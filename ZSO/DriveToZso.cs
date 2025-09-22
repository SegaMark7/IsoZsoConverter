using Microsoft.Win32.SafeHandles;
using System;
using System.IO;
using System.Threading;

namespace ZSO
{
    public class DriveToZso
    {
        public event EventHandler<ZsoCompressionProgressEventArgs> ProgressChanged;

        public event EventHandler ProgressCanceled;
        public event EventHandler ProgressCompleted;
        public event EventHandler<DriveToZsoExceptionEventArgs> ProgressException;

        public DriveToZso()
        {
            this._autoEvent = new AutoResetEvent(false);
        }

        public void CreateZso(string discPath, string output, int compressThreshold = 100, byte defaultPadding = 0)
        {
            if (this._thWorks != null && this._thWorks.ThreadState == ThreadState.Running)
            {
                return;
            }
            this._discPath = discPath;
            this.ZsoFilePath = output;
            this.CompressThreshold = compressThreshold;
            this.DefaultPadding = defaultPadding;
            this._thWorks = new Thread(new ThreadStart(this.DoWork));
            this._thWorks.Name = "DriveToZsoThread";
            this._thWorks.Start();
        }

        public void Abort()
        {
            this._autoEvent.Set();
        }

        public bool IsRunning
        {
            get
            {
                Thread thWorks = this._thWorks;
                return thWorks != null && thWorks.IsAlive;
            }
        }

        private void DoWork()
        {
            //IL_0017: Unknown result type (might be due to invalid IL or missing references)
            //IL_001d: Expected O, but got Unknown
            //IL_002a: Unknown result type (might be due to invalid IL or missing references)
            //IL_0030: Invalid comparison between Unknown and I4
            //IL_00b5: Unknown result type (might be due to invalid IL or missing references)
            lock (thisLock)
            {
                DriveInfo val = new DriveInfo(_discPath);
                DiscLength = val.TotalSize;
                if ((int)val.DriveType != 5)
                {
                    this.ProgressException?.Invoke(this, new DriveToZsoExceptionEventArgs(DriveToZsoExceptions.DriveNotCdRom));
                    return;
                }
                if (!val.IsReady)
                {
                    this.ProgressException?.Invoke(this, new DriveToZsoExceptionEventArgs(DriveToZsoExceptions.DriveEmptyOrNotReady));
                    return;
                }
                if (File.Exists(ZsoFilePath))
                {
                    this.ProgressException?.Invoke(this, new DriveToZsoExceptionEventArgs(DriveToZsoExceptions.ZsoFileAlreadyExists));
                    return;
                }
                if (new DriveInfo(Path.GetPathRoot(ZsoFilePath)).TotalSize < DiscLength)
                {
                    this.ProgressException?.Invoke(this, new DriveToZsoExceptionEventArgs(DriveToZsoExceptions.NoFreeSpace));
                    return;
                }
                _autoEvent.Reset();
                SafeFileHandle safeFileHandle = CreateFileDevice(_discPath);
                FileStream fileStream = null;
                FileStream fileStream2 = null;
                try
                {
                    if (safeFileHandle.IsClosed)
                    {
                        throw new IOException("The device handle is closed.");
                    }
                    if (safeFileHandle.IsInvalid)
                    {
                        throw new IOException("The device handle is invalid.");
                    }
                    fileStream = new FileStream(safeFileHandle, FileAccess.Read);
                    fileStream2 = new FileStream(ZsoFilePath, FileMode.CreateNew);
                    _ = new byte[20480];
                    byte b = (byte)(DiscLength / 2147483648u);
                    long num = DiscLength / 2048;
                    fileStream2.Write(BitConverter.GetBytes(1330858330u), 0, 4);
                    fileStream2.Write(BitConverter.GetBytes(24u), 0, 4);
                    fileStream2.Write(BitConverter.GetBytes((ulong)DiscLength), 0, 8);
                    fileStream2.Write(BitConverter.GetBytes(2048u), 0, 4);
                    fileStream2.WriteByte(1);
                    fileStream2.WriteByte(b);
                    fileStream2.Write(new byte[2], 0, 2);
                    long position = fileStream2.Position;
                    uint[] array = new uint[num + 1];
                    byte[] buffer = new byte[4];
                    for (int i = 0; i < array.Length; i++)
                    {
                        fileStream2.Write(buffer, 0, 4);
                    }
                    ulong num2 = (ulong)fileStream2.Position;
                    long num3 = 0L;
                    int num4 = -1;
                    bool flag = false;
                    while (num3 < num)
                    {
                        if (_autoEvent.WaitOne(0, exitContext: false))
                        {
                            flag = true;
                            this.ProgressCanceled?.Invoke(this, EventArgs.Empty);
                            break;
                        }
                        byte[] array2 = new byte[2048];
                        int num5 = fileStream.Read(array2, 0, 2048);
                        int num6 = 10240;
                        byte[] array3 = new byte[num6];
                        int num7 = LZ4Extern.LZ4_compress_default(array2, array3, num5, num6);
                        if (num2 % (ulong)(1L << (int)b) != 0)
                        {
                            uint num8 = (uint)((uint)(1 << (int)b) - num2 % (uint)(1 << (int)b));
                            for (int j = 0; j < num8; j++)
                            {
                                fileStream2.WriteByte(DefaultPadding);
                            }
                            num2 += num8;
                        }
                        array[num3] = (uint)(num2 >> (int)b);
                        if (num7 <= 0)
                        {
                            throw new Exception("Decompressed 0 bytes!");
                        }
                        if (num7 == 0 || 100 * num7 / num5 >= CompressThreshold)
                        {
                            Array.Copy(array2, 0, array3, 0, num5);
                            array[num3] |= 2147483648u;
                            num7 = num5;
                        }
                        else if ((array[num3] & 0x80000000u) != 0)
                        {
                            throw new Exception("Align error");
                        }
                        fileStream2.Write(array3, 0, num7);
                        num2 += (uint)num7;
                        num3++;
                        int num9 = (int)(100 * fileStream.Position / DiscLength);
                        if (num9 > num4)
                        {
                            num4 = num9;
                            int ratio = (int)(num2 * 100 / (ulong)fileStream.Position);
                            ZsoCompressionProgressEventArgs e = new ZsoCompressionProgressEventArgs(num9, ratio);
                            this.ProgressChanged(this, e);
                        }
                    }
                    if (!flag)
                    {
                        array[num3] = (uint)(num2 >> (int)b);
                        fileStream2.Seek(position, SeekOrigin.Begin);
                        for (int k = 0; k < array.Length; k++)
                        {
                            fileStream2.Write(BitConverter.GetBytes(array[k]), 0, 4);
                        }
                        this.ProgressCompleted?.Invoke(this, EventArgs.Empty);
                    }
                    if (!flag)
                    {
                        return;
                    }
                    try
                    {
                        if (fileStream2 != null)
                        {
                            fileStream2.Close();
                            fileStream2.Dispose();
                        }
                        File.Delete(ZsoFilePath);
                    }
                    catch (Exception)
                    {
                    }
                }
                catch (Exception ex2)
                {
                    this.ProgressException?.Invoke(this, new DriveToZsoExceptionEventArgs(DriveToZsoExceptions.Other, ex2.Message));
                }
                finally
                {
                    if (fileStream != null)
                    {
                        fileStream.Close();
                        fileStream.Dispose();
                    }
                    if (fileStream2 != null)
                    {
                        fileStream2.Close();
                        fileStream2.Dispose();
                    }
                    safeFileHandle.Close();
                    safeFileHandle.Dispose();
                }
            }
        }

        private SafeFileHandle CreateFileDevice(string path)
        {
            string str = path.EndsWith("\\") ? path.Substring(0, path.Length - 1) : path;
            return new SafeFileHandle(SafeNativeMethods.CreateFile("\\\\.\\" + str, 2147483648U, 1U, IntPtr.Zero, 3U, 128U, IntPtr.Zero), true);
        }

        public void Dispose()
        {
            if (this._autoEvent != null)
            {
                this._autoEvent.Close();
            }
            GC.SuppressFinalize(this);
        }

        private Thread _thWorks;
        private readonly AutoResetEvent _autoEvent;
        private int CompressThreshold;
        private byte DefaultPadding;
        private long DiscLength;
        private string _discPath;
        private string ZsoFilePath;
        private readonly object thisLock = new object();

        public const int DEFAULT_BUFFER_SIZE = 20480;
    }
}

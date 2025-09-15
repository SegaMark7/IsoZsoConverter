using Microsoft.Win32.SafeHandles;
using System;
using System.IO;
using System.Threading;

namespace ZSO
{
    public class DriveToIso
    {
        public event EventHandler<DriveToIsoEventArgs> ProgressChanged;
        public event EventHandler ProgressCanceled;
        public event EventHandler ProgressCompleted;
        public event EventHandler<DriveToIsoExceptionEventArgs> ProgressException;

        public DriveToIso()
        {
            this._autoEvent = new AutoResetEvent(false);
        }

        public void CreateIso(string discPath, string output)
        {
            if (this._thWorks != null && this._thWorks.ThreadState == ThreadState.Running)
            {
                return;
            }
            this._discPath = discPath;
            this.IsoFilePath = output;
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
            lock (thisLock)
            {
                _autoEvent.Reset();
                DriveInfo val = new DriveInfo(_discPath);
                DiscLength = val.TotalSize;
                if ((int)val.DriveType != 5)
                {
                    this.ProgressException?.Invoke(this, new DriveToIsoExceptionEventArgs(DriveToIsoExceptions.DriveNotCdRom));
                    return;
                }
                if (!val.IsReady)
                {
                    this.ProgressException?.Invoke(this, new DriveToIsoExceptionEventArgs(DriveToIsoExceptions.DriveEmptyOrNotReady));
                    return;
                }
                if (File.Exists(IsoFilePath))
                {
                    this.ProgressException?.Invoke(this, new DriveToIsoExceptionEventArgs(DriveToIsoExceptions.IsoFileAlreadyExists));
                    return;
                }
                if (new DriveInfo(Path.GetPathRoot(IsoFilePath)).TotalSize < DiscLength)
                {
                    this.ProgressException?.Invoke(this, new DriveToIsoExceptionEventArgs(DriveToIsoExceptions.NoFreeSpace));
                    return;
                }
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
                    fileStream2 = new FileStream(IsoFilePath, FileMode.CreateNew);
                    byte[] buffer = new byte[20480];
                    int num = -1;
                    bool flag = false;
                    do
                    {
                        if (_autoEvent.WaitOne(0, exitContext: false))
                        {
                            flag = true;
                            this.ProgressCanceled?.Invoke(this, EventArgs.Empty);
                            break;
                        }
                        int count = fileStream.Read(buffer, 0, 20480);
                        fileStream2.Write(buffer, 0, count);
                        int num2 = (int)(100 * fileStream.Position / DiscLength);
                        if (num2 > num)
                        {
                            num = num2;
                            DriveToIsoEventArgs e = new DriveToIsoEventArgs(num2);
                            this.ProgressChanged?.Invoke(this, e);
                        }
                    }
                    while (fileStream.Position < DiscLength);
                    if (flag)
                    {
                        try
                        {
                            if (fileStream2 != null)
                            {
                                fileStream2.Close();
                                fileStream2.Dispose();
                            }
                            File.Delete(IsoFilePath);
                        }
                        catch (Exception)
                        {
                        }
                    }
                    if (!flag)
                    {
                        this.ProgressCompleted?.Invoke(this, EventArgs.Empty);
                    }
                }
                catch (Exception ex2)
                {
                    this.ProgressException?.Invoke(this, new DriveToIsoExceptionEventArgs(DriveToIsoExceptions.Other, ex2.Message));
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

        private long DiscLength;

        private string _discPath;

        private string IsoFilePath;

        private readonly object thisLock = new object();

        public const int DEFAULT_BUFFER_SIZE = 20480;
    }
}

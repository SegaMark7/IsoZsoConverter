using Microsoft.Win32.SafeHandles;
using System;
using System.IO;
using System.Threading;

namespace ZSO
{
    // Token: 0x02000005 RID: 5
    public class DriveToIso
    {
        // Token: 0x14000001 RID: 1
        // (add) Token: 0x06000006 RID: 6 RVA: 0x00002090 File Offset: 0x00000290
        // (remove) Token: 0x06000007 RID: 7 RVA: 0x000020C8 File Offset: 0x000002C8
        public event EventHandler<DriveToIsoEventArgs> ProgressChanged;

        // Token: 0x14000002 RID: 2
        // (add) Token: 0x06000008 RID: 8 RVA: 0x00002100 File Offset: 0x00000300
        // (remove) Token: 0x06000009 RID: 9 RVA: 0x00002138 File Offset: 0x00000338
        public event EventHandler ProgressCanceled;

        // Token: 0x14000003 RID: 3
        // (add) Token: 0x0600000A RID: 10 RVA: 0x00002170 File Offset: 0x00000370
        // (remove) Token: 0x0600000B RID: 11 RVA: 0x000021A8 File Offset: 0x000003A8
        public event EventHandler ProgressCompleted;

        // Token: 0x14000004 RID: 4
        // (add) Token: 0x0600000C RID: 12 RVA: 0x000021E0 File Offset: 0x000003E0
        // (remove) Token: 0x0600000D RID: 13 RVA: 0x00002218 File Offset: 0x00000418
        public event EventHandler<DriveToIsoExceptionEventArgs> ProgressException;

        // Token: 0x0600000E RID: 14 RVA: 0x0000224D File Offset: 0x0000044D
        public DriveToIso()
        {
            this._autoEvent = new AutoResetEvent(false);
        }

        // Token: 0x0600000F RID: 15 RVA: 0x0000226C File Offset: 0x0000046C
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

        // Token: 0x06000010 RID: 16 RVA: 0x000022CF File Offset: 0x000004CF
        public void Abort()
        {
            this._autoEvent.Set();
        }

        // Token: 0x17000004 RID: 4
        // (get) Token: 0x06000011 RID: 17 RVA: 0x000022DD File Offset: 0x000004DD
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

        // Token: 0x06000013 RID: 19 RVA: 0x000025F0 File Offset: 0x000007F0
        private SafeFileHandle CreateFileDevice(string path)
        {
            string str = path.EndsWith("\\") ? path.Substring(0, path.Length - 1) : path;
            return new SafeFileHandle(SafeNativeMethods.CreateFile("\\\\.\\" + str, 2147483648U, 1U, IntPtr.Zero, 3U, 128U, IntPtr.Zero), true);
        }

        // Token: 0x06000014 RID: 20 RVA: 0x00002649 File Offset: 0x00000849
        public void Dispose()
        {
            if (this._autoEvent != null)
            {
                this._autoEvent.Close();
            }
            GC.SuppressFinalize(this);
        }

        // Token: 0x0400000A RID: 10
        private Thread _thWorks;

        // Token: 0x0400000B RID: 11
        private readonly AutoResetEvent _autoEvent;

        // Token: 0x0400000C RID: 12
        private long DiscLength;

        // Token: 0x0400000D RID: 13
        private string _discPath;

        // Token: 0x0400000E RID: 14
        private string IsoFilePath;

        // Token: 0x0400000F RID: 15
        private readonly object thisLock = new object();

        // Token: 0x04000010 RID: 16
        public const int DEFAULT_BUFFER_SIZE = 20480;
    }
}

using System;
using System.IO;
using System.Threading;

namespace ZSO
{
    public class ZsoToIso : IDisposable
    {
        public event EventHandler<ZsoDecompressionProgressEventArgs> ProgressChanged;
        public event EventHandler ProgressCanceled;
        public event EventHandler ProgressCompleted;
        public event EventHandler<ZsoToIsoExceptionEventArgs> ProgressException;

        public ZsoToIso()
        {
            this._autoEvent = new AutoResetEvent(false);
        }

        public void Run(string zsoFilePath, string isoFilePath, string debugIsoFilePath = null)
        {
            this.IsoFilePath = isoFilePath;
            this.ZsoFilePath = zsoFilePath;
            this.DebugIsoFilePath = debugIsoFilePath;
            if (this._thWorks != null && this._thWorks.ThreadState == ThreadState.Running)
            {
                return;
            }
            this._thWorks = new Thread(new ThreadStart(this.DoWork));
            this._thWorks.Name = "ZsoToIsoThread";
            this._thWorks.Start();
        }

        public void RunSync(string zsoFilePath, string isoFilePath, string debugIsoFilePath = null)
        {
            this.IsoFilePath = isoFilePath;
            this.ZsoFilePath = zsoFilePath;
            this.DebugIsoFilePath = debugIsoFilePath;
            this.DoWork();
        }

        public void DoWork()
        {
            lock (thisLock)
            {
                try
                {
                    if (!File.Exists(ZsoFilePath))
                    {
                        this.ProgressException?.Invoke(this, new ZsoToIsoExceptionEventArgs(ZsoToIsoExceptions.ZsoFileNotFound));
                        return;
                    }
                    if (File.Exists(IsoFilePath))
                    {
                        this.ProgressException?.Invoke(this, new ZsoToIsoExceptionEventArgs(ZsoToIsoExceptions.IsoFileAlreadyExists));
                        return;
                    }
                    using ZSOReadStream zSOReadStream = new ZSOReadStream(ZsoFilePath, DebugIsoFilePath);//TODO
                    using FileStream fileStream = new FileStream(IsoFilePath, FileMode.CreateNew);//TODO
                    byte[] buffer = new byte[10485760];
                    zSOReadStream.Seek(0L, SeekOrigin.Begin);
                    fileStream.Seek(0L, SeekOrigin.Begin);
                    int num = 0;
                    int num2 = -1;
                    bool flag = false;
                    do
                    {
                        if (_autoEvent.WaitOne(0, exitContext: false))
                        {
                            flag = true;
                            this.ProgressCanceled?.Invoke(this, null);
                            break;
                        }
                        num = zSOReadStream.Read(buffer, 0, 10485760);
                        if (num > 0)
                        {
                            fileStream.Write(buffer, 0, num);
                        }
                        int num3 = (int)(100 * zSOReadStream.Position / zSOReadStream.Length);
                        if (num3 > num2)
                        {
                            num2 = num3;
                            ZsoDecompressionProgressEventArgs e = new ZsoDecompressionProgressEventArgs(num3);
                            this.ProgressChanged?.Invoke(this, e);
                        }
                    }
                    while (num > 0);
                    Console.WriteLine("ziso decompress completed , total size = {0}, rate {1}%", fileStream.Position, zSOReadStream.Position * 100 / fileStream.Length);
                    fileStream.Close();
                    zSOReadStream.Close();
                    if (flag)
                    {
                        try
                        {
                            File.Delete(IsoFilePath);
                        }
                        catch (Exception)
                        {
                        }
                    }
                    if (this.ProgressCompleted != null && !flag)
                    {
                        this.ProgressCompleted(this, null);
                    }
                }
                catch (Exception ex2)
                {
                    this.ProgressException?.Invoke(this, new ZsoToIsoExceptionEventArgs(ZsoToIsoExceptions.Other, ex2.Message));
                }
            }
        }

        public bool IsRunning
        {
            get
            {
                Thread thWorks = this._thWorks;
                return thWorks != null && thWorks.IsAlive;
            }
        }

        public void Abort()
        {
            this._autoEvent.Set();
        }

        public void Dispose()
        {
            if (this._autoEvent != null)
            {
                this._autoEvent.Close();
            }
        }

        private Thread _thWorks;
        private readonly AutoResetEvent _autoEvent;
        private readonly object thisLock = new object();
        private string IsoFilePath;
        private string ZsoFilePath;
        private string DebugIsoFilePath;
        private const int BUFF_SIZE = 10485760;
    }
}

using System;
using System.IO;
using System.Threading;

namespace ZSO
{
    public class ZsoToIso : IDisposable
    {
        public event EventHandler<ZsoDecompressionProgressEventArgs>? ProgressChanged;
        public event EventHandler? ProgressCanceled;
        public event EventHandler? ProgressCompleted;
        public event EventHandler<ZsoToIsoExceptionEventArgs>? ProgressException;

        private Thread? _thread;
        private readonly AutoResetEvent _autoEvent = new(false);
        private readonly object _lock = new();
        private string? _isoFilePath;
        private string? _zsoFilePath;
        private string? _debugIsoFilePath;

        private const int BufferSize = 10 * 1024 * 1024; // 10 MB

        public void Run(string zsoFilePath, string isoFilePath, string? debugIsoFilePath = null)
        {
            _zsoFilePath = zsoFilePath;
            _isoFilePath = isoFilePath;
            _debugIsoFilePath = debugIsoFilePath;

            if (IsRunning) return;

            _thread = new Thread(DoWork) { Name = "ZsoToIsoThread" };
            _thread.Start();
        }

        public void RunSync(string zsoFilePath, string isoFilePath, string? debugIsoFilePath = null)
        {
            _zsoFilePath = zsoFilePath;
            _isoFilePath = isoFilePath;
            _debugIsoFilePath = debugIsoFilePath;

            DoWork();
        }

        private void DoWork()
        {
            lock (_lock)
            {
                try
                {
                    if (!File.Exists(_zsoFilePath))
                    {
                        ProgressException?.Invoke(this, new ZsoToIsoExceptionEventArgs(ZsoToIsoExceptions.ZsoFileNotFound));
                        return;
                    }

                    //if (File.Exists(IsoFilePath)) 
                    //{ 
                    // this.ProgressException?.Invoke(this, new ZsoToIsoExceptionEventArgs(ZsoToIsoExceptions.IsoFileAlreadyExists)); 
                    // return; 
                    //}

                    using var zsoStream = new ZSOReadStream(_zsoFilePath, _debugIsoFilePath);
                    using var isoStream = new FileStream(_isoFilePath, FileMode.Create, FileAccess.Write, FileShare.None);

                    var buffer = new byte[BufferSize];
                    int bytesRead;
                    int lastPercent = -1;
                    bool canceled = false;

                    do
                    {
                        if (_autoEvent.WaitOne(0))
                        {
                            canceled = true;
                            ProgressCanceled?.Invoke(this, EventArgs.Empty);
                            break;
                        }

                        bytesRead = zsoStream.Read(buffer, 0, buffer.Length);
                        if (bytesRead > 0)
                            isoStream.Write(buffer, 0, bytesRead);

                        int percent = (int)(100 * zsoStream.Position / zsoStream.Length);
                        if (percent > lastPercent)
                        {
                            lastPercent = percent;
                            ProgressChanged?.Invoke(this, new ZsoDecompressionProgressEventArgs(percent));
                        }
                    }
                    while (bytesRead > 0);

                    Console.WriteLine(
                        "ziso decompress completed , total size = {0}, rate {1}%",
                        isoStream.Position,
                        zsoStream.Position * 100 / isoStream.Length);

                    if (canceled)
                    {
                        try { File.Delete(_isoFilePath); } catch { }
                    }
                    else
                    {
                        ProgressCompleted?.Invoke(this, EventArgs.Empty);
                    }
                }
                catch (Exception ex)
                {
                    ProgressException?.Invoke(this,
                        new ZsoToIsoExceptionEventArgs(ZsoToIsoExceptions.Other, ex.Message));
                }
            }
        }

        public bool IsRunning => _thread?.IsAlive ?? false;

        public void Abort() => _autoEvent.Set();

        public void Dispose()
        {
            _autoEvent.Dispose();
        }
    }
}

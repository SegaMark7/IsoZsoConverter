using K4os.Compression.LZ4;
using System;
using System.IO;
using System.Threading;

namespace ZSO
{
    public class IsoToZso : IDisposable
    {
        public event EventHandler<ZsoCompressionProgressEventArgs>? ProgressChanged;
        public event EventHandler? ProgressCanceled;
        public event EventHandler? ProgressCompleted;
        public event EventHandler<IsoToZsoExceptionEventArgs>? ProgressException;

        private Thread? _workerThread;
        private readonly AutoResetEvent _autoEvent = new(false);
        private readonly object _lockObj = new();

        private string _isoFilePath = string.Empty;
        private string _zsoFilePath = string.Empty;
        private int _compressThreshold;
        private byte _defaultPadding;

        public bool IsRunning => _workerThread?.IsAlive == true;

        public IsoToZso() { }

        public void Run(string isoFilePath, string zsoFilePath, int compressThreshold = 100, byte defaultPadding = 0)
        {
            _isoFilePath = isoFilePath;
            _zsoFilePath = zsoFilePath;
            _compressThreshold = compressThreshold;
            _defaultPadding = defaultPadding;

            _workerThread = new Thread(DoWork)
            {
                Name = "IsoToZsoThread",
                IsBackground = true
            };
            _workerThread.Start();
        }

        public void RunSync(string isoFilePath, string zsoFilePath, int compressThreshold = 100, byte defaultPadding = 0)
        {
            _isoFilePath = isoFilePath;
            _zsoFilePath = zsoFilePath;
            _compressThreshold = compressThreshold;
            _defaultPadding = defaultPadding;
            DoWork();
        }

        private void DoWork()
        {
            lock (_lockObj)
            {
                try
                {
                    if (!File.Exists(_isoFilePath))
                    {
                        ProgressException?.Invoke(this, 
                            new IsoToZsoExceptionEventArgs(IsoToZsoExceptions.IsoFileNotFound));//TODO: e.Msg=null
                        return;
                    }

                    //if (File.Exists(ZsoFilePath))
                    //{
                    //    this.ProgressException?.Invoke(this, new IsoToZsoExceptionEventArgs(IsoToZsoExceptions.ZsoFileAlreadyExists));
                    //    return;
                    //}

                    _autoEvent.Reset();

                    using var iso = new FileStream(_isoFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    using var zso = new FileStream(_zsoFilePath, FileMode.Create, FileAccess.Write, FileShare.None);

                    if (iso.Length <= 0)
                    {
                        ProgressException?.Invoke(this,
                            new IsoToZsoExceptionEventArgs(IsoToZsoExceptions.IsoFileIsInvalid));
                        return;
                    }

                    long length = iso.Length;
                    byte alignShift = (byte)(length / 2147483648u);
                    long sectorCount = length / 2048;

                    // заголовок ZSO
                    zso.Write(BitConverter.GetBytes(1330858330u), 0, 4); // 'ZISO'
                    zso.Write(BitConverter.GetBytes(24u), 0, 4);
                    zso.Write(BitConverter.GetBytes((ulong)length), 0, 8);
                    zso.Write(BitConverter.GetBytes(2048u), 0, 4);
                    zso.WriteByte(1);
                    zso.WriteByte(alignShift);
                    zso.Write(new byte[2], 0, 2);

                    long indexPos = zso.Position;
                    uint[] index = new uint[sectorCount + 1];
                    zso.Position += index.Length * 4; // резервируем место под таблицу индексов

                    ulong outPos = (ulong)zso.Position;
                    long sector = 0;
                    int lastPercent = -1;
                    bool canceled = false;

                    byte[] inBuf = new byte[2048];
                    byte[] outBuf = new byte[10240];

                    while (sector < sectorCount)
                    {
                        if (_autoEvent.WaitOne(0, false))
                        {
                            canceled = true;
                            ProgressCanceled?.Invoke(this, EventArgs.Empty);
                            break;
                        }

                        int read = iso.Read(inBuf, 0, inBuf.Length);
                        int compressed = LZ4Codec.Encode(inBuf, 0, read, outBuf, 0, outBuf.Length);

                        // выравнивание
                        if (outPos % (1u << alignShift) != 0)
                        {
                            uint pad = (uint)((1u << alignShift) - (outPos % (1u << alignShift)));
                            zso.Write(new byte[pad], 0, (int)pad);
                            outPos += pad;
                        }

                        index[sector] = (uint)(outPos >> alignShift);

                        if (compressed <= 0 || 100 * compressed / read >= _compressThreshold)
                        {
                            Array.Copy(inBuf, 0, outBuf, 0, read);
                            index[sector] |= 0x80000000u;
                            compressed = read;
                        }

                        zso.Write(outBuf, 0, compressed);
                        outPos += (uint)compressed;
                        sector++;

                        int percent = (int)(100 * iso.Position / iso.Length);
                        if (percent > lastPercent)
                        {
                            lastPercent = percent;
                            int ratio = (int)(outPos * 100 / (ulong)iso.Position);
                            ProgressChanged?.Invoke(this, new ZsoCompressionProgressEventArgs(percent, ratio));
                        }
                    }

                    // финальный индекс
                    index[sector] = (uint)(outPos >> alignShift);
                    zso.Seek(indexPos, SeekOrigin.Begin);
                    foreach (uint v in index)
                        zso.Write(BitConverter.GetBytes(v), 0, 4);

                    if (canceled)
                    {
                        try { File.Delete(_zsoFilePath); } catch { }
                    }
                    else
                    {
                        int rate = (int)(outPos * 100 / (ulong)length);
                        Console.WriteLine($"ziso compress completed , total size = {outPos}, rate {rate}%");
                        ProgressCompleted?.Invoke(this, EventArgs.Empty);
                    }
                }
                catch (Exception ex)
                {
                    ProgressException?.Invoke(this,
                        new IsoToZsoExceptionEventArgs(IsoToZsoExceptions.Other, ex.Message));
                }
            }
        }

        public void Abort()
        {
            _autoEvent.Set();
        }

        public void Dispose()
        {
            _autoEvent.Dispose();
        }
    }
}

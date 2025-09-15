using K4os.Compression.LZ4;
using System;
using System.IO;
using System.Threading;

namespace ZSO
{
    // Token: 0x02000011 RID: 17
    public class IsoToZso : IDisposable
    {
        // Token: 0x1400000D RID: 13
        // (add) Token: 0x06000044 RID: 68 RVA: 0x0000343C File Offset: 0x0000163C
        // (remove) Token: 0x06000045 RID: 69 RVA: 0x00003474 File Offset: 0x00001674
        public event EventHandler<ZsoCompressionProgressEventArgs> ProgressChanged;

        // Token: 0x1400000E RID: 14
        // (add) Token: 0x06000046 RID: 70 RVA: 0x000034AC File Offset: 0x000016AC
        // (remove) Token: 0x06000047 RID: 71 RVA: 0x000034E4 File Offset: 0x000016E4
        public event EventHandler ProgressCanceled;

        // Token: 0x1400000F RID: 15
        // (add) Token: 0x06000048 RID: 72 RVA: 0x0000351C File Offset: 0x0000171C
        // (remove) Token: 0x06000049 RID: 73 RVA: 0x00003554 File Offset: 0x00001754
        public event EventHandler ProgressCompleted;

        // Token: 0x14000010 RID: 16
        // (add) Token: 0x0600004A RID: 74 RVA: 0x0000358C File Offset: 0x0000178C
        // (remove) Token: 0x0600004B RID: 75 RVA: 0x000035C4 File Offset: 0x000017C4
        public event EventHandler<IsoToZsoExceptionEventArgs> ProgressException;

        // Token: 0x0600004C RID: 76 RVA: 0x000035F9 File Offset: 0x000017F9
        public IsoToZso()
        {
            this._autoEvent = new AutoResetEvent(false);
        }

        // Token: 0x0600004D RID: 77 RVA: 0x00003618 File Offset: 0x00001818
        public void Run(string isoFilePath, string zsoFilePath, int compressThreshold = 100, byte defaultPadding = 0)
        {
            this.IsoFilePath = isoFilePath;
            this.ZsoFilePath = zsoFilePath;
            this.CompressThreshold = compressThreshold;
            this.DefaultPadding = defaultPadding;
            this._thWorks = new Thread(new ThreadStart(this.DoWork));
            this._thWorks.Name = "IsoToZsoThread";
            this._thWorks.Start();
        }

        // Token: 0x0600004E RID: 78 RVA: 0x00003674 File Offset: 0x00001874
        public void RunSync(string isoFilePath, string zsoFilePath, int compressThreshold = 100, byte defaultPadding = 0)
        {
            this.IsoFilePath = isoFilePath;
            this.ZsoFilePath = zsoFilePath;
            this.CompressThreshold = compressThreshold;
            this.DefaultPadding = defaultPadding;
            this.DoWork();
        }


        private void DoWork()
        {
            lock (thisLock)
            {
                try
                {
                    if (!File.Exists(IsoFilePath))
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

                    using var iso = new FileStream(IsoFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    using var zso = new FileStream(ZsoFilePath, FileMode.Create, FileAccess.Write, FileShare.None);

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
                    zso.Position += index.Length * 4; // место под таблицу индексов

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

                        if (compressed <= 0 || 100 * compressed / read >= CompressThreshold)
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
                        try { File.Delete(ZsoFilePath); } catch { }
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



        // Token: 0x17000011 RID: 17
        // (get) Token: 0x06000050 RID: 80 RVA: 0x00003AEC File Offset: 0x00001CEC
        public bool IsRunning
        {
            get
            {
                Thread thWorks = this._thWorks;
                return thWorks != null && thWorks.IsAlive;
            }
        }

        // Token: 0x06000051 RID: 81 RVA: 0x00003AFF File Offset: 0x00001CFF
        public void Abort()
        {
            this._autoEvent.Set();
        }

        // Token: 0x06000052 RID: 82 RVA: 0x00003B0D File Offset: 0x00001D0D
        public void Dispose()
        {
            if (this._autoEvent != null)
            {
                this._autoEvent.Close();
            }
        }

        // Token: 0x0400004A RID: 74
        private Thread _thWorks;

        // Token: 0x0400004B RID: 75
        private readonly AutoResetEvent _autoEvent;

        // Token: 0x0400004C RID: 76
        private readonly object thisLock = new object();

        // Token: 0x0400004D RID: 77
        private string IsoFilePath;

        // Token: 0x0400004E RID: 78
        private string ZsoFilePath;

        // Token: 0x0400004F RID: 79
        private int CompressThreshold;

        // Token: 0x04000050 RID: 80
        private byte DefaultPadding;
    }
}

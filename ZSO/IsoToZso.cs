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
                        this.ProgressException?.Invoke(this, new IsoToZsoExceptionEventArgs(IsoToZsoExceptions.IsoFileNotFound));//TODO: e.Msg=null
                        return;
                    }

                    //if (File.Exists(ZsoFilePath))
                    //{
                    //    this.ProgressException?.Invoke(this, new IsoToZsoExceptionEventArgs(IsoToZsoExceptions.ZsoFileAlreadyExists));
                    //    return;
                    //}

                    _autoEvent.Reset();
                    using FileStream fileStream = new FileStream(IsoFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    using FileStream fileStream2 = new FileStream(ZsoFilePath, FileMode.OpenOrCreate);
                    if (fileStream.Length <= 0)
                    {
                        this.ProgressException?.Invoke(this, new IsoToZsoExceptionEventArgs(IsoToZsoExceptions.IsoFileIsInvalid));
                        return;
                    }

                    long length = fileStream.Length;
                    byte b = (byte)(length / 2147483648u);
                    long num = length / 2048;
                    fileStream2.Write(BitConverter.GetBytes(1330858330u), 0, 4);
                    fileStream2.Write(BitConverter.GetBytes(24u), 0, 4);
                    fileStream2.Write(BitConverter.GetBytes((ulong)length), 0, 8);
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
                            if (this.ProgressCanceled != null)
                            {
                                this.ProgressCanceled(this, null);
                            }

                            break;
                        }

                        byte[] array2 = new byte[2048];
                        int num5 = fileStream.Read(array2, 0, 2048);
                        int num6 = 10240;
                        byte[] array3 = new byte[num6];
                        int num7 = LZ4Codec.Encode(
                                        array2, 0, num5,      // входной буфер и размер
                                        array3, 0, num6       // выходной буфер и размер
                                    );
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
                        int num9 = (int)(100 * fileStream.Position / fileStream.Length);
                        if (num9 > num4)
                        {
                            num4 = num9;
                            int ratio = (int)(num2 * 100 / (ulong)fileStream.Position);
                            ZsoCompressionProgressEventArgs e = new ZsoCompressionProgressEventArgs(num9, ratio);
                            if (this.ProgressChanged != null)
                            {
                                this.ProgressChanged(this, e);
                            }
                        }
                    }

                    array[num3] = (uint)(num2 >> (int)b);
                    fileStream2.Seek(position, SeekOrigin.Begin);
                    for (int k = 0; k < array.Length; k++)
                    {
                        fileStream2.Write(BitConverter.GetBytes(array[k]), 0, 4);
                    }

                    uint num10 = (uint)(num2 * 100 / (ulong)length);
                    Console.WriteLine("ziso compress completed , total size = {0}, rate {1}%", num2, num10);
                    fileStream.Close();
                    fileStream2.Close();
                    fileStream.Dispose();
                    fileStream2.Dispose();
                    if (flag)
                    {
                        try
                        {
                            File.Delete(ZsoFilePath);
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
                    this.ProgressException?.Invoke(this, new IsoToZsoExceptionEventArgs(IsoToZsoExceptions.Other, ex2.Message));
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

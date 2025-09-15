using K4os.Compression.LZ4;
using System;
using System.IO;
using System.Security.Cryptography;

namespace ZSO
{
    public class ZSOReadStream : Stream
    {
        public ZSOReadStream(string filePath, string debugIsoPath = null)
        {
            this.isDebug = (debugIsoPath != null);
            if (this.isDebug)
            {
                this.isoStreamReal = new FileStream(debugIsoPath, FileMode.Open);
            }
            this.Position = 0L;
            this.isoStream = new FileStream(filePath, FileMode.Open);
            byte[] array = new byte[4];
            this.isoStream.Read(array, 0, array.Length);
            this.magic = BitConverter.ToUInt32(array, 0);
            if (this.magic != 1330858330U)
            {
                throw new Exception("Bad ZSO magic");
            }
            byte[] array2 = new byte[4];
            this.isoStream.Read(array2, 0, array2.Length);
            this.header_size = BitConverter.ToUInt32(array2, 0);
            byte[] array3 = new byte[8];
            this.isoStream.Read(array3, 0, array3.Length);
            this.total_bytes = BitConverter.ToUInt64(array3, 0);
            byte[] array4 = new byte[4];
            this.isoStream.Read(array4, 0, array4.Length);
            this.block_size = BitConverter.ToUInt32(array4, 0);
            byte[] array5 = new byte[1];
            this.isoStream.Read(array5, 0, array5.Length);
            this.ver = array5[0];
            byte[] array6 = new byte[1];
            this.isoStream.Read(array6, 0, array6.Length);
            this.align = array6[0];
            this.isoStream.Read(this.rsv_06, 0, 2);
            this.total_block = (long)(this.total_bytes / (ulong)this.block_size);
            this.indexesBuff = new uint[this.total_block + 1L];
            byte[] array7 = new byte[4];
            uint num = 0U;
            while ((ulong)num <= (ulong)this.total_block)
            {
                this.isoStream.Read(array7, 0, 4);
                this.indexesBuff[(int)num] = BitConverter.ToUInt32(array7, 0);
                num += 1U;
            }
        }

        public override bool CanRead
        {
            get
            {
                return true;
            }
        }

        public override bool CanSeek
        {
            get
            {
                return true;
            }
        }

        public override bool CanWrite
        {
            get
            {
                return false;
            }
        }

        public override long Length
        {
            get
            {
                return (long)this.total_bytes;
            }
        }

        public override long Position { get; set; }

        public override void Flush()
        {
            this.isoStream.Flush();
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            if (origin == SeekOrigin.Begin)
            {
                this.Position = offset;
            }
            else
            {
                if (origin != SeekOrigin.Current)
                {
                    throw new NotSupportedException();
                }
                this.Position += offset;
            }
            return this.Position;
        }

        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        private string GetMd5(byte[] bytes, int bytesL)
        {
            MD5 md = MD5.Create();
            md.TransformFinalBlock(bytes, 0, bytesL);
            return BitConverter.ToString(md.Hash).Replace("-", "");
        }

        public override int Read(byte[] reqBuffer, int reqOffset, int reqCount)
        {
            long num = this.Position / (long)((ulong)this.block_size);
            int num2 = reqCount;
            long num3 = this.Position - num * (long)((ulong)this.block_size);
            int num4 = 0;
            while (num2 > 0 && num < this.total_block)
            {
                uint num5 = this.indexesBuff[(int)(checked((IntPtr)num))];
                uint num6 = num5 & 2147483648U;
                num5 &= 2147483647U;
                ulong num7 = (ulong)num5 << (int)this.align;
                uint num8;
                if (num6 > 0U)
                {
                    num8 = this.block_size;
                }
                else
                {
                    num8 = (this.indexesBuff[(int)(checked((IntPtr)(unchecked(num + 1L))))] & 2147483647U) - num5 << (int)this.align;
                    if (num == this.total_block - 1L)
                    {
                        num8 = (uint)(this.isoStream.Length - (long)num7);
                    }
                }
                byte[] array = new byte[num8];
                this.isoStream.Seek((long)num7, SeekOrigin.Begin);
                this.isoStream.Read(array, 0, (int)num8);
                if (num6 > 0U)
                {
                    int num9 = (int)Math.Min((long)((ulong)num8 - (ulong)num3), (long)num2);
                    Array.Copy(array, num3, reqBuffer, (long)(reqOffset + num4), (long)num9);
                    num4 += num9;
                    num2 -= num9;
                }
                else
                {
                    uint num10 = num8;
                    int num11 = 0;
                    byte[] array2 = new byte[2048];
                    int targetOutputSize = Math.Min(num2, 2048);
                    while (num10 > 0U)
                    {
                        try
                        {
                            num11 = LZ4Codec.Decode(
                                        array, 0, (int)num10,   // входной буфер
                                        array2, 0, targetOutputSize // выходной буфер
                                    );

                            if (num11 < 0)
                            {
                                num11 = 0;
                                throw new Exception("Not good sir");
                            }
                            break;
                        }
                        catch (Exception)
                        {
                            num10 -= 1U;
                        }
                    }
                    if (num11 == 0)
                    {
                        throw new Exception("Decoded 0 bytes!");
                    }
                    int num12 = (int)Math.Min((long)num11 - num3, (long)num2);
                    Array.Copy(array2, num3, reqBuffer, (long)(reqOffset + num4), (long)num12);
                    num4 += num12;
                    num2 -= num12;
                }
                num += 1L;
            }
            if (this.isDebug)
            {
                byte[] array3 = new byte[reqCount];
                this.isoStreamReal.Seek(this.Position, SeekOrigin.Begin);
                this.isoStreamReal.Read(array3, 0, reqCount);
                for (int i = 0; i < num4; i++)
                {
                    if (array3[i] != reqBuffer[reqOffset + i])
                    {
                        throw new Exception(string.Format("ISO differed ZSO at position {0}", this.Position));
                    }
                }
            }
            this.Position += (long)num4;
            return num4;
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }

        public override void Close()
        {
            this.isoStream.Close();
            if (this.isDebug)
            {
                this.isoStreamReal.Close();
            }
            base.Close();
        }

        protected override void Dispose(bool disposing)
        {
            this.isoStream.Close();
            this.isoStream.Dispose();
            if (this.isDebug)
            {
                this.isoStreamReal.Close();
                this.isoStreamReal.Dispose();
            }
            base.Dispose(disposing);
        }

        public const uint ZISO_HEADER_SIZE = 24U;
        public const uint ZISO_IDX_MAX_ENTRIES = 256U;
        private uint magic;
        private uint header_size;
        private ulong total_bytes;
        private uint block_size;
        private byte ver;
        private byte align;
        private byte[] rsv_06 = new byte[2];
        private FileStream isoStream;
        private FileStream isoStreamReal;
        private uint[] indexesBuff;
        private long total_block;
        private bool isDebug;
    }
}

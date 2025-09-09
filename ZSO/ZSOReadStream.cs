using System;
using System.IO;
using System.Security.Cryptography;

namespace ZSO
{
	// Token: 0x02000014 RID: 20
	public class ZSOReadStream : Stream
	{
		// Token: 0x06000057 RID: 87 RVA: 0x00003B24 File Offset: 0x00001D24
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

		// Token: 0x17000012 RID: 18
		// (get) Token: 0x06000058 RID: 88 RVA: 0x00003CE9 File Offset: 0x00001EE9
		public override bool CanRead
		{
			get
			{
				return true;
			}
		}

		// Token: 0x17000013 RID: 19
		// (get) Token: 0x06000059 RID: 89 RVA: 0x00003CEC File Offset: 0x00001EEC
		public override bool CanSeek
		{
			get
			{
				return true;
			}
		}

		// Token: 0x17000014 RID: 20
		// (get) Token: 0x0600005A RID: 90 RVA: 0x00003CEF File Offset: 0x00001EEF
		public override bool CanWrite
		{
			get
			{
				return false;
			}
		}

		// Token: 0x17000015 RID: 21
		// (get) Token: 0x0600005B RID: 91 RVA: 0x00003CF2 File Offset: 0x00001EF2
		public override long Length
		{
			get
			{
				return (long)this.total_bytes;
			}
		}

		// Token: 0x17000016 RID: 22
		// (get) Token: 0x0600005C RID: 92 RVA: 0x00003CFA File Offset: 0x00001EFA
		// (set) Token: 0x0600005D RID: 93 RVA: 0x00003D02 File Offset: 0x00001F02
		public override long Position { get; set; }

		// Token: 0x0600005E RID: 94 RVA: 0x00003D0B File Offset: 0x00001F0B
		public override void Flush()
		{
			this.isoStream.Flush();
		}

		// Token: 0x0600005F RID: 95 RVA: 0x00003D18 File Offset: 0x00001F18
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

		// Token: 0x06000060 RID: 96 RVA: 0x00003D46 File Offset: 0x00001F46
		public override void SetLength(long value)
		{
			throw new NotSupportedException();
		}

		// Token: 0x06000061 RID: 97 RVA: 0x00003D4D File Offset: 0x00001F4D
		private string GetMd5(byte[] bytes, int bytesL)
		{
			MD5 md = MD5.Create();
			md.TransformFinalBlock(bytes, 0, bytesL);
			return BitConverter.ToString(md.Hash).Replace("-", "");
		}

		// Token: 0x06000062 RID: 98 RVA: 0x00003D78 File Offset: 0x00001F78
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
							num11 = LZ4Extern.LZ4_decompress_safe_partial(array, array2, (int)num10, targetOutputSize, 2048);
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

		// Token: 0x06000063 RID: 99 RVA: 0x00003FB8 File Offset: 0x000021B8
		public override void Write(byte[] buffer, int offset, int count)
		{
			throw new NotSupportedException();
		}

		// Token: 0x06000064 RID: 100 RVA: 0x00003FBF File Offset: 0x000021BF
		public override void Close()
		{
			this.isoStream.Close();
			if (this.isDebug)
			{
				this.isoStreamReal.Close();
			}
			base.Close();
		}

		// Token: 0x06000065 RID: 101 RVA: 0x00003FE5 File Offset: 0x000021E5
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

		// Token: 0x04000052 RID: 82
		public const uint ZISO_HEADER_SIZE = 24U;

		// Token: 0x04000053 RID: 83
		public const uint ZISO_IDX_MAX_ENTRIES = 256U;

		// Token: 0x04000054 RID: 84
		private uint magic;

		// Token: 0x04000055 RID: 85
		private uint header_size;

		// Token: 0x04000056 RID: 86
		private ulong total_bytes;

		// Token: 0x04000057 RID: 87
		private uint block_size;

		// Token: 0x04000058 RID: 88
		private byte ver;

		// Token: 0x04000059 RID: 89
		private byte align;

		// Token: 0x0400005A RID: 90
		private byte[] rsv_06 = new byte[2];

		// Token: 0x0400005B RID: 91
		private FileStream isoStream;

		// Token: 0x0400005C RID: 92
		private FileStream isoStreamReal;

		// Token: 0x0400005D RID: 93
		private uint[] indexesBuff;

		// Token: 0x0400005E RID: 94
		private long total_block;

		// Token: 0x0400005F RID: 95
		private bool isDebug;
	}
}

using System;
using System.IO;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace ZSO
{
	// Token: 0x02000008 RID: 8
	public class DriveToZso
	{
		// Token: 0x14000005 RID: 5
		// (add) Token: 0x06000018 RID: 24 RVA: 0x0000268C File Offset: 0x0000088C
		// (remove) Token: 0x06000019 RID: 25 RVA: 0x000026C4 File Offset: 0x000008C4
		public event EventHandler<ZsoCompressionProgressEventArgs> ProgressChanged;

		// Token: 0x14000006 RID: 6
		// (add) Token: 0x0600001A RID: 26 RVA: 0x000026FC File Offset: 0x000008FC
		// (remove) Token: 0x0600001B RID: 27 RVA: 0x00002734 File Offset: 0x00000934
		public event EventHandler ProgressCanceled;

		// Token: 0x14000007 RID: 7
		// (add) Token: 0x0600001C RID: 28 RVA: 0x0000276C File Offset: 0x0000096C
		// (remove) Token: 0x0600001D RID: 29 RVA: 0x000027A4 File Offset: 0x000009A4
		public event EventHandler ProgressCompleted;

		// Token: 0x14000008 RID: 8
		// (add) Token: 0x0600001E RID: 30 RVA: 0x000027DC File Offset: 0x000009DC
		// (remove) Token: 0x0600001F RID: 31 RVA: 0x00002814 File Offset: 0x00000A14
		public event EventHandler<DriveToZsoExceptionEventArgs> ProgressException;

		// Token: 0x06000020 RID: 32 RVA: 0x00002849 File Offset: 0x00000A49
		public DriveToZso()
		{
			this._autoEvent = new AutoResetEvent(false);
		}

		// Token: 0x06000021 RID: 33 RVA: 0x00002868 File Offset: 0x00000A68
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

		// Token: 0x06000022 RID: 34 RVA: 0x000028DA File Offset: 0x00000ADA
		public void Abort()
		{
			this._autoEvent.Set();
		}

		// Token: 0x17000007 RID: 7
		// (get) Token: 0x06000023 RID: 35 RVA: 0x000028E8 File Offset: 0x00000AE8
		public bool IsRunning
		{
			get
			{
				Thread thWorks = this._thWorks;
				return thWorks != null && thWorks.IsAlive;
			}
		}

		// Token: 0x06000024 RID: 36 RVA: 0x000028FC File Offset: 0x00000AFC
		private void DoWork()
		{
			object obj = this.thisLock;
			lock (obj)
			{
				DriveInfo driveInfo = new DriveInfo(this._discPath);
				this.DiscLength = driveInfo.TotalSize;
				if (driveInfo.DriveType != DriveType.CDRom)
				{
					EventHandler<DriveToZsoExceptionEventArgs> progressException = this.ProgressException;
					if (progressException != null)
					{
						progressException(this, new DriveToZsoExceptionEventArgs(DriveToZsoExceptions.DriveNotCdRom, null));
					}
				}
				else if (!driveInfo.IsReady)
				{
					EventHandler<DriveToZsoExceptionEventArgs> progressException2 = this.ProgressException;
					if (progressException2 != null)
					{
						progressException2(this, new DriveToZsoExceptionEventArgs(DriveToZsoExceptions.DriveEmptyOrNotReady, null));
					}
				}
				else if (File.Exists(this.ZsoFilePath))
				{
					EventHandler<DriveToZsoExceptionEventArgs> progressException3 = this.ProgressException;
					if (progressException3 != null)
					{
						progressException3(this, new DriveToZsoExceptionEventArgs(DriveToZsoExceptions.ZsoFileAlreadyExists, null));
					}
				}
				else if (new DriveInfo(Path.GetPathRoot(this.ZsoFilePath)).TotalSize < this.DiscLength)
				{
					EventHandler<DriveToZsoExceptionEventArgs> progressException4 = this.ProgressException;
					if (progressException4 != null)
					{
						progressException4(this, new DriveToZsoExceptionEventArgs(DriveToZsoExceptions.NoFreeSpace, null));
					}
				}
				else
				{
					this._autoEvent.Reset();
					SafeFileHandle safeFileHandle = this.CreateFileDevice(this._discPath);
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
						fileStream2 = new FileStream(this.ZsoFilePath, FileMode.CreateNew);
						new byte[20480];
						byte b = (byte)(this.DiscLength / (long)((ulong)int.MinValue));
						long num = this.DiscLength / 2048L;
						fileStream2.Write(BitConverter.GetBytes(1330858330U), 0, 4);
						fileStream2.Write(BitConverter.GetBytes(24U), 0, 4);
						fileStream2.Write(BitConverter.GetBytes((ulong)this.DiscLength), 0, 8);
						fileStream2.Write(BitConverter.GetBytes(2048U), 0, 4);
						fileStream2.WriteByte(1);
						fileStream2.WriteByte(b);
						fileStream2.Write(new byte[2], 0, 2);
						long position = fileStream2.Position;
						uint[] array = new uint[num + 1L];
						byte[] buffer = new byte[4];
						for (int i = 0; i < array.Length; i++)
						{
							fileStream2.Write(buffer, 0, 4);
						}
						ulong num2 = (ulong)fileStream2.Position;
						long num3 = 0L;
						int num4 = -1;
						bool flag2 = false;
						while (num3 < num)
						{
							if (this._autoEvent.WaitOne(0, false))
							{
								flag2 = true;
								EventHandler progressCanceled = this.ProgressCanceled;
								if (progressCanceled == null)
								{
									break;
								}
								progressCanceled(this, EventArgs.Empty);
								break;
							}
							else
							{
								byte[] array2 = new byte[2048];
								int num5 = fileStream.Read(array2, 0, 2048);
								int num6 = 10240;
								byte[] array3 = new byte[num6];
								int num7 = LZ4Extern.LZ4_compress_default(array2, array3, num5, num6);
								if (num2 % (1UL << (int)b) > 0UL)
								{
									uint num8 = (uint)((1UL << (int)(b & 31)) - num2 % (1UL << (int)(b & 31)));
									int num9 = 0;
									while ((long)num9 < (long)((ulong)num8))
									{
										fileStream2.WriteByte(this.DefaultPadding);
										num9++;
									}
									num2 += (ulong)num8;
								}
								array[(int)(checked((IntPtr)num3))] = (uint)(num2 >> (int)b);
								if (num7 <= 0)
								{
									throw new Exception("Decompressed 0 bytes!");
								}
								if (num7 == 0 || 100 * num7 / num5 >= this.CompressThreshold)
								{
									Array.Copy(array2, 0, array3, 0, num5);
									array[(int)(checked((IntPtr)num3))] |= 2147483648U;
									num7 = num5;
								}
								else if ((array[(int)(checked((IntPtr)num3))] & 2147483648U) > 0U)
								{
									throw new Exception("Align error");
								}
								fileStream2.Write(array3, 0, num7);
								num2 += (ulong)num7;
								num3 += 1L;
								int num10 = (int)(100L * fileStream.Position / this.DiscLength);
								if (num10 > num4)
								{
									num4 = num10;
									int ratio = (int)(num2 * 100UL / (ulong)fileStream.Position);
									ZsoCompressionProgressEventArgs e = new ZsoCompressionProgressEventArgs(num10, ratio, false);
									this.ProgressChanged(this, e);
								}
							}
						}
						if (!flag2)
						{
							array[(int)(checked((IntPtr)num3))] = (uint)(num2 >> (int)b);
							fileStream2.Seek(position, SeekOrigin.Begin);
							for (int j = 0; j < array.Length; j++)
							{
								fileStream2.Write(BitConverter.GetBytes(array[j]), 0, 4);
							}
							EventHandler progressCompleted = this.ProgressCompleted;
							if (progressCompleted != null)
							{
								progressCompleted(this, EventArgs.Empty);
							}
						}
						if (flag2)
						{
							try
							{
								if (fileStream2 != null)
								{
									fileStream2.Close();
									fileStream2.Dispose();
								}
								File.Delete(this.ZsoFilePath);
							}
							catch (Exception)
							{
							}
						}
					}
					catch (Exception ex)
					{
						EventHandler<DriveToZsoExceptionEventArgs> progressException5 = this.ProgressException;
						if (progressException5 != null)
						{
							progressException5(this, new DriveToZsoExceptionEventArgs(DriveToZsoExceptions.Other, ex.Message));
						}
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
		}

		// Token: 0x06000025 RID: 37 RVA: 0x00002E18 File Offset: 0x00001018
		private SafeFileHandle CreateFileDevice(string path)
		{
			string str = path.EndsWith("\\") ? path.Substring(0, path.Length - 1) : path;
			return new SafeFileHandle(SafeNativeMethods.CreateFile("\\\\.\\" + str, 2147483648U, 1U, IntPtr.Zero, 3U, 128U, IntPtr.Zero), true);
		}

		// Token: 0x06000026 RID: 38 RVA: 0x00002E71 File Offset: 0x00001071
		public void Dispose()
		{
			if (this._autoEvent != null)
			{
				this._autoEvent.Close();
			}
			GC.SuppressFinalize(this);
		}

		// Token: 0x0400001D RID: 29
		private Thread _thWorks;

		// Token: 0x0400001E RID: 30
		private readonly AutoResetEvent _autoEvent;

		// Token: 0x0400001F RID: 31
		private int CompressThreshold;

		// Token: 0x04000020 RID: 32
		private byte DefaultPadding;

		// Token: 0x04000021 RID: 33
		private long DiscLength;

		// Token: 0x04000022 RID: 34
		private string _discPath;

		// Token: 0x04000023 RID: 35
		private string ZsoFilePath;

		// Token: 0x04000024 RID: 36
		private readonly object thisLock = new object();

		// Token: 0x04000025 RID: 37
		public const int DEFAULT_BUFFER_SIZE = 20480;
	}
}

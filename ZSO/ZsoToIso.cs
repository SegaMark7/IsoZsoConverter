using System;
using System.IO;
using System.Threading;

namespace ZSO
{
	// Token: 0x0200000D RID: 13
	public class ZsoToIso : IDisposable
	{
		// Token: 0x14000009 RID: 9
		// (add) Token: 0x0600002E RID: 46 RVA: 0x00002ED4 File Offset: 0x000010D4
		// (remove) Token: 0x0600002F RID: 47 RVA: 0x00002F0C File Offset: 0x0000110C
		public event EventHandler<ZsoDecompressionProgressEventArgs> ProgressChanged;

		// Token: 0x1400000A RID: 10
		// (add) Token: 0x06000030 RID: 48 RVA: 0x00002F44 File Offset: 0x00001144
		// (remove) Token: 0x06000031 RID: 49 RVA: 0x00002F7C File Offset: 0x0000117C
		public event EventHandler ProgressCanceled;

		// Token: 0x1400000B RID: 11
		// (add) Token: 0x06000032 RID: 50 RVA: 0x00002FB4 File Offset: 0x000011B4
		// (remove) Token: 0x06000033 RID: 51 RVA: 0x00002FEC File Offset: 0x000011EC
		public event EventHandler ProgressCompleted;

		// Token: 0x1400000C RID: 12
		// (add) Token: 0x06000034 RID: 52 RVA: 0x00003024 File Offset: 0x00001224
		// (remove) Token: 0x06000035 RID: 53 RVA: 0x0000305C File Offset: 0x0000125C
		public event EventHandler<ZsoToIsoExceptionEventArgs> ProgressException;

		// Token: 0x06000036 RID: 54 RVA: 0x00003091 File Offset: 0x00001291
		public ZsoToIso()
		{
			this._autoEvent = new AutoResetEvent(false);
		}

		// Token: 0x06000037 RID: 55 RVA: 0x000030B0 File Offset: 0x000012B0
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

		// Token: 0x06000038 RID: 56 RVA: 0x0000311A File Offset: 0x0000131A
		public void RunSync(string zsoFilePath, string isoFilePath, string debugIsoFilePath = null)
		{
			this.IsoFilePath = isoFilePath;
			this.ZsoFilePath = zsoFilePath;
			this.DebugIsoFilePath = debugIsoFilePath;
			this.DoWork();
		}

		// Token: 0x06000039 RID: 57 RVA: 0x00003138 File Offset: 0x00001338
		public void DoWork()
		{
			object obj = this.thisLock;
			lock (obj)
			{
				try
				{
					if (!File.Exists(this.ZsoFilePath))
					{
						EventHandler<ZsoToIsoExceptionEventArgs> progressException = this.ProgressException;
						if (progressException != null)
						{
							progressException(this, new ZsoToIsoExceptionEventArgs(ZsoToIsoExceptions.ZsoFileNotFound, null));
						}
					}
					else if (File.Exists(this.IsoFilePath))
					{
						EventHandler<ZsoToIsoExceptionEventArgs> progressException2 = this.ProgressException;
						if (progressException2 != null)
						{
							progressException2(this, new ZsoToIsoExceptionEventArgs(ZsoToIsoExceptions.IsoFileAlreadyExists, null));
						}
					}
					else
					{
						using (ZSOReadStream zsoreadStream = new ZSOReadStream(this.ZsoFilePath, this.DebugIsoFilePath))
						{
							using (FileStream fileStream = new FileStream(this.IsoFilePath, FileMode.CreateNew))
							{
								byte[] buffer = new byte[10485760];
								zsoreadStream.Seek(0L, SeekOrigin.Begin);
								fileStream.Seek(0L, SeekOrigin.Begin);
								int num = -1;
								bool flag2 = false;
								while (!this._autoEvent.WaitOne(0, false))
								{
									int num2 = zsoreadStream.Read(buffer, 0, 10485760);
									if (num2 > 0)
									{
										fileStream.Write(buffer, 0, num2);
									}
									int num3 = (int)(100L * zsoreadStream.Position / zsoreadStream.Length);
									if (num3 > num)
									{
										num = num3;
										ZsoDecompressionProgressEventArgs e = new ZsoDecompressionProgressEventArgs(num3);
										EventHandler<ZsoDecompressionProgressEventArgs> progressChanged = this.ProgressChanged;
										if (progressChanged != null)
										{
											progressChanged(this, e);
										}
									}
									if (num2 <= 0)
									{
										IL_139:
										Console.WriteLine("ziso decompress completed , total size = {0}, rate {1}%", fileStream.Position, zsoreadStream.Position * 100L / fileStream.Length);
										fileStream.Close();
										zsoreadStream.Close();
										if (flag2)
										{
											try
											{
												File.Delete(this.IsoFilePath);
											}
											catch (Exception)
											{
											}
										}
										if (this.ProgressCompleted != null && !flag2)
										{
											this.ProgressCompleted(this, null);
										}
										goto IL_1A9;
									}
								}
								flag2 = true;
								EventHandler progressCanceled = this.ProgressCanceled;
								if (progressCanceled == null)
								{
									goto IL_139;
								}
								progressCanceled(this, null);
								goto IL_139;
							}
							IL_1A9:;
						}
					}
				}
				catch (Exception ex)
				{
					EventHandler<ZsoToIsoExceptionEventArgs> progressException3 = this.ProgressException;
					if (progressException3 != null)
					{
						progressException3(this, new ZsoToIsoExceptionEventArgs(ZsoToIsoExceptions.Other, ex.Message));
					}
				}
			}
		}

		// Token: 0x1700000B RID: 11
		// (get) Token: 0x0600003A RID: 58 RVA: 0x000033A8 File Offset: 0x000015A8
		public bool IsRunning
		{
			get
			{
				Thread thWorks = this._thWorks;
				return thWorks != null && thWorks.IsAlive;
			}
		}

		// Token: 0x0600003B RID: 59 RVA: 0x000033BB File Offset: 0x000015BB
		public void Abort()
		{
			this._autoEvent.Set();
		}

		// Token: 0x0600003C RID: 60 RVA: 0x000033C9 File Offset: 0x000015C9
		public void Dispose()
		{
			if (this._autoEvent != null)
			{
				this._autoEvent.Close();
			}
		}

		// Token: 0x04000035 RID: 53
		private Thread _thWorks;

		// Token: 0x04000036 RID: 54
		private readonly AutoResetEvent _autoEvent;

		// Token: 0x04000037 RID: 55
		private readonly object thisLock = new object();

		// Token: 0x04000038 RID: 56
		private string IsoFilePath;

		// Token: 0x04000039 RID: 57
		private string ZsoFilePath;

		// Token: 0x0400003A RID: 58
		private string DebugIsoFilePath;

		// Token: 0x0400003B RID: 59
		private const int BUFF_SIZE = 10485760;
	}
}

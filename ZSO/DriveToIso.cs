using System;
using System.IO;
using System.Threading;
using Microsoft.Win32.SafeHandles;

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

		// Token: 0x06000012 RID: 18 RVA: 0x000022F0 File Offset: 0x000004F0
		private void DoWork()
		{
			object obj = this.thisLock;
			lock (obj)
			{
				this._autoEvent.Reset();
				DriveInfo driveInfo = new DriveInfo(this._discPath);
				this.DiscLength = driveInfo.TotalSize;
				if (driveInfo.DriveType != DriveType.CDRom)
				{
					EventHandler<DriveToIsoExceptionEventArgs> progressException = this.ProgressException;
					if (progressException != null)
					{
						progressException(this, new DriveToIsoExceptionEventArgs(DriveToIsoExceptions.DriveNotCdRom, null));
					}
				}
				else if (!driveInfo.IsReady)
				{
					EventHandler<DriveToIsoExceptionEventArgs> progressException2 = this.ProgressException;
					if (progressException2 != null)
					{
						progressException2(this, new DriveToIsoExceptionEventArgs(DriveToIsoExceptions.DriveEmptyOrNotReady, null));
					}
				}
				else if (File.Exists(this.IsoFilePath))
				{
					EventHandler<DriveToIsoExceptionEventArgs> progressException3 = this.ProgressException;
					if (progressException3 != null)
					{
						progressException3(this, new DriveToIsoExceptionEventArgs(DriveToIsoExceptions.IsoFileAlreadyExists, null));
					}
				}
				else if (new DriveInfo(Path.GetPathRoot(this.IsoFilePath)).TotalSize < this.DiscLength)
				{
					EventHandler<DriveToIsoExceptionEventArgs> progressException4 = this.ProgressException;
					if (progressException4 != null)
					{
						progressException4(this, new DriveToIsoExceptionEventArgs(DriveToIsoExceptions.NoFreeSpace, null));
					}
				}
				else
				{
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
						fileStream2 = new FileStream(this.IsoFilePath, FileMode.CreateNew);
						byte[] buffer = new byte[20480];
						int num = -1;
						bool flag2 = false;
						while (!this._autoEvent.WaitOne(0, false))
						{
							int count = fileStream.Read(buffer, 0, 20480);
							fileStream2.Write(buffer, 0, count);
							int num2 = (int)(100L * fileStream.Position / this.DiscLength);
							if (num2 > num)
							{
								num = num2;
								DriveToIsoEventArgs e = new DriveToIsoEventArgs(num2);
								EventHandler<DriveToIsoEventArgs> progressChanged = this.ProgressChanged;
								if (progressChanged != null)
								{
									progressChanged(this, e);
								}
							}
							if (fileStream.Position >= this.DiscLength)
							{
								IL_1EC:
								if (flag2)
								{
									try
									{
										if (fileStream2 != null)
										{
											fileStream2.Close();
											fileStream2.Dispose();
										}
										File.Delete(this.IsoFilePath);
									}
									catch (Exception)
									{
									}
								}
								if (!flag2)
								{
									EventHandler progressCompleted = this.ProgressCompleted;
									if (progressCompleted != null)
									{
										progressCompleted(this, EventArgs.Empty);
									}
								}
								return;
							}
						}
						flag2 = true;
						EventHandler progressCanceled = this.ProgressCanceled;
						if (progressCanceled == null)
						{
							goto IL_1EC;
						}
						progressCanceled(this, EventArgs.Empty);
						goto IL_1EC;
					}
					catch (Exception ex)
					{
						EventHandler<DriveToIsoExceptionEventArgs> progressException5 = this.ProgressException;
						if (progressException5 != null)
						{
							progressException5(this, new DriveToIsoExceptionEventArgs(DriveToIsoExceptions.Other, ex.Message));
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

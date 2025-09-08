using System;

namespace ZSO
{
	// Token: 0x02000006 RID: 6
	public class DriveToZsoExceptionEventArgs : EventArgs
	{
		// Token: 0x06000015 RID: 21 RVA: 0x00002664 File Offset: 0x00000864
		public DriveToZsoExceptionEventArgs(DriveToZsoExceptions errorType, string msg = null)
		{
			this.ErrorType = errorType;
			this.Msg = msg;
		}

		// Token: 0x17000005 RID: 5
		// (get) Token: 0x06000016 RID: 22 RVA: 0x0000267A File Offset: 0x0000087A
		public DriveToZsoExceptions ErrorType { get; }

		// Token: 0x17000006 RID: 6
		// (get) Token: 0x06000017 RID: 23 RVA: 0x00002682 File Offset: 0x00000882
		public string Msg { get; }
	}
}

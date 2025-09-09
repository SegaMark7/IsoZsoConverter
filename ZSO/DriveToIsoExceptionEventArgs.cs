using System;

namespace ZSO
{
	// Token: 0x02000002 RID: 2
	public class DriveToIsoExceptionEventArgs : EventArgs
	{
		// Token: 0x06000001 RID: 1 RVA: 0x00002050 File Offset: 0x00000250
		public DriveToIsoExceptionEventArgs(DriveToIsoExceptions errorType, string msg = null)
		{
			this.ErrorType = errorType;
			this.Msg = msg;
		}

		// Token: 0x17000001 RID: 1
		// (get) Token: 0x06000002 RID: 2 RVA: 0x00002066 File Offset: 0x00000266
		public DriveToIsoExceptions ErrorType { get; }

		// Token: 0x17000002 RID: 2
		// (get) Token: 0x06000003 RID: 3 RVA: 0x0000206E File Offset: 0x0000026E
		public string Msg { get; }
	}
}

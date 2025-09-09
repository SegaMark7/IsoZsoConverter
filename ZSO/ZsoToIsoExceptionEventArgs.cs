using System;

namespace ZSO
{
	// Token: 0x0200000B RID: 11
	public class ZsoToIsoExceptionEventArgs : EventArgs
	{
		// Token: 0x0600002B RID: 43 RVA: 0x00002EAC File Offset: 0x000010AC
		public ZsoToIsoExceptionEventArgs(ZsoToIsoExceptions errorType, string msg = null)
		{
			this.ErrorType = errorType;
			this.Msg = msg;
		}

		// Token: 0x17000009 RID: 9
		// (get) Token: 0x0600002C RID: 44 RVA: 0x00002EC2 File Offset: 0x000010C2
		public ZsoToIsoExceptions ErrorType { get; }

		// Token: 0x1700000A RID: 10
		// (get) Token: 0x0600002D RID: 45 RVA: 0x00002ECA File Offset: 0x000010CA
		public string Msg { get; }
	}
}

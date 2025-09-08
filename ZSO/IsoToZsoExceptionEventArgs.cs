using System;

namespace ZSO
{
	// Token: 0x0200000F RID: 15
	public class IsoToZsoExceptionEventArgs : EventArgs
	{
		// Token: 0x06000041 RID: 65 RVA: 0x00003413 File Offset: 0x00001613
		public IsoToZsoExceptionEventArgs(IsoToZsoExceptions errorType, string msg = null)
		{
			this.ErrorType = errorType;
			this.Msg = msg;
		}

		// Token: 0x1700000F RID: 15
		// (get) Token: 0x06000042 RID: 66 RVA: 0x00003429 File Offset: 0x00001629
		public IsoToZsoExceptions ErrorType { get; }

		// Token: 0x17000010 RID: 16
		// (get) Token: 0x06000043 RID: 67 RVA: 0x00003431 File Offset: 0x00001631
		public string Msg { get; }
	}
}

using System;

namespace ZSO
{
	// Token: 0x02000006 RID: 6
	public class DriveToZsoExceptionEventArgs : EventArgs
	{
		public DriveToZsoExceptionEventArgs(DriveToZsoExceptions errorType, string msg = null)
		{
			this.ErrorType = errorType;
			this.Msg = msg;
		}

		public DriveToZsoExceptions ErrorType { get; }

		public string Msg { get; }
	}
}

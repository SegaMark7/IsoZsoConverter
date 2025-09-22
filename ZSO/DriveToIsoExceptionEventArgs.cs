using System;

namespace ZSO
{
	public class DriveToIsoExceptionEventArgs : EventArgs
	{
		public DriveToIsoExceptionEventArgs(DriveToIsoExceptions errorType, string msg = null)
		{
			this.ErrorType = errorType;
			this.Msg = msg;
		}

		public DriveToIsoExceptions ErrorType { get; }

		public string Msg { get; }
	}
}

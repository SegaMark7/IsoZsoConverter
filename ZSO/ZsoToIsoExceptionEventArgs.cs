using System;

namespace ZSO
{
	public class ZsoToIsoExceptionEventArgs : EventArgs
	{
		public ZsoToIsoExceptionEventArgs(ZsoToIsoExceptions errorType, string msg = null)
		{
			this.ErrorType = errorType;
			this.Msg = msg;
		}

		public ZsoToIsoExceptions ErrorType { get; }

		public string Msg { get; }
	}
}

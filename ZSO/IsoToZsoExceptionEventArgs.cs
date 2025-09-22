using System;

namespace ZSO
{
	public class IsoToZsoExceptionEventArgs : EventArgs
	{
		public IsoToZsoExceptionEventArgs(IsoToZsoExceptions errorType, string msg = null)
		{
			this.ErrorType = errorType;
			this.Msg = msg;
		}

		public IsoToZsoExceptions ErrorType { get; }
		public string Msg { get; }
	}
}

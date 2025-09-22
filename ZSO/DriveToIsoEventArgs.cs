using System;

namespace ZSO
{
	public class DriveToIsoEventArgs : EventArgs
	{
		public int Percent { get; }

		public DriveToIsoEventArgs(int percent)
		{
			this.Percent = percent;
		}
	}
}

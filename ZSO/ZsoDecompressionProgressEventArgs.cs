using System;

namespace ZSO
{
	public class ZsoDecompressionProgressEventArgs : EventArgs
	{
		public ZsoDecompressionProgressEventArgs(int percent)
		{
			this.Percent = percent;
		}

		public int Percent { get; set; }
	}
}

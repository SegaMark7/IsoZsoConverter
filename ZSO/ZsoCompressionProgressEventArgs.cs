using System;

namespace ZSO
{
	public class ZsoCompressionProgressEventArgs : EventArgs
	{
		public ZsoCompressionProgressEventArgs(int percent, int ratio, bool aborted = false)
		{
			this.Percent = percent;
			this.Ratio = ratio;
			this.Aborted = aborted;
		}

		public int Percent { get; }
		public int Ratio { get; }
		public bool Aborted { get; }
	}
}

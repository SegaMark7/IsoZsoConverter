using System;

namespace ZSO
{
	// Token: 0x0200000E RID: 14
	public class ZsoCompressionProgressEventArgs : EventArgs
	{
		// Token: 0x0600003D RID: 61 RVA: 0x000033DE File Offset: 0x000015DE
		public ZsoCompressionProgressEventArgs(int percent, int ratio, bool aborted = false)
		{
			this.Percent = percent;
			this.Ratio = ratio;
			this.Aborted = aborted;
		}

		// Token: 0x1700000C RID: 12
		// (get) Token: 0x0600003E RID: 62 RVA: 0x000033FB File Offset: 0x000015FB
		public int Percent { get; }

		// Token: 0x1700000D RID: 13
		// (get) Token: 0x0600003F RID: 63 RVA: 0x00003403 File Offset: 0x00001603
		public int Ratio { get; }

		// Token: 0x1700000E RID: 14
		// (get) Token: 0x06000040 RID: 64 RVA: 0x0000340B File Offset: 0x0000160B
		public bool Aborted { get; }
	}
}

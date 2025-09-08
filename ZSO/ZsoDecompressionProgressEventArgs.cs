using System;

namespace ZSO
{
	// Token: 0x0200000A RID: 10
	public class ZsoDecompressionProgressEventArgs : EventArgs
	{
		// Token: 0x06000028 RID: 40 RVA: 0x00002E8C File Offset: 0x0000108C
		public ZsoDecompressionProgressEventArgs(int percent)
		{
			this.Percent = percent;
		}

		// Token: 0x17000008 RID: 8
		// (get) Token: 0x06000029 RID: 41 RVA: 0x00002E9B File Offset: 0x0000109B
		// (set) Token: 0x0600002A RID: 42 RVA: 0x00002EA3 File Offset: 0x000010A3
		public int Percent { get; set; }
	}
}

using System;

namespace ZSO
{
	// Token: 0x02000003 RID: 3
	public class DriveToIsoEventArgs : EventArgs
	{
		// Token: 0x17000003 RID: 3
		// (get) Token: 0x06000004 RID: 4 RVA: 0x00002076 File Offset: 0x00000276
		public int Percent { get; }

		// Token: 0x06000005 RID: 5 RVA: 0x0000207E File Offset: 0x0000027E
		public DriveToIsoEventArgs(int percent)
		{
			this.Percent = percent;
		}
	}
}

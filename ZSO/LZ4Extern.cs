using System;
using System.Runtime.InteropServices;

namespace ZSO
{
	// Token: 0x02000012 RID: 18
	public static class LZ4Extern
	{
		// Token: 0x06000053 RID: 83
		[DllImport("msys-lz4-1.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int LZ4_decompress_safe_partial([In] byte[] src, [Out] byte[] dst, int srcSize, int targetOutputSize, int dstCapacity);

		// Token: 0x06000054 RID: 84
		[DllImport("msys-lz4-1.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int LZ4_compress_default([In] byte[] src, [Out] byte[] dst, int srcSize, int dstCapacity);

		// Token: 0x06000055 RID: 85
		[DllImport("msys-lz4-1.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int LZ4_compress_fast([In] byte[] src, [Out] byte[] dst, int srcSize, int dstCapacity, int acceleration);

		// Token: 0x06000056 RID: 86
		[DllImport("msys-lz4-1.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int LZ4_compressBound(int inputSize);
	}
}

using System;
using System.Runtime.InteropServices;

namespace ZSO
{
	//TODO: класс заглушка. удалить в дальнейшем
	public static class LZ4Extern
	{
		[DllImport("msys-lz4-1.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int LZ4_decompress_safe_partial([In] byte[] src, [Out] byte[] dst, int srcSize, int targetOutputSize, int dstCapacity);

		[DllImport("msys-lz4-1.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int LZ4_compress_default([In] byte[] src, [Out] byte[] dst, int srcSize, int dstCapacity);

		[DllImport("msys-lz4-1.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int LZ4_compress_fast([In] byte[] src, [Out] byte[] dst, int srcSize, int dstCapacity, int acceleration);

		[DllImport("msys-lz4-1.dll", CallingConvention = CallingConvention.Cdecl)]
		public static extern int LZ4_compressBound(int inputSize);
	}
}

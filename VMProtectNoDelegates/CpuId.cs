/*
 * Created by SharpDevelop.
 * User: Elev
 * Date: 11.12.2024
 * Time: 14:47
 * 
 * To change this template use Tools | Options | Coding | Edit Standard Headers.
 */
using System;
using System.Runtime.InteropServices;

namespace VMProtect
{

	// Token: 0x02000011 RID: 17
	public static class CpuId
	{
	
	[DllImport("kernel32.dll", SetLastError=true, ExactSpelling=true)]
static extern IntPtr VirtualAlloc(IntPtr lpAddress,
   int dwSize, AllocationType flAllocationType, MemoryProtection flProtect);
	
	[Flags]
public enum AllocationType
{
     Commit = 0x1000,
     Reserve = 0x2000,
     Decommit = 0x4000,
     Release = 0x8000,
     Reset = 0x80000,
     Physical = 0x400000,
     TopDown = 0x100000,
     WriteWatch = 0x200000,
     LargePages = 0x20000000
}

[Flags]
public enum MemoryProtection
{
     Execute = 0x10,
     ExecuteRead = 0x20,
     ExecuteReadWrite = 0x40,
     ExecuteWriteCopy = 0x80,
     NoAccess = 0x01,
     ReadOnly = 0x02,
     ReadWrite = 0x04,
     WriteCopy = 0x08,
     GuardModifierflag = 0x100,
     NoCacheModifierflag = 0x200,
     WriteCombineModifierflag = 0x400
}

[Flags]
public enum FreeType
{
     Decommit = 0x4000,
     Release = 0x8000,
}

[DllImport("kernel32.dll", SetLastError=true, ExactSpelling=true)]
static extern bool VirtualFree(IntPtr lpAddress,
   int dwSize, FreeType dwFreeType);
   
		// Token: 0x0600007C RID: 124 RVA: 0x00004ACC File Offset: 0x00002CCC
		public static int[] Invoke(int level)
		{
			IntPtr intPtr = IntPtr.Zero;
			int[] result;
			try
			{
				byte[] array;
				if (IntPtr.Size == 4)
				{
					array = new byte[]
					{
						85,
						139,
						236,
						83,
						87,
						139,
						69,
						8,
						15,
						162,
						139,
						125,
						12,
						137,
						7,
						137,
						95,
						4,
						137,
						79,
						8,
						137,
						87,
						12,
						95,
						91,
						139,
						229,
						93,
						195
					};
				}
				else
				{
					array = new byte[]
					{
						83,
						73,
						137,
						208,
						137,
						200,
						15,
						162,
						65,
						137,
						64,
						0,
						65,
						137,
						88,
						4,
						65,
						137,
						72,
						8,
						65,
						137,
						80,
						12,
						91,
						195
					};
				}
				//intPtr = Win32.VirtualAlloc(IntPtr.Zero, new UIntPtr((uint)array.Length), Win32.AllocationType.Commit | Win32.AllocationType.Reserve, Win32.MemoryProtection.ExecuteReadWrite);
				intPtr = VirtualAlloc(IntPtr.Zero, array.Length, AllocationType.Commit | AllocationType.Reserve, MemoryProtection.ExecuteReadWrite);
				Marshal.Copy(array, 0, intPtr, array.Length);
				CpuId.CpuIdDelegate cpuIdDelegate = (CpuId.CpuIdDelegate)Marshal.GetDelegateForFunctionPointer(intPtr, typeof(CpuId.CpuIdDelegate));
				int[] array2 = new int[4];
				GCHandle gchandle = GCHandle.Alloc(array2, GCHandleType.Pinned);
				try
				{
					cpuIdDelegate(level, array2);
				}
				finally
				{
					gchandle.Free();
				}
				result = array2;
			}
			finally
			{
				if (intPtr != IntPtr.Zero)
				{
					//Win32.VirtualFree(intPtr, UIntPtr.Zero, Win32.FreeType.Release);
					VirtualFree(intPtr, 0, FreeType.Release);
				}
			}
			return result;
		}

		// Token: 0x0200002C RID: 44
		// (Invoke) Token: 0x0600015A RID: 346
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate void CpuIdDelegate(int level, int[] buffer);
	}
}

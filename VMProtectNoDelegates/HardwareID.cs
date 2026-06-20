/*
 * Created by SharpDevelop.
 * User: Elev
 * Date: 11.12.2024
 * Time: 14:44
 * 
 * To change this template use Tools | Options | Coding | Edit Standard Headers.
 */
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Text;


namespace VMProtect
{
	// Token: 0x0200001A RID: 26
	public class HardwareID
	{
		// Token: 0x060000A0 RID: 160 RVA: 0x000052C4 File Offset: 0x000034C4
		public HardwareID()
		{
			this.GetCpu(0);
			this.GetCpu(1);
			this._startBlock = this._blocks.Count;
			this.GetCpu(2);
			this.GetMachineName();
			this.GetHdd();
			this.GetMacAddresses();
		}

		// Token: 0x060000A1 RID: 161 RVA: 0x0000531C File Offset: 0x0000351C
		private void AddBlock(byte[] p, HardwareID.BlockType type)
		{
			if (this._blocks.Count == 24)
			{
				return;
			}
			if (p.Length == 0)
			{
				return;
			}
			using (SHA1Managed sha1Managed = new SHA1Managed())
			{
				byte[] array = sha1Managed.ComputeHash(p);
				uint num = (uint)((int)array[0] << 24 | (int)array[1] << 16 | (int)array[2] << 8 | (int)array[3]);
				num &= 4294967292U;
				num |= (uint)(type & HardwareID.BlockType.Hdd);
				for (int i = this._blocks.Count; i > this._startBlock; i--)
				{
					uint num2 = this._blocks[i - 1];
					if (num2 == num)
					{
						return;
					}
					if ((num2 & 3U) != (num & 3U))
					{
						break;
					}
				}
				this._blocks.Add(num);
			}
		}

		// Token: 0x060000A2 RID: 162 RVA: 0x000053D4 File Offset: 0x000035D4
		private void GetCpu(int method)
		{
			int[] array = CpuId.Invoke(1);
			if ((array[0] & 4080) == 4064)
			{
				array[0] ^= 32;
			}
			array[1] &= 16777215;
			if (method == 2)
			{
				array[2] = 0;
			}
			else if (method == 1)
			{
				array[2] &= -134217729;
			}
			byte[] array2 = new byte[16];
			Buffer.BlockCopy(array, 0, array2, 0, array2.Length);
			this.AddBlock(array2, HardwareID.BlockType.Cpu);
		}

		// Token: 0x060000A3 RID: 163 RVA: 0x00005450 File Offset: 0x00003650
		private void GetMachineName()
		{
			try
			{
				byte[] bytes = Encoding.Unicode.GetBytes(Dns.GetHostName().ToUpperInvariant());
				this.AddBlock(bytes, HardwareID.BlockType.Host);
			}
			catch (SocketException)
			{
			}
		}

		// Token: 0x060000A4 RID: 164 RVA: 0x00005490 File Offset: 0x00003690
		private void ProcessMac(byte[] p)
		{
			int num = ((int)p[0] << 16) + ((int)p[1] << 8) + (int)p[2];
			if (num == 1385 || num == 3113 || num == 7188 || num == 20566 || num == 1023 || num == 3386 || num == 4698 || num == 5469 || num == 6138 || num == 7640 || num == 8776 || num == 9646 || num == 20722 || num == 7234 || num == 8694)
			{
				return;
			}
			this.AddBlock(p, HardwareID.BlockType.Mac);
		}

		// Token: 0x060000A5 RID: 165 RVA: 0x00005530 File Offset: 0x00003730
		private void GetMacAddresses()
		{
			int count = this._blocks.Count;
			byte[] array = null;
			foreach (NetworkInterface networkInterface in NetworkInterface.GetAllNetworkInterfaces())
			{
				if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
				{
					array = networkInterface.GetPhysicalAddress().GetAddressBytes();
					if (array.Length >= 3)
					{
						this.ProcessMac(array);
					}
				}
			}
			if (count == this._blocks.Count && array != null && array.Length >= 3)
			{
				this.AddBlock(array, HardwareID.BlockType.Mac);
			}
		}

				// Token: 0x06000135 RID: 309
		[DllImport("kernel32", SetLastError = true)]
		public static extern bool GetVolumeInformation(string pathName, StringBuilder volumeNameBuffer, uint volumeNameSize, ref uint volumeSerialNumber, ref uint maximumComponentLength, ref uint fileSystemFlags, StringBuilder fileSystemNameBuffer, uint fileSystemNameSize);
		
		// Token: 0x060000A6 RID: 166 RVA: 0x000055A8 File Offset: 0x000037A8
		private void GetHdd()
		{
			try
			{
				PlatformID platform = Environment.OSVersion.Platform;
				if (platform != PlatformID.Unix)
				{
					if (platform != PlatformID.MacOSX)
					{
						string pathRoot = Path.GetPathRoot(Environment.SystemDirectory);
						uint num = 0U;
						uint num2 = 0U;
						uint num3 = 0U;
						if (GetVolumeInformation(pathRoot, null, 0U, ref num, ref num2, ref num3, null, 0U) && num != 0U)
						{
							this.AddBlock(BitConverter.GetBytes(num), HardwareID.BlockType.Hdd);
						}
					}
				}
				else
				{
					DirectoryInfo directoryInfo = new DirectoryInfo("/dev/disk/by-uuid");
					StringBuilder stringBuilder = new StringBuilder();
					foreach (FileInfo fileInfo in directoryInfo.GetFiles("*"))
					{
						stringBuilder.Append(fileInfo.Name);
					}
					if (stringBuilder.Length > 0)
					{
						this.AddBlock(Encoding.UTF8.GetBytes(stringBuilder.ToString()), HardwareID.BlockType.Hdd);
					}
				}
			}
			catch (Exception)
			{
			}
		}

		// Token: 0x060000A7 RID: 167 RVA: 0x0000567C File Offset: 0x0000387C
		public byte[] GetBytes()
		{
			MemoryStream memoryStream = new MemoryStream();
			for (int i = this._startBlock; i < this._blocks.Count; i++)
			{
				memoryStream.Write(BitConverter.GetBytes(this._blocks[i]), 0, 4);
			}
			return memoryStream.ToArray();
		}

		// Token: 0x060000A8 RID: 168 RVA: 0x000056C9 File Offset: 0x000038C9
		public override string ToString()
		{
			return Convert.ToBase64String(this.GetBytes());
		}

		// Token: 0x060000A9 RID: 169 RVA: 0x000056D8 File Offset: 0x000038D8
		public bool IsCorrect(byte[] p)
		{
			if (p.Length == 0 || (p.Length & 3) != 0)
			{
				return false;
			}
			bool[] array = new bool[4];
			bool[] array2 = new bool[4];
			foreach (uint num in this._blocks)
			{
				array2[(int)(num & 3U)] = true;
				for (int i = 0; i < p.Length; i += 4)
				{
					uint num2 = BitConverter.ToUInt32(p, i);
					if (num == num2)
					{
						array[(int)(num & 3U)] = true;
						break;
					}
				}
			}
			if (!array[0])
			{
				return false;
			}
			int num3 = 0;
			int num4 = 0;
			for (int j = 0; j < 4; j++)
			{
				if (array2[j])
				{
					num4++;
				}
				if (array[j])
				{
					num3++;
				}
			}
			return num3 == num4 || num3 >= 3;
		}

		// Token: 0x040000F3 RID: 243
		private const int OldMethodBlocks = 8;

		// Token: 0x040000F4 RID: 244
		private const int MaxBlocks = 24;

		// Token: 0x040000F5 RID: 245
		private const uint TypeMask = 3U;

		// Token: 0x040000F6 RID: 246
		private readonly int _startBlock;

		// Token: 0x040000F7 RID: 247
		public readonly List<uint> _blocks = new List<uint>();

		// Token: 0x0200002E RID: 46
		private enum BlockType
		{
			// Token: 0x04000255 RID: 597
			Cpu,
			// Token: 0x04000256 RID: 598
			Host,
			// Token: 0x04000257 RID: 599
			Mac,
			// Token: 0x04000258 RID: 600
			Hdd
		}
	}
}


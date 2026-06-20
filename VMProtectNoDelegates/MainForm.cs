/*
 * Created by SharpDevelop.
 * User: Elvev
 * Date: 9/29/2024
 * Time: 3:36 PM
 * 
 * To change this template use Tools | Options | Coding | Edit Standard Headers.
 */
using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

using dnlib.DotNet;
using dnlib.DotNet.Writer;
using dnlib.DotNet.Emit;
using dnlib.DotNet.MD;
using HarmonyLib;
using ClrTest.Reflection;

namespace VMProtectNoDelegates
{
	/// <summary>
	/// Description of MainForm.
	/// </summary>
	public partial class MainForm : Form
	{
		public MainForm()
		{
			//
			// The InitializeComponent() call is required for Windows Forms designer support.
			//
			InitializeComponent();
			
			//
			// TODO: Add constructor code after the InitializeComponent() call.
			//
		}
		

		public string DirectoryName = "";
		void Button1Click(object sender, EventArgs e)
		{
			label3.Text="";
			OpenFileDialog fdlg = new OpenFileDialog();
			fdlg.Title = "Browse for target assembly";
			fdlg.InitialDirectory = @"c:\";
			if (DirectoryName!="") fdlg.InitialDirectory = DirectoryName;
			fdlg.Filter = "All files (*.exe,*.dll)|*.exe;*.dll";
			fdlg.FilterIndex = 2;
			fdlg.RestoreDirectory = true;
			if(fdlg.ShowDialog() == DialogResult.OK)
			{
				string FileName = fdlg.FileName;
				textBox1.Text = FileName;
				int lastslash = FileName.LastIndexOf("\\");
				if (lastslash!=-1) DirectoryName = FileName.Remove(lastslash,FileName.Length-lastslash);
				if (DirectoryName.Length==2) DirectoryName=DirectoryName+"\\";
			}
		}
		
		void Button2Click(object sender, System.EventArgs e)
		{
			label3.Text="";
			OpenFileDialog fdlg = new OpenFileDialog();
			fdlg.Title = "Browse for target assembly";
			fdlg.InitialDirectory = @"c:\";
			if (DirectoryName!="") fdlg.InitialDirectory = DirectoryName;
			fdlg.Filter = "All files (*.exe,*.dll)|*.exe;*.dll";
			fdlg.FilterIndex = 2;
			fdlg.RestoreDirectory = true;
			if(fdlg.ShowDialog() == DialogResult.OK)
			{
				string FileName = fdlg.FileName;
				textBox2.Text = FileName;
				int lastslash = FileName.LastIndexOf("\\");
				if (lastslash!=-1) DirectoryName = FileName.Remove(lastslash,FileName.Length-lastslash);
				if (DirectoryName.Length==2) DirectoryName=DirectoryName+"\\";
			}
		}
		
		
		List<MethodDef> methods = new List<MethodDef>();
		int last_token = 0;
		public void AddMethods(TypeDef type)
		{
			if (type.HasMethods)
			{
				foreach (MethodDef method in type.Methods)
				{
					//if (method.HasBody)
					methods.Add(method);
					
					if (method.MDToken.Raw>last_token)
						last_token = (int)method.MDToken.Rid;
					
				}
			}
			if (type.HasNestedTypes)
			{
				foreach (TypeDef nestedtype in type.NestedTypes)
				{
					AddMethods(nestedtype);
				}
			}
		}
		
		[DllImport("kernel32.dll")]
		public static extern IntPtr GetModuleHandle(string lpModuleName);

		[DllImport("kernel32", CharSet=CharSet.Ansi, ExactSpelling=true, SetLastError=true)]
		static extern IntPtr GetProcAddress(IntPtr hModule, string procName);
		
		[DllImport("kernel32", ExactSpelling=true, CharSet=CharSet.Ansi, SetLastError=true)]
		private static extern int WriteProcessMemory(int hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int nSize, ref int lpNumberOfBytesWritten);

		
		
		
		[DllImport("kernel32.dll")]
		private static extern IntPtr LoadLibrary(string lib);
		
		[StructLayout(LayoutKind.Sequential)]
		private struct ExeContext
		{
			public IntPtr lib;
			public IntPtr func;
			public void Exe()
			{
				ExecuteEXE execute = (ExecuteEXE) Marshal.GetDelegateForFunctionPointer(this.func, typeof(ExecuteEXE));
				execute(this.lib);
			}
		}

		[UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.StdCall)]
		private delegate int ExecuteEXE(IntPtr hInst);

		[DllImport("kernel32.dll", SetLastError=true)]
		static extern IntPtr VirtualAlloc(IntPtr lpAddress, int dwSize,
		                                  AllocationType flAllocationType, MemoryProtection flProtect);
		
		[Flags()]
		public enum AllocationType:uint
		{
			COMMIT=0x1000,
			RESERVE=0x2000,
			RESET=0x80000,
			LARGE_PAGES=0x20000000,
			PHYSICAL=0x400000,
			TOP_DOWN=0x100000,
			WRITE_WATCH=0x200000
		}

		[Flags()]
		public enum MemoryProtection:uint
		{
			EXECUTE=0x10,
			EXECUTE_READ=0x20,
			EXECUTE_READWRITE=0x40,
			EXECUTE_WRITECOPY=0x80,
			NOACCESS=0x01,
			READONLY=0x02,
			READWRITE=0x04,
			WRITECOPY=0x08,
			GUARD_Modifierflag=0x100,
			NOCACHE_Modifierflag = 0x200,
			WRITECOMBINE_Modifierflag = 0x400
		}
		
		[DllImport("kernel32", CharSet = CharSet.Ansi, SetLastError = true, ExactSpelling = true)]
		static extern int ReadProcessMemory(int hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int nSize, ref int lpNumberOfBytesRead);

		public unsafe void LoadMixedAssembly(string ifilename, bool executeasm)
		{
			AssemblyName rassemblyName = AssemblyName.GetAssemblyName(ifilename);

			Thread t = null;

			IntPtr lib = LoadLibrary(textBox1.Text);
			string procedure = "_CorExeMain";
			//if (!executeasm)
			//procedure = "_CorDllMain";
			
			byte* ptr = (byte*) GetProcAddress(LoadLibrary("mscorwks.dll"), procedure).ToPointer();
			MessageBox.Show(((uint)ptr).ToString("X8"));
			bool is_last_fr = false;
			if ((int)ptr!=0)
			{
				// 5D876FDE    50              PUSH EAX   ; 50h = 80
				// 5D876FDF    E8 87000000     CALL 5D87706B  ; mscorwks.5D87706B
				// 5D876FE4    3BC3            CMP EAX,EBX
				// 5D876FE6    0F84 CB590F00   JE 5D96C9B7    ; mscorwks.5D96C9B7


				while ((((ptr[0] != 0xe8) || (*((ptr - 1)) != 80)) || (ptr[5] != 0x3b)) || ((ptr + 5)[1] != 0xc3))
				{
					ptr++;
				}
			}
			else
			{
				ptr = (byte*) GetProcAddress(LoadLibrary("clr.dll"), procedure).ToPointer();
				/*
713DAEE4 >  6A 10           PUSH 10
713DAEE6    68 10AF3D71     PUSH 713DAF10
713DAEEB    E8 106BE9FF     CALL 71271A00                            ; clr.71271A00
713DAEF0    33C0            XOR EAX,EAX
713DAEF2    8945 E0         MOV DWORD PTR SS:[EBP-20],EAX
713DAEF5    8945 E4         MOV DWORD PTR SS:[EBP-1C],EAX
713DAEF8    8945 FC         MOV DWORD PTR SS:[EBP-4],EAX
713DAEFB    E8 E420F8FF     CALL 7135CFE4  ; clr.7135CFE4 - THIS CALL!
713DAF00    C745 FC FEFFFFF>MOV DWORD PTR SS:[EBP-4],-2
713DAF07    33C0            XOR EAX,EAX
713DAF09    E8 376BE9FF     CALL 71271A45                            ; clr.71271A45
713DAF0E    C3              RETN
				 */

				while (((((ptr[0] != 0xe8) || (*((ptr - 3)) != 0x89)) || ((*((ptr - 2)) != 0x45) || (*((ptr - 1)) != 0xfc))) || ((ptr[5] != 0xc7) || ((ptr + 5)[1] != 0x45))) || ((ptr + 5)[2] != 0xfc))
				{
					ptr++;
				}
				ptr++;
				ptr = (byte*) ((ptr + *(((uint*) ptr))) + 4);
				
				/*
79298A85    53              PUSH EBX
79298A86    FF15 6C121479   CALL DWORD PTR DS:[7914126C]   ; KERNEL32.GetModuleHandleW - SHOULD NOT BE CHECKED!
79298A8C    50              PUSH EAX       ; byte ok for checking!
79298A8D    E8 AA000000     CALL 79298B3C  ; clr.79298B3C - THIS IS THE CALL!
79298A92    3BC3            CMP EAX,EBX    ; ok for checking!
79298A94    0F84 24350800   JE 7931BFBE    ; clr.7931BFBE - first byte checked!

7135D08D    53              PUSH EBX
7135D08E    FF15 6C122771   CALL DWORD PTR DS:[7127126C]             ; KERNEL32.GetModuleHandleW
7135D094    50              PUSH EAX
7135D095    E8 AA000000     CALL 7135D144                            ; clr.7135D144
7135D09A    3BC3            CMP EAX,EBX
7135D09C    0F84 74E50E00   JE 7144B616                              ; clr.7144B616
7135D0A2    895D DC         MOV DWORD PTR SS:[EBP-24],EBX

On new version:
5D53869A    803D 0CE3A65D 0>CMP BYTE PTR DS:[5DA6E30C],0
5D5386A1    0F85 BD8C0700   JNZ 5D5B1364                             ; clr.5D5B1364
5D5386A7    C645 FC 04      MOV BYTE PTR SS:[EBP-4],4
5D5386AB    6A 00           PUSH 0
5D5386AD    FF15 C401A85D   CALL DWORD PTR DS:[5DA801C4]             ; KERNEL32.GetModuleHandleW
5D5386B3    8BC8            MOV ECX,EAX
5D5386B5    E8 2F080000     CALL 5D538EE9                            ; clr.5D538EE9
5D5386BA    85C0            TEST EAX,EAX
5D5386BC    0F84 C38C0700   JE 5D5B1385                              ; clr.5D5B1385

 
				 */
				while ((((((ptr[0] != 0xe8) || (*((ptr - 1)) != 80))) || ((ptr[5] != 0x3b) || ((ptr + 5)[1] != 0xc3))) || ((ptr + 5)[2] != 15))&&
				       (((((ptr[0] != 0xe8) || (*((ptr - 2)) != 0x8B) || (*((ptr - 1)) != 0xC8))) || ((ptr[5] != 0x85) || ((ptr + 5)[1] != 0xc0))) || ((ptr + 5)[2] != 0x0F)))
				{
					ptr++;
				}
				byte test1 = (*((ptr - 1)));
				byte test2 = (*((ptr - 2)));
				if (*((ptr - 1))==0x0C8&&*((ptr - 2))==0x8B)
					is_last_fr = true;
			}
			

			ptr++;
			IntPtr funcptr = (IntPtr) (((ptr + *(((uint*) ptr)))) + 4);
			if (is_last_fr)
			{
				byte[] asmbytes = new byte[20];
				asmbytes[0]=0x0B9;  //  MOV ECX,value
				byte[] abytes = BitConverter.GetBytes((uint)lib);
				asmbytes[1]=abytes[0];
				asmbytes[2]=abytes[1];
				asmbytes[3]=abytes[2];
				asmbytes[4]=abytes[3];
				asmbytes[5]=0x0B8;  //  MOV EAX,value
				abytes = BitConverter.GetBytes((uint)funcptr);
				asmbytes[6]=abytes[0];
				asmbytes[7]=abytes[1];
				asmbytes[8]=abytes[2];
				asmbytes[9]=abytes[3];
				asmbytes[10]=0x0FF; // CALL EAX
				asmbytes[11]=0x0D0; // CALL EAX
				asmbytes[12]=0x0C3; // retn

				IntPtr allocatedPointer = VirtualAlloc(IntPtr.Zero, 20, AllocationType.RESERVE | AllocationType.COMMIT, MemoryProtection.EXECUTE_READWRITE);
				Marshal.Copy(asmbytes, 0, allocatedPointer, asmbytes.Length);

				//int kapa = (int)allocatedPointer;
				//MessageBox.Show(kapa.ToString("X8"));
				funcptr = allocatedPointer;
			}
			ExeContext exeContext = new ExeContext();
			exeContext.lib = lib;
			exeContext.func = funcptr;

			t = new System.Threading.Thread(new System.Threading.ThreadStart(exeContext.Exe));
			t.SetApartmentState(ApartmentState.STA);
			t.Start();

			while (t.IsAlive)
			{
				System.Windows.Forms.Application.DoEvents();
			}

			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();

			for (int i=0;i<assemblies.Length;i++)
			{
				if (assemblies[i].FullName==rassemblyName.FullName)
				{
					assembly = assemblies[i];
					break;
				}
			}

			if (assembly==null)
			{
				MessageBox.Show("Failed to load the mixed mode assembly! - Aborted!");
				return;
			}
		}
		
		public static int SkippNastyCraps(int insindex, CilBody body)
		{
			if (insindex>=body.Instructions.Count)
				return insindex;
			
			int NewIndex = insindex;
			bool WasFound = false;
			
			if (insindex<body.Instructions.Count&&body.Instructions[insindex].IsLdcI4()&&
			    (insindex+1)<body.Instructions.Count&&
			    body.Instructions[insindex+1].IsStloc())
			{
				WasFound = true;
				NewIndex += 2;
			}
			
			if (NewIndex<body.Instructions.Count&&body.Instructions[NewIndex].IsLdcI4()&&(NewIndex+1)<body.Instructions.Count&&
			    body.Instructions[NewIndex+1].OpCode == OpCodes.Pop)
			{
				WasFound = true;
				NewIndex += 2;
			}
			
			if ((NewIndex+3)<body.Instructions.Count&&body.Instructions[NewIndex].IsLdcI4()&&
			    body.Instructions[NewIndex+1].IsLdcI4()&&
			    body.Instructions[NewIndex+2].OpCode == OpCodes.Pop&&
			    body.Instructions[NewIndex+3].OpCode == OpCodes.Pop)
			{
				WasFound = true;
				NewIndex += 4;
			}
			
			if (WasFound)
				return SkippNastyCraps(NewIndex, body);
			
			return NewIndex;
			
		}
		
		private static int HashCount = 0;
		public static bool MyPrefix_ComputeHash(
			ref byte[] __result,
			byte[] buffer)
		{
			if (buffer!=null&&buffer.Length>0&&HashCount<6)
			{
				if (HashCount==0)  // first time
					PatchBitConverter_ToUInt32();
				
				__result = new byte[4];
				__result[0] = 0;
				__result[1] = 0;
				__result[2] = 0;
				__result[3] = 0;
				HashCount++;
				return false;
				
			}
			
			return true;
		}
		
		private static int ToUInt32Count = 0;
		
		public static bool IsNoZeroIntAt(byte[] array, int index)
		{
			if (array==null||array.Length==0)
				return false;
			
			if (index<0)
				return false;
			
			if ((index+3)>array.Length)
				return false;
			
			if (array[index]==0)
				return false;
			
			if (array[index+1]==0)
				return false;
			
			if (array[index+2]==0)
				return false;
			
			if (array[index+3]==0)
				return false;
			
			return true;
			
		}
		
		public static bool MyPrefix_ToUInt32(
			ref uint __result,
			byte[] value,
			int startIndex)
		{
			if (value!=null&&value.Length==16&&IsNoZeroIntAt(value,12))
			{
				ToUInt32Count++;
				int index = startIndex/4;
				//__result = properHardwareID[index];
				__result = (uint)index;
				return false;
			}
			
			return true;
		}
		
		public static int SkippNastyCrapsBackwards(int insindex, CilBody body)
		{
			
			if (insindex<0)
				return insindex;
			
			int NewIndex = insindex;
			bool WasFound = false;
			
			if (insindex>=0&&body.Instructions[insindex].IsStloc()&&(insindex-1)>=0&&
			    body.Instructions[insindex-1].IsLdcI4())
			{
				WasFound = true;
				NewIndex -= 2;
			}
			
			if (NewIndex>=0&&body.Instructions[NewIndex].OpCode == OpCodes.Pop&&(NewIndex-1)>=0&&
			    body.Instructions[NewIndex-1].IsLdcI4())
			{
				WasFound = true;
				NewIndex -= 2;
			}
			
			if ((NewIndex-3)>=0&&
			    body.Instructions[NewIndex].OpCode == OpCodes.Pop&&
			    body.Instructions[NewIndex-1].OpCode == OpCodes.Pop&&
			    body.Instructions[NewIndex-2].IsLdcI4()&&
			    body.Instructions[NewIndex-3].IsLdcI4())
			{
				WasFound = true;
				NewIndex -= 4;
			}
			
			
			
			if (WasFound)
				return SkippNastyCraps(NewIndex, body);
			
			return NewIndex;
			
		}
		
		static void PatchBitConverter_ToUInt32()
		{

			harmony2 = new Harmony("net.example.plugin2");
			MethodInfo ToUInt32Method = typeof(BitConverter).GetMethod("ToUInt32", BindingFlags.Public | BindingFlags.Static, null,
			                                                           new Type[] { typeof(byte[]), typeof(int)}, null);
			MethodInfo newToUInt32Method = typeof(MainForm).GetMethod("MyPrefix_ToUInt32", BindingFlags.Public | BindingFlags.Static);
			harmony2.Patch(ToUInt32Method, new HarmonyMethod(newToUInt32Method));

		}
		
		static Harmony harmony;
		static Harmony harmony2;
		
		static uint[] properHardwareID;
		
		void PatchHashAlgorithm_ComputeHash()
		{
			VMProtect.HardwareID HWID = new VMProtect.HardwareID();
			properHardwareID = HWID._blocks.ToArray();

			HashCount = 0;
			harmony = new Harmony("net.example.plugin");
			MethodInfo ComputeHashMethod = typeof(HashAlgorithm).GetMethod("ComputeHash", BindingFlags.Public | BindingFlags.Instance, null,
			                                                               new Type[] { typeof(byte[])}, null);
			MethodInfo newComputeHashMethod = typeof(MainForm).GetMethod("MyPrefix_ComputeHash", BindingFlags.Public | BindingFlags.Static);

			harmony.Patch(ComputeHashMethod, new HarmonyMethod(newComputeHashMethod));

			/*byte[] array = new byte[]{1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16};
VMProtect.HardwareID HWID2 = new VMProtect.HardwareID();
bool iscor = HWID2.IsCorrect(array);
			 */
//



			/*
MethodInfo InvokeMethod = rmi_Type.GetMethod("Invoke", BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance, null,
                                             new Type[] { typeof(object), typeof(System.Reflection.BindingFlags), typeof(System.Reflection.Binder), typeof(object[]),  typeof(System.Globalization.CultureInfo) },
                                            null);
RuntimeHelpers.PrepareMethod(InvokeMethod.MethodHandle);

IntPtr adresa = InvokeMethod.MethodHandle.GetFunctionPointer();


			 */

			//MessageBox.Show(adresa.ToString("X8")+"-"+newInvokeMethod.MethodHandle.GetFunctionPointer());

			/*
MethodInfo ExitMethod2 = typeof(Environment).GetMethod("Exit", BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance);
MethodInfo newExitMethod = typeof(MainForm).GetMethod("Exit_code", BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance);
harmony.Patch(ExitMethod2, new HarmonyMethod(newExitMethod));
			 */

		}
		
		static Assembly assembly = null;
		static ModuleDefMD moddef;
		
		static int DelegatesCount = 0;
		
		[STAThread]
		public static void InvokeEntryPoint()
		{
			
			object[] parameters = new object[0];
			try
			{
				if (assembly.EntryPoint.GetParameters().Length > 0)
				{
					if (assembly.EntryPoint.GetParameters()[0].ParameterType != typeof(string[]))
					{
						parameters = new string[1];
					}
					else
					{
						parameters = new object[] { "" };
					}
				}
			}
			catch
			{
			}
			try
			{
				if (assembly.EntryPoint.IsStatic)
				{
					assembly.EntryPoint.Invoke(null, parameters);
				}
				else
				{
					object obj2 = Activator.CreateInstance(assembly.EntryPoint.DeclaringType);
					assembly.EntryPoint.Invoke(obj2, parameters);
				}
			}
			catch (Exception exception3)
			{
				Exception exception2 = exception3;
				MessageBox.Show(exception2.ToString());
			}
			
		}
		
		public static bool MyPrefix_Exit(
			int exitCode)
		{
			//int index = startIndex/4;
			//__result = properHardwareID[index];
			//__result = (uint)index;

			
			return false;
		}
		
		static Harmony harmony3;
		void Patch_EnvironmentExit()
		{
			
			harmony3 = new Harmony("net.example.plugin3");
			MethodInfo ExitMethod = typeof(Environment).GetMethod("Exit", BindingFlags.Public | BindingFlags.Static, null,
			                                                      new Type[] { typeof(int)}, null);
			MethodInfo newExitMethod = typeof(MainForm).GetMethod("MyPrefix_Exit", BindingFlags.Public | BindingFlags.Static);

			harmony3.Patch(ExitMethod, new HarmonyMethod(newExitMethod));

		}
		
		
		public unsafe static MethodBase GetMethodBaseFromHandleFesable(IntPtr handle)
		{

			Type RuntimeMethodHandle = typeof(RuntimeMethodHandle).Assembly.GetType("System.RuntimeMethodHandleInternal");
			
			Type RuntimeMethodHandleInternal = typeof(RuntimeMethodHandle).Assembly.GetType("System.RuntimeMethodHandleInternal");
			Type[] types1 = new[] { typeof(IntPtr) };
			ConstructorInfo RuntimeMethodHandleInternal_Constructor = RuntimeMethodHandleInternal.GetConstructor
				(BindingFlags.NonPublic | BindingFlags.Instance,null,types1,null);
			
			// Wrap the handle
			object runtimeHandle = RuntimeMethodHandleInternal_Constructor.Invoke(new[] { (object)handle });
			
			Type[] types3 = new[] {RuntimeMethodHandleInternal };
			MethodInfo RuntimeMethodHandle_IsDynamic = typeof(RuntimeMethodHandle).GetMethod
				(
					"IsDynamicMethod",
					BindingFlags.NonPublic | BindingFlags.Static,
					null,
					types3,
					null
				);
			bool IsDynamic = (bool)RuntimeMethodHandle_IsDynamic.Invoke(null, new[] { runtimeHandle });
			//if (!IsDynamic) return null;
			
			Type RuntimeType = typeof(Type).Assembly.GetType("System.RuntimeType", throwOnError: true);
			Type[] types2 = new[] {RuntimeType, RuntimeMethodHandleInternal };
			MethodInfo RuntimeType_GetMethodBase = RuntimeType.GetMethod
				(
					"GetMethodBase",
					BindingFlags.NonPublic | BindingFlags.Static,
					null,
					types2,
					null
				);
			
			try
			{
				object ret = RuntimeType_GetMethodBase.Invoke(null, new[] { null, runtimeHandle });
				return (MethodBase)ret;
			}
			catch
			{
				
				return null;
			}

		}

		public static bool IsPinvoke(MethodBase method)
		{
			foreach (CustomAttributeData catd in method.CustomAttributes)
			{
				if (catd.AttributeType == typeof(System.Runtime.InteropServices.DllImportAttribute))
					return true;
			}
			return false;
		}

		
		private delegate bool BoolInvoker();
		
		void Button4Click(object sender, System.EventArgs e)
		{
			IntPtr ExitPtr = IntPtr.Zero;
			byte[] OldCode = new byte[1];
			string filename = textBox1.Text;
			if (File.Exists(filename))
			{
				DelegatesCount = 0;
				if (checkBox4.Checked)
				{
					int Length = 0;
					byte[] NewValues = { 0x33, 0xC0, 0x40, 0xC2, 0x18, 0x00};
					IntPtr advapiaddress = GetModuleHandle("advapi32.dll");

					if (advapiaddress!=IntPtr.Zero)
					{
						IntPtr CryptVerifySignatureA = GetProcAddress(advapiaddress, "CryptVerifySignatureA");
						if (CryptVerifySignatureA!=IntPtr.Zero)
						{
							// patch strong name verification:
							WriteProcessMemory(-1, CryptVerifySignatureA, NewValues, NewValues.Length, ref Length);
						}
						IntPtr CryptVerifySignatureW = GetProcAddress(advapiaddress, "CryptVerifySignatureW");
						if (CryptVerifySignatureW!=IntPtr.Zero)
						{
							// patch strong name verification:
							WriteProcessMemory(-1, CryptVerifySignatureW, NewValues, NewValues.Length, ref Length);
						}
					}
				}
				
				
				if (checkBox6.Checked)
				{
					//Patch_EnvironmentExit();
					
					byte[] justReturn = new byte[] { 0xEB, 0xFE };
					byte[] OldCode2 = new byte[1];
					IntPtr ExitPtr2 = IntPtr.Zero;
					int lpNumberOfBytesWritten = 0;

					MethodInfo ExitMethod = typeof(Environment).GetMethod("Exit", BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance);
					if (ExitMethod != null)
					{
						RuntimeHelpers.PrepareMethod(ExitMethod.MethodHandle);
						ExitPtr2 = ExitMethod.MethodHandle.GetFunctionPointer();
						if (ExitPtr2 != IntPtr.Zero)
						{
							ReadProcessMemory(-1, ExitPtr, OldCode2, 2, ref lpNumberOfBytesWritten);
							WriteProcessMemory(-1, ExitPtr, justReturn, 2, ref lpNumberOfBytesWritten);
						}
					}

				}
				
				if (checkBox3.Checked)
				{
					PatchHashAlgorithm_ComputeHash();
				}
				

				try
				{
					assembly = System.Reflection.Assembly.LoadFrom(filename);

				}
				catch(Exception exc)
				{
					MessageBox.Show(exc.ToString());
					if (GetModuleHandle("mscorwks.dll")!=IntPtr.Zero)
						LoadMixedAssembly(filename, false);
					else
						assembly = MixedAssemblyLoader.MixedLoader.LoadMixedAssembly(filename, false);

				}
				
				
				RuntimeHelpers.RunModuleConstructor(assembly.ManifestModule.ModuleHandle);
				
				if (harmony!=null)
					harmony.UnpatchAll();
				
				if (harmony2!=null)
					harmony2.UnpatchAll();
				
				if (checkBox5.Checked&&assembly.EntryPoint!=null)
				{  // if Invoke Assembly checked
					Thread t = new Thread(new ThreadStart(InvokeEntryPoint));
					t.Start();
					t.Join();

				}
				// Open or create an assembly
				string filename2 = filename;
				if (textBox2.Text!=null&& textBox2.Text!=""&&File.Exists(textBox2.Text))
					filename2 = textBox2.Text;
				
				AssemblyDef asm = AssemblyDef.Load(filename2);
				ModuleDef mod = asm.ManifestModule;
				moddef = (ModuleDefMD)mod;
				
				if (moddef==null)
				{
					Status.ForeColor=Color.Red;
					Status.Text="Invalid assembly (dnlib)!";
					return;
				}
				//if (mod.IsILOnly)
				//{
				//var opts = new NativeModuleWriterOptions(moddef);
				// ModuleWriterOptions writerOptions = new ModuleWriterOptions(mod);
				//opts.MetaDataOptions.Flags |= MetaDataFlags.PreserveUSOffsets | MetaDataFlags.PreserveBlobOffsets | MetaDataFlags.PreserveExtraSignatureData | MetaDataFlags.PreserveAllMethodRids | MetaDataFlags.PreserveFieldRids | MetaDataFlags.PreserveParamRids | MetaDataFlags.PreserveTypeRefRids | MetaDataFlags.PreserveTypeDefRids | MetaDataFlags.PreservePropertyRids | MetaDataFlags.PreserveTypeSpecRids | MetaDataFlags.PreserveStandAloneSigRids | MetaDataFlags.PreserveEventRids | MetaDataFlags.KeepOldMaxStack;
				methods = new List<MethodDef>();
				last_token = 0;
				if (mod.HasTypes)
				{
					foreach (TypeDef typedef in mod.Types)
					{
						AddMethods(typedef);
					}
				}
				
				BindingFlags bindingAttr = BindingFlags.NonPublic | BindingFlags.Instance;
				FieldInfo s_scopeFi = Type.GetType("System.Reflection.Emit.DynamicILGenerator").GetField("m_scope", bindingAttr);
				PropertyInfo s_indexer = Type.GetType("System.Reflection.Emit.DynamicScope").GetProperty("Item", bindingAttr);

				FieldInfo m_tokens = Type.GetType("System.Reflection.Emit.DynamicScope").GetField("m_tokens", bindingAttr);

				FieldInfo s_scopediFi = Type.GetType("System.Reflection.Emit.DynamicILInfo").GetField("m_scope", bindingAttr);
				Importer importer = new Importer(moddef);
				
				foreach (MethodDef mdef in methods)
				{
					if (!mdef.HasBody) continue;
					
					for (int i = 0; i < mdef.Body.Instructions.Count; i++)
					{
						Delegate obj = null;
						int tonop1 = -1;
						int tonop2 = -1;
						
						if (mdef.Body.Instructions[i].OpCode == OpCodes.Ldsfld && mdef.Body.Instructions[i].Operand is FieldDef && (i+1)<mdef.Body.Instructions.Count)
						{
							FieldDef field = mdef.Body.Instructions[i].Operand as FieldDef;
							if (field.DeclaringType.BaseType==null||field.DeclaringType.BaseType.FullName!="System.MulticastDelegate")
								continue;
							if (field==null) continue;
							FieldInfo field_info = null;
							try
							{
								field_info = assembly.ManifestModule.ResolveField(field.MDToken.ToInt32());
							}
							catch
							{
							}


							if (field_info==null) continue;
							object fvalue1 = field_info.GetValue(null);
							
							obj = (Delegate)fvalue1;
							if (obj!=null)
							{
								tonop1 = i;  // ldsfld offset
								
								for (int j=i;j<mdef.Body.Instructions.Count;j++)
								{
									if (mdef.Body.Instructions[j].OpCode == OpCodes.Call||mdef.Body.Instructions[j].OpCode == OpCodes.Callvirt)
									{
										MethodDef methodr = mdef.Body.Instructions[j].Operand as MethodDef;
										if (methodr==null)
											continue;
										
										if (methodr.DeclaringType.BaseType==null||methodr.DeclaringType.BaseType.FullName!="System.MulticastDelegate")
											continue;
										
										tonop2 = j;
										break;
										
									}
								}
								
								if (tonop2==-1)
									obj = null;
							}
							

						}
						
						if (mdef.Body.Instructions[i].OpCode == OpCodes.Call)
						{
							MethodDef called = mdef.Body.Instructions[i].Operand as MethodDef;
							if (called==null) continue;
							
							if (!called.HasBody) continue;
							
							if (called.Body.Instructions.Count<5) continue;
							
							if (called.DeclaringType==null)  // ||called.DeclaringType.BaseType==null
								continue;
							
							//if (called.DeclaringType.BaseType.FullName!="System.MulticastDelegate")
							//	continue;

							int ni = SkippNastyCraps(0, called.Body);
							int fieldOffset = ni;
							
							if (called.Body.Instructions[ni+0].OpCode!=OpCodes.Ldsfld)
								continue;
							
							ni = SkippNastyCraps(ni+1, called.Body);
							
							int ldcOffset = ni;
							if (!called.Body.Instructions[ni].IsLdcI4())
								continue;

							ni = SkippNastyCraps(ni+1, called.Body);
							
							if (called.Body.Instructions[ni].OpCode!=OpCodes.Ldelem_Ref)
								continue;
							
							if (called.Body.Instructions[called.Body.Instructions.Count-1].OpCode!=OpCodes.Ret)
								continue;
							
							int CallIndex = SkippNastyCrapsBackwards(called.Body.Instructions.Count-2, called.Body);
							
							if (called.Body.Instructions[CallIndex].OpCode!=OpCodes.Call)
								continue;
							
							MethodDef called2 = called.Body.Instructions[CallIndex].Operand as MethodDef;
							if (called2==null) continue;
							
							if (called2.Name.String!="Invoke")
								continue;
							
							FieldDef field = called.Body.Instructions[fieldOffset].Operand as FieldDef;
							if (field==null) continue;
							FieldInfo field_info = null;
							try
							{
								field_info = assembly.ManifestModule.ResolveField(field.MDToken.ToInt32());
							}
							catch
							{
							}

							if (field_info==null) continue;
							object[] values = (object[])field_info.GetValue(null);
							
							int varindex = called.Body.Instructions[ldcOffset].GetLdcI4Value();
							if (varindex>=values.Length) continue;
							
							obj = (Delegate)values[varindex];
						}
						
						
						if (obj==null) continue;
						if (obj.Method==null) continue;
						
						System.Reflection.Emit.DynamicMethod dynamic1 = null;
						byte firstbyte = 0;
						MemberInfo method = null;
						
						Instruction fieldIns = null;
						//MessageBox.Show(called2.Name.String);
						dynamic1 = null;
						try
						{
							Type RTDynamicMethod = typeof(System.Reflection.Emit.DynamicMethod).GetNestedType("RTDynamicMethod",BindingFlags.NonPublic);
							FieldInfo owner = RTDynamicMethod.
								GetField("m_owner", BindingFlags.Instance | BindingFlags.NonPublic);
							dynamic1 = (System.Reflection.Emit.DynamicMethod)owner.GetValue(obj.Method);

							//dynamic = (DynamicMethod)owner.GetValue(obj.Method);
							//Void EnableVisualStyles()
						}
						catch(Exception exc)
						{
							//MessageBox.Show(exc.ToString());
						}
						
						//MessageBox.Show(Convert.ToString(Marshal.GetFunctionPointerForDelegate(obj).ToInt64(), 16));
						//	object[] invokeArgs = {};
						//MessageBox.Show("before");
						//object objRet = dynamic1.Invoke(null, BindingFlags.ExactBinding, null, invokeArgs, new System.Globalization.CultureInfo("en-us"));
						//MessageBox.Show(obj.Method.GetType().FullName);
						
						
						if (obj.Method.GetType().FullName=="System.Reflection.RuntimeMethodInfo")
						{
							FieldInfo HandleField = obj.Method.GetType().GetField("m_handle", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
							IntPtr methodPtr = (IntPtr)HandleField.GetValue(obj.Method);
							if (methodPtr!=IntPtr.Zero)
							{
								method = GetMethodBaseFromHandleFesable(methodPtr);
								//MessageBox.Show(method.ToString());
							}
							
						}
						else if (dynamic1==null&&obj.Method!=null)
						{
							method = (MemberInfo)obj.Method;
							//MessageBox.Show(obj.Method.ToString());
						}
						else
						{

							System.Reflection.Emit.ILGenerator iLGenerator = null;
							System.Reflection.Emit.DynamicILInfo dininfo = null;
							int bodylenght = 0;
							byte[] body = null;
							try
							{
								iLGenerator = dynamic1.GetILGenerator();
								dininfo = dynamic1.GetDynamicILInfo();
							}
							catch(Exception exc)
							{
								MessageBox.Show(exc.ToString());
							}
							
							if (checkBox1.Checked)
							{
								FieldInfo m_code = typeof(System.Reflection.Emit.DynamicILInfo).
									GetField("m_code", BindingFlags.Instance | BindingFlags.NonPublic);
								bodylenght = ((byte[])m_code.GetValue(dininfo)).Length;
							}
							else
							{
								FieldInfo m_length = typeof(System.Reflection.Emit.ILGenerator).
									GetField("m_length", BindingFlags.Instance | BindingFlags.NonPublic);
								bodylenght = (int)m_length.GetValue(iLGenerator);
							}

							if (bodylenght>0)
							{
								
								if (checkBox1.Checked)
								{
									FieldInfo m_code = typeof(System.Reflection.Emit.DynamicILInfo).
										GetField("m_code", BindingFlags.Instance | BindingFlags.NonPublic);
									body = (byte[])m_code.GetValue(dininfo);
								}
								else
								{
									FieldInfo m_ILStream = typeof(System.Reflection.Emit.ILGenerator).
										GetField("m_ILStream", BindingFlags.Instance | BindingFlags.NonPublic);
									body = (byte[])m_ILStream.GetValue(iLGenerator);
								}

								int callplace = bodylenght-1;
								while (body[callplace]==0)
									callplace--;
								while (body[callplace]==0x2A)  // while return
									callplace--;
								
								if ((callplace-3)<0)
									continue;
								
								
								int token = BitConverter.ToInt32(body,callplace-3);
								
								firstbyte = body[callplace-4];
								if (checkBox1.Checked)
								{
									object m_scope = s_scopediFi.GetValue(dininfo);
									object rmh = s_indexer.GetValue(m_scope,new object[] { token });
									
									if (rmh is RuntimeMethodHandle)
										method = (MemberInfo)MethodBase.GetMethodFromHandle((RuntimeMethodHandle)rmh);
									else if (rmh is RuntimeFieldHandle)
									{
										SuperDynamicReader superDynamicReader = new SuperDynamicReader(moddef, dynamic1);
										if (superDynamicReader.codeSize<=0)
										{
											throw new Exception();
											//Console.WriteLine(encryptedMethodDetails.method.FullName + " Code size=0 on "+encryptedMethodDetails.method.MDToken.ToUInt32().ToString("X8"));
										}
										superDynamicReader.Read();
										
										fieldIns = superDynamicReader.Instructions[superDynamicReader.Instructions.Count-2];
										
									}
									else
									{
										MessageBox.Show("Unknown type!");
									}
								}
								else
								{
									object m_scope = s_scopeFi.GetValue(dynamic1.GetILGenerator());
									object rmh = s_indexer.GetValue(m_scope,new object[] { token });
									if (rmh is RuntimeMethodHandle)
										method = (MemberInfo)MethodBase.GetMethodFromHandle((RuntimeMethodHandle)rmh);
								}
							}
							else
							{
								method = null;
							}
						}

						if (method!=null)
						{

							System.Reflection.MethodBase mbase = method as System.Reflection.MethodBase;
							
							IMethod newMethod = null;
							if (mbase!=null)
							{
								if (mbase.DeclaringType.Assembly==assembly)
								{
									//MessageBox.Show(method.MetadataToken.ToString("X8"));
									newMethod = moddef.ResolveMethod((uint)mbase.MetadataToken);
									
									if (newMethod==null)
									{
										foreach (MethodDef mdef1 in methods)
										{
											if (mdef1.MDToken.ToUInt32()==(uint)mbase.MetadataToken)
											{
											newMethod = mdef1;
											break;
											}
										}
									}
								}
								else
									newMethod = importer.Import(mbase);
							}


							
							if (newMethod==null)
								continue;
							
							bool ExceptionVirtMethod = false;
							bool HasBody = true;
							try
							{
								HasBody = mbase.GetMethodBody()!=null;
							}
							catch
							{
								
							}
							
							if (mbase.IsVirtual&&HasBody)
							{
								byte[] ilbytes = mbase.GetMethodBody().GetILAsByteArray();
								if (ilbytes.Length==6)
								{
									
									if (ilbytes[0]==0x73&&ilbytes[5]==0x7A)  // newobj + throw
									{
										ExceptionVirtMethod = true;
										//string hex = BitConverter.ToString(ilbytes).Replace("-", string.Empty);
										//MessageBox.Show(hex);
									}
								}
							}

							//mdef.Body.Instructions[i].OpCode = OpCodes.Call;
							
							if (newMethod==null)
								continue;
							
							int patchAdr = i;
							if (tonop2!=-1)
								patchAdr = tonop2;
							
							Instruction original = mdef.Body.Instructions[patchAdr];
							
							if (mdef.Body.Instructions[patchAdr].OpCode == OpCodes.Ldsfld || mdef.Body.Instructions[patchAdr].OpCode == OpCodes.Callvirt)
								mdef.Body.Instructions[patchAdr].OpCode = OpCodes.Call;
							
							if (mbase.IsConstructor && original!=null &&original.Operand is IMethod && (original.Operand as IMethod).MethodSig!=null&&(original.Operand as IMethod).MethodSig.RetType!=null&&(original.Operand as IMethod).MethodSig.RetType.RemovePinnedAndModifiers().GetElementType() != ElementType.Void)
							mdef.Body.Instructions[patchAdr].OpCode = OpCodes.Newobj;
								else if ((!HasBody&&!IsPinvoke(mbase)&&
							          (mbase.GetMethodImplementationFlags()&System.Reflection.MethodImplAttributes.InternalCall)!=System.Reflection.MethodImplAttributes.InternalCall)||
							         ExceptionVirtMethod)
								mdef.Body.Instructions[patchAdr].OpCode = OpCodes.Callvirt;
							
							/*if (mbase.IsConstructor&&!mdef.IsConstructor)
								mdef.Body.Instructions[patchAdr].OpCode = OpCodes.Newobj;
							else if ((!HasBody&&!IsPinvoke(mbase)&&
							          (mbase.GetMethodImplementationFlags()&System.Reflection.MethodImplAttributes.InternalCall)!=System.Reflection.MethodImplAttributes.InternalCall)||
							         ExceptionVirtMethod)
								mdef.Body.Instructions[patchAdr].OpCode = OpCodes.Callvirt;
							*/
							//MessageBox.Show(newMethod.ToString());
							//MessageBox.Show(mdef.Body.Instructions[i].OpCode.ToString());
							
							mdef.Body.Instructions[patchAdr].Operand = newMethod;
							
							if (tonop1!=-1)
								mdef.Body.Instructions[tonop1].OpCode = OpCodes.Nop;
							
							DelegatesCount++;
						}
						else if (fieldIns!=null)
						{
							int patchAdr = i;
							if (tonop2!=-1)
								patchAdr = tonop2;
							
							mdef.Body.Instructions[patchAdr].OpCode = fieldIns.OpCode;
							mdef.Body.Instructions[patchAdr].Operand = fieldIns.Operand;
							DelegatesCount++;
							
							if (tonop1!=-1)
								mdef.Body.Instructions[tonop1].OpCode = OpCodes.Nop;
						}
						


						
						
					}
				}
				
				Status.ForeColor=Color.Blue;
				Status.Text=DelegatesCount.ToString()+ " delegates cleaned!";
				
				// end of loop
				string newfilename = Path.Combine(Path.GetDirectoryName(filename2),Path.GetFileNameWithoutExtension(filename2)+"_nodel"+Path.GetExtension(filename2));
				// finaly save to a file:
				
				if (moddef.IsILOnly&&!checkBox7.Checked)
				{
					// Create writer options
					ModuleWriterOptions opts = new ModuleWriterOptions(moddef);
					//NativeModuleWriterOptions writerOptions = new NativeModuleWriterOptions(module, true);
					opts.Logger = DummyLogger.NoThrowInstance;
					
					if (checkBox2.Checked)
						opts.MetadataOptions.Flags = MetadataFlags.PreserveAll;
					else
						opts.MetadataOptions.Flags |= MetadataFlags.PreserveUSOffsets | MetadataFlags.PreserveBlobOffsets | MetadataFlags.PreserveExtraSignatureData | MetadataFlags.PreserveAllMethodRids | MetadataFlags.PreserveFieldRids | MetadataFlags.PreserveParamRids | MetadataFlags.PreserveTypeRefRids | MetadataFlags.PreserveTypeDefRids | MetadataFlags.PreservePropertyRids | dnlib.DotNet.Writer.MetadataFlags.PreserveTypeSpecRids | MetadataFlags.PreserveStandAloneSigRids | MetadataFlags.PreserveEventRids | MetadataFlags.KeepOldMaxStack;
					// This assembly has only IL code, and no native code (eg. it's a C# or VB assembly)
					moddef.Write(newfilename,opts);
					//textBox3.Text = "File saved on: "+newfilename;
				}
				else
				{
					
					// Create writer options
					NativeModuleWriterOptions opts = new NativeModuleWriterOptions(moddef, false);
					if (checkBox2.Checked)
						opts.MetadataOptions.Flags = MetadataFlags.PreserveAll;
					//else
					//opts.MetadataOptions.Flags |= MetadataFlags.PreserveUSOffsets | MetadataFlags.PreserveBlobOffsets | MetadataFlags.PreserveExtraSignatureData | MetadataFlags.PreserveAllMethodRids | MetadataFlags.PreserveFieldRids | MetadataFlags.PreserveParamRids | MetadataFlags.PreserveTypeRefRids | MetadataFlags.PreserveTypeDefRids | MetadataFlags.PreservePropertyRids | dnlib.DotNet.Writer.MetadataFlags.PreserveTypeSpecRids | MetadataFlags.PreserveStandAloneSigRids | MetadataFlags.PreserveEventRids | MetadataFlags.KeepOldMaxStack;
					
					opts.Logger = DummyLogger.NoThrowInstance;
					
					opts.MetadataOptions.Flags |= MetadataFlags.KeepOldMaxStack;
					// This assembly has native code (eg. C++/CLI)
					moddef.NativeWrite(newfilename,opts);
					//textBox3.Text = "File saved on: "+newfilename;
				}
				

			}
			
			if (ExitPtr != IntPtr.Zero&&OldCode!=null&&OldCode.Length>0)
			{
				int lpNumberOfBytesWritten = 0 ;
				WriteProcessMemory(-1, ExitPtr, OldCode, 1, ref lpNumberOfBytesWritten);
			}
			
		}
		
		void Button3Click(object sender, System.EventArgs e)
		{
			Application.Exit();
		}
	}
}

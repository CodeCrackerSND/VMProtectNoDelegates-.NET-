/*
 * Created by SharpDevelop.
 * User: Bogdan
 * Date: 3/31/2015
 * Time: 7:07 PM
 * 
 * To change this template use Tools | Options | Coding | Edit Standard Headers.
 */
using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Collections.Generic;

namespace ClrTest.Reflection
{
	/// <summary>
	/// Fix tokens
	/// </summary>
	public class ILInfoGetTokenVisitor : ILInstructionVisitor
	{
		public ILInfoGetTokenVisitor(ModuleBuilder imodulebuilder)
		{
		modulebuilder = imodulebuilder;
		//gfileds = new Dictionary<string, FieldInfo>();
		}
		
		public static Dictionary<string,FieldInfo> gfileds;
		
		public byte[] code;
		ModuleBuilder modulebuilder;
		public override void VisitInlineMethodInstruction(InlineMethodInstruction inlineMethodInstruction) {
			int newtoken = 0;
			if (inlineMethodInstruction.Method is MethodInfo)
			newtoken = modulebuilder.GetMethodToken((MethodInfo)inlineMethodInstruction.Method).Token;
			else if (inlineMethodInstruction.Method is ConstructorInfo)
			newtoken = modulebuilder.GetConstructorToken((ConstructorInfo)inlineMethodInstruction.Method).Token;
			
            OverwriteInt32(newtoken,inlineMethodInstruction.Offset + inlineMethodInstruction.OpCode.Size);
            }

            public override void VisitInlineSigInstruction(InlineSigInstruction inlineSigInstruction) {
			int newtoken = modulebuilder.GetSignatureToken(inlineSigInstruction.Signature,inlineSigInstruction.Signature.Length).Token;
            OverwriteInt32(newtoken,inlineSigInstruction.Offset + inlineSigInstruction.OpCode.Size);
            }

            public override void VisitInlineFieldInstruction(InlineFieldInstruction inlineFieldInstruction) {
                //CLR BUG: 
                //OverwriteInt32(ilInfo.GetTokenFor(inlineFieldInstruction.Field.FieldHandle, inlineFieldInstruction.Field.DeclaringType.TypeHandle),
                //    inlineFieldInstruction.Offset + inlineFieldInstruction.OpCode.Size);

               // OverwriteInt32(ilInfo.GetTokenFor(inlineFieldInstruction.Field.FieldHandle),
               //     inlineFieldInstruction.Offset + inlineFieldInstruction.OpCode.Size);
               
               
			int newtoken = 0;
			if (inlineFieldInstruction.Field.DeclaringType==null)
			{	
			var moduleData  = modulebuilder.GetType().GetField("m_moduleData", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(modulebuilder);
			var globalTypeBuilder = (TypeBuilder) moduleData.GetType().GetField("m_globalTypeBuilder", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(moduleData);
			
			FieldInfo Nfield = null;
			if (globalTypeBuilder.IsCreated()&&gfileds.ContainsKey(inlineFieldInstruction.Field.Name))
			Nfield = gfileds[inlineFieldInstruction.Field.Name];
			
			if (Nfield==null)
			{
			Nfield = globalTypeBuilder.DefineField(inlineFieldInstruction.Field.Name, inlineFieldInstruction.Field.FieldType, inlineFieldInstruction.Field.Attributes);
			if (!globalTypeBuilder.IsCreated())
			modulebuilder.CreateGlobalFunctions();
			
			gfileds[inlineFieldInstruction.Field.Name] = Nfield;
			}
			
			newtoken = modulebuilder.GetFieldToken(Nfield).Token;
			}
			else
			newtoken = modulebuilder.GetFieldToken(inlineFieldInstruction.Field).Token;
			OverwriteInt32(newtoken,inlineFieldInstruction.Offset + inlineFieldInstruction.OpCode.Size);
            }

            public override void VisitInlineStringInstruction(InlineStringInstruction inlineStringInstruction) {
			int newtoken = modulebuilder.GetStringConstant(inlineStringInstruction.String).Token;
			OverwriteInt32(newtoken,inlineStringInstruction.Offset + inlineStringInstruction.OpCode.Size);
            }

            public override void VisitInlineTypeInstruction(InlineTypeInstruction inlineTypeInstruction) {
			int newtoken = modulebuilder.GetTypeToken(inlineTypeInstruction.Type).Token;
			OverwriteInt32(newtoken,inlineTypeInstruction.Offset + inlineTypeInstruction.OpCode.Size);
            }

            public override void VisitInlineTokInstruction(InlineTokInstruction inlineTokInstruction) {
                MemberInfo mi = inlineTokInstruction.Member;
                int token = 0;
                if (mi.MemberType == MemberTypes.TypeInfo || mi.MemberType == MemberTypes.NestedType) {
                    Type type = mi as Type;
                    token = modulebuilder.GetTypeToken(type).Token;
                } else if (mi.MemberType == MemberTypes.Method || mi.MemberType == MemberTypes.Constructor) {
                    MethodBase m = mi as MethodBase;
                    token = modulebuilder.GetMethodToken((MethodInfo)m).Token;
                } else if (mi.MemberType == MemberTypes.Field) {
                    FieldInfo f = mi as FieldInfo;
                    token = modulebuilder.GetFieldToken(f).Token;
                }

                OverwriteInt32(token,
                    inlineTokInstruction.Offset + inlineTokInstruction.OpCode.Size);
            }

            void OverwriteInt32(int value, int pos) {
                code[pos++] = (byte)value;
                code[pos++] = (byte)(value >> 8);
                code[pos++] = (byte)(value >> 16);
                code[pos++] = (byte)(value >> 24);
            }
		
	}
}

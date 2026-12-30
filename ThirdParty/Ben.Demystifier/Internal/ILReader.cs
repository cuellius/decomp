#nullable enable

using System;
using System.Buffers.Binary;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace Decomp.ThirdParty.Ben.Demystifier.Internal;

internal sealed class IlReader(byte[] cil)
{
    private static readonly (OpCode[] Single, OpCode[] Double) OpCodes = CreateOpCodes();
    
    private static OpCode[] SingleByteOpCode => OpCodes.Single;
    private static OpCode[] DoubleByteOpCode => OpCodes.Double;

    private static (OpCode[] Single, OpCode[] Double) CreateOpCodes()
    {
        var single = new OpCode[225];
        var doubleByte = new OpCode[31];

        foreach (var code in GetOpCodeFields().Select(t => (OpCode)t.GetValue(null)!)
                     .Where(code => code.OpCodeType != OpCodeType.Nternal))
        {
            if (code.Size == 1)
                single[code.Value] = code;
            else
                doubleByte[code.Value & 0xff] = code;
        }

        return (single, doubleByte);
    }

    private static FieldInfo[] GetOpCodeFields() => typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static);

    private int _ptr;
    
    public OpCode OpCode { get; private set; }
    public int MetadataToken { get; private set; }
    public MemberInfo? Operand { get; private set; }

    public bool Read(MethodBase methodInfo)
    {
        if (_ptr >= cil.Length) 
            return false;

        OpCode = ReadOpCode();
        Operand = ReadOperand(OpCode, methodInfo);
        return true;
    }

    private OpCode ReadOpCode()
    {
        var instruction = ReadByte();
        return instruction < 254 ? SingleByteOpCode[instruction] : DoubleByteOpCode[ReadByte()];
    }

    private MemberInfo? ReadOperand(OpCode code, MethodBase methodInfo)
    {
        MetadataToken = 0;
        int inlineLength;
        // ReSharper disable once SwitchStatementHandlesSomeKnownEnumValuesWithDefault
        switch (code.OperandType)
        {
            case OperandType.InlineMethod:
                MetadataToken = ReadInt();
                var methodArgs = methodInfo.GetType() != typeof(ConstructorInfo) &&
                                 !methodInfo.GetType().IsSubclassOf(typeof(ConstructorInfo))
                                ? methodInfo.GetGenericArguments() : null;

                var typeArgs = methodInfo.DeclaringType?.GetGenericArguments();

                try
                {
                    return methodInfo.Module.ResolveMember(MetadataToken, typeArgs, methodArgs);
                }
#pragma warning disable CA1031
                catch
#pragma warning restore CA1031
                {
                    // Can return System.ArgumentException : Token xxx is not a valid MemberInfo token in the scope of module xxx.dll
                    return null;
                }

            case OperandType.InlineNone:
                inlineLength = 0;
                break;

            case OperandType.ShortInlineBrTarget:
            case OperandType.ShortInlineVar:
            case OperandType.ShortInlineI:
                inlineLength = 1;
                break;

            case OperandType.InlineVar:
                inlineLength = 2;
                break;

            case OperandType.InlineBrTarget:
            case OperandType.InlineField:
            case OperandType.InlineI:
            case OperandType.InlineString:
            case OperandType.InlineSig:
            case OperandType.InlineSwitch:
            case OperandType.InlineTok:
            case OperandType.InlineType:
            case OperandType.ShortInlineR:
                inlineLength = 4;
                break;

            case OperandType.InlineI8:
            case OperandType.InlineR:
                inlineLength = 8;
                break;

            default:
                return null;
        }

        _ptr += inlineLength;
        return null;
    }

    private byte ReadByte() => cil[_ptr++];

    private int ReadInt()
    {
        var val = BinaryPrimitives.ReadInt32LittleEndian(cil.AsSpan(_ptr));
        _ptr += 4;
        return val;
    }
}
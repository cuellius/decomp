// Copyright (c) Ben A Adams. All rights reserved.
// Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.
// Copyright (c) .NET Foundation. All rights reserved.
// Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Decomp.ThirdParty.Ben.Demystifier.Enumerable;
using Decomp.ThirdParty.Ben.Demystifier.Internal;

namespace Decomp.ThirdParty.Ben.Demystifier;

public sealed partial class EnhancedStackTrace
{
    private static IList<EnhancedStackFrame> GetFrames(Exception? exception)
    {
        if (exception == null)
            return [];

        const bool needFileInfo = true;
        var stackTrace = new StackTrace(exception, needFileInfo);

        return GetFrames(stackTrace);
    }

    public static IList<EnhancedStackFrame> GetFrames(StackTrace stackTrace)
    {
        var frames = new List<EnhancedStackFrame>();
        var stackFrames = stackTrace.GetFrames();

        EnhancedStackFrame? lastFrame = null;
        for (var i = 0; i < stackFrames.Length; i++)
        {
            var frame = stackFrames[i];
            var method = frame.GetMethod();

            if (method is null)
                continue;

            // Always show last stackFrame
            if (!ShowInStackTrace(method) && i < stackFrames.Length - 1)
                continue;

            var fileName = frame.GetFileName();
            int row = frame.GetFileLineNumber(), column = frame.GetFileColumnNumber();

            var resolvedMethod = GetMethodDisplayString(method);
            if (lastFrame?.IsEquivalent(resolvedMethod, fileName, row, column) ?? false)
                lastFrame.IsRecursive = true;
            else
            {
                var stackFrame = new EnhancedStackFrame(frame, resolvedMethod, fileName, row, column);
                frames.Add(stackFrame);
                lastFrame = stackFrame;
            }
        }

        return frames;
    }

    public static ResolvedMethod GetMethodDisplayString(MethodBase originMethod)
    {
        var method = originMethod;
        var methodDisplayInfo = new ResolvedMethod
        {
            SubMethodBase = method
        };

        // Type name
        var type = method.DeclaringType;

        var subMethodName = method.Name;
        var methodName = method.Name;

        var isAsyncStateMachine = typeof(IAsyncStateMachine).IsAssignableFrom(type);
        if (isAsyncStateMachine || typeof(IEnumerator).IsAssignableFrom(type))
        {
            methodDisplayInfo.IsAsync = isAsyncStateMachine;

            // Convert StateMachine methods to correct overload +MoveNext()
            if (!TryResolveStateMachineMethod(ref method, out type))
            {
                methodDisplayInfo.SubMethodBase = null;
                subMethodName = null;
            }

            methodName = method.Name;
        }
        else if (IsFSharpAsync(method))
        {
            methodDisplayInfo.IsAsync = true;
            methodDisplayInfo.SubMethodBase = null;
            subMethodName = null;
            methodName = null;
        }

        // Method name
        methodDisplayInfo.MethodBase = method;
        methodDisplayInfo.Name = methodName;
        if (method.Name.Contains('<', StringComparison.Ordinal))
        {
            if (TryResolveGeneratedName(ref method, out type, out methodName, out subMethodName, out var kind, out var ordinal))
            {
                methodName = method.Name;
                methodDisplayInfo.MethodBase = method;
                methodDisplayInfo.Name = methodName;
                methodDisplayInfo.Ordinal = ordinal;
            }
            else
                methodDisplayInfo.MethodBase = null;

            methodDisplayInfo.IsLambda = kind == GeneratedNameKind.LambdaMethod;

            if (methodDisplayInfo.IsLambda && type != null)
            {
                if (methodName == ".cctor")
                {
                    if (type is { IsGenericTypeDefinition: true, IsConstructedGenericType: false })
                    {
                        // TODO: diagnose type's generic type arguments from frame's "this" or something
                    }
                    else
                    {
                        var fields = type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                        foreach (var field in fields)
                        {
                            var value = field.GetValue(field);
                            if (value is not Delegate { Target: not null } d) 
                                continue;

                            if (d.Method != originMethod ||
                                d.Target.ToString() != originMethod.DeclaringType?.ToString()) continue;

                            methodDisplayInfo.Name = field.Name;
                            methodDisplayInfo.IsLambda = false;
                            method = originMethod;
                            break;
                        }
                    }
                }
            }
        }

        if (subMethodName != methodName)
            methodDisplayInfo.SubMethod = subMethodName;

        // ResolveStateMachineMethod may have set declaringType to null
        if (type != null)
            methodDisplayInfo.DeclaringType = type;

        if (method is MethodInfo mi)
            methodDisplayInfo.ReturnParameter = GetParameter(mi.ReturnParameter);

        if (method.IsGenericMethod)
        {
            var genericArguments = method.GetGenericArguments();
            var genericArgumentsString = string.Join(", ", genericArguments
                .Select(arg =>
                    TypeNameHelper.GetTypeDisplayName(arg, fullName: false, includeGenericParameterNames: true)));
            methodDisplayInfo.GenericArguments += "<" + genericArgumentsString + ">";
            methodDisplayInfo.ResolvedGenericArguments = genericArguments;
        }

        // Method parameters
        var parameters = method.GetParameters();
        if (parameters.Length > 0)
        {
            var parameterList = new List<ResolvedParameter>(parameters.Length);
            parameterList.AddRange(parameters.Select(GetParameter));
            methodDisplayInfo.Parameters = parameterList;
        }

        if (methodDisplayInfo.SubMethodBase == methodDisplayInfo.MethodBase)
            methodDisplayInfo.SubMethodBase = null;
        else if (methodDisplayInfo.SubMethodBase != null)
        {
            parameters = methodDisplayInfo.SubMethodBase.GetParameters();
            if (parameters.Length <= 0) 
                return methodDisplayInfo;

            var parameterList = new List<ResolvedParameter>(parameters.Length);
            parameterList.AddRange(parameters.Select(GetParameter).Where(param => !(param.Name?.StartsWith('<') ?? true)));

            methodDisplayInfo.SubMethodParameters = parameterList;
        }

        return methodDisplayInfo;
    }

    private static bool IsFSharpAsync(MethodBase method) => 
        method is MethodInfo { ReturnType: { Namespace: "Microsoft.FSharp.Control", Name: "FSharpAsync`1" } };

    private static bool TryResolveGeneratedName(ref MethodBase method, out Type? type, out string methodName, out string? subMethodName, out GeneratedNameKind kind, out int? ordinal)
    {
        kind = GeneratedNameKind.None;
        type = method.DeclaringType;
        subMethodName = null;
        ordinal = null;
        methodName = method.Name;

        var generatedName = methodName;

        if (!TryParseGeneratedName(generatedName, out kind, out var openBracketOffset, out var closeBracketOffset))
            return false;

        methodName = generatedName.Substring(openBracketOffset + 1, closeBracketOffset - openBracketOffset - 1);

        // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault
        switch (kind)
        {
            case GeneratedNameKind.LocalFunction:
            {
                var localNameStart = generatedName.IndexOf((char)kind, closeBracketOffset + 1);
                if (localNameStart < 0) break;
                localNameStart += 3;

                if (localNameStart < generatedName.Length)
                {
                    var localNameEnd = generatedName.IndexOf('|', localNameStart);
                    if (localNameEnd > 0)
                        subMethodName = generatedName.Substring(localNameStart, localNameEnd - localNameStart);
                }
                break;
            }
            case GeneratedNameKind.LambdaMethod:
                subMethodName = "";
                break;
        }

        var dt = method.DeclaringType;
        if (dt == null)
            return false;

        var matchHint = GetMatchHint(kind, method);
        var matchName = methodName;

        var candidateMethods =
            dt.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance |
                          BindingFlags.DeclaredOnly).Where(m => m.Name == matchName);
        if (TryResolveSourceMethod(candidateMethods, kind, matchHint, ref method, ref type, out ordinal)) return true;

        var candidateConstructors =
            dt.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                               BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m.Name == matchName);
        if (TryResolveSourceMethod(candidateConstructors, kind, matchHint, ref method, ref type, out ordinal)) return true;

        const int maxResolveDepth = 10;
        for (var i = 0; i < maxResolveDepth; i++)
        {
            dt = dt.DeclaringType;
            if (dt == null)
                return false;

            candidateMethods =
                dt.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                              BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m.Name == matchName);
            if (TryResolveSourceMethod(candidateMethods, kind, matchHint, ref method, ref type, out ordinal)) return true;

            candidateConstructors =
                dt.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                                   BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m.Name == matchName);
            if (TryResolveSourceMethod(candidateConstructors, kind, matchHint, ref method, ref type, out ordinal)) return true;

            if (!string.Equals(methodName, ".cctor", StringComparison.Ordinal)) continue;
            candidateConstructors =
                dt.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                                   BindingFlags.DeclaredOnly).Where(m => m.Name == matchName);

            foreach (var cctor in candidateConstructors)
            {
                method = cctor;
                type = dt;
                return true;
            }
        }

        return false;
    }

    private static bool TryResolveSourceMethod(IEnumerable<MethodBase> candidateMethods, GeneratedNameKind kind, string? matchHint, ref MethodBase method, ref Type? type, out int? ordinal)
    {
        ordinal = null;
        if (!RuntimeFeature.IsDynamicCodeSupported)
            return false;

        foreach (var candidateMethod in candidateMethods)
        {
            if (candidateMethod.GetMethodBody() is not { } methodBody)
                continue;

            if (kind == GeneratedNameKind.LambdaMethod)
            {
                foreach (var v in ZeroAllocationEnumerableIList.Create(methodBody.LocalVariables))
                {
                    if (v.LocalType == type)
                        GetOrdinal(method, ref ordinal);
                    method = candidateMethod;
                    type = method.DeclaringType;
                    return true;
                }
            }

            try
            {
                var rawIl = methodBody.GetILAsByteArray();
                if (rawIl is null)
                    continue;

                var reader = new IlReader(rawIl);
                while (reader.Read(candidateMethod))
                {
                    if (reader.Operand is not MethodBase mb) 
                        continue;

                    if (method != mb && (matchHint == null || !method.Name.Contains(matchHint, StringComparison.Ordinal))) 
                        continue;

                    if (kind == GeneratedNameKind.LambdaMethod)
                        GetOrdinal(method, ref ordinal);

                    method = candidateMethod;
                    type = method.DeclaringType;
                    return true;
                }
            }
#pragma warning disable CA1031
            catch
#pragma warning restore CA1031
            {
                // https://github.com/benaadams/Ben.Demystifier/issues/32
                // Skip methods where il can't be interpreted
            }
        }

        return false;
    }

    private static void GetOrdinal(MethodBase method, ref int? ordinal)
    {
        var lambdaStart = method.Name.IndexOf((char)GeneratedNameKind.LambdaMethod + "__", StringComparison.Ordinal) + 3;
        if (lambdaStart <= 3) 
            return;

        var secondStart = method.Name.IndexOf('_', lambdaStart) + 1;
        lambdaStart = secondStart > 0 ? secondStart : lambdaStart;

        if (!int.TryParse(method.Name[lambdaStart..], out var foundOrdinal))
        {
            ordinal = null;
            return;
        }

        ordinal = foundOrdinal;
        var methods = method.DeclaringType?.GetMethods(BindingFlags.Public | BindingFlags.NonPublic |
                                                       BindingFlags.Static | BindingFlags.Instance |
                                                       BindingFlags.DeclaredOnly);

        var count = 0;
        if (methods != null)
        {
            var startName = method.Name.AsSpan(0, lambdaStart);
            foreach (var m in methods)
            {
                if (m.Name.Length <= lambdaStart || !m.Name.AsSpan().StartsWith(startName, StringComparison.Ordinal)) 
                    continue;

                count++;
                if (count > 1)
                    break;
            }
        }

        if (count <= 1)
            ordinal = null;
    }

    private static string? GetMatchHint(GeneratedNameKind kind, MethodBase method)
    {
        if (kind != GeneratedNameKind.LocalFunction)
            return null;

        var methodName = method.Name;
        var start = methodName.IndexOf('|', StringComparison.Ordinal);
        if (start < 1) return null;
        var end = methodName.IndexOf('_', start) + 1;
        return end <= start ? null : methodName.Substring(start, end - start);

    }

    // Parse the generated name. Returns true for names of the form
    // [CS$]<[middle]>c[__[suffix]] where [CS$] is included for certain
    // generated names, where [middle] and [__[suffix]] are optional,
    // and where c is a single character in [1-9a-z]
    // (csharp\LanguageAnalysis\LIB\SpecialName.cpp).
    internal static bool TryParseGeneratedName(string name, out GeneratedNameKind kind, out int openBracketOffset, out int closeBracketOffset)
    {
        openBracketOffset = name.StartsWith("CS$<", StringComparison.Ordinal) ? 3 : name.StartsWith('<') ? 0 : -1;

        if (openBracketOffset >= 0)
        {
            closeBracketOffset = IndexOfBalancedParenthesis(name, openBracketOffset, '>');
            if (closeBracketOffset >= 0 && closeBracketOffset + 1 < name.Length)
            {
                int c = name[closeBracketOffset + 1];
                if (c is >= '1' and <= '9' or >= 'a' and <= 'z') // Note '0' is not special.
                {
                    kind = (GeneratedNameKind)c;
                    return true;
                }
            }
        }

        kind = GeneratedNameKind.None;
        openBracketOffset = -1;
        closeBracketOffset = -1;
        return false;
    }

    private static int IndexOfBalancedParenthesis(string str, int openingOffset, char closing)
    {
        var opening = str[openingOffset];

        var depth = 1;
        for (var i = openingOffset + 1; i < str.Length; i++)
        {
            var c = str[i];
            if (c == opening)
                depth++;
            else if (c == closing)
            {
                depth--;
                if (depth == 0)
                    return i;
            }
        }

        return -1;
    }

    private static string GetPrefix(ParameterInfo parameter) =>
        Attribute.IsDefined(parameter, typeof(ParamArrayAttribute), false) ? "params" :
        parameter.IsOut ? "out" :
        parameter.IsIn ? "in" :
        parameter.ParameterType.IsByRef ? "ref" : string.Empty;

    private static ResolvedParameter GetParameter(ParameterInfo parameter)
    {
        var prefix = GetPrefix(parameter);
        var parameterType = parameter.ParameterType;

        if (parameterType.IsGenericType)
        {
            var customAttribs = parameter.GetCustomAttributes(inherit: false);
            var tupleNameAttribute = customAttribs.OfType<TupleElementNamesAttribute>().FirstOrDefault();
            var tupleNames = tupleNameAttribute?.TransformNames;

            if (tupleNames?.Count > 0)
                return GetValueTupleParameter(tupleNames, prefix, parameter.Name, parameterType);
        }

        if (parameterType.IsByRef && parameterType.GetElementType() is {} elementType)
            parameterType = elementType;

        return new ResolvedParameter(parameterType)
        {
            Prefix = prefix,
            Name = parameter.Name,
            IsDynamicType = parameter.IsDefined(typeof(DynamicAttribute), false)
        };
    }

    private static ValueTupleResolvedParameter GetValueTupleParameter(IList<string?> tupleNames, string prefix,
        string? name, Type parameterType) =>
        new(parameterType, tupleNames)
        {
            Prefix = prefix,
            Name = name
        };

    /*private static string GetValueTupleParameterName(IList<string> tupleNames, Type parameterType)
    {
        var sb = new StringBuilder();
        sb.Append('(');
        var args = parameterType.GetGenericArguments();
        for (var i = 0; i < args.Length; i++)
        {
            if (i > 0)
                sb.Append(", ");

            sb.Append(TypeNameHelper.GetTypeDisplayName(args[i], fullName: false, includeGenericParameterNames: true));

            if (i >= tupleNames.Count)
                continue;

            var argName = tupleNames[i];
            //if (argName == null)
            //    continue;

            sb.Append(' ');
            sb.Append(argName);
        }

        sb.Append(')');
        return sb.ToString();
    }*/

    private static bool ShowInStackTrace(MethodBase method)
    {
        // ReSharper disable once BitwiseOperatorOnEnumWithoutFlags
        if ((method.MethodImplementationFlags & MethodImplAttributes.AggressiveInlining) != 0)
            return false;
        if (method.IsDefined(typeof(StackTraceHiddenAttribute), inherit: false))
            return false;

        var type = method.DeclaringType;
        if (type is null)
            return true;
        if (type.IsDefined(typeof(StackTraceHiddenAttribute), inherit: false))
            return false;

        if (type == typeof(Task<>) && method.Name == "InnerInvoke")
            return false;
        if (type == typeof(ValueTask<>) && method.Name == "get_Result")
            return false;
        if (method.Name.StartsWith("System.Threading.Tasks.Sources.IValueTaskSource", StringComparison.Ordinal) && method.Name.EndsWith(".GetResult", StringComparison.Ordinal))
            return false;
        if (method is { Name: "GetResult", DeclaringType.FullName: "System.Threading.Tasks.Sources.ManualResetValueTaskSourceCore`1" })
            return false;
        if (type == typeof(Task) || type.DeclaringType == typeof(Task))
        {
            if (method.Name.Contains(".cctor", StringComparison.Ordinal))
                return false;

            switch (method.Name)
            {
                case "ExecuteWithThreadLocal":
                case "Execute":
                case "ExecutionContextCallback":
                case "ExecuteEntry":
                case "InnerInvoke":
                case "ExecuteEntryUnsafe":
                case "ExecuteFromThreadPool":
                    return false;
            }
        }
        if (type == typeof(ExecutionContext))
        {
            if (method.Name.Contains(".cctor", StringComparison.Ordinal))
                return false;

            switch (method.Name)
            {
                case "RunInternal":
                case "Run":
                case "RunFromThreadPoolDispatchLoop":
                    return false;
            }
        }

        switch (type.Namespace)
        {
            case "Microsoft.FSharp.Control":
                switch (type.Name)
                {
                    case "AsyncPrimitives":
                    case "Trampoline":
                        return false;
                    case var typeName when type.IsGenericType:
                    {
                        if (typeName == "AsyncResult`1") return false;
                        break;
                    }
                }

                break;
            case "Ply" when type.DeclaringType?.Name == "TplPrimitives":
                return false;
        }

        // Fallbacks for runtime pre-StackTraceHiddenAttribute
        if (type == typeof(ExceptionDispatchInfo) && method.Name == "Throw")
            return false;

        if (type == typeof(TaskAwaiter) ||
            type == typeof(TaskAwaiter<>) ||
            type == typeof(ValueTaskAwaiter) ||
            type == typeof(ValueTaskAwaiter<>) ||
            type == typeof(ConfiguredValueTaskAwaitable.ConfiguredValueTaskAwaiter) ||
            type == typeof(ConfiguredValueTaskAwaitable<>.ConfiguredValueTaskAwaiter) ||
            type == typeof(ConfiguredTaskAwaitable.ConfiguredTaskAwaiter) ||
            type == typeof(ConfiguredTaskAwaitable<>.ConfiguredTaskAwaiter))
        {
            switch (method.Name)
            {
                case "HandleNonSuccessAndDebuggerNotification":
                case "ThrowForNonSuccess":
                case "ValidateEnd":
                case "GetResult":
                    return false;
            }
        }
        else if (type.FullName == "System.ThrowHelper")
            return false;

        return true;
    }

    // https://github.com/dotnet/runtime/blob/c985bdcec2a9190e733bcada413a193d5ff60c0d/src/libraries/System.Private.CoreLib/src/System/Diagnostics/StackTrace.cs#L375-L430
    private static bool TryResolveStateMachineMethod(ref MethodBase method, out Type declaringType)
    {
        if (method.DeclaringType is null)
        {
            declaringType = null!;
            return false;
        }
        declaringType = method.DeclaringType;

        var parentType = declaringType.DeclaringType;
        if (parentType is null)
            return false;

        var methods = GetDeclaredMethods(parentType);

        foreach (var candidateMethod in methods)
        {
            var attributes = candidateMethod.GetCustomAttributes<StateMachineAttribute>(inherit: false);
            bool foundAttribute = false, foundIteratorAttribute = false;

            foreach (var asma in attributes)
            {
                if (asma.StateMachineType != declaringType)
                    continue;

                foundAttribute = true;
                foundIteratorAttribute |= asma is IteratorStateMachineAttribute or AsyncIteratorStateMachineAttribute;
            }

            if (!foundAttribute) continue;
            // If this is an iterator (sync or async), mark the iterator as changed, so it gets the + annotation
            // of the original method. Non-iterator async state machines resolve directly to their builder methods
            // so aren't marked as changed.
            method = candidateMethod;
            declaringType = candidateMethod.DeclaringType!;
            return foundIteratorAttribute;
        }

        return false;

        [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2070:UnrecognizedReflectionPattern",
            Justification = "Using Reflection to find the state machine's corresponding method is safe because the corresponding method is the only " +
                            "caller of the state machine. If the state machine is present, the corresponding method will be, too.")]
        static MethodInfo[] GetDeclaredMethods(Type type) =>
            type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance |
                            BindingFlags.DeclaredOnly);
    }

    // ReSharper disable UnusedMember.Global
    internal enum GeneratedNameKind
    {
        None = 0,

        // Used by EE:
        ThisProxyField = '4',
        HoistedLocalField = '5',
        DisplayClassLocalOrField = '8',
        LambdaMethod = 'b',
        LambdaDisplayClass = 'c',
        StateMachineType = 'd',
        LocalFunction = 'g', // note collision with Deprecated_InitializerLocal, however this one is only used for method names

        // Used by EnC:
        AwaiterField = 'u',
        HoistedSynthesizedLocalField = 's',

        // Currently not parsed:
        StateMachineStateField = '1',
        IteratorCurrentBackingField = '2',
        StateMachineParameterProxyField = '3',
        ReusableHoistedLocalField = '7',
        LambdaCacheField = '9',
        FixedBufferField = 'e',
        AnonymousType = 'f',
        TransparentIdentifier = 'h',
        AnonymousTypeField = 'i',
        AutoPropertyBackingField = 'k',
        IteratorCurrentThreadIdField = 'l',
        IteratorFinallyMethod = 'm',
        BaseMethodWrapper = 'n',
        AsyncBuilderField = 't',
        DynamicCallSiteContainerType = 'o',
        DynamicCallSiteField = 'p'
    }
    // ReSharper restore UnusedMember.Global
}
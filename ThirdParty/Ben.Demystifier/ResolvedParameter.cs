// Copyright (c) Ben A Adams. All rights reserved.
// Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

#nullable enable

using System;
using System.Text;

namespace Decomp.ThirdParty.Ben.Demystifier;

public class ResolvedParameter(Type resolvedType)
{
    public string? Name { get; set; }
    public Type ResolvedType { get; set; } = resolvedType;
    public string? Prefix { get; set; }
    public bool IsDynamicType { get; set; }

    public override string ToString() => Append(new StringBuilder()).ToString();

    public StringBuilder Append(StringBuilder sb)
    {
        if (ResolvedType.FullName == "Microsoft.FSharp.Core.Unit" && ResolvedType.Assembly.GetName().Name == "FSharp.Core")
            return sb;
            
        if (!string.IsNullOrEmpty(Prefix))
            sb.Append(Prefix).Append(' ');

        if (IsDynamicType)
            sb.Append("dynamic");
        else
            AppendTypeName(sb);

        if (!string.IsNullOrEmpty(Name))
            sb.Append(' ').Append(Name);

        return sb;
    }

    protected virtual void AppendTypeName(StringBuilder sb) => 
        sb.AppendTypeDisplayName(ResolvedType, fullName: false, includeGenericParameterNames: true);
}
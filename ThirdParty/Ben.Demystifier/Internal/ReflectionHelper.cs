// Copyright (c) Ben A Adams. All rights reserved.
// Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

#nullable enable

using System;

namespace Decomp.ThirdParty.Ben.Demystifier.Internal;

/// <summary>
/// A helper class that contains utilities methods for dealing with reflection.
/// </summary>
public static class ReflectionHelper
{
    /// <summary>
    /// Returns true if the <paramref name="type"/> is a value tuple type.
    /// </summary>
    public static bool IsValueTuple(this Type type)
    {
        if (!type.IsGenericType)
            return false;

        var x = type.GetGenericTypeDefinition();
        return x == typeof(ValueTuple<>) ||
               x == typeof(ValueTuple<,>) ||
               x == typeof(ValueTuple<,,>) ||
               x == typeof(ValueTuple<,,,>) ||
               x == typeof(ValueTuple<,,,,>) ||
               x == typeof(ValueTuple<,,,,,>) ||
               x == typeof(ValueTuple<,,,,,,>) ||
               x == typeof(ValueTuple<,,,,,,,>);
    }
}
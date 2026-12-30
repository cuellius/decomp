// Copyright (c) Ben A Adams. All rights reserved.
// Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections;
using System.Collections.Generic;

namespace Decomp.ThirdParty.Ben.Demystifier.Enumerable;

public static class ZeroAllocationEnumerableIList
{
    public static ZeroAllocationEnumerableIList<T> Create<T>(IList<T> list) => new(list);
}

public readonly record struct ZeroAllocationEnumerableIList<T>(IList<T> List) : IZeroAllocationEnumerableIList<T>, IList<T>
{
#pragma warning disable CA2211
#pragma warning disable CA1805
    public static ZeroAllocationEnumerableIList<T> Empty = default;
#pragma warning restore CA1805
#pragma warning restore CA2211

#pragma warning disable CA2225
#pragma warning disable CA1002
    public static implicit operator ZeroAllocationEnumerableIList<T>(List<T> list) => new(list);
#pragma warning restore CA1002
    public static implicit operator ZeroAllocationEnumerableIList<T>(T[] array) => new(array);
#pragma warning restore CA2225

    /// <inheritdoc />
    public T this[int index] { get => List[index]; set => List[index] = value; }
    /// <inheritdoc />
    public int Count => List.Count;
    /// <inheritdoc />
    public bool IsReadOnly => List.IsReadOnly;
    /// <inheritdoc />
    public void Add(T item) => List.Add(item);
    /// <inheritdoc />
    public void Clear() => List.Clear();
    /// <inheritdoc />
    public bool Contains(T item) => List.Contains(item);
    /// <inheritdoc />
    public void CopyTo(T[] array, int arrayIndex) => List.CopyTo(array, arrayIndex);
    /// <inheritdoc />
    public int IndexOf(T item) => List.IndexOf(item);
    /// <inheritdoc />
    public void Insert(int index, T item) => List.Insert(index, item);
    /// <inheritdoc />
    public bool Remove(T item) => List.Remove(item);
    /// <inheritdoc />
    public void RemoveAt(int index) => List.RemoveAt(index);

    public ZeroAllocationEnumeratorIList<T> GetEnumerator() => new(List);
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
}
// Copyright (c) Ben A Adams. All rights reserved.
// Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections;
using System.Collections.Generic;

namespace Decomp.ThirdParty.Ben.Demystifier.Enumerable;

public struct ZeroAllocationEnumeratorIList<T>(IList<T> list) : IEnumerator<T>
{
    private int _index = -1;
    public T Current => list[_index];
    public bool MoveNext() => ++_index < (list?.Count ?? 0);
    public void Dispose() { }
    object IEnumerator.Current => Current;
    public void Reset() => _index = -1;
}
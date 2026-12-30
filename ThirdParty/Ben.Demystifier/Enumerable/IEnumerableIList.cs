// Copyright (c) Ben A Adams. All rights reserved.
// Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;

namespace Decomp.ThirdParty.Ben.Demystifier.Enumerable;

internal interface IZeroAllocationEnumerableIList<T> : IEnumerable<T>
{
    new ZeroAllocationEnumeratorIList<T> GetEnumerator();
}
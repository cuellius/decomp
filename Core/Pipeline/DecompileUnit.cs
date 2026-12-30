#nullable enable

using System;
using System.Collections.Generic;

namespace Decomp.Core.Pipeline;

public sealed record DecompileUnit(
    string Name,
    Action Execute,
    IReadOnlyList<string>? After = null,
    Action? InitOnly = null,
    bool LogTime = true,
    Func<bool>? Condition = null,
    string? NameToLog = null);


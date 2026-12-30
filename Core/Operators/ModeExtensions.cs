using System;
using System.Collections.Generic;
using System.Linq;

namespace Decomp.Core.Operators;

public static class ModeExtensions
{
    public static IEnumerable<Operator> GetOperators(this Mode mode) => mode switch
    {
        Mode.Caribbean => GetOperators(new CaribbeanVersion()),
        Mode.WarbandScriptEnhancer450 => GetOperators(new Warband1171Version(), new WarbandScriptEnhancer450Version()),
        Mode.WarbandScriptEnhancer320 => GetOperators(new Warband1153Version(), new WarbandScriptEnhancer320Version()),
        Mode.Vanilla => GetOperators(new VanillaVersion()),
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null)
    };

    private static IEnumerable<Operator> GetOperators(params IGameVersion[] versions) =>
        versions.SelectMany(v => v.GetOperators());
}

using System.Collections.Generic;

namespace Decomp.Core.Operators;

public interface IGameVersion
{
    IEnumerable<Operator> GetOperators();
}

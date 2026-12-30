using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Decomp.Core.Pipeline;

public static class UnitExecutor
{
    public static async Task RunAllAsync(DecompilationContext ctx, IReadOnlyList<DecompileUnit> units, 
        Action<string> log = null, Action<string> setStatus = null, CancellationToken ct = default)
    {
        var activeUnits = units.Where(u => u.Condition?.Invoke() ?? true).ToArray();
        var tasks = new Dictionary<string, Task>(activeUnits.Length, StringComparer.OrdinalIgnoreCase);
        var completions = new Dictionary<string, TaskCompletionSource>(activeUnits.Length, StringComparer.OrdinalIgnoreCase);

        foreach (var unit in activeUnits)
            completions[unit.Name] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        foreach (var unit in activeUnits)
        {
            var u = unit;
            var tcs = completions[u.Name];

            tasks[u.Name] = Task.Run(async () =>
            {
                try
                {
                    if (u.After is { Count: > 0 })
                    {
                        var deps = u.After.Where(completions.ContainsKey).Select(dep => completions[dep].Task).ToArray();

                        if (deps.Length > 0)
                            await Task.WhenAll(deps).ConfigureAwait(false);
                    }

                    ct.ThrowIfCancellationRequested();

                    var sw = u.LogTime ? Stopwatch.StartNew() : null;
                    u.Execute();
                    if (sw is not null)
                        log?.Invoke($"[{u.NameToLog ?? u.Name}] done in {sw.ElapsedMilliseconds} ms\n");

                    tcs.TrySetResult();
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                    throw;
                }
            }, ct);
        }

        try
        {
            await Task.WhenAll(tasks.Values).ConfigureAwait(false);
        }
        finally
        {
            foreach (var tcs in completions.Values)
                _ = tcs.Task.Exception;
        }
    }

    public static async Task RunSingleAsync(
        DecompilationContext ctx,
        IReadOnlyList<DecompileUnit> units,
        string targetUnitName,
        Action<string> log = null,
        Action<string> setStatus = null,
        CancellationToken ct = default)
    {
        var byName = units.ToDictionary(u => u.Name, StringComparer.OrdinalIgnoreCase);
        if (!byName.TryGetValue(targetUnitName, out var target))
            throw new FileNotFoundException($"Unit not found: {targetUnitName}", targetUnitName);

        var required = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        CollectDeps(target);

        var subPlan = units
            .Where(u => required.Contains(u.Name) && (u.Condition?.Invoke() ?? true))
            .Select(u => string.Equals(u.Name, target.Name, StringComparison.OrdinalIgnoreCase)
                ? u
                : u with { Execute = u.InitOnly ?? u.Execute, LogTime = false })
            .ToArray();

        await RunAllAsync(ctx, subPlan, log, setStatus, ct).ConfigureAwait(false);

        return;

        void CollectDeps(DecompileUnit unit)
        {
            if (!required.Add(unit.Name))
                return;

            if (unit.After is null)
                return;

            foreach (var depName in unit.After)
            {
                if (byName.TryGetValue(depName, out var depUnit) && (depUnit.Condition?.Invoke() ?? true))
                    CollectDeps(depUnit);
            }
        }
    }
}
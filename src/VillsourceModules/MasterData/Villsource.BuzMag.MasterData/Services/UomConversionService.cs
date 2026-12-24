using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.MasterData.Contracts.Dtos.UnitsOfMeasure;
using Villsource.BuzMag.MasterData.Contracts.Services;
using Villsource.BuzMag.MasterData.Data;

namespace Villsource.BuzMag.MasterData.Services;

public sealed class UomConversionService(MasterDataDbContext dbContext) : IUomConversionService
{
    private const int MaxConversionHops = 4;

    public async ValueTask<UomConversionResultDto> ConvertAsync(
        decimal quantity,
        string fromUomCode,
        string toUomCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fromUomCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(toUomCode);

        string from = fromUomCode.Trim().ToUpperInvariant();
        string to = toUomCode.Trim().ToUpperInvariant();

        var uoms = await dbContext.UnitsOfMeasure
            .AsNoTracking()
            .Where(u => u.Code == from || u.Code == to)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var fromUom = uoms.FirstOrDefault(u => u.Code == from)
            ?? throw new NotFoundException($"Unit of measure '{from}' was not found.");
        var toUom = uoms.FirstOrDefault(u => u.Code == to)
            ?? throw new NotFoundException($"Unit of measure '{to}' was not found.");

        if (!fromUom.IsActive)
        {
            throw new InvalidOperationException($"Unit of measure '{from}' is inactive.");
        }

        if (!toUom.IsActive)
        {
            throw new InvalidOperationException($"Unit of measure '{to}' is inactive.");
        }

        if (fromUom.Id == toUom.Id)
        {
            return new UomConversionResultDto(from, to, quantity, toUom.RoundQuantity(quantity), 1m, $"{from}");
        }

        // Load only active conversion edges between active units (lightweight SQL projection)
        var edges = await dbContext.UomConversions
            .AsNoTracking()
            .Where(c => c.IsActive && c.FromUom!.IsActive && c.ToUom!.IsActive)
            .Select(c => new ConversionEdge(c.FromUomId, c.FromUom!.Code, c.ToUomId, c.ToUom!.Code, c.Factor, c.AllowInverse))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var direct = edges.FirstOrDefault(c => c.FromUomId == fromUom.Id && c.ToUomId == toUom.Id);
        if (direct is not null)
        {
            return new UomConversionResultDto(from, to, quantity, toUom.RoundQuantity(quantity * direct.Factor), direct.Factor, $"{from} -> {to}");
        }

        var inverse = edges.FirstOrDefault(c => c.FromUomId == toUom.Id && c.ToUomId == fromUom.Id && c.AllowInverse);
        if (inverse is not null)
        {
            decimal factor = 1m / inverse.Factor;
            return new UomConversionResultDto(from, to, quantity, toUom.RoundQuantity(quantity * factor), factor, $"{from} -> {to} (inverse)");
        }

        // Bounded cycle-safe BFS up to MaxConversionHops (e.g. TON -> KG -> G -> MG)
        var graph = BuildGraph(edges);
        var queue = new Queue<(Guid NodeId, decimal Factor, List<string> Path)>();
        var visited = new HashSet<Guid> { fromUom.Id };
        queue.Enqueue((fromUom.Id, 1m, [from]));

        while (queue.Count > 0)
        {
            var (currentId, currentFactor, currentPath) = queue.Dequeue();
            if (currentPath.Count - 1 >= MaxConversionHops)
            {
                continue;
            }

            if (!graph.TryGetValue(currentId, out var neighbors))
            {
                continue;
            }

            foreach (var (targetId, targetCode, edgeFactor) in neighbors)
            {
                if (!visited.Add(targetId))
                {
                    continue;
                }

                decimal combinedFactor = currentFactor * edgeFactor;
                var nextPath = new List<string>(currentPath.Count + 1);
                nextPath.AddRange(currentPath);
                nextPath.Add(targetCode);

                if (targetId == toUom.Id)
                {
                    return new UomConversionResultDto(
                        from,
                        to,
                        quantity,
                        toUom.RoundQuantity(quantity * combinedFactor),
                        combinedFactor,
                        string.Join(" -> ", nextPath));
                }

                queue.Enqueue((targetId, combinedFactor, nextPath));
            }
        }

        throw new NotFoundException($"No active conversion path found from '{from}' to '{to}'.");
    }

    private static Dictionary<Guid, List<(Guid TargetId, string TargetCode, decimal Factor)>> BuildGraph(
        List<ConversionEdge> edges)
    {
        var graph = new Dictionary<Guid, List<(Guid, string, decimal)>>();
        foreach (var e in edges)
        {
            if (!graph.TryGetValue(e.FromUomId, out var fromList))
            {
                fromList = [];
                graph[e.FromUomId] = fromList;
            }

            fromList.Add((e.ToUomId, e.ToUomCode, e.Factor));

            if (e.AllowInverse)
            {
                if (!graph.TryGetValue(e.ToUomId, out var toList))
                {
                    toList = [];
                    graph[e.ToUomId] = toList;
                }

                toList.Add((e.FromUomId, e.FromUomCode, 1m / e.Factor));
            }
        }

        return graph;
    }

    private sealed record ConversionEdge(
        Guid FromUomId,
        string FromUomCode,
        Guid ToUomId,
        string ToUomCode,
        decimal Factor,
        bool AllowInverse);
}

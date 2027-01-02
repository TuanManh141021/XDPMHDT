using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OISM.Application.Common.Interfaces;

namespace OISM.Infrastructure.Persistence;

/// <summary>
/// Temporary adapter for BE-04 prior to BE-05 merge.
/// Once BE-05 merges into develop, replace the implementation body with IInventoryBalanceRepository.EnsureExistsAsync.
/// </summary>
public sealed class InventoryBalanceInitializer(
    AppDbContext dbContext,
    ILogger<InventoryBalanceInitializer> logger) : IInventoryBalanceInitializer
{
    private const int BatchSize = 500;

    public async Task EnsureZeroBalancesAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> branchIds,
        IReadOnlyCollection<Guid> skuIds,
        CancellationToken cancellationToken = default)
    {
        if (branchIds.Count == 0 || skuIds.Count == 0)
            return;

        // Avoid breaking BE-04 API tests while BE-05 migration has not been merged yet.
        var tableExists = await dbContext.Database
            .SqlQueryRaw<bool>("SELECT to_regclass('\"InventoryBalances\"') IS NOT NULL AS \"Value\"")
            .SingleAsync(cancellationToken);

        if (!tableExists)
        {
            logger.LogWarning(
                "Table InventoryBalances does not exist yet (pending BE-05 merge). Skipped zero-balance initialization for TenantId={TenantId}.",
                tenantId);
            return;
        }

        // Canonical ascending order (BranchId, SkuId) matches OISM_Docs_v1 lock ordering rule to prevent deadlocks.
        var orderedBranches = branchIds.Distinct().OrderBy(id => id).ToList();
        var orderedSkus = skuIds.Distinct().OrderBy(id => id).ToList();

        var pairs = new List<(Guid BranchId, Guid SkuId)>(orderedBranches.Count * orderedSkus.Count);
        foreach (var branchId in orderedBranches)
        {
            foreach (var skuId in orderedSkus)
            {
                pairs.Add((branchId, skuId));
            }
        }

        foreach (var chunk in pairs.Chunk(BatchSize))
        {
            var placeholders = new List<string>(chunk.Length);
            var parameters = new List<object>(chunk.Length * 3);

            for (var i = 0; i < chunk.Length; i++)
            {
                var baseIdx = i * 3;
                placeholders.Add($"({{{baseIdx}}}, {{{baseIdx + 1}}}, {{{baseIdx + 2}}}, 0, 0)");
                parameters.Add(tenantId);
                parameters.Add(chunk[i].BranchId);
                parameters.Add(chunk[i].SkuId);
            }

            var sql =
                "INSERT INTO \"InventoryBalances\" (\"TenantId\", \"BranchId\", \"SkuId\", \"OnHand\", \"Reserved\") VALUES "
                + string.Join(", ", placeholders)
                + " ON CONFLICT (\"TenantId\", \"BranchId\", \"SkuId\") DO NOTHING";

            await dbContext.Database.ExecuteSqlRawAsync(sql, parameters, cancellationToken);
        }
    }
}
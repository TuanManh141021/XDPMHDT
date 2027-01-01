using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;
using OISM.Application.Inventory.Interfaces;
using OISM.Domain.Inventory;

namespace OISM.Infrastructure.Persistence.Repositories;

public sealed class InventoryBalanceRepository : IInventoryBalanceRepository
{
    private readonly AppDbContext _dbContext;
    private readonly ITenantProvider _tenantProvider;

    public InventoryBalanceRepository(
        AppDbContext dbContext,
        ITenantProvider tenantProvider)
    {
        _dbContext = dbContext;
        _tenantProvider = tenantProvider;
    }

    public async Task EnsureExistsAsync(
        Guid branchId,
        Guid skuId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        await _dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "InventoryBalances"
                ("TenantId", "BranchId", "SkuId", "OnHand", "Reserved", "Version", "UpdatedAt")
            VALUES
                ({tenantId}, {branchId}, {skuId}, 0, 0, 1, NOW())
            ON CONFLICT ("TenantId", "BranchId", "SkuId") DO NOTHING
            """, cancellationToken);
    }

    public async Task<InventoryBalance?> GetForUpdateAsync(
        Guid branchId,
        Guid skuId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        // Reviewed IgnoreQueryFilters(): avoids EF Core wrapping SELECT ... FOR UPDATE inside a subquery.
        // Tenant isolation is strictly enforced via explicit WHERE "TenantId" = {tenantId} from ITenantProvider.
        var rows = await _dbContext.InventoryBalances
            
            .FromSqlInterpolated($"""
                SELECT "TenantId", "BranchId", "SkuId", "OnHand", "Reserved", "Version", "UpdatedAt"
                FROM "InventoryBalances"
                WHERE "TenantId" = {tenantId}
                  AND "BranchId" = {branchId}
                  AND "SkuId" = {skuId}
                FOR UPDATE
                """)
            .IgnoreQueryFilters().AsTracking()
            .ToListAsync(cancellationToken);

        return rows.SingleOrDefault();
    }

    public async Task<IReadOnlyDictionary<(Guid BranchId, Guid SkuId), InventoryBalance>> GetBatchForUpdateAsync(
        IEnumerable<(Guid BranchId, Guid SkuId)> keys,
        CancellationToken cancellationToken = default)
    {
        // Deterministic ascending lock ordering on (BranchId, SkuId) prevents deadlocks (OISM-12).
        var orderedKeys = keys
            .Distinct()
            .OrderBy(k => k.BranchId)
            .ThenBy(k => k.SkuId)
            .ToList();

        var result = new Dictionary<(Guid BranchId, Guid SkuId), InventoryBalance>(orderedKeys.Count);

        foreach (var (branchId, skuId) in orderedKeys)
        {
            await EnsureExistsAsync(branchId, skuId, cancellationToken);
            var balance = await GetForUpdateAsync(branchId, skuId, cancellationToken)
                ?? throw new InvalidOperationException(
                    $"InventoryBalance could not be locked for BranchId={branchId}, SkuId={skuId}.");

            result[(branchId, skuId)] = balance;
        }

        return result;
    }

    public Task<InventoryBalance?> GetAsync(
        Guid branchId,
        Guid skuId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        return _dbContext.InventoryBalances
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.TenantId == tenantId && x.BranchId == branchId && x.SkuId == skuId,
                cancellationToken);
    }

    private Guid RequireTenantId()
    {
        if (!_tenantProvider.HasTenant || _tenantProvider.TenantId == Guid.Empty)
            throw new UnauthorizedAccessException("Tenant context is required for InventoryBalance operations.");

        return _tenantProvider.TenantId;
    }
}
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OISM.Application.Inventory.DTOs;
using OISM.Domain.Inventory;
using OISM.Domain.Tenants;
using OISM.Infrastructure.MultiTenancy;
using OISM.Infrastructure.Persistence;
using OISM.Infrastructure.Persistence.Interceptors;
using OISM.Infrastructure.Persistence.Repositories;
using Testcontainers.PostgreSql;

namespace OISM.IntegrationTests.Inventory;

public sealed class InventoryLedgerAndBalanceTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("oism_test")
        .WithUsername("oism_test")
        .WithPassword("oism_test_pass")
        .Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        await using var ctx = CreateContext(new TenantProvider());
        await ctx.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    private AppDbContext CreateContext(TenantProvider provider)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .AddInterceptors(
                new TenantSaveChangesInterceptor(provider),
                new AppendOnlyLedgerInterceptor())
            .Options;

        return new AppDbContext(options, provider);
    }

    [Fact]
    public async Task AppendOnlyLedger_ShouldAllowAppend_AndBlockUpdateDeleteTruncateAtDbAndEfLevels()
    {
        var (tenantId, branchId) = await SeedTenantAndBranchAsync("LEDGER1", "BR01");
        var skuId = Guid.NewGuid();

        var provider = new TenantProvider();
        provider.SetTenant(tenantId);

        long insertedId;
        await using (var ctx = CreateContext(provider))
        {
            var repo = new InventoryLedgerRepository(ctx);
            var entry = new InventoryTransaction(
                tenantId, branchId, skuId,
                InventoryTransactionType.IN,
                InventoryTransactionReason.Purchase,
                quantity: 10m,
                unitCost: 125000.5000m,
                balanceAfter: 10m,
                referenceType: "PurchaseReceipt",
                referenceId: "PR-2027-0001");

            await repo.AppendAsync(entry);
            await ctx.SaveChangesAsync();
            insertedId = entry.Id;
        }

        Assert.True(insertedId > 0);

        // 1. EF Core Interceptor blocks DELETE
        await using (var ctx = CreateContext(provider))
        {
            var existing = await ctx.InventoryTransactions.SingleAsync(x => x.Id == insertedId);
            ctx.InventoryTransactions.Remove(existing);
            await Assert.ThrowsAsync<InvalidOperationException>(() => ctx.SaveChangesAsync());
        }

        // 2. PostgreSQL Trigger blocks raw UPDATE, DELETE and TRUNCATE (SQLSTATE 55000)
        await using (var ctx = CreateContext(provider))
        {
            var updateEx = await Assert.ThrowsAsync<PostgresException>(() =>
                ctx.Database.ExecuteSqlInterpolatedAsync(
                    $"""UPDATE "InventoryTransactions" SET "Quantity" = 99 WHERE "Id" = {insertedId}"""));
            Assert.Equal("55000", updateEx.SqlState);

            var deleteEx = await Assert.ThrowsAsync<PostgresException>(() =>
                ctx.Database.ExecuteSqlInterpolatedAsync(
                    $"""DELETE FROM "InventoryTransactions" WHERE "Id" = {insertedId}"""));
            Assert.Equal("55000", deleteEx.SqlState);

            var truncateEx = await Assert.ThrowsAsync<PostgresException>(() =>
                ctx.Database.ExecuteSqlRawAsync("TRUNCATE TABLE \"InventoryTransactions\""));
            Assert.Equal("55000", truncateEx.SqlState);
        }
    }

    [Fact]
    public async Task InventoryBalances_ShouldEnforceCheckConstraint_IdempotentEnsureExists_AndForUpdateLock()
    {
        var (tenantId, branchId) = await SeedTenantAndBranchAsync("BAL01", "BR01");
        var skuId = Guid.NewGuid();

        var provider = new TenantProvider();
        provider.SetTenant(tenantId);

        await using (var ctx = CreateContext(provider))
        {
            var balanceRepo = new InventoryBalanceRepository(ctx, provider);

            await balanceRepo.EnsureExistsAsync(branchId, skuId);
            await balanceRepo.EnsureExistsAsync(branchId, skuId);

            await using var tx = await ctx.Database.BeginTransactionAsync();
            var locked = await balanceRepo.GetForUpdateAsync(branchId, skuId);
            Assert.NotNull(locked);

            locked!.IncreaseOnHand(5m);
            locked.Reserve(2m);
            await ctx.SaveChangesAsync();
            await tx.CommitAsync();

            Assert.Equal(5m, locked.OnHand);
            Assert.Equal(2m, locked.Reserved);
            Assert.Equal(3m, locked.Available);
            Assert.Equal(3, locked.Version);
        }

        // PostgreSQL CHECK constraint blocks Reserved > OnHand (SQLSTATE 23514)
        await using (var ctx = CreateContext(provider))
        {
            var checkEx = await Assert.ThrowsAsync<PostgresException>(() =>
                ctx.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE "InventoryBalances"
                    SET "Reserved" = 10
                    WHERE "TenantId" = {tenantId} AND "BranchId" = {branchId} AND "SkuId" = {skuId}
                    """));
            Assert.Equal("23514", checkEx.SqlState);
        }
    }

    [Fact]
    public async Task LedgerQuery_ShouldFilterProperly_MaskUnitCostForStaff_AndIsolateTenants()
    {
        var (tenantA, branchA) = await SeedTenantAndBranchAsync("QRY_A", "BRA");
        var (tenantB, branchB) = await SeedTenantAndBranchAsync("QRY_B", "BRB");
        var skuId = Guid.NewGuid();

        var providerA = new TenantProvider();
        providerA.SetTenant(tenantA);
        await using (var ctxA = CreateContext(providerA))
        {
            var repoA = new InventoryLedgerRepository(ctxA);
            await repoA.AppendAsync(new InventoryTransaction(
                tenantA, branchA, skuId,
                InventoryTransactionType.IN, InventoryTransactionReason.Purchase,
                20m, 50000m, 20m, "PurchaseReceipt", "PR-A1"));
            await ctxA.SaveChangesAsync();
        }

        var providerB = new TenantProvider();
        providerB.SetTenant(tenantB);
        await using (var ctxB = CreateContext(providerB))
        {
            var repoB = new InventoryLedgerRepository(ctxB);
            await repoB.AppendAsync(new InventoryTransaction(
                tenantB, branchB, skuId,
                InventoryTransactionType.IN, InventoryTransactionReason.Purchase,
                99m, 77777m, 99m, "PurchaseReceipt", "PR-B1"));
            await ctxB.SaveChangesAsync();
        }

        await using (var ctxA = CreateContext(providerA))
        {
            var repoA = new InventoryLedgerRepository(ctxA);

            var ownerResult = await repoA.GetPagedAsync(
                new InventoryLedgerQuery(BranchId: branchA, SkuId: skuId, Type: InventoryTransactionType.IN),
                includeUnitCost: true);

            Assert.Single(ownerResult.Items);
            Assert.Equal(50000m, ownerResult.Items[0].UnitCost);

            var staffResult = await repoA.GetPagedAsync(
                new InventoryLedgerQuery(BranchId: branchA, SkuId: skuId),
                includeUnitCost: false,
                allowedBranchIds: new[] { branchA });

            Assert.Single(staffResult.Items);
            Assert.Null(staffResult.Items[0].UnitCost);
        }
    }

    private async Task<(Guid TenantId, Guid BranchId)> SeedTenantAndBranchAsync(string tenantCode, string branchCode)
    {
        var tenant = new Tenant($"Store {tenantCode}", tenantCode);
        await using (var setupCtx = CreateContext(new TenantProvider()))
        {
            setupCtx.Tenants.Add(tenant);
            await setupCtx.SaveChangesAsync();
        }

        var provider = new TenantProvider();
        provider.SetTenant(tenant.Id);
        var branch = new Branch(tenant.Id, branchCode, $"Branch {branchCode}");

        await using (var tenantCtx = CreateContext(provider))
        {
            tenantCtx.Branches.Add(branch);
            await tenantCtx.SaveChangesAsync();
        }

        return (tenant.Id, branch.Id);
    }
}
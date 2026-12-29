using Microsoft.EntityFrameworkCore;
using OISM.Domain.Auth;
using OISM.Domain.Tenants;
using OISM.Infrastructure.MultiTenancy;
using OISM.Infrastructure.Persistence;
using OISM.Infrastructure.Persistence.Interceptors;
using Testcontainers.PostgreSql;

namespace OISM.IntegrationTests.MultiTenancy;

public sealed class TenantIsolationTests : IAsyncLifetime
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
            .AddInterceptors(new TenantSaveChangesInterceptor(provider))
            .Options;

        return new AppDbContext(options, provider);
    }

    [Fact]
    public async Task GlobalQueryFilter_ShouldIsolateDataBetweenTenants_AndFailClosedWhenNoTenant()
    {
        var tenantA = new Tenant("Shop Alpha", "ALPHA01");
        var tenantB = new Tenant("Shop Beta", "BETA01");

        await using (var setupCtx = CreateContext(new TenantProvider()))
        {
            setupCtx.Tenants.AddRange(tenantA, tenantB);
            await setupCtx.SaveChangesAsync();
        }

        var providerA = new TenantProvider();
        providerA.SetTenant(tenantA.Id);
        await using (var ctxA = CreateContext(providerA))
        {
            ctxA.Branches.Add(new Branch(Guid.Empty, "HCM01", "Alpha Q1"));
            ctxA.Users.Add(new User(Guid.Empty, "owner@shared.com", "hashA", "Owner A", UserRole.Owner));
            await ctxA.SaveChangesAsync();
        }

        var providerB = new TenantProvider();
        providerB.SetTenant(tenantB.Id);
        await using (var ctxB = CreateContext(providerB))
        {
            ctxB.Branches.Add(new Branch(tenantB.Id, "HCM01", "Beta Q7"));
            ctxB.Users.Add(new User(tenantB.Id, "owner@shared.com", "hashB", "Owner B", UserRole.Owner));
            await ctxB.SaveChangesAsync();
        }

        await using (var queryCtxA = CreateContext(providerA))
        {
            var branchesA = await queryCtxA.Branches.ToListAsync();
            var usersA = await queryCtxA.Users.ToListAsync();

            Assert.Single(branchesA);
            Assert.Equal("Alpha Q1", branchesA[0].Name);
            Assert.Equal(tenantA.Id, branchesA[0].TenantId);

            Assert.Single(usersA);
            Assert.Equal("Owner A", usersA[0].FullName);
        }

        await using (var noTenantCtx = CreateContext(new TenantProvider()))
        {
            Assert.Empty(await noTenantCtx.Branches.ToListAsync());
            Assert.Empty(await noTenantCtx.Users.ToListAsync());

            var allUsers = await noTenantCtx.Users.IgnoreQueryFilters().ToListAsync();
            Assert.Equal(2, allUsers.Count);
        }
    }

    [Fact]
    public async Task SaveChangesInterceptor_ShouldBlockCrossTenantWrites_AndTenantIdMutation()
    {
        var tenantA = new Tenant("Guard Alpha", "GUARD_A");
        var tenantB = new Tenant("Guard Beta", "GUARD_B");

        await using (var setupCtx = CreateContext(new TenantProvider()))
        {
            setupCtx.Tenants.AddRange(tenantA, tenantB);
            await setupCtx.SaveChangesAsync();
        }

        var providerA = new TenantProvider();
        providerA.SetTenant(tenantA.Id);

        // Case 1: Adding entity with Tenant B's ID under Tenant A context -> blocked by Interceptor
        await using (var ctxA = CreateContext(providerA))
        {
            ctxA.Branches.Add(new Branch(tenantB.Id, "HACK", "Spoofed Branch"));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ctxA.SaveChangesAsync());
        }

        // Case 2: Saving ITenantEntity without tenant context -> blocked by Interceptor
        await using (var noTenantCtx = CreateContext(new TenantProvider()))
        {
            noTenantCtx.Branches.Add(new Branch(tenantA.Id, "NOCTX", "No Context Branch"));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => noTenantCtx.SaveChangesAsync());
        }

        // Seed valid Branch, User and RefreshToken for Tenant A
        Guid branchId;
        Guid tokenId;
        await using (var ctxA = CreateContext(providerA))
        {
            var branch = new Branch(tenantA.Id, "VALID", "Valid Branch");
            var user = new User(tenantA.Id, "guard@alpha.com", "hash", "Guard Owner", UserRole.Owner);
            var token = new RefreshToken(tenantA.Id, user.Id, "sha256_guard_token_1", DateTimeOffset.UtcNow.AddDays(7));

            ctxA.Branches.Add(branch);
            ctxA.Users.Add(user);
            ctxA.RefreshTokens.Add(token);
            await ctxA.SaveChangesAsync();

            branchId = branch.Id;
            tokenId = token.Id;
        }

        // Case 3a: Mutating TenantId on entity where TenantId is part of Alternate Key -> blocked by EF Core
        await using (var ctxA = CreateContext(providerA))
        {
            var branch = await ctxA.Branches.SingleAsync(b => b.Id == branchId);
            branch.TenantId = tenantB.Id;
            await Assert.ThrowsAsync<InvalidOperationException>(() => ctxA.SaveChangesAsync());
        }

        // Case 3b: Mutating TenantId on non-key entity (RefreshToken) -> blocked by Interceptor
        await using (var ctxA = CreateContext(providerA))
        {
            var savedToken = await ctxA.RefreshTokens.SingleAsync(t => t.Id == tokenId);
            savedToken.TenantId = tenantB.Id;
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ctxA.SaveChangesAsync());
        }

        // Case 4: Cross-tenant update & delete (even if loaded via IgnoreQueryFilters) -> blocked by Interceptor
        var providerB = new TenantProvider();
        providerB.SetTenant(tenantB.Id);

        await using (var ctxB = CreateContext(providerB))
        {
            var tenantABranch = await ctxB.Branches.IgnoreQueryFilters().SingleAsync(b => b.Id == branchId);
            tenantABranch.Update("Tampered Name", null, false);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ctxB.SaveChangesAsync());
        }

        await using (var ctxB = CreateContext(providerB))
        {
            var tenantABranch = await ctxB.Branches.IgnoreQueryFilters().SingleAsync(b => b.Id == branchId);
            ctxB.Branches.Remove(tenantABranch);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ctxB.SaveChangesAsync());
        }
    }
}

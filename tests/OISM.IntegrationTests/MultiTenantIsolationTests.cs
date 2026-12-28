using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;
using OISM.Domain.Auth;
using OISM.Domain.Tenants;
using OISM.Infrastructure.Identity;
using OISM.Infrastructure.Persistence;
using OISM.Infrastructure.Persistence.Interceptors;
using OISM.WebApi.Middleware;
using Xunit;

namespace OISM.IntegrationTests;

public sealed class MultiTenantIsolationTests : IDisposable
{
    private readonly SqliteConnection _connection;

    public MultiTenantIsolationTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    [Fact]
    public async Task GlobalQueryFilter_ShouldIsolateTenants_AndFailClosedWhenNoTenant()
    {
        var tenantA = new Tenant { Id = Guid.NewGuid(), Name = "Shop A", Code = "SHOPA" };
        var tenantB = new Tenant { Id = Guid.NewGuid(), Name = "Shop B", Code = "SHOPB" };
        var provider = new FakeTenantProvider();

        await using (var setupDb = CreateContext(provider))
        {
            await setupDb.Database.EnsureCreatedAsync();
            setupDb.Tenants.AddRange(tenantA, tenantB);
            await setupDb.SaveChangesAsync();

            using (provider.BeginScope(tenantA.Id))
            {
                setupDb.Branches.Add(new Branch { Code = "HCM-01", Name = "Chi nhanh A", IsWarehouse = true });
                setupDb.Users.Add(new User
                {
                    Email = "owner@shared.com",
                    Phone = "0901234567",
                    PasswordHash = "hash-a",
                    FullName = "Owner A",
                    Role = UserRole.Owner
                });
                await setupDb.SaveChangesAsync();
            }

            using (provider.BeginScope(tenantB.Id))
            {
                setupDb.Branches.Add(new Branch { Code = "HN-01", Name = "Chi nhanh B", IsWarehouse = false });
                // Same email and phone in Tenant B must be allowed (UNIQUE per TenantId)
                setupDb.Users.Add(new User
                {
                    Email = "owner@shared.com",
                    Phone = "0901234567",
                    PasswordHash = "hash-b",
                    FullName = "Owner B",
                    Role = UserRole.Owner
                });
                await setupDb.SaveChangesAsync();
            }
        }

        // Tenant A sees only Tenant A
        provider.SetContext(tenantA.Id);
        await using (var dbA = CreateContext(provider))
        {
            var branches = await dbA.Branches.ToListAsync();
            var users = await dbA.Users.ToListAsync();

            Assert.Single(branches);
            Assert.Equal("HCM-01", branches[0].Code);
            Assert.Equal(tenantA.Id, branches[0].TenantId);

            Assert.Single(users);
            Assert.Equal("Owner A", users[0].FullName);
        }

        // Tenant B sees only Tenant B
        provider.SetContext(tenantB.Id);
        await using (var dbB = CreateContext(provider))
        {
            var branches = await dbB.Branches.ToListAsync();
            Assert.Single(branches);
            Assert.Equal("HN-01", branches[0].Code);
            Assert.Equal(tenantB.Id, branches[0].TenantId);
        }

        // Fail-Closed: without TenantId, returns 0 rows
        provider.Clear();
        await using (var dbEmpty = CreateContext(provider))
        {
            Assert.Empty(await dbEmpty.Branches.ToListAsync());
            Assert.Empty(await dbEmpty.Users.ToListAsync());

            // Explicit IgnoreQueryFilters() still works for controlled Login lookup
            var allUsers = await dbEmpty.Users.IgnoreQueryFilters().ToListAsync();
            Assert.Equal(2, allUsers.Count);
        }
    }

    [Fact]
    public async Task SaveChangesInterceptor_ShouldAutoAssignTenantId_AndBlockCrossTenantWrites()
    {
        var tenantA = new Tenant { Id = Guid.NewGuid(), Name = "Shop A", Code = "SHOPA" };
        var tenantB = new Tenant { Id = Guid.NewGuid(), Name = "Shop B", Code = "SHOPB" };
        var provider = new FakeTenantProvider();

        await using var db = CreateContext(provider);
        await db.Database.EnsureCreatedAsync();
        db.Tenants.AddRange(tenantA, tenantB);
        await db.SaveChangesAsync();

        // 1. Insert without tenant context -> blocked
        db.Branches.Add(new Branch { Code = "NO-CTX", Name = "No Context" });
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // 2. Insert with mismatched TenantId -> blocked
        provider.SetContext(tenantA.Id);
        db.Branches.Add(new Branch { TenantId = tenantB.Id, Code = "CROSS", Name = "Cross Insert" });
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // 3. Insert with Guid.Empty -> auto-assigned TenantA
        var validBranch = new Branch { Code = "VALID-A", Name = "Valid A" };
        db.Branches.Add(validBranch);
        await db.SaveChangesAsync();
        Assert.Equal(tenantA.Id, validBranch.TenantId);

        // 4. Mutate TenantId on existing entity -> blocked
        validBranch.TenantId = tenantB.Id;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // 5. Update TenantA's entity while operating in TenantB context -> blocked
        provider.SetContext(tenantB.Id);
        var crossUpdate = new Branch { Id = validBranch.Id, TenantId = tenantA.Id, Code = "VALID-A", Name = "Hacked" };
        db.Branches.Attach(crossUpdate);
        db.Entry(crossUpdate).Property(x => x.Name).IsModified = true;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // 6. Delete TenantA's entity while operating in TenantB context -> blocked
        db.Branches.Attach(new Branch { Id = validBranch.Id, TenantId = tenantA.Id });
        db.Entry(db.Branches.Local.Single()).State = EntityState.Deleted;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task TenantMiddleware_AndProvider_ShouldReadJwtClaimsAccurately()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var branch1 = Guid.NewGuid();
        var branch2 = Guid.NewGuid();

        var claims = new[]
        {
            new Claim(TenantProvider.TenantIdClaim, tenantId.ToString()),
            new Claim(TenantProvider.UserIdClaim, userId.ToString()),
            new Claim(TenantProvider.RoleClaim, nameof(UserRole.Staff)),
            new Claim(TenantProvider.BranchIdsClaim, $"{branch1},{branch2}")
        };

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"))
        };

        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var provider = new TenantProvider(accessor);
        var middleware = new TenantMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(httpContext, provider);

        Assert.True(provider.HasTenant);
        Assert.Equal(tenantId, provider.TenantId);
        Assert.Equal(userId, provider.UserId);
        Assert.Equal("Staff", provider.Role);
        Assert.Contains(branch1, provider.BranchIds);
        Assert.Contains(branch2, provider.BranchIds);
        Assert.Equal(2, provider.BranchIds.Count);
    }

    private AppDbContext CreateContext(ITenantProvider provider)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(new TenantSaveChangesInterceptor(provider))
            .Options;

        return new AppDbContext(options, provider);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    private sealed class FakeTenantProvider : ITenantProvider
    {
        private Guid? _tenantId;
        public Guid? TenantId => _tenantId;
        public bool HasTenant => _tenantId.HasValue && _tenantId.Value != Guid.Empty;
        public Guid? UserId => null;
        public string? Role => null;
        public IReadOnlyCollection<Guid> BranchIds => Array.Empty<Guid>();

        public void SetContext(
            Guid tenantId,
            Guid? userId = null,
            string? role = null,
            IEnumerable<Guid>? branchIds = null)
        {
            _tenantId = tenantId == Guid.Empty ? null : tenantId;
        }

        public void Clear() => _tenantId = null;

        public IDisposable BeginScope(Guid tenantId)
        {
            var prev = _tenantId;
            _tenantId = tenantId == Guid.Empty ? null : tenantId;
            return new Scope(() => _tenantId = prev);
        }

        private sealed class Scope : IDisposable
        {
            private readonly Action _onDispose;
            public Scope(Action onDispose) => _onDispose = onDispose;
            public void Dispose() => _onDispose();
        }
    }
}

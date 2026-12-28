using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using OISM.Application.Common.Interfaces;

namespace OISM.Infrastructure.Persistence;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = ResolveConnectionString();

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));

        return new AppDbContext(optionsBuilder.Options, new DesignTimeTenantProvider());
    }

    private static string ResolveConnectionString()
    {
        var fromEnv =
            Environment.GetEnvironmentVariable("OISM_DB_CONNECTION")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");

        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            return fromEnv;
        }

        // Locate src/OISM.WebApi/appsettings.Development.json when running dotnet ef from repo root or project dir
        var candidatePaths = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), "src", "OISM.WebApi"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "OISM.WebApi"),
            Directory.GetCurrentDirectory()
        };

        foreach (var basePath in candidatePaths.Where(Directory.Exists))
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(basePath)
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var conn = config.GetConnectionString("DefaultConnection");
            if (!string.IsNullOrWhiteSpace(conn))
            {
                return conn;
            }
        }

        throw new InvalidOperationException(
            "Connection string 'DefaultConnection' not found. " +
            "Copy src/OISM.WebApi/appsettings.Development.json.example to appsettings.Development.json " +
            "or set environment variable OISM_DB_CONNECTION.");
    }

    private sealed class DesignTimeTenantProvider : ITenantProvider
    {
        public Guid? TenantId => null;
        public bool HasTenant => false;
        public Guid? UserId => null;
        public string? Role => null;
        public IReadOnlyCollection<Guid> BranchIds => Array.Empty<Guid>();

        public void SetContext(
            Guid tenantId,
            Guid? userId = null,
            string? role = null,
            IEnumerable<Guid>? branchIds = null)
        {
        }

        public IDisposable BeginScope(Guid tenantId) => NoOpDisposable.Instance;

        private sealed class NoOpDisposable : IDisposable
        {
            public static readonly NoOpDisposable Instance = new();
            public void Dispose() { }
        }
    }
}

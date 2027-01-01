using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OISM.Application.Common.Interfaces;
using OISM.Infrastructure.MultiTenancy;
using OISM.Infrastructure.Persistence;
using OISM.Infrastructure.Persistence.Interceptors;
using OISM.Infrastructure.Security;

using OISM.Application.Inventory.Interfaces;
using OISM.Infrastructure.Persistence.Repositories;

namespace OISM.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. Copy .env.example and appsettings.Development.json.example.");
        }

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<ITenantProvider, TenantProvider>();
        services.AddScoped<TenantSaveChangesInterceptor>();
        services.AddScoped<AppendOnlyLedgerInterceptor>();
        services.AddScoped<IInventoryLedgerRepository, InventoryLedgerRepository>();
        services.AddScoped<IInventoryBalanceRepository, InventoryBalanceRepository>();
        services.AddScoped<IUserBranchScopeReader, UserBranchScopeReader>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // FR-AUTH-02: Password hashing (BCrypt) & JWT generation (60m access token)
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            var tenantInterceptor = serviceProvider.GetRequiredService<TenantSaveChangesInterceptor>();

            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "public");
            });

            options.AddInterceptors(tenantInterceptor, serviceProvider.GetRequiredService<AppendOnlyLedgerInterceptor>());
        });

        return services;
    }
}
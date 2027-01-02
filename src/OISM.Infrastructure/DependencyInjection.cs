using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OISM.Application.Common.Interfaces;
using OISM.Infrastructure.Catalog;
using OISM.Infrastructure.MultiTenancy;
using OISM.Infrastructure.Persistence;
using OISM.Infrastructure.Persistence.Interceptors;
using OISM.Infrastructure.Security;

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
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // FR-AUTH-02: Password hashing (BCrypt) & JWT generation (60m access token)
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        // FR-PROD-04 & BE-05 sync: Barcode generation & zero-balance initialization
        services.AddSingleton<IBarcodeGenerator, BarcodeGenerator>();
        services.AddScoped<IInventoryBalanceInitializer, InventoryBalanceInitializer>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            var tenantInterceptor = serviceProvider.GetRequiredService<TenantSaveChangesInterceptor>();

            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "public");
            });

            options.AddInterceptors(tenantInterceptor);
        });

        return services;
    }
}
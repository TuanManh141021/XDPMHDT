using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OISM.Application;
using OISM.Application.Common.Constants;
using OISM.Infrastructure;
using OISM.Infrastructure.Security;
using OISM.WebApi.Authorization;
using OISM.WebApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Layer DI registrations (Clean Architecture)
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// JWT Settings binding & validation thống nhất theo section "Jwt" (.env.example & appsettings.Development.json.example)
var jwtSection = builder.Configuration.GetSection(JwtSettings.SectionName);
var jwtSettings = jwtSection.Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        $"Missing '{JwtSettings.SectionName}' configuration. Configure via appsettings.Development.json, environment variables (Jwt__*), or dotnet user-secrets.");

if (string.IsNullOrWhiteSpace(jwtSettings.Secret) || jwtSettings.Secret.Length < 32)
{
    throw new InvalidOperationException(
        $"{JwtSettings.SectionName}:Secret must be at least 32 characters long.");
}

if (string.IsNullOrWhiteSpace(jwtSettings.Issuer) || string.IsNullOrWhiteSpace(jwtSettings.Audience))
{
    throw new InvalidOperationException(
        $"{JwtSettings.SectionName}:Issuer and {JwtSettings.SectionName}:Audience must be configured.");
}

builder.Services.Configure<JwtSettings>(jwtSection);

// JWT Bearer Authentication (OISM-20)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // Giữ nguyên tên claim theo OismClaimTypes (TenantId, UserId, Role, BranchIds)
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret)),
            NameClaimType = OismClaimTypes.UserId,
            RoleClaimType = OismClaimTypes.Role,
            ClockSkew = TimeSpan.Zero // Hết hạn chính xác sau 60 phút
        };
    });

// RBAC Authorization Policies (FR-AUTH-03: Owner, Staff, Cashier)
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(PolicyNames.OwnerOnly, p => p.RequireRole("Owner"));
    options.AddPolicy(PolicyNames.OwnerOrStaff, p => p.RequireRole("Owner", "Staff"));
    options.AddPolicy(PolicyNames.OwnerOrCashier, p => p.RequireRole("Owner", "Cashier"));
    options.AddPolicy(PolicyNames.AllAuthenticated, p => p.RequireAuthenticatedUser());
});

// API Controllers + Global Exception Handler (RFC 7807 ProblemDetails - OISM-16)
builder.Services.AddControllers();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Basic health check endpoint (/health)
builder.Services.AddHealthChecks();

// Development CORS policy for ReactJS Admin Dashboard & PWA POS
const string DevCorsPolicy = "OismDevCors";
builder.Services.AddCors(options =>
{
    options.AddPolicy(DevCorsPolicy, policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:3000",
                "http://localhost:5173",
                "http://localhost:5174")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Swagger / OpenAPI with JWT Bearer definition
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "OISM Web API",
        Version = "v1",
        Description = "Omnichannel Inventory and Sales Management System (Multi-tenant SaaS, Clean Architecture)"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT Access Token (without 'Bearer ' prefix)."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "OISM Web API v1");
    });
    app.UseCors(DevCorsPolicy);
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

// Expose Program class for WebApplicationFactory integration tests
public partial class Program { }
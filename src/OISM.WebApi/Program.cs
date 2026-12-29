using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OISM.Application;
using OISM.Infrastructure;
using OISM.Infrastructure.Security;
using OISM.WebApi.Authorization;
using OISM.WebApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Layer DI registrations (Clean Architecture)
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// JWT Settings binding & validation (OISM-20 / FR-AUTH-02)
var jwtSection = builder.Configuration.GetSection(JwtSettings.SectionName);
var jwtSettings = jwtSection.Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "Missing 'JwtSettings' configuration. Configure via dotnet user-secrets or appsettings.");

if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey) || jwtSettings.SecretKey.Length < 32)
{
    throw new InvalidOperationException(
        "JwtSettings:SecretKey must be at least 32 characters long.");
}

if (string.IsNullOrWhiteSpace(jwtSettings.Issuer) || string.IsNullOrWhiteSpace(jwtSettings.Audience))
{
    throw new InvalidOperationException(
        "JwtSettings:Issuer and JwtSettings:Audience must be configured.");
}

builder.Services.Configure<JwtSettings>(jwtSection);

// JWT Bearer Authentication (OISM-20)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // Giữ nguyên tên claim "sub", "tenant_id", "role"
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = "role",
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

// API Controllers + RFC 7807 ProblemDetails error formatting (OISM-16)
builder.Services.AddControllers();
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

// Swagger / OpenAPI with JWT Bearer definition ready for OISM-20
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
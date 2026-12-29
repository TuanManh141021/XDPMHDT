using Microsoft.OpenApi.Models;
using OISM.Application;
using OISM.Infrastructure;
using OISM.WebApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Layer DI registrations (Clean Architecture)
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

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

// OISM-20 will add app.UseAuthentication(); immediately above TenantResolutionMiddleware
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

// Expose Program class for WebApplicationFactory integration tests
public partial class Program { }
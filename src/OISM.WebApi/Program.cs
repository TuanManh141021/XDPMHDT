using OISM.Infrastructure;
using OISM.WebApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Base Authentication/Authorization registration (OISM-20 will attach AddJwtBearer & RBAC Policies here)
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

// BE-02: Multi-tenant Provider, AppDbContext (PostgreSQL), Global Query Filters & Interceptor
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Strict middleware order: Authentication -> TenantMiddleware -> Authorization
app.UseAuthentication();
app.UseMiddleware<TenantMiddleware>();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy",
    service = "OISM.WebApi",
    timestampUtc = DateTime.UtcNow
}));

app.MapControllers();

app.Run();

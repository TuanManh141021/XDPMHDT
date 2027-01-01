using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;
using OISM.Domain.Catalog;

namespace OISM.Application.Features.Catalog.Brands;

public record BrandDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt);

public record CreateBrandCommand(
    string Code,
    string Name,
    string? Description = null,
    Guid? CreatedBy = null) : IRequest<BrandDto>;

public record UpdateBrandCommand(
    Guid Id,
    string Name,
    string? Description = null) : IRequest<BrandDto>;

public record ToggleBrandStatusCommand(Guid Id, bool IsActive) : IRequest<BrandDto>;
public record GetBrandsQuery(bool IncludeInactive = false) : IRequest<List<BrandDto>>;
public record GetBrandByIdQuery(Guid Id) : IRequest<BrandDto>;

public class CreateBrandValidator : AbstractValidator<CreateBrandCommand>
{
    public CreateBrandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500).When(x => !string.IsNullOrWhiteSpace(x.Description));
    }
}

public class UpdateBrandValidator : AbstractValidator<UpdateBrandCommand>
{
    public UpdateBrandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500).When(x => !string.IsNullOrWhiteSpace(x.Description));
    }
}

public class BrandHandlers(
    IApplicationDbContext db,
    ITenantProvider tenantProvider)
    : IRequestHandler<CreateBrandCommand, BrandDto>,
      IRequestHandler<UpdateBrandCommand, BrandDto>,
      IRequestHandler<ToggleBrandStatusCommand, BrandDto>,
      IRequestHandler<GetBrandsQuery, List<BrandDto>>,
      IRequestHandler<GetBrandByIdQuery, BrandDto>
{
    public async Task<BrandDto> Handle(CreateBrandCommand req, CancellationToken ct)
    {
        if (!tenantProvider.HasTenant)
            throw new UnauthorizedAccessException("AUTH_TENANT_REQUIRED");

        var code = req.Code.Trim().ToUpperInvariant();
        if (await db.Brands.AnyAsync(b => b.Code == code, ct))
            throw new InvalidOperationException("DUPLICATE_RESOURCE: Mã thương hiệu đã tồn tại.");

        var brand = new Brand(tenantProvider.TenantId, code, req.Name, req.Description, req.CreatedBy);
        db.Brands.Add(brand);
        await db.SaveChangesAsync(ct);

        return ToDto(brand);
    }

    public async Task<BrandDto> Handle(UpdateBrandCommand req, CancellationToken ct)
    {
        var brand = await db.Brands.FirstOrDefaultAsync(b => b.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy thương hiệu.");

        brand.Update(req.Name, req.Description);
        await db.SaveChangesAsync(ct);

        return ToDto(brand);
    }

    public async Task<BrandDto> Handle(ToggleBrandStatusCommand req, CancellationToken ct)
    {
        var brand = await db.Brands.FirstOrDefaultAsync(b => b.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy thương hiệu.");

        brand.SetActive(req.IsActive);
        await db.SaveChangesAsync(ct);

        return ToDto(brand);
    }

    public async Task<List<BrandDto>> Handle(GetBrandsQuery req, CancellationToken ct)
    {
        var query = db.Brands.AsNoTracking();
        if (!req.IncludeInactive)
            query = query.Where(b => b.IsActive);

        return await query
            .OrderBy(b => b.Code)
            .Select(b => new BrandDto(b.Id, b.Code, b.Name, b.Description, b.IsActive, b.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<BrandDto> Handle(GetBrandByIdQuery req, CancellationToken ct)
    {
        var brand = await db.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy thương hiệu.");

        return ToDto(brand);
    }

    private static BrandDto ToDto(Brand b) =>
        new(b.Id, b.Code, b.Name, b.Description, b.IsActive, b.CreatedAt);
}
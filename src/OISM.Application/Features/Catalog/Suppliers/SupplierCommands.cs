using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;
using OISM.Application.Common.Models;
using OISM.Domain.Catalog;

namespace OISM.Application.Features.Catalog.Suppliers;

public record SupplierDto(
    Guid Id,
    string Code,
    string Name,
    string? Phone,
    string? Email,
    string? Address,
    string? TaxCode,
    bool IsActive,
    DateTimeOffset CreatedAt);

public record CreateSupplierCommand(
    string Code,
    string Name,
    string? Phone = null,
    string? Email = null,
    string? Address = null,
    string? TaxCode = null,
    Guid? CreatedBy = null) : IRequest<SupplierDto>;

public record UpdateSupplierCommand(
    Guid Id,
    string Name,
    string? Phone = null,
    string? Email = null,
    string? Address = null,
    string? TaxCode = null) : IRequest<SupplierDto>;

public record ToggleSupplierStatusCommand(Guid Id, bool IsActive) : IRequest<SupplierDto>;

public record GetSuppliersQuery(
    string? Keyword = null,
    bool IncludeInactive = false,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<SupplierDto>>;

public record GetSupplierByIdQuery(Guid Id) : IRequest<SupplierDto>;

public class CreateSupplierValidator : AbstractValidator<CreateSupplierCommand>
{
    public CreateSupplierValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).MaximumLength(32).When(x => !string.IsNullOrWhiteSpace(x.Phone));
        RuleFor(x => x.Email).EmailAddress().MaximumLength(255).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Address).MaximumLength(500).When(x => !string.IsNullOrWhiteSpace(x.Address));
        RuleFor(x => x.TaxCode).MaximumLength(50).When(x => !string.IsNullOrWhiteSpace(x.TaxCode));
    }
}

public class UpdateSupplierValidator : AbstractValidator<UpdateSupplierCommand>
{
    public UpdateSupplierValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).MaximumLength(32).When(x => !string.IsNullOrWhiteSpace(x.Phone));
        RuleFor(x => x.Email).EmailAddress().MaximumLength(255).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Address).MaximumLength(500).When(x => !string.IsNullOrWhiteSpace(x.Address));
        RuleFor(x => x.TaxCode).MaximumLength(50).When(x => !string.IsNullOrWhiteSpace(x.TaxCode));
    }
}

public class SupplierHandlers(
    IApplicationDbContext db,
    ITenantProvider tenantProvider)
    : IRequestHandler<CreateSupplierCommand, SupplierDto>,
      IRequestHandler<UpdateSupplierCommand, SupplierDto>,
      IRequestHandler<ToggleSupplierStatusCommand, SupplierDto>,
      IRequestHandler<GetSuppliersQuery, PagedResult<SupplierDto>>,
      IRequestHandler<GetSupplierByIdQuery, SupplierDto>
{
    public async Task<SupplierDto> Handle(CreateSupplierCommand req, CancellationToken ct)
    {
        if (!tenantProvider.HasTenant)
            throw new UnauthorizedAccessException("AUTH_TENANT_REQUIRED");

        var code = req.Code.Trim().ToUpperInvariant();
        if (await db.Suppliers.AnyAsync(s => s.Code == code, ct))
            throw new InvalidOperationException("DUPLICATE_RESOURCE: Mã nhà cung cấp đã tồn tại.");

        var supplier = new Supplier(
            tenantProvider.TenantId, code, req.Name, req.Phone, req.Email, req.Address, req.TaxCode, req.CreatedBy);

        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync(ct);

        return ToDto(supplier);
    }

    public async Task<SupplierDto> Handle(UpdateSupplierCommand req, CancellationToken ct)
    {
        var supplier = await db.Suppliers.FirstOrDefaultAsync(s => s.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy nhà cung cấp.");

        supplier.Update(req.Name, req.Phone, req.Email, req.Address, req.TaxCode);
        await db.SaveChangesAsync(ct);

        return ToDto(supplier);
    }

    public async Task<SupplierDto> Handle(ToggleSupplierStatusCommand req, CancellationToken ct)
    {
        var supplier = await db.Suppliers.FirstOrDefaultAsync(s => s.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy nhà cung cấp.");

        supplier.SetActive(req.IsActive);
        await db.SaveChangesAsync(ct);

        return ToDto(supplier);
    }

    public async Task<PagedResult<SupplierDto>> Handle(GetSuppliersQuery req, CancellationToken ct)
    {
        var page = Math.Max(1, req.Page);
        var pageSize = Math.Clamp(req.PageSize, 1, 100);

        var query = db.Suppliers.AsNoTracking();
        if (!req.IncludeInactive)
            query = query.Where(s => s.IsActive);

        if (!string.IsNullOrWhiteSpace(req.Keyword))
        {
            var kw = req.Keyword.Trim().ToLower();
            query = query.Where(s =>
                s.Code.ToLower().Contains(kw) ||
                s.Name.ToLower().Contains(kw) ||
                (s.Phone != null && s.Phone.Contains(kw)));
        }

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(s => s.Code)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new SupplierDto(s.Id, s.Code, s.Name, s.Phone, s.Email, s.Address, s.TaxCode, s.IsActive, s.CreatedAt))
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResult<SupplierDto>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<SupplierDto> Handle(GetSupplierByIdQuery req, CancellationToken ct)
    {
        var supplier = await db.Suppliers.AsNoTracking().FirstOrDefaultAsync(s => s.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy nhà cung cấp.");

        return ToDto(supplier);
    }

    private static SupplierDto ToDto(Supplier s) =>
        new(s.Id, s.Code, s.Name, s.Phone, s.Email, s.Address, s.TaxCode, s.IsActive, s.CreatedAt);
}
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;
using OISM.Domain.Tenants;

namespace OISM.Application.Features.Branches.Commands;

public record BranchDto(
    Guid Id,
    string Code,
    string Name,
    string? Address,
    string? Phone,
    bool IsWarehouse,
    bool IsActive);

public record CreateBranchCommand(
    string Code,
    string Name,
    string? Address,
    bool IsWarehouse = false,
    Guid? CreatedBy = null,
    string? Phone = null) : IRequest<BranchDto>;

public record UpdateBranchCommand(
    Guid Id,
    string Name,
    string? Address,
    bool IsWarehouse,
    string? Phone = null) : IRequest<BranchDto>;

public record ToggleBranchVisibilityCommand(Guid Id, bool IsActive) : IRequest<BranchDto>;
public record GetBranchesQuery(bool IncludeInactive = false) : IRequest<List<BranchDto>>;

public class CreateBranchValidator : AbstractValidator<CreateBranchCommand>
{
    public CreateBranchValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Address).MaximumLength(500).When(x => !string.IsNullOrWhiteSpace(x.Address));
        RuleFor(x => x.Phone).MaximumLength(32).When(x => !string.IsNullOrWhiteSpace(x.Phone));
    }
}

public class UpdateBranchValidator : AbstractValidator<UpdateBranchCommand>
{
    public UpdateBranchValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Address).MaximumLength(500).When(x => !string.IsNullOrWhiteSpace(x.Address));
        RuleFor(x => x.Phone).MaximumLength(32).When(x => !string.IsNullOrWhiteSpace(x.Phone));
    }
}

public class BranchHandlers(
    IApplicationDbContext db,
    ITenantProvider tenantProvider,
    IUnitOfWork unitOfWork,
    IInventoryBalanceInitializer inventoryBalanceInitializer)
    : IRequestHandler<CreateBranchCommand, BranchDto>,
      IRequestHandler<UpdateBranchCommand, BranchDto>,
      IRequestHandler<ToggleBranchVisibilityCommand, BranchDto>,
      IRequestHandler<GetBranchesQuery, List<BranchDto>>
{
    public async Task<BranchDto> Handle(CreateBranchCommand req, CancellationToken ct)
    {
        if (!tenantProvider.HasTenant)
            throw new UnauthorizedAccessException("AUTH_TENANT_REQUIRED");

        var normalizedCode = req.Code.Trim().ToUpperInvariant();
        var normalizedName = req.Name.Trim();

        var codeExists = await db.Branches.AnyAsync(b => b.Code == normalizedCode, ct);
        if (codeExists)
            throw new InvalidOperationException("DUPLICATE_RESOURCE: Mã chi nhánh đã tồn tại.");

        var nameExists = await db.Branches.AnyAsync(b => b.Name.ToLower() == normalizedName.ToLower(), ct);
        if (nameExists)
            throw new InvalidOperationException("DUPLICATE_RESOURCE: Tên chi nhánh đã tồn tại.");

        var branch = new Branch(
            tenantId: tenantProvider.TenantId,
            code: normalizedCode,
            name: normalizedName,
            address: req.Address,
            isWarehouse: req.IsWarehouse,
            createdBy: req.CreatedBy,
            phone: req.Phone);

        await unitOfWork.BeginTransactionAsync(ct);
        try
        {
            db.Branches.Add(branch);
            await unitOfWork.SaveChangesAsync(ct);

            var existingSkuIds = await db.ProductVariants
                .AsNoTracking()
                .Select(v => v.Id)
                .ToListAsync(ct);

            if (existingSkuIds.Count > 0)
            {
                await inventoryBalanceInitializer.EnsureZeroBalancesAsync(
                    tenantProvider.TenantId,
                    new[] { branch.Id },
                    existingSkuIds,
                    ct);
            }

            await unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await unitOfWork.RollbackAsync(ct);
            throw;
        }

        return ToDto(branch);
    }

    public async Task<BranchDto> Handle(UpdateBranchCommand req, CancellationToken ct)
    {
        var branch = await db.Branches.FirstOrDefaultAsync(b => b.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND");

        var normalizedName = req.Name.Trim();
        var nameExists = await db.Branches
            .AnyAsync(b => b.Id != req.Id && b.Name.ToLower() == normalizedName.ToLower(), ct);

        if (nameExists)
            throw new InvalidOperationException("DUPLICATE_RESOURCE: Tên chi nhánh đã tồn tại.");

        branch.Update(normalizedName, req.Address, req.IsWarehouse, req.Phone);
        await db.SaveChangesAsync(ct);
        return ToDto(branch);
    }

    public async Task<BranchDto> Handle(ToggleBranchVisibilityCommand req, CancellationToken ct)
    {
        var branch = await db.Branches.FirstOrDefaultAsync(b => b.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND");

        if (!req.IsActive && branch.IsActive)
        {
            var hasOtherActiveBranch = await db.Branches.AnyAsync(b => b.Id != req.Id && b.IsActive, ct);
            if (!hasOtherActiveBranch)
                throw new InvalidOperationException("BUSINESS_RULE_VIOLATION: Không thể ẩn chi nhánh đang hoạt động duy nhất.");
        }

        branch.SetActive(req.IsActive);
        await db.SaveChangesAsync(ct);
        return ToDto(branch);
    }

    public async Task<List<BranchDto>> Handle(GetBranchesQuery req, CancellationToken ct)
    {
        var query = db.Branches.AsNoTracking();
        if (!req.IncludeInactive)
            query = query.Where(b => b.IsActive);

        return await query
            .OrderBy(b => b.Code)
            .Select(b => new BranchDto(b.Id, b.Code, b.Name, b.Address, b.Phone, b.IsWarehouse, b.IsActive))
            .ToListAsync(ct);
    }

    private static BranchDto ToDto(Branch b) =>
        new(b.Id, b.Code, b.Name, b.Address, b.Phone, b.IsWarehouse, b.IsActive);
}
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;
using OISM.Domain.Auth;
using OISM.Domain.Tenants;

namespace OISM.Application.Features.Auth.Commands;

public record RegisterTenantCommand(
    string StoreName,
    string StoreCode,
    string OwnerFullName,
    string Email,
    string Password,
    string DefaultBranchName,
    string? Phone = null,
    string DefaultBranchCode = "HQ",
    string? DefaultBranchAddress = null,
    bool DefaultBranchIsWarehouse = false,
    string? DefaultBranchPhone = null) : IRequest<RegisterTenantResponse>;

public record RegisterTenantResponse(
    Guid TenantId,
    string StoreName,
    string StoreCode,
    Guid OwnerUserId,
    Guid DefaultBranchId,
    DateTimeOffset CreatedAt);

public class RegisterTenantValidator : AbstractValidator<RegisterTenantCommand>
{
    public RegisterTenantValidator()
    {
        RuleFor(x => x.StoreName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.StoreCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.OwnerFullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.Phone)
            .Matches(@"^(0|\+84)[0-9]{9,10}$")
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.DefaultBranchCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.DefaultBranchName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DefaultBranchAddress)
            .MaximumLength(500)
            .When(x => !string.IsNullOrWhiteSpace(x.DefaultBranchAddress));
        RuleFor(x => x.DefaultBranchPhone)
            .MaximumLength(32)
            .When(x => !string.IsNullOrWhiteSpace(x.DefaultBranchPhone));
    }
}

public class RegisterTenantCommandHandler(
    IApplicationDbContext db,
    ITenantProvider tenantProvider,
    IPasswordHasher passwordHasher) : IRequestHandler<RegisterTenantCommand, RegisterTenantResponse>
{
    public async Task<RegisterTenantResponse> Handle(RegisterTenantCommand req, CancellationToken ct)
    {
        var normalizedStoreCode = req.StoreCode.Trim().ToUpperInvariant();
        var normalizedEmail = req.Email.Trim().ToLowerInvariant();
        var normalizedPhone = string.IsNullOrWhiteSpace(req.Phone) ? null : req.Phone.Trim();
        var normalizedBranchPhone = string.IsNullOrWhiteSpace(req.DefaultBranchPhone)
            ? normalizedPhone
            : req.DefaultBranchPhone.Trim();

        // Chỉ kiểm tra trùng StoreCode toàn hệ thống
        var tenantCodeExists = await db.Tenants
            .AnyAsync(t => t.Code == normalizedStoreCode, ct);

        if (tenantCodeExists)
            throw new InvalidOperationException("DUPLICATE_RESOURCE: Mã cửa hàng (StoreCode) đã tồn tại.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var tenant = new Tenant(req.StoreName, normalizedStoreCode);

        // Thiết lập ngữ cảnh Tenant mới cho scoped ITenantProvider
        tenantProvider.SetTenant(tenant.Id);

        // Email / Phone chỉ kiểm tra trùng trong phạm vi cùng Tenant
        var duplicateUserInTenant = await db.Users
            .AnyAsync(
                u => u.TenantId == tenant.Id
                     && (u.Email == normalizedEmail || (normalizedPhone != null && u.Phone == normalizedPhone)),
                ct);

        if (duplicateUserInTenant)
            throw new InvalidOperationException("DUPLICATE_RESOURCE: Email hoặc số điện thoại đã tồn tại trong cửa hàng này.");

        var owner = new User(
            tenantId: tenant.Id,
            email: normalizedEmail,
            passwordHash: passwordHasher.Hash(req.Password),
            fullName: req.OwnerFullName,
            role: UserRole.Owner,
            phone: normalizedPhone);

        var branchCode = string.IsNullOrWhiteSpace(req.DefaultBranchCode) ? "HQ" : req.DefaultBranchCode;
        var defaultBranch = new Branch(
            tenantId: tenant.Id,
            code: branchCode,
            name: req.DefaultBranchName,
            address: req.DefaultBranchAddress,
            isWarehouse: req.DefaultBranchIsWarehouse,
            createdBy: owner.Id,
            phone: normalizedBranchPhone);

        var ownerBranch = new UserBranch(
            tenantId: tenant.Id,
            userId: owner.Id,
            branchId: defaultBranch.Id,
            createdBy: owner.Id);

        db.Tenants.Add(tenant);
        db.Users.Add(owner);
        db.Branches.Add(defaultBranch);
        db.UserBranches.Add(ownerBranch);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new RegisterTenantResponse(
            tenant.Id,
            tenant.Name,
            tenant.Code,
            owner.Id,
            defaultBranch.Id,
            tenant.CreatedAt);
    }
}
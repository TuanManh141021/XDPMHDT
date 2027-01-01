using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OISM.Application.Common.Interfaces;
using OISM.Domain.Catalog;

namespace OISM.Application.Features.Catalog.Categories;

public record CategoryDto(
    Guid Id,
    Guid? ParentId,
    string Code,
    string Name,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt,
    IReadOnlyList<CategoryDto>? Children = null);

public record CreateCategoryCommand(
    string Code,
    string Name,
    Guid? ParentId = null,
    string? Description = null,
    Guid? CreatedBy = null) : IRequest<CategoryDto>;

public record UpdateCategoryCommand(
    Guid Id,
    string Name,
    Guid? ParentId = null,
    string? Description = null) : IRequest<CategoryDto>;

public record ToggleCategoryStatusCommand(Guid Id, bool IsActive) : IRequest<CategoryDto>;
public record GetCategoriesQuery(bool IncludeInactive = false, bool AsTree = false) : IRequest<List<CategoryDto>>;
public record GetCategoryByIdQuery(Guid Id) : IRequest<CategoryDto>;

public class CreateCategoryValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500).When(x => !string.IsNullOrWhiteSpace(x.Description));
    }
}

public class UpdateCategoryValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500).When(x => !string.IsNullOrWhiteSpace(x.Description));
    }
}

public class CategoryHandlers(
    IApplicationDbContext db,
    ITenantProvider tenantProvider)
    : IRequestHandler<CreateCategoryCommand, CategoryDto>,
      IRequestHandler<UpdateCategoryCommand, CategoryDto>,
      IRequestHandler<ToggleCategoryStatusCommand, CategoryDto>,
      IRequestHandler<GetCategoriesQuery, List<CategoryDto>>,
      IRequestHandler<GetCategoryByIdQuery, CategoryDto>
{
    public async Task<CategoryDto> Handle(CreateCategoryCommand req, CancellationToken ct)
    {
        if (!tenantProvider.HasTenant)
            throw new UnauthorizedAccessException("AUTH_TENANT_REQUIRED");

        var code = req.Code.Trim().ToUpperInvariant();
        if (await db.Categories.AnyAsync(c => c.Code == code, ct))
            throw new InvalidOperationException("DUPLICATE_RESOURCE: Mã danh mục đã tồn tại.");

        if (req.ParentId.HasValue)
        {
            var parentExists = await db.Categories.AnyAsync(c => c.Id == req.ParentId.Value, ct);
            if (!parentExists)
                throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy danh mục cha.");
        }

        var category = new Category(
            tenantId: tenantProvider.TenantId,
            code: code,
            name: req.Name,
            parentId: req.ParentId,
            description: req.Description,
            createdBy: req.CreatedBy);

        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);

        return ToDto(category);
    }

    public async Task<CategoryDto> Handle(UpdateCategoryCommand req, CancellationToken ct)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy danh mục.");

        if (req.ParentId.HasValue)
        {
            if (req.ParentId.Value == req.Id)
                throw new InvalidOperationException("BUSINESS_RULE_VIOLATION: Danh mục không thể là danh mục cha của chính nó.");

            var parentMap = await db.Categories
                .AsNoTracking()
                .Select(c => new { c.Id, c.ParentId })
                .ToDictionaryAsync(c => c.Id, c => c.ParentId, ct);

            if (!parentMap.ContainsKey(req.ParentId.Value))
                throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy danh mục cha.");

            // Cycle detection: walk up from target parent
            var visited = new HashSet<Guid>();
            Guid? cursor = req.ParentId.Value;
            while (cursor.HasValue)
            {
                if (cursor.Value == req.Id)
                    throw new InvalidOperationException("BUSINESS_RULE_VIOLATION: Không thể chọn danh mục con/cháu làm danh mục cha.");

                if (!visited.Add(cursor.Value))
                    break;

                cursor = parentMap.TryGetValue(cursor.Value, out var nextParent) ? nextParent : null;
            }
        }

        category.Update(req.Name, req.ParentId, req.Description);
        await db.SaveChangesAsync(ct);

        return ToDto(category);
    }

    public async Task<CategoryDto> Handle(ToggleCategoryStatusCommand req, CancellationToken ct)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy danh mục.");

        category.SetActive(req.IsActive);
        await db.SaveChangesAsync(ct);

        return ToDto(category);
    }

    public async Task<List<CategoryDto>> Handle(GetCategoriesQuery req, CancellationToken ct)
    {
        var query = db.Categories.AsNoTracking();
        if (!req.IncludeInactive)
            query = query.Where(c => c.IsActive);

        var items = await query
            .OrderBy(c => c.Code)
            .Select(c => new CategoryDto(c.Id, c.ParentId, c.Code, c.Name, c.Description, c.IsActive, c.CreatedAt, null))
            .ToListAsync(ct);

        if (!req.AsTree)
            return items;

        var lookup = items.ToDictionary(c => c.Id);
        var childrenMap = items.ToDictionary(c => c.Id, _ => new List<CategoryDto>());
        var roots = new List<CategoryDto>();

        foreach (var item in items)
        {
            if (item.ParentId.HasValue && lookup.ContainsKey(item.ParentId.Value))
                childrenMap[item.ParentId.Value].Add(item);
            else
                roots.Add(item);
        }

        CategoryDto AttachChildren(CategoryDto node) =>
            node with { Children = childrenMap[node.Id].Select(AttachChildren).ToList() };

        return roots.Select(AttachChildren).ToList();
    }

    public async Task<CategoryDto> Handle(GetCategoryByIdQuery req, CancellationToken ct)
    {
        var category = await db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == req.Id, ct)
            ?? throw new KeyNotFoundException("RESOURCE_NOT_FOUND: Không tìm thấy danh mục.");

        return ToDto(category);
    }

    private static CategoryDto ToDto(Category c) =>
        new(c.Id, c.ParentId, c.Code, c.Name, c.Description, c.IsActive, c.CreatedAt);
}
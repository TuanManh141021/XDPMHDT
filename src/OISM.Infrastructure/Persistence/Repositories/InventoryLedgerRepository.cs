using Microsoft.EntityFrameworkCore;
using OISM.Application.Inventory.DTOs;
using OISM.Application.Inventory.Interfaces;
using OISM.Domain.Inventory;

namespace OISM.Infrastructure.Persistence.Repositories;

public sealed class InventoryLedgerRepository : IInventoryLedgerRepository
{
    private readonly AppDbContext _dbContext;

    public InventoryLedgerRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AppendAsync(
        InventoryTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        await _dbContext.InventoryTransactions.AddAsync(transaction, cancellationToken);
    }

    public async Task<PagedResult<InventoryLedgerItemDto>> GetPagedAsync(
        InventoryLedgerQuery query,
        bool includeUnitCost,
        IReadOnlyCollection<Guid>? allowedBranchIds = null,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => query.PageSize
        };

        var dbQuery = _dbContext.InventoryTransactions.AsNoTracking();

        if (allowedBranchIds is not null)
        {
            if (allowedBranchIds.Count == 0)
            {
                return new PagedResult<InventoryLedgerItemDto>(
                    Array.Empty<InventoryLedgerItemDto>(), page, pageSize, 0, 0);
            }

            dbQuery = dbQuery.Where(x => allowedBranchIds.Contains(x.BranchId));
        }

        if (query.BranchId.HasValue)
            dbQuery = dbQuery.Where(x => x.BranchId == query.BranchId.Value);

        if (query.SkuId.HasValue)
            dbQuery = dbQuery.Where(x => x.SkuId == query.SkuId.Value);

        if (query.Type.HasValue)
            dbQuery = dbQuery.Where(x => x.Type == query.Type.Value);

        if (query.FromDate.HasValue)
            dbQuery = dbQuery.Where(x => x.CreatedAt >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            dbQuery = dbQuery.Where(x => x.CreatedAt <= query.ToDate.Value);

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        var items = await dbQuery
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new InventoryLedgerItemDto(
                x.Id,
                x.BranchId,
                x.SkuId,
                x.Type.ToString(),
                x.Reason.ToString(),
                x.Quantity,
                includeUnitCost ? x.UnitCost : (decimal?)null,
                x.BalanceAfter,
                x.ReferenceType,
                x.ReferenceId,
                x.CreatedBy,
                x.CreatedAt))
            .ToListAsync(cancellationToken);

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedResult<InventoryLedgerItemDto>(items, page, pageSize, totalCount, totalPages);
    }
}
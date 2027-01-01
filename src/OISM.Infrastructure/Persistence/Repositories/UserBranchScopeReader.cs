using Microsoft.EntityFrameworkCore;
using OISM.Application.Inventory.Interfaces;

namespace OISM.Infrastructure.Persistence.Repositories;

public sealed class UserBranchScopeReader : IUserBranchScopeReader
{
    private readonly AppDbContext _dbContext;

    public UserBranchScopeReader(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Guid>> GetAssignedBranchIdsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.UserBranches
            .AsNoTracking()
            .Where(ub => ub.UserId == userId)
            .Select(ub => ub.BranchId)
            .ToListAsync(cancellationToken);
    }
}
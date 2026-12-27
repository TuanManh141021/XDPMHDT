namespace OISM.Application.Common.Interfaces;

/// <summary>
/// Coordinates atomic database transactions across repositories (BR-10, NFR-SEC-02, OISM-14).
/// Implementation wrapping AppDbContext will be added in OISM-19 / Sprint 2.
/// </summary>
public interface IUnitOfWork
{
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task CommitAsync(CancellationToken cancellationToken = default);
    Task RollbackAsync(CancellationToken cancellationToken = default);
}

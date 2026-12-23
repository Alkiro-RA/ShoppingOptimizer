using ShoppingOptimizer.Optimization;

namespace ShoppingOptimizer.Application;

public sealed record OptimizationRequestItem(int ProductId, int Quantity);

public enum OptimizationJobStatus
{
    Queued,
    Running,
    Completed,
    Failed
}

public sealed record OptimizationJobDto(
    Guid Id,
    OptimizationJobStatus Status,
    OptimizationResult? Result,
    string? Error);

public interface IOptimizationJobService
{
    Task<Guid> StartAsync(string userId, string email, IReadOnlyCollection<OptimizationRequestItem> items, CancellationToken cancellationToken);
    Task<OptimizationJobDto?> GetAsync(Guid jobId, string userId, CancellationToken cancellationToken);
}

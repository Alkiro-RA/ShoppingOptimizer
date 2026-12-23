using System.Data;
using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using ShoppingOptimizer.Application;
using ShoppingOptimizer.Infrastructure.Persistence;
using ShoppingOptimizer.Optimization;

namespace ShoppingOptimizer.Infrastructure.Services;

public sealed class OptimizationJobService(
    ShoppingOptimizerDbContext db,
    InMemoryOptimizationJobs jobs,
    OptimizationJobQueue queue) : IOptimizationJobService
{
    public async Task<Guid> StartAsync(string userId, string email, IReadOnlyCollection<OptimizationRequestItem> items,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Zadanie wymaga zalogowanego użytkownika.");
        }

        if (items.Count == 0 || items.Any(item => item.ProductId <= 0 || item.Quantity < 1)
            || items.Select(item => item.ProductId).Distinct().Count() != items.Count)
        {
            throw new ArgumentException("Koszyk zawiera nieprawidłowe pozycje.");
        }

        var productIds = items.Select(item => item.ProductId).ToArray();
        await using var snapshotTransaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        var products = await db.Products.AsNoTracking().Where(product => productIds.Contains(product.Id))
            .Select(product => new { product.Id, product.ProductCode, product.Category.CategoryCode })
            .ToDictionaryAsync(product => product.Id, cancellationToken);
        if (products.Count != items.Count)
        {
            throw new ArgumentException("Koszyk zawiera produkt, którego nie ma już w katalogu.");
        }

        var dbOffers = await db.Offers.AsNoTracking().Include(offer => offer.Store)
            .Where(offer => productIds.Contains(offer.ProductId))
            .ToArrayAsync(cancellationToken);
        var offers = dbOffers.Select(offer => new OfferSnapshot(products[offer.ProductId].ProductCode, offer.StoreId,
            offer.Store.Name, products[offer.ProductId].CategoryCode, offer.UnitPrice, offer.StockQuantity)).ToArray();

        foreach (var item in items)
        {
            var product = products[item.ProductId];
            var available = offers.Where(offer => offer.ProductCode == product.ProductCode).Sum(offer => (long)offer.StockQuantity);
            if (available < item.Quantity)
            {
                throw new ArgumentException($"Dla produktu {product.ProductCode} nie ma wystarczającego stanu magazynowego.");
            }
        }

        var storeIds = offers.Select(offer => offer.StoreId).Distinct().ToArray();
        var dbRules = await db.DeliveryRules.AsNoTracking().Include(rule => rule.Category)
            .Where(rule => storeIds.Contains(rule.StoreId))
            .ToArrayAsync(cancellationToken);
        var rules = dbRules
            .Select(rule => new DeliveryRuleSnapshot(rule.Id, rule.RuleCode, rule.StoreId, rule.Name, rule.DeliveryCost,
                rule.Priority, rule.IsActive, (DeliveryConditionType)rule.ConditionType,
                rule.Operator == null ? null : (ComparisonOperator?)rule.Operator.Value,
                rule.Value, rule.Category == null ? null : rule.Category.CategoryCode))
            .ToArray();
        var snapshot = new OptimizationSnapshot(items.Select(item =>
                new CartLine(products[item.ProductId].ProductCode, item.Quantity)).ToArray(), offers, rules);
        await snapshotTransaction.CommitAsync(cancellationToken);

        var jobId = Guid.NewGuid();
        jobs.Create(jobId, userId);
        await queue.EnqueueAsync(new QueuedOptimizationJob(jobId, userId, email, snapshot), cancellationToken);
        return jobId;
    }

    public Task<OptimizationJobDto?> GetAsync(Guid jobId, string userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(jobs.Get(jobId, userId));
    }
}

public sealed record QueuedOptimizationJob(Guid Id, string UserId, string Email, OptimizationSnapshot Snapshot);

public sealed class OptimizationJobQueue
{
    private readonly Channel<QueuedOptimizationJob> _channel = Channel.CreateUnbounded<QueuedOptimizationJob>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false, AllowSynchronousContinuations = false });

    public ValueTask EnqueueAsync(QueuedOptimizationJob job, CancellationToken cancellationToken) =>
        _channel.Writer.WriteAsync(job, cancellationToken);

    public IAsyncEnumerable<QueuedOptimizationJob> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

public sealed class InMemoryOptimizationJobs
{
    private readonly ConcurrentDictionary<Guid, JobEntry> _entries = new();

    public void Create(Guid id, string userId) =>
        _entries.TryAdd(id, new JobEntry(userId, OptimizationJobStatus.Queued, null, null));

    public bool Set(Guid id, string userId, OptimizationJobStatus status, OptimizationResult? result = null, string? error = null)
    {
        if (!_entries.TryGetValue(id, out var current) || current.UserId != userId) return false;
        _entries[id] = new JobEntry(userId, status, result, error);
        return true;
    }

    public OptimizationJobDto? Get(Guid id, string userId)
    {
        if (!_entries.TryGetValue(id, out var entry) || entry.UserId != userId) return null;
        return new OptimizationJobDto(id, entry.Status, entry.Result, entry.Error);
    }

    private sealed record JobEntry(string UserId, OptimizationJobStatus Status, OptimizationResult? Result, string? Error);
}

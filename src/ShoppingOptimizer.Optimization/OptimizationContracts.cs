namespace ShoppingOptimizer.Optimization;

public enum DeliveryConditionType
{
    Always,
    StoreOrderValue,
    CategoryOrderValue
}

public enum ComparisonOperator
{
    GreaterThan,
    GreaterThanOrEqual,
    Equal,
    LessThan,
    LessThanOrEqual
}

public sealed record CartLine(string ProductCode, int Quantity);

public sealed record OfferSnapshot(
    string ProductCode,
    int StoreId,
    string StoreName,
    string CategoryCode,
    decimal UnitPrice,
    int StockQuantity);

public sealed record DeliveryRuleSnapshot(
    int Id,
    string RuleCode,
    int StoreId,
    string Name,
    decimal DeliveryCost,
    int Priority,
    bool IsActive,
    DeliveryConditionType ConditionType,
    ComparisonOperator? Operator,
    decimal? Value,
    string? CategoryCode);

public sealed record OptimizationSnapshot(
    IReadOnlyCollection<CartLine> CartLines,
    IReadOnlyCollection<OfferSnapshot> Offers,
    IReadOnlyCollection<DeliveryRuleSnapshot> DeliveryRules);

public sealed record AllocatedItem(
    string ProductCode,
    string CategoryCode,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record StoreOptimization(
    int StoreId,
    string StoreName,
    IReadOnlyList<AllocatedItem> Items,
    decimal ProductTotal,
    int DeliveryRuleId,
    string DeliveryRuleCode,
    string DeliveryRuleName,
    decimal DeliveryCost);

public sealed record OptimizationResult(
    IReadOnlyList<StoreOptimization> Stores,
    decimal ProductTotal,
    decimal DeliveryTotal,
    decimal TotalCost,
    decimal ElapsedSeconds,
    int StoreCount);

public sealed class NoFeasibleOptimizationException(string message) : Exception(message);

using ShoppingOptimizer.Domain;

namespace ShoppingOptimizer.Application;

public sealed record UpdateOfferRequest(string ProductCode, string StoreCode, decimal UnitPrice, int StockQuantity);

public sealed record UpdateDeliveryRuleRequest(
    string StoreCode,
    string RuleCode,
    string Name,
    decimal DeliveryCost,
    int Priority,
    bool IsActive,
    DeliveryConditionType ConditionType,
    ComparisonOperator? Operator,
    decimal? Value,
    string? CategoryCode);

public sealed record ImportSummary(int AddedProducts, int UpdatedProducts, int AddedOffers, int UpdatedOffers, int AddedRules, int UpdatedRules);

public sealed record AdminProductDto(int Id, string ProductCode, string Name, string CategoryName);
public sealed record AdminStoreDto(string StoreCode, string Name, int OfferCount, int RuleCount);
public sealed record AdminOfferDto(string ProductCode, string ProductName, string StoreCode, string StoreName, decimal UnitPrice, int StockQuantity);
public sealed record AdminDeliveryRuleDto(string StoreCode, string StoreName, string RuleCode, string Name,
    decimal DeliveryCost, int Priority, bool IsActive, DeliveryConditionType ConditionType,
    ComparisonOperator? Operator, decimal? Value, string? CategoryCode, int? CategoryId);

public interface IAdministrationReadService
{
    Task<IReadOnlyList<AdminProductDto>> GetProductsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminStoreDto>> GetStoresAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminOfferDto>> GetOffersAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminDeliveryRuleDto>> GetDeliveryRulesAsync(CancellationToken cancellationToken);
}

public interface IAdministrationService
{
    Task UpdateOfferAsync(UpdateOfferRequest request, CancellationToken cancellationToken);
    Task UpdateDeliveryRuleAsync(UpdateDeliveryRuleRequest request, CancellationToken cancellationToken);
    Task<int> GetEmailThresholdAsync(CancellationToken cancellationToken);
    Task SetEmailThresholdAsync(int seconds, CancellationToken cancellationToken);
    Task<ImportSummary> ImportWorkbookAsync(Stream workbook, CancellationToken cancellationToken);
}

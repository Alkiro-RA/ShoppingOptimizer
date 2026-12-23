namespace ShoppingOptimizer.Application;

public sealed record CartEstimateItemRequest(int ProductId, int Quantity);

public sealed record CartEstimateItemDto(
    int ProductId,
    string ProductCode,
    string ProductName,
    int Quantity,
    decimal AverageUnitPrice,
    decimal LineTotal,
    int AvailableQuantity);

public sealed record CartEstimateDto(
    IReadOnlyList<CartEstimateItemDto> Items,
    decimal ProductTotal,
    decimal DeliveryUpperBound,
    decimal TotalUpperBound,
    int StoreCount);

public interface ICartEstimateService
{
    Task<CartEstimateDto> EstimateAsync(IReadOnlyCollection<CartEstimateItemRequest> items, CancellationToken cancellationToken);
}

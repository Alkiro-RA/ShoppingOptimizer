namespace ShoppingOptimizer.Application;

public sealed record ProductCardDto(
    int Id,
    string ProductCode,
    string Name,
    string CategoryCode,
    string CategoryName,
    decimal? LowestUnitPrice,
    long AvailableQuantity);

public sealed record CategoryDto(string CategoryCode, string Name);

public sealed record ProductCatalogPageDto(
    IReadOnlyList<ProductCardDto> Products,
    int PageNumber,
    int PageSize,
    int TotalProducts,
    int TotalPages);

public interface IProductCatalogService
{
    const int PageSize = 16;

    Task<ProductCatalogPageDto> SearchAsync(string? query, string? categoryCode, int pageNumber, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProductCardDto>> GetByIdsAsync(IReadOnlyCollection<int> productIds, CancellationToken cancellationToken);
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken);
}

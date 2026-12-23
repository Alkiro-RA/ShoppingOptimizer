using Microsoft.EntityFrameworkCore;
using ShoppingOptimizer.Application;
using ShoppingOptimizer.Infrastructure.Persistence;

namespace ShoppingOptimizer.Infrastructure.Services;

public sealed class ProductCatalogService(ShoppingOptimizerDbContext db) : IProductCatalogService
{
    public async Task<ProductCatalogPageDto> SearchAsync(string? query, string? categoryCode, int pageNumber, CancellationToken cancellationToken)
    {
        var products = ApplyFilters(db.Products.AsNoTracking(), query, categoryCode);
        var totalProducts = await products.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalProducts / (double)IProductCatalogService.PageSize));
        pageNumber = Math.Clamp(pageNumber, 1, totalPages);

        var rows = await ProjectCards(products
                .OrderBy(product => product.Name)
                .ThenBy(product => product.ProductCode)
                .Skip((pageNumber - 1) * IProductCatalogService.PageSize)
                .Take(IProductCatalogService.PageSize))
            .ToListAsync(cancellationToken);

        return new ProductCatalogPageDto(rows, pageNumber, IProductCatalogService.PageSize, totalProducts, totalPages);
    }

    public async Task<IReadOnlyList<ProductCardDto>> GetByIdsAsync(IReadOnlyCollection<int> productIds, CancellationToken cancellationToken)
    {
        if (productIds.Count == 0) return [];

        var ids = productIds.Distinct().ToArray();
        return await ProjectCards(db.Products.AsNoTracking()
                .Where(product => ids.Contains(product.Id))
                .OrderBy(product => product.Name)
                .ThenBy(product => product.ProductCode))
            .ToListAsync(cancellationToken);
    }

    private IQueryable<ShoppingOptimizer.Domain.Product> ApplyFilters(
        IQueryable<ShoppingOptimizer.Domain.Product> products, string? query, string? categoryCode)
    {
        if (!string.IsNullOrWhiteSpace(query))
        {
            var value = query.Trim();
            products = products.Where(product => product.Name.Contains(value) || product.ProductCode.Contains(value));
        }

        if (!string.IsNullOrWhiteSpace(categoryCode))
            products = products.Where(product => product.Category.CategoryCode == categoryCode);

        return products;
    }

    private IQueryable<ProductCardDto> ProjectCards(IQueryable<ShoppingOptimizer.Domain.Product> products) =>
        products.Select(product => new ProductCardDto(
            product.Id,
            product.ProductCode,
            product.Name,
            product.Category.CategoryCode,
            product.Category.Name,
            db.Offers.Where(offer => offer.ProductId == product.Id && offer.StockQuantity > 0)
                .Select(offer => (decimal?)offer.UnitPrice).Min(),
            db.Offers.Where(offer => offer.ProductId == product.Id)
                .Sum(offer => (long)offer.StockQuantity)));

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        await db.Categories.AsNoTracking().OrderBy(category => category.Name)
            .Select(category => new CategoryDto(category.CategoryCode, category.Name))
            .ToArrayAsync(cancellationToken);
}

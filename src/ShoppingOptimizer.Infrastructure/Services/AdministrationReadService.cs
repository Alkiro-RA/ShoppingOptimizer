using Microsoft.EntityFrameworkCore;
using ShoppingOptimizer.Application;
using ShoppingOptimizer.Infrastructure.Persistence;

namespace ShoppingOptimizer.Infrastructure.Services;

public sealed class AdministrationReadService(ShoppingOptimizerDbContext db) : IAdministrationReadService
{
    public async Task<IReadOnlyList<AdminProductDto>> GetProductsAsync(CancellationToken cancellationToken) =>
        await db.Products.AsNoTracking().Include(product => product.Category).OrderBy(product => product.Name)
            .Select(product => new AdminProductDto(product.Id, product.ProductCode, product.Name, product.Category.Name))
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<AdminStoreDto>> GetStoresAsync(CancellationToken cancellationToken) =>
        await db.Stores.AsNoTracking().OrderBy(store => store.Name)
            .Select(store => new AdminStoreDto(store.StoreCode, store.Name,
                db.Offers.Count(offer => offer.StoreId == store.Id), db.DeliveryRules.Count(rule => rule.StoreId == store.Id)))
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<AdminOfferDto>> GetOffersAsync(CancellationToken cancellationToken) =>
        await db.Offers.AsNoTracking().Include(offer => offer.Product).Include(offer => offer.Store)
            .OrderBy(offer => offer.Product.Name).ThenBy(offer => offer.Store.Name)
            .Select(offer => new AdminOfferDto(offer.Product.ProductCode, offer.Product.Name, offer.Store.StoreCode,
                offer.Store.Name, offer.UnitPrice, offer.StockQuantity))
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<AdminDeliveryRuleDto>> GetDeliveryRulesAsync(CancellationToken cancellationToken) =>
        await db.DeliveryRules.AsNoTracking().Include(rule => rule.Store).Include(rule => rule.Category)
            .OrderBy(rule => rule.Store.Name).ThenByDescending(rule => rule.Priority).ThenBy(rule => rule.DeliveryCost).ThenBy(rule => rule.Id)
            .Select(rule => new AdminDeliveryRuleDto(rule.Store.StoreCode, rule.Store.Name, rule.RuleCode, rule.Name,
                rule.DeliveryCost, rule.Priority, rule.IsActive, rule.ConditionType, rule.Operator, rule.Value,
                rule.Category == null ? null : rule.Category.CategoryCode, rule.CategoryId))
            .ToArrayAsync(cancellationToken);
}

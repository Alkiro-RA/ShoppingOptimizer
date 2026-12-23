using Microsoft.EntityFrameworkCore;
using ShoppingOptimizer.Domain;

namespace ShoppingOptimizer.Infrastructure.Persistence;

public static class DevelopmentDataSeeder
{
    private const string SeedMarker = "DemoCatalogSeedVersion";
    private const string SeedVersion = "1";

    public static async Task SeedAsync(ShoppingOptimizerDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.ApplicationSettings.AnyAsync(item => item.Key == SeedMarker && item.Value == SeedVersion, cancellationToken))
            return;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (await db.ApplicationSettings.AnyAsync(item => item.Key == SeedMarker && item.Value == SeedVersion, cancellationToken))
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var data = DemoCatalogDataFactory.Create();
        var categories = await db.Categories.ToDictionaryAsync(item => item.CategoryCode, StringComparer.Ordinal, cancellationToken);
        foreach (var row in data.Categories)
        {
            if (!categories.ContainsKey(row.Code))
                categories.Add(row.Code, new Category(row.Code, row.Name));
        }

        var stores = await db.Stores.ToDictionaryAsync(item => item.StoreCode, StringComparer.Ordinal, cancellationToken);
        foreach (var row in data.Stores)
        {
            if (!stores.ContainsKey(row.Code))
                stores.Add(row.Code, new Store(row.Code, row.Name));
        }

        var products = await db.Products.Include(item => item.Category)
            .ToDictionaryAsync(item => item.ProductCode, StringComparer.Ordinal, cancellationToken);
        foreach (var row in data.Products)
        {
            if (!products.ContainsKey(row.Code))
                products.Add(row.Code, new Product(row.Code, row.Name, categories[row.CategoryCode]));
        }

        var existingOffers = await db.Offers.Include(item => item.Product).Include(item => item.Store)
            .Select(item => new { item.Product.ProductCode, item.Store.StoreCode }).ToListAsync(cancellationToken);
        var offerKeys = existingOffers.Select(item => (item.ProductCode, item.StoreCode)).ToHashSet();
        foreach (var row in data.Offers)
        {
            if (offerKeys.Add((row.ProductCode, row.StoreCode)))
                db.Offers.Add(new Offer(products[row.ProductCode], stores[row.StoreCode], row.UnitPrice, row.StockQuantity));
        }

        var existingRules = await db.DeliveryRules.Include(item => item.Store)
            .Select(item => new { item.Store.StoreCode, item.RuleCode }).ToListAsync(cancellationToken);
        var ruleKeys = existingRules.Select(item => (item.StoreCode, item.RuleCode)).ToHashSet();
        foreach (var row in data.Rules)
        {
            if (!ruleKeys.Add((row.StoreCode, row.Code))) continue;
            var category = row.CategoryCode is null ? null : categories[row.CategoryCode];
            db.DeliveryRules.Add(new DeliveryRule(row.Code, stores[row.StoreCode], row.Name, row.DeliveryCost,
                row.Priority, row.IsActive, row.ConditionType, row.Operator, row.Value, category));
        }

        db.ApplicationSettings.Add(new ApplicationSetting(SeedMarker, SeedVersion));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

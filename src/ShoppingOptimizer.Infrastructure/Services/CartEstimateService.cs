using Microsoft.EntityFrameworkCore;
using ShoppingOptimizer.Application;
using ShoppingOptimizer.Infrastructure.Persistence;

namespace ShoppingOptimizer.Infrastructure.Services;

public sealed class CartEstimateService(ShoppingOptimizerDbContext db) : ICartEstimateService
{
    public async Task<CartEstimateDto> EstimateAsync(IReadOnlyCollection<CartEstimateItemRequest> items, CancellationToken cancellationToken)
    {
        if (items.Count == 0 || items.Any(item => item.ProductId <= 0 || item.Quantity < 1)
            || items.Select(item => item.ProductId).Distinct().Count() != items.Count)
            throw new ArgumentException("Koszyk zawiera nieprawidłowe pozycje.");

        var productIds = items.Select(item => item.ProductId).ToArray();
        var products = await db.Products.AsNoTracking()
            .Where(product => productIds.Contains(product.Id))
            .Select(product => new { product.Id, product.ProductCode, product.Name })
            .ToDictionaryAsync(product => product.Id, cancellationToken);
        if (products.Count != items.Count)
            throw new ArgumentException("Koszyk zawiera produkt, którego nie ma już w katalogu.");

        var offers = await db.Offers.AsNoTracking()
            .Where(offer => productIds.Contains(offer.ProductId) && offer.StockQuantity > 0)
            .Select(offer => new { offer.ProductId, offer.StoreId, offer.UnitPrice, offer.StockQuantity })
            .ToArrayAsync(cancellationToken);

        var resultItems = new List<CartEstimateItemDto>(items.Count);
        var usedStoreIds = new HashSet<int>();
        decimal productTotal = 0;
        foreach (var item in items)
        {
            var available = offers.Where(offer => offer.ProductId == item.ProductId).Sum(offer => (long)offer.StockQuantity);
            if (available < item.Quantity)
                throw new ArgumentException($"Dla produktu {products[item.ProductId].ProductCode} nie ma wystarczającego stanu magazynowego.");

            var remaining = item.Quantity;
            decimal lineTotal = 0;
            foreach (var offer in offers.Where(offer => offer.ProductId == item.ProductId)
                         .OrderBy(offer => offer.UnitPrice).ThenBy(offer => offer.StoreId))
            {
                if (remaining == 0) break;
                var allocated = Math.Min(remaining, offer.StockQuantity);
                lineTotal += offer.UnitPrice * allocated;
                remaining -= allocated;
                usedStoreIds.Add(offer.StoreId);
            }

            productTotal += lineTotal;
            resultItems.Add(new CartEstimateItemDto(item.ProductId, products[item.ProductId].ProductCode,
                products[item.ProductId].Name, item.Quantity, lineTotal / item.Quantity, lineTotal, (int)Math.Min(available, int.MaxValue)));
        }

        var rules = await db.DeliveryRules.AsNoTracking()
            .Where(rule => usedStoreIds.Contains(rule.StoreId) && rule.IsActive)
            .Select(rule => new { rule.StoreId, rule.DeliveryCost })
            .ToArrayAsync(cancellationToken);
        decimal deliveryUpperBound = 0;
        foreach (var storeId in usedStoreIds)
        {
            var storeRules = rules.Where(rule => rule.StoreId == storeId).ToArray();
            if (storeRules.Length == 0)
                throw new InvalidOperationException($"Sklep {storeId} nie ma aktywnej reguły dostawy.");
            deliveryUpperBound += storeRules.Max(rule => rule.DeliveryCost);
        }

        return new CartEstimateDto(resultItems, productTotal, deliveryUpperBound, productTotal + deliveryUpperBound, usedStoreIds.Count);
    }
}

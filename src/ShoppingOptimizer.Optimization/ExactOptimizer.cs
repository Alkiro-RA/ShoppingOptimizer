using System.Diagnostics;

namespace ShoppingOptimizer.Optimization;

/// <summary>Exact branch-and-bound optimizer. It never returns an unproven partial result.</summary>
public sealed class ExactOptimizer
{
    public OptimizationResult Optimize(OptimizationSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var stopwatch = Stopwatch.StartNew();
        var data = Prepare(snapshot);
        var search = new Search(data);
        search.Run();
        stopwatch.Stop();

        if (search.Best is null)
        {
            throw new NoFeasibleOptimizationException("Nie istnieje pełny przydział koszyka do dostępnych ofert.");
        }

        return search.Best.ToResult((decimal)stopwatch.Elapsed.TotalSeconds);
    }

    private static PreparedData Prepare(OptimizationSnapshot snapshot)
    {
        if (snapshot.CartLines.Count == 0)
        {
            throw new ArgumentException("Koszyk musi zawierać co najmniej jedną pozycję.", nameof(snapshot));
        }

        var cart = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var line in snapshot.CartLines)
        {
            if (string.IsNullOrWhiteSpace(line.ProductCode) || line.Quantity < 1 || !cart.TryAdd(line.ProductCode, line.Quantity))
            {
                throw new ArgumentException("Koszyk zawiera pusty kod, nieprawidłową ilość lub powtórzony produkt.", nameof(snapshot));
            }
        }

        var offerKeys = new HashSet<(string ProductCode, int StoreId)>();
        foreach (var offer in snapshot.Offers)
        {
            if (string.IsNullOrWhiteSpace(offer.ProductCode) || string.IsNullOrWhiteSpace(offer.CategoryCode)
                || offer.StoreId <= 0 || string.IsNullOrWhiteSpace(offer.StoreName)
                || offer.UnitPrice < 0 || offer.StockQuantity < 0
                || !offerKeys.Add((offer.ProductCode, offer.StoreId)))
            {
                throw new ArgumentException("Snapshot zawiera nieprawidłową lub zduplikowaną ofertę.", nameof(snapshot));
            }
        }

        var offersByProduct = snapshot.Offers
            .Where(offer => cart.ContainsKey(offer.ProductCode) && offer.StockQuantity > 0)
            .GroupBy(offer => offer.ProductCode, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.OrderBy(offer => offer.UnitPrice).ThenBy(offer => offer.StoreId).ToArray(),
                StringComparer.Ordinal);

        var activeRules = snapshot.DeliveryRules.Where(rule => rule.IsActive).ToArray();
        var ruleIds = new HashSet<int>();
        var ruleCodes = new HashSet<(int StoreId, string RuleCode)>();
        foreach (var rule in snapshot.DeliveryRules)
        {
            if (rule.Id <= 0 || rule.StoreId <= 0 || string.IsNullOrWhiteSpace(rule.RuleCode)
                || string.IsNullOrWhiteSpace(rule.Name) || rule.DeliveryCost < 0
                || !ruleIds.Add(rule.Id) || !ruleCodes.Add((rule.StoreId, rule.RuleCode)))
            {
                throw new ArgumentException("Snapshot zawiera nieprawidłową lub zduplikowaną regułę dostawy.", nameof(snapshot));
            }

            var validCondition = rule.ConditionType switch
            {
                DeliveryConditionType.Always => rule.Operator is null && rule.Value is null && rule.CategoryCode is null,
                DeliveryConditionType.StoreOrderValue => rule.Operator is not null && rule.Value is not null && rule.CategoryCode is null,
                DeliveryConditionType.CategoryOrderValue => rule.Operator is not null && rule.Value is not null && !string.IsNullOrWhiteSpace(rule.CategoryCode),
                _ => false
            };
            if (!validCondition)
            {
                throw new ArgumentException("Snapshot zawiera regułę z niezgodnymi polami warunku.", nameof(snapshot));
            }
        }

        var storesWithOffers = snapshot.Offers.Select(offer => offer.StoreId).Distinct();
        foreach (var storeId in storesWithOffers)
        {
            if (!activeRules.Any(rule => rule.StoreId == storeId && rule.ConditionType == DeliveryConditionType.Always))
            {
                throw new ArgumentException($"Sklep {storeId} nie ma aktywnej reguły domyślnej Always.", nameof(snapshot));
            }
        }

        var products = new List<ProductWork>();
        foreach (var (productCode, quantity) in cart.OrderBy(item => item.Key, StringComparer.Ordinal))
        {
            if (!offersByProduct.TryGetValue(productCode, out var offers)
                || offers.Sum(offer => (long)offer.StockQuantity) < quantity)
            {
                throw new NoFeasibleOptimizationException($"Produkt {productCode} nie ma wystarczającego stanu magazynowego.");
            }

            var categoryCodes = offers.Select(offer => offer.CategoryCode).Distinct(StringComparer.Ordinal).ToArray();
            if (categoryCodes.Length != 1)
            {
                throw new ArgumentException($"Oferty produktu {productCode} wskazują różne kategorie.", nameof(snapshot));
            }

            var remaining = quantity;
            decimal minimumProductCost = 0;
            foreach (var offer in offers)
            {
                var allocated = Math.Min(remaining, offer.StockQuantity);
                minimumProductCost = checked(minimumProductCost + checked(offer.UnitPrice * allocated));
                remaining -= allocated;
                if (remaining == 0) break;
            }

            products.Add(new ProductWork(productCode, categoryCodes[0], quantity, offers, minimumProductCost));
        }

        var rulesByStore = activeRules
            .GroupBy(rule => rule.StoreId)
            .ToDictionary(group => group.Key, group => group.ToArray());

        return new PreparedData(products.ToArray(), rulesByStore);
    }

    private sealed record ProductWork(string ProductCode, string CategoryCode, int Quantity, OfferSnapshot[] Offers, decimal MinimumProductCost);
    private sealed record PreparedData(ProductWork[] Products, IReadOnlyDictionary<int, DeliveryRuleSnapshot[]> RulesByStore);

    private sealed class Search(PreparedData data)
    {
        private readonly Dictionary<int, StoreAccumulator> _stores = [];
        private readonly decimal[] _remainingProductLowerBounds = BuildSuffixBounds(data.Products);

        public Candidate? Best { get; private set; }

        public void Run() => VisitProduct(0, 0m);

        private void VisitProduct(int productIndex, decimal productCost)
        {
            var lowerCost = checked(productCost + _remainingProductLowerBounds[productIndex]);
            foreach (var (storeId, accumulator) in _stores)
            {
                var cheapestPossibleDelivery = data.RulesByStore[storeId].Min(rule => rule.DeliveryCost);
                lowerCost = checked(lowerCost + cheapestPossibleDelivery);
            }

            if (Best is not null && (lowerCost > Best.TotalCost
                || (lowerCost == Best.TotalCost && _stores.Count > Best.Stores.Length)))
            {
                return;
            }

            if (productIndex == data.Products.Length)
            {
                var candidate = BuildCandidate(productCost);
                if (IsBetter(candidate, Best)) Best = candidate;
                return;
            }

            var product = data.Products[productIndex];
            var allocation = new int[product.Offers.Length];
            EnumerateAllocations(productIndex, product, allocation, 0, product.Quantity, productCost);
        }

        private void EnumerateAllocations(int productIndex, ProductWork product, int[] allocation, int offerIndex, int remaining, decimal currentCost)
        {
            if (offerIndex == product.Offers.Length - 1)
            {
                var offer = product.Offers[offerIndex];
                if (remaining > offer.StockQuantity) return;
                allocation[offerIndex] = remaining;
                var nextCost = checked(currentCost + checked(offer.UnitPrice * remaining));
                ApplyAllocation(productIndex, product, allocation, nextCost);
                return;
            }

            var currentOffer = product.Offers[offerIndex];
            var capacityAfter = 0L;
            for (var index = offerIndex + 1; index < product.Offers.Length; index++)
            {
                capacityAfter += product.Offers[index].StockQuantity;
            }

            var minimumHere = (int)Math.Max(0, remaining - capacityAfter);
            var maximumHere = Math.Min(remaining, currentOffer.StockQuantity);
            for (var quantity = maximumHere; quantity >= minimumHere; quantity--)
            {
                allocation[offerIndex] = quantity;
                EnumerateAllocations(productIndex, product, allocation, offerIndex + 1, remaining - quantity,
                    checked(currentCost + checked(currentOffer.UnitPrice * quantity)));
            }
        }

        private void ApplyAllocation(int productIndex, ProductWork product, int[] allocation, decimal productCost)
        {
            var changedStores = new List<(int StoreId, bool WasAdded, AllocatedItem Item)>();
            for (var index = 0; index < allocation.Length; index++)
            {
                var quantity = allocation[index];
                if (quantity == 0) continue;

                var offer = product.Offers[index];
                var wasAdded = !_stores.TryGetValue(offer.StoreId, out var store);
                if (wasAdded)
                {
                    store = new StoreAccumulator(offer.StoreId, offer.StoreName);
                    _stores.Add(offer.StoreId, store);
                }

                var item = new AllocatedItem(product.ProductCode, product.CategoryCode, quantity, offer.UnitPrice,
                    checked(offer.UnitPrice * quantity));
                store!.Items.Add(item);
                store.ProductTotal = checked(store.ProductTotal + item.LineTotal);
                changedStores.Add((offer.StoreId, wasAdded, item));
            }

            VisitProduct(productIndex + 1, productCost);

            foreach (var (storeId, wasAdded, item) in changedStores)
            {
                var store = _stores[storeId];
                store.Items.RemoveAt(store.Items.Count - 1);
                store.ProductTotal -= item.LineTotal;
                if (wasAdded) _stores.Remove(storeId);
            }
        }

        private Candidate BuildCandidate(decimal productCost)
        {
            var stores = _stores.Values.OrderBy(store => store.StoreId).Select(store =>
            {
                var rule = data.RulesByStore[store.StoreId]
                    .Where(candidate => Matches(candidate, store))
                    .OrderByDescending(candidate => candidate.Priority)
                    .ThenBy(candidate => candidate.DeliveryCost)
                    .ThenBy(candidate => candidate.Id)
                    .First();
                return new StoreCandidate(store.StoreId, store.StoreName, store.Items.ToArray(), store.ProductTotal, rule);
            }).ToArray();

            var deliveryCost = stores.Sum(store => store.Rule.DeliveryCost);
            return new Candidate(stores, productCost, deliveryCost, checked(productCost + deliveryCost));
        }

        private static bool Matches(DeliveryRuleSnapshot rule, StoreAccumulator store)
        {
            if (rule.ConditionType == DeliveryConditionType.Always) return true;

            var value = rule.ConditionType == DeliveryConditionType.StoreOrderValue
                ? store.ProductTotal
                : store.Items.Where(item => item.CategoryCode == rule.CategoryCode).Sum(item => item.LineTotal);

            return rule.Operator switch
            {
                ComparisonOperator.GreaterThan => value > rule.Value,
                ComparisonOperator.GreaterThanOrEqual => value >= rule.Value,
                ComparisonOperator.Equal => value == rule.Value,
                ComparisonOperator.LessThan => value < rule.Value,
                ComparisonOperator.LessThanOrEqual => value <= rule.Value,
                _ => false
            };
        }

        private static bool IsBetter(Candidate candidate, Candidate? incumbent)
        {
            if (incumbent is null) return true;
            var comparison = candidate.TotalCost.CompareTo(incumbent.TotalCost);
            if (comparison != 0) return comparison < 0;
            comparison = candidate.Stores.Length.CompareTo(incumbent.Stores.Length);
            if (comparison != 0) return comparison < 0;

            for (var index = 0; index < candidate.Stores.Length; index++)
            {
                comparison = candidate.Stores[index].StoreId.CompareTo(incumbent.Stores[index].StoreId);
                if (comparison != 0) return comparison < 0;
            }

            return false;
        }

        private static decimal[] BuildSuffixBounds(ProductWork[] products)
        {
            var bounds = new decimal[products.Length + 1];
            for (var index = products.Length - 1; index >= 0; index--)
            {
                bounds[index] = checked(bounds[index + 1] + products[index].MinimumProductCost);
            }

            return bounds;
        }
    }

    private sealed class StoreAccumulator(int storeId, string storeName)
    {
        public int StoreId { get; } = storeId;
        public string StoreName { get; } = storeName;
        public List<AllocatedItem> Items { get; } = [];
        public decimal ProductTotal { get; set; }
    }

    private sealed record StoreCandidate(int StoreId, string StoreName, AllocatedItem[] Items, decimal ProductTotal, DeliveryRuleSnapshot Rule);

    private sealed record Candidate(StoreCandidate[] Stores, decimal ProductTotal, decimal DeliveryTotal, decimal TotalCost)
    {
        public OptimizationResult ToResult(decimal elapsedSeconds)
        {
            var storeResults = Stores.Select(store => new StoreOptimization(
                store.StoreId,
                store.StoreName,
                store.Items,
                store.ProductTotal,
                store.Rule.Id,
                store.Rule.RuleCode,
                store.Rule.Name,
                store.Rule.DeliveryCost)).ToArray();

            return new OptimizationResult(storeResults, ProductTotal, DeliveryTotal, TotalCost, elapsedSeconds, Stores.Length);
        }
    }
}

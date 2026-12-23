using ShoppingOptimizer.Optimization;

namespace ShoppingOptimizer.Optimization.Tests;

public sealed class ExactOptimizerTests
{
    [Fact]
    public void SplitsQuantityWhenThatIsCheapestCompleteAllocation()
    {
        var snapshot = new OptimizationSnapshot(
            [new CartLine("P1", 2)],
            [new OfferSnapshot("P1", 1, "Sklep 1", "C1", 1m, 1), new OfferSnapshot("P1", 2, "Sklep 2", "C1", 2m, 1)],
            [Always(1, 1, 4m), Always(2, 2, 0m)]);

        var result = new ExactOptimizer().Optimize(snapshot);

        Assert.Equal(7m, result.TotalCost);
        Assert.Equal(2, result.StoreCount);
        Assert.All(result.Stores, store => Assert.Equal(1, store.Items.Single().Quantity));
    }

    [Fact]
    public void UsesHighestPriorityMatchingRuleAndStoreLocalCategoryValue()
    {
        var snapshot = new OptimizationSnapshot(
            [new CartLine("P1", 2), new CartLine("P2", 1)],
            [new OfferSnapshot("P1", 1, "Sklep 1", "A", 5m, 2), new OfferSnapshot("P2", 1, "Sklep 1", "B", 3m, 1)],
            [
                Always(1, 1, 12m),
                new DeliveryRuleSnapshot(2, "RULE-CAT", 1, "Kategoria A od 10", 1m, 5, true,
                    DeliveryConditionType.CategoryOrderValue, ComparisonOperator.GreaterThanOrEqual, 10m, "A"),
                new DeliveryRuleSnapshot(3, "RULE-STORE", 1, "Sklep od 10", 2m, 5, true,
                    DeliveryConditionType.StoreOrderValue, ComparisonOperator.GreaterThanOrEqual, 10m, null)
            ]);

        var result = new ExactOptimizer().Optimize(snapshot);

        Assert.Equal(13m, result.Stores.Single().ProductTotal);
        Assert.Equal(1m, result.DeliveryTotal);
        Assert.Equal(2, result.Stores.Single().DeliveryRuleId);
    }

    [Fact]
    public void ChoosesLowestStoreIdWhenCostAndStoreCountTie()
    {
        var snapshot = new OptimizationSnapshot(
            [new CartLine("P1", 1)],
            [new OfferSnapshot("P1", 20, "Sklep 20", "C1", 2m, 1), new OfferSnapshot("P1", 10, "Sklep 10", "C1", 2m, 1)],
            [Always(1, 20, 0m), Always(2, 10, 0m)]);

        var result = new ExactOptimizer().Optimize(snapshot);

        Assert.Equal(10, result.Stores.Single().StoreId);
    }

    [Fact]
    public void DeliveryRuleSelectionUsesPriorityThenCostThenInternalId()
    {
        var snapshot = new OptimizationSnapshot(
            [new CartLine("P1", 1)],
            [new OfferSnapshot("P1", 1, "Sklep 1", "C1", 2m, 1)],
            [
                Always(1, 1, 0m),
                new DeliveryRuleSnapshot(9, "EXPENSIVE", 1, "Droższa reguła o niższym priorytecie", 1m, 5, true,
                    DeliveryConditionType.StoreOrderValue, ComparisonOperator.GreaterThanOrEqual, 0m, null),
                new DeliveryRuleSnapshot(7, "LOW-ID", 1, "Niższe ID", 6m, 8, true,
                    DeliveryConditionType.StoreOrderValue, ComparisonOperator.GreaterThanOrEqual, 0m, null),
                new DeliveryRuleSnapshot(4, "LOWEST-ID", 1, "Najniższe ID", 6m, 8, true,
                    DeliveryConditionType.StoreOrderValue, ComparisonOperator.GreaterThanOrEqual, 0m, null)
            ]);

        var result = new ExactOptimizer().Optimize(snapshot);

        Assert.Equal(4, result.Stores.Single().DeliveryRuleId);
    }

    [Fact]
    public void RejectsSnapshotWhenWholeCartCannotBeSupplied()
    {
        var snapshot = new OptimizationSnapshot(
            [new CartLine("P1", 3)],
            [new OfferSnapshot("P1", 1, "Sklep 1", "C1", 2m, 2)],
            [Always(1, 1, 0m)]);

        Assert.Throws<NoFeasibleOptimizationException>(() => new ExactOptimizer().Optimize(snapshot));
    }

    [Fact]
    public void MatchesIndependentExhaustiveOracleForSmallInstances()
    {
        var random = new Random(4711);
        for (var trial = 0; trial < 80; trial++)
        {
            var storeCount = random.Next(2, 4);
            var productCount = random.Next(1, 4);
            var lines = Enumerable.Range(1, productCount)
                .Select(product => new CartLine($"P{product}", random.Next(1, 4))).ToArray();
            var offers = new List<OfferSnapshot>();
            var rules = new List<DeliveryRuleSnapshot>();

            for (var store = 1; store <= storeCount; store++)
            {
                rules.Add(Always(store, store, random.Next(0, 5)));
                for (var product = 1; product <= productCount; product++)
                {
                    if (random.NextDouble() < 0.8)
                    {
                        offers.Add(new OfferSnapshot($"P{product}", store, $"Sklep {store}", product % 2 == 0 ? "B" : "A",
                            random.Next(1, 8), random.Next(0, 4)));
                    }
                }
            }

            if (lines.Any(line => offers.Where(offer => offer.ProductCode == line.ProductCode).Sum(offer => offer.StockQuantity) < line.Quantity))
            {
                continue;
            }

            for (var store = 1; store <= storeCount; store++)
            {
                rules.Add(new DeliveryRuleSnapshot(100 + store, $"CAT-{store}", store, "Reguła kategorii", 0m,
                    2, true, DeliveryConditionType.CategoryOrderValue, ComparisonOperator.GreaterThanOrEqual,
                    7m, "A"));
            }

            var snapshot = new OptimizationSnapshot(lines, offers, rules);
            var expected = BruteForce(snapshot);
            var actual = new ExactOptimizer().Optimize(snapshot);

            Assert.Equal(expected.TotalCost, actual.TotalCost);
            Assert.Equal(expected.StoreCount, actual.StoreCount);
            Assert.Equal(expected.StoreIds, actual.Stores.Select(store => store.StoreId).ToArray());
        }
    }

    private static DeliveryRuleSnapshot Always(int id, int storeId, decimal cost) =>
        new(id, $"ALWAYS-{storeId}", storeId, "Standardowa", cost, -100, true,
            DeliveryConditionType.Always, null, null, null);

    private static OracleResult BruteForce(OptimizationSnapshot snapshot)
    {
        var products = snapshot.CartLines.OrderBy(line => line.ProductCode, StringComparer.Ordinal).ToArray();
        var assignments = new Dictionary<(string ProductCode, int StoreId), int>();
        OracleResult? best = null;

        void EnumerateProduct(int productIndex)
        {
            if (productIndex == products.Length)
            {
                var storeIds = assignments.Where(pair => pair.Value > 0).Select(pair => pair.Key.StoreId).Distinct().Order().ToArray();
                decimal productCost = 0;
                foreach (var pair in assignments.Where(pair => pair.Value > 0))
                {
                    var offer = snapshot.Offers.Single(candidate => candidate.ProductCode == pair.Key.ProductCode && candidate.StoreId == pair.Key.StoreId);
                    productCost += offer.UnitPrice * pair.Value;
                }

                decimal deliveryCost = 0;
                foreach (var storeId in storeIds)
                {
                    var storeItems = assignments.Where(pair => pair.Key.StoreId == storeId && pair.Value > 0).ToArray();
                    var storeValue = storeItems.Sum(pair => snapshot.Offers.Single(offer => offer.ProductCode == pair.Key.ProductCode && offer.StoreId == storeId).UnitPrice * pair.Value);
                    var matchingRules = snapshot.DeliveryRules.Where(rule => rule.StoreId == storeId && rule.IsActive).Where(rule =>
                    {
                        if (rule.ConditionType == DeliveryConditionType.Always) return true;
                        var value = rule.ConditionType == DeliveryConditionType.StoreOrderValue
                            ? storeValue
                            : storeItems.Where(pair => snapshot.Offers.Single(offer => offer.ProductCode == pair.Key.ProductCode && offer.StoreId == storeId).CategoryCode == rule.CategoryCode)
                                .Sum(pair => snapshot.Offers.Single(offer => offer.ProductCode == pair.Key.ProductCode && offer.StoreId == storeId).UnitPrice * pair.Value);
                        return rule.Operator switch
                        {
                            ComparisonOperator.GreaterThan => value > rule.Value,
                            ComparisonOperator.GreaterThanOrEqual => value >= rule.Value,
                            ComparisonOperator.Equal => value == rule.Value,
                            ComparisonOperator.LessThan => value < rule.Value,
                            ComparisonOperator.LessThanOrEqual => value <= rule.Value,
                            _ => false
                        };
                    }).OrderByDescending(rule => rule.Priority).ThenBy(rule => rule.DeliveryCost).ThenBy(rule => rule.Id).First();
                    deliveryCost += matchingRules.DeliveryCost;
                }

                var candidate = new OracleResult(productCost + deliveryCost, storeIds.Length, storeIds);
                if (best is null || candidate.TotalCost < best.TotalCost
                    || (candidate.TotalCost == best.TotalCost && candidate.StoreCount < best.StoreCount)
                    || (candidate.TotalCost == best.TotalCost && candidate.StoreCount == best.StoreCount && Compare(candidate.StoreIds, best.StoreIds) < 0))
                {
                    best = candidate;
                }

                return;
            }

            var line = products[productIndex];
            var productOffers = snapshot.Offers.Where(offer => offer.ProductCode == line.ProductCode).OrderBy(offer => offer.StoreId).ToArray();
            void Allocate(int offerIndex, int remaining)
            {
                if (offerIndex == productOffers.Length)
                {
                    if (remaining == 0) EnumerateProduct(productIndex + 1);
                    return;
                }

                var offer = productOffers[offerIndex];
                for (var quantity = 0; quantity <= Math.Min(remaining, offer.StockQuantity); quantity++)
                {
                    assignments[(line.ProductCode, offer.StoreId)] = quantity;
                    Allocate(offerIndex + 1, remaining - quantity);
                }

                assignments.Remove((line.ProductCode, offer.StoreId));
            }

            Allocate(0, line.Quantity);
        }

        EnumerateProduct(0);
        return best ?? throw new NoFeasibleOptimizationException("Oracle: brak rozwiązania.");
    }

    private static int Compare(int[] left, int[] right)
    {
        for (var index = 0; index < left.Length; index++)
        {
            var comparison = left[index].CompareTo(right[index]);
            if (comparison != 0) return comparison;
        }

        return 0;
    }

    private sealed record OracleResult(decimal TotalCost, int StoreCount, int[] StoreIds);
}

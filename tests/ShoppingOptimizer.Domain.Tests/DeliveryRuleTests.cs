using ShoppingOptimizer.Domain;

namespace ShoppingOptimizer.Domain.Tests;

public sealed class DeliveryRuleTests
{
    [Fact]
    public void OfferRejectsNegativePriceOrStock()
    {
        var product = new Product("P1", "Produkt", new Category("C1", "Kategoria"));
        var store = new Store("S1", "Sklep");

        Assert.Throws<ArgumentOutOfRangeException>(() => new Offer(product, store, -0.01m, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Offer(product, store, 1m, -1));
    }

    [Fact]
    public void DeliveryRuleRequiresConditionFieldsForItsType()
    {
        var store = new Store("S1", "Sklep");

        Assert.Throws<ArgumentException>(() => new DeliveryRule("R1", store, "Reguła", 1m, 1, true,
            DeliveryConditionType.StoreOrderValue));
        Assert.Throws<ArgumentException>(() => new DeliveryRule("R2", store, "Reguła", 1m, 1, true,
            DeliveryConditionType.Always, ComparisonOperator.Equal, 0m));
    }

    [Fact]
    public void RuleSetRequiresActiveAlwaysBelowConditionalRules()
    {
        var store = new Store("S1", "Sklep");
        var fallback = new DeliveryRule("FALLBACK", store, "Standardowa", 8m, -10, true,
            DeliveryConditionType.Always);
        var conditional = new DeliveryRule("FREE", store, "Darmowa od 50", 0m, 5, true,
            DeliveryConditionType.StoreOrderValue, ComparisonOperator.GreaterThanOrEqual, 50m);

        DeliveryRuleSetValidator.ValidateForStore([fallback, conditional]);

        Assert.Throws<InvalidOperationException>(() => DeliveryRuleSetValidator.ValidateForStore([conditional]));
        Assert.Throws<InvalidOperationException>(() => DeliveryRuleSetValidator.ValidateForStore([
            new DeliveryRule("HIGH-FALLBACK", store, "Standardowa", 8m, 5, true, DeliveryConditionType.Always),
            conditional]));
    }
}

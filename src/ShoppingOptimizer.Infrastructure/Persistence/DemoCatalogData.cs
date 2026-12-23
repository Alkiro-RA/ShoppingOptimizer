using ShoppingOptimizer.Domain;

namespace ShoppingOptimizer.Infrastructure.Persistence;

public sealed record DemoCategoryRow(string Code, string Name);
public sealed record DemoStoreRow(string Code, string Name);
public sealed record DemoProductRow(string Code, string Name, string CategoryCode);
public sealed record DemoOfferRow(string ProductCode, string StoreCode, decimal UnitPrice, int StockQuantity);
public sealed record DemoRuleRow(
    string Code,
    string StoreCode,
    string Name,
    decimal DeliveryCost,
    int Priority,
    bool IsActive,
    DeliveryConditionType ConditionType,
    ComparisonOperator? Operator = null,
    decimal? Value = null,
    string? CategoryCode = null);

public sealed record DemoCatalogData(
    IReadOnlyList<DemoCategoryRow> Categories,
    IReadOnlyList<DemoStoreRow> Stores,
    IReadOnlyList<DemoProductRow> Products,
    IReadOnlyList<DemoOfferRow> Offers,
    IReadOnlyList<DemoRuleRow> Rules);

public static class DemoCatalogDataFactory
{
    private static readonly string[] CategoryNames =
    [
        "Napoje", "Kawa i herbata", "Produkty mleczne", "Pieczywo", "Warzywa", "Owoce", "Mięso",
        "Ryby i owoce morza", "Produkty zbożowe", "Makaron", "Ryż i kasze", "Konserwy", "Przyprawy",
        "Oleje i octy", "Słodycze", "Przekąski", "Mrożonki", "Gotowe dania", "Produkty śniadaniowe",
        "Sosy", "Produkty do pieczenia", "Dania wegetariańskie", "Dania wegańskie", "Produkty bezglutenowe",
        "Woda", "Soki", "Napoje gazowane", "Napoje roślinne", "Jogurty", "Sery", "Jaja", "Wędliny",
        "Drób", "Produkty sezonowe", "Produkty ekologiczne", "Artykuły dla dzieci", "Karma dla zwierząt",
        "Higiena", "Chemia gospodarcza", "Pielęgnacja", "Papier i chusteczki", "Akcesoria kuchenne",
        "Bakalie", "Orzechy", "Nasiona", "Miód i dżemy", "Pieczywo chrupkie", "Produkty instant",
        "Produkty lokalne", "Artykuły domowe"
    ];

    private static readonly string[] StoreNames =
    [
        "Market Północ", "Sklep Nad Rzeką", "Delikatesy Miejskie", "Market Słoneczny", "Sklep Rodzinny",
        "Hala Zakupowa", "Market Zielony", "Delikatesy Centralne", "Sklep Osiedlowy", "Market Południe"
    ];

    private static readonly int[] RuleCounts = [1, 2, 2, 1, 3, 2, 2, 4, 1, 2];

    public static DemoCatalogData Create()
    {
        var categories = CategoryNames.Select((name, index) =>
            new DemoCategoryRow($"DEMO-CAT-{index + 1:00}", name)).ToArray();
        var stores = StoreNames.Select((name, index) =>
            new DemoStoreRow($"DEMO-STORE-{index + 1:00}", name)).ToArray();
        var products = Enumerable.Range(1, 1000).Select(index =>
        {
            var category = categories[(index - 1) % categories.Length];
            return new DemoProductRow($"DEMO-PROD-{index:0000}", $"Produkt testowy {index:0000} — {category.Name}", category.Code);
        }).ToArray();

        var random = new Random(20261222);
        var offers = new List<DemoOfferRow>(4000);
        foreach (var product in products)
        {
            var selectedStores = Enumerable.Range(0, stores.Length).OrderBy(_ => random.Next()).Take(random.Next(3, 6)).ToArray();
            var basePrice = random.Next(99, 5000);
            for (var index = 0; index < selectedStores.Length; index++)
            {
                var store = stores[selectedStores[index]];
                var stock = index == 0 ? random.Next(5, 40) : random.Next(0, 40);
                var cents = Math.Max(49, basePrice + random.Next(-180, 181));
                offers.Add(new DemoOfferRow(product.Code, store.Code, cents / 100m, stock));
            }
        }

        var rules = new List<DemoRuleRow>();
        for (var storeIndex = 0; storeIndex < stores.Length; storeIndex++)
        {
            var store = stores[storeIndex];
            rules.Add(new DemoRuleRow("DEFAULT", store.Code, "Dostawa standardowa", 8.99m, 0, true,
                DeliveryConditionType.Always));

            for (var ruleIndex = 1; ruleIndex < RuleCounts[storeIndex]; ruleIndex++)
            {
                var category = categories[(storeIndex * 7 + ruleIndex * 11) % categories.Length];
                var isCategoryRule = ruleIndex % 2 == 0;
                var isActive = ruleIndex % 3 != 0;
                rules.Add(isCategoryRule
                    ? new DemoRuleRow($"PROMO-{ruleIndex:00}", store.Code, $"Promocja: {category.Name}", 2.49m,
                        10 + ruleIndex, isActive, DeliveryConditionType.CategoryOrderValue,
                        ComparisonOperator.GreaterThanOrEqual, 40m, category.Code)
                    : new DemoRuleRow($"ORDER-{ruleIndex:00}", store.Code, "Darmowa dostawa od 150 zł", 0m,
                        10 + ruleIndex, isActive, DeliveryConditionType.StoreOrderValue,
                        ComparisonOperator.GreaterThanOrEqual, 150m));
            }
        }

        return new DemoCatalogData(categories, stores, products, offers, rules);
    }
}

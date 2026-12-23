using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using ShoppingOptimizer.Application;
using ShoppingOptimizer.Domain;
using ShoppingOptimizer.Infrastructure.Persistence;

namespace ShoppingOptimizer.Infrastructure.Services;

public sealed class AdministrationService(ShoppingOptimizerDbContext db) : IAdministrationService
{
    private const string EmailThresholdKey = "EmailThresholdSeconds";

    public async Task UpdateOfferAsync(UpdateOfferRequest request, CancellationToken cancellationToken)
    {
        var offer = await db.Offers.Include(item => item.Product).Include(item => item.Store)
            .SingleOrDefaultAsync(item => item.Product.ProductCode == request.ProductCode && item.Store.StoreCode == request.StoreCode,
                cancellationToken)
            ?? throw new KeyNotFoundException("Nie znaleziono oferty dla podanego produktu i sklepu.");
        offer.SetPriceAndStock(request.UnitPrice, request.StockQuantity);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateDeliveryRuleAsync(UpdateDeliveryRuleRequest request, CancellationToken cancellationToken)
    {
        var rule = await db.DeliveryRules.Include(item => item.Store).Include(item => item.Category)
            .SingleOrDefaultAsync(item => item.Store.StoreCode == request.StoreCode && item.RuleCode == request.RuleCode,
                cancellationToken)
            ?? throw new KeyNotFoundException("Nie znaleziono reguły dostawy.");

        Category? category = null;
        if (request.CategoryCode is not null)
        {
            category = await db.Categories.SingleOrDefaultAsync(item => item.CategoryCode == request.CategoryCode, cancellationToken)
                ?? throw new KeyNotFoundException("Nie znaleziono kategorii wskazanej w regule.");
        }

        rule.Edit(request.Name, request.DeliveryCost, request.Priority, request.IsActive,
            request.ConditionType, request.Operator, request.Value, category);
        var rules = await db.DeliveryRules.Where(item => item.StoreId == rule.StoreId).ToArrayAsync(cancellationToken);
        DeliveryRuleSetValidator.ValidateForStore(rules);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> GetEmailThresholdAsync(CancellationToken cancellationToken)
    {
        var setting = await db.ApplicationSettings.AsNoTracking().SingleOrDefaultAsync(item => item.Key == EmailThresholdKey,
            cancellationToken);
        return setting is null ? 10 : int.Parse(setting.Value, CultureInfo.InvariantCulture);
    }

    public async Task SetEmailThresholdAsync(int seconds, CancellationToken cancellationToken)
    {
        if (seconds < 1) throw new ArgumentOutOfRangeException(nameof(seconds), "Próg musi wynosić co najmniej 1 sekundę.");
        var setting = await db.ApplicationSettings.SingleOrDefaultAsync(item => item.Key == EmailThresholdKey, cancellationToken);
        if (setting is null)
        {
            db.ApplicationSettings.Add(new ApplicationSetting(EmailThresholdKey, seconds.ToString(CultureInfo.InvariantCulture)));
        }
        else
        {
            setting.SetValue(seconds.ToString(CultureInfo.InvariantCulture));
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<ImportSummary> ImportWorkbookAsync(Stream workbook, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(workbook);
        var parsed = WorkbookParser.Parse(workbook);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var categories = await db.Categories.ToDictionaryAsync(item => item.CategoryCode, StringComparer.Ordinal, cancellationToken);
        var stores = await db.Stores.ToDictionaryAsync(item => item.StoreCode, StringComparer.Ordinal, cancellationToken);
        var products = await db.Products.Include(item => item.Category)
            .ToDictionaryAsync(item => item.ProductCode, StringComparer.Ordinal, cancellationToken);

        var addedProducts = 0;
        var updatedProducts = 0;
        foreach (var row in parsed.Categories)
        {
            if (categories.TryGetValue(row.CategoryCode, out var category)) category.Rename(row.Name);
            else categories.Add(row.CategoryCode, AddCategory(row));
        }

        foreach (var row in parsed.Stores)
        {
            if (stores.TryGetValue(row.StoreCode, out var store)) store.Rename(row.Name);
            else stores.Add(row.StoreCode, AddStore(row));
        }

        foreach (var row in parsed.Products)
        {
            if (!categories.TryGetValue(row.CategoryCode, out var category))
                throw new InvalidDataException($"Produkt {row.ProductCode} wskazuje nieznaną kategorię {row.CategoryCode}.");
            if (products.TryGetValue(row.ProductCode, out var product))
            {
                product.Rename(row.Name);
                product.ChangeCategory(category);
                updatedProducts++;
            }
            else
            {
                products.Add(row.ProductCode, AddProduct(row, category));
                addedProducts++;
            }
        }

        var offers = await db.Offers.Include(item => item.Product).Include(item => item.Store)
            .ToDictionaryAsync(item => (item.Product.ProductCode, item.Store.StoreCode), cancellationToken);
        var addedOffers = 0;
        var updatedOffers = 0;
        foreach (var row in parsed.Offers)
        {
            if (!products.TryGetValue(row.ProductCode, out var product))
                throw new InvalidDataException($"Oferta wskazuje nieznany produkt {row.ProductCode}.");
            if (!stores.TryGetValue(row.StoreCode, out var store))
                throw new InvalidDataException($"Oferta wskazuje nieznany sklep {row.StoreCode}.");

            if (offers.TryGetValue((row.ProductCode, row.StoreCode), out var offer))
            {
                offer.SetPriceAndStock(row.UnitPrice, row.StockQuantity);
                updatedOffers++;
            }
            else
            {
                db.Offers.Add(new Offer(product, store, row.UnitPrice, row.StockQuantity));
                addedOffers++;
            }
        }

        var rules = await db.DeliveryRules.Include(item => item.Store).Include(item => item.Category)
            .ToDictionaryAsync(item => (item.Store.StoreCode, item.RuleCode), cancellationToken);
        var addedRules = 0;
        var updatedRules = 0;
        var impactedStoreCodes = new HashSet<string>(parsed.Stores.Select(row => row.StoreCode), StringComparer.Ordinal);
        foreach (var row in parsed.Rules)
        {
            if (!stores.TryGetValue(row.StoreCode, out var store))
                throw new InvalidDataException($"Reguła wskazuje nieznany sklep {row.StoreCode}.");
            Category? category = null;
            if (row.CategoryCode is not null && !categories.TryGetValue(row.CategoryCode, out category))
                throw new InvalidDataException($"Reguła wskazuje nieznaną kategorię {row.CategoryCode}.");

            if (rules.TryGetValue((row.StoreCode, row.RuleCode), out var rule))
            {
                rule.Edit(row.Name, row.DeliveryCost, row.Priority, row.IsActive, row.ConditionType,
                    row.Operator, row.Value, category);
                updatedRules++;
                impactedStoreCodes.Add(row.StoreCode);
            }
            else
            {
                var newRule = new DeliveryRule(row.RuleCode, store, row.Name, row.DeliveryCost, row.Priority,
                    row.IsActive, row.ConditionType, row.Operator, row.Value, category);
                db.DeliveryRules.Add(newRule);
                addedRules++;
                impactedStoreCodes.Add(row.StoreCode);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        var impactedStoreIds = stores.Values.Where(store => impactedStoreCodes.Contains(store.StoreCode))
            .Select(store => store.Id).ToArray();
        foreach (var storeId in impactedStoreIds)
        {
            var storeRules = await db.DeliveryRules.Where(rule => rule.StoreId == storeId).ToArrayAsync(cancellationToken);
            DeliveryRuleSetValidator.ValidateForStore(storeRules);
        }

        await transaction.CommitAsync(cancellationToken);
        return new ImportSummary(addedProducts, updatedProducts, addedOffers, updatedOffers, addedRules, updatedRules);

        Category AddCategory(CategoryRow row)
        {
            var entity = new Category(row.CategoryCode, row.Name);
            db.Categories.Add(entity);
            return entity;
        }

        Store AddStore(StoreRow row)
        {
            var entity = new Store(row.StoreCode, row.Name);
            db.Stores.Add(entity);
            return entity;
        }

        Product AddProduct(ProductRow row, Category category)
        {
            var entity = new Product(row.ProductCode, row.Name, category);
            db.Products.Add(entity);
            return entity;
        }
    }
}

internal static class WorkbookParser
{
    private static readonly string[] CategoryColumns = ["CategoryCode", "Name"];
    private static readonly string[] ProductColumns = ["ProductCode", "Name", "CategoryCode"];
    private static readonly string[] StoreColumns = ["StoreCode", "Name"];
    private static readonly string[] OfferColumns = ["ProductCode", "StoreCode", "UnitPrice", "StockQuantity"];
    private static readonly string[] RuleColumns = ["RuleCode", "StoreCode", "Name", "DeliveryCost", "Priority", "IsActive", "ConditionType", "Operator", "Value", "CategoryCode"];

    public static ParsedWorkbook Parse(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var expectedNames = new[] { "Categories", "Products", "Stores", "Offers", "DeliveryRules" };
        if (workbook.Worksheets.Count != expectedNames.Length || expectedNames.Any(name => !workbook.Worksheets.Contains(name)))
            throw new InvalidDataException("Skoroszyt musi zawierać arkusze Categories, Products, Stores, Offers i DeliveryRules.");

        var categories = Rows(workbook.Worksheet("Categories"), CategoryColumns).Select(row =>
            new CategoryRow(Required(row, "CategoryCode"), Required(row, "Name"))).ToArray();
        var products = Rows(workbook.Worksheet("Products"), ProductColumns).Select(row =>
            new ProductRow(Required(row, "ProductCode"), Required(row, "Name"), Required(row, "CategoryCode"))).ToArray();
        var stores = Rows(workbook.Worksheet("Stores"), StoreColumns).Select(row =>
            new StoreRow(Required(row, "StoreCode"), Required(row, "Name"))).ToArray();
        var offers = Rows(workbook.Worksheet("Offers"), OfferColumns).Select(row =>
            new OfferRow(Required(row, "ProductCode"), Required(row, "StoreCode"), Decimal(row, "UnitPrice"), Int(row, "StockQuantity"))).ToArray();
        var rules = Rows(workbook.Worksheet("DeliveryRules"), RuleColumns).Select(row => ParseRule(row)).ToArray();

        EnsureUnique(categories.Select(row => row.CategoryCode), "CategoryCode");
        EnsureUnique(products.Select(row => row.ProductCode), "ProductCode");
        EnsureUnique(stores.Select(row => row.StoreCode), "StoreCode");
        EnsureUnique(offers.Select(row => $"{row.ProductCode}\0{row.StoreCode}"), "ProductCode+StoreCode");
        EnsureUnique(rules.Select(row => $"{row.StoreCode}\0{row.RuleCode}"), "StoreCode+RuleCode");
        return new ParsedWorkbook(categories, products, stores, offers, rules);
    }

    private static RuleRow ParseRule(Dictionary<string, string> row)
    {
        var condition = EnumValue<DeliveryConditionType>(row, "ConditionType");
        var operatorText = Optional(row, "Operator");
        var valueText = Optional(row, "Value");
        var categoryCode = Optional(row, "CategoryCode");
        ComparisonOperator? @operator = operatorText is null ? null : EnumValue<ComparisonOperator>(row, "Operator");
        decimal? value = valueText is null ? null : Decimal(row, "Value");
        var result = new RuleRow(Required(row, "RuleCode"), Required(row, "StoreCode"), Required(row, "Name"),
            Decimal(row, "DeliveryCost"), Int(row, "Priority"), Boolean(row, "IsActive"), condition,
            @operator, value, categoryCode);
        _ = new DeliveryRule(result.RuleCode, new Store(result.StoreCode, "Walidacja"), result.Name, result.DeliveryCost,
            result.Priority, result.IsActive, result.ConditionType, result.Operator, result.Value,
            result.CategoryCode is null ? null : new Category(result.CategoryCode, "Walidacja"));
        return result;
    }

    private static IEnumerable<Dictionary<string, string>> Rows(IXLWorksheet worksheet, IReadOnlyCollection<string> requiredColumns)
    {
        var headers = worksheet.Row(1).CellsUsed().ToDictionary(cell => cell.GetString().Trim(), cell => cell.Address.ColumnNumber,
            StringComparer.Ordinal);
        if (requiredColumns.Any(column => !headers.ContainsKey(column)))
            throw new InvalidDataException($"Arkusz {worksheet.Name} nie zawiera wymaganych nagłówków.");

        var duplicateHeaders = worksheet.Row(1).CellsUsed().Select(cell => cell.GetString().Trim())
            .GroupBy(header => header, StringComparer.Ordinal).Any(group => group.Count() > 1 || string.IsNullOrWhiteSpace(group.Key));
        if (duplicateHeaders) throw new InvalidDataException($"Arkusz {worksheet.Name} ma puste lub powtórzone nagłówki.");

        foreach (var row in worksheet.RowsUsed().Skip(1))
        {
            if (row.CellsUsed().All(cell => string.IsNullOrWhiteSpace(cell.GetString()))) continue;
            yield return headers.ToDictionary(pair => pair.Key, pair => row.Cell(pair.Value).GetString().Trim(), StringComparer.Ordinal);
        }
    }

    private static string Required(IReadOnlyDictionary<string, string> row, string column) =>
        Optional(row, column) ?? throw new InvalidDataException($"Brak wartości w kolumnie {column}.");

    private static string? Optional(IReadOnlyDictionary<string, string> row, string column) =>
        row.TryGetValue(column, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    private static decimal Decimal(IReadOnlyDictionary<string, string> row, string column)
    {
        var text = Required(row, column);
        var polishCulture = CultureInfo.GetCultureInfo("pl-PL");
        if (text.Contains(',') && !text.Contains('.')
            && decimal.TryParse(text, NumberStyles.Number, polishCulture, out var polishValue)) return polishValue;
        if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
            || decimal.TryParse(text, NumberStyles.Number, polishCulture, out value)) return value;
        throw new InvalidDataException($"Nieprawidłowa liczba w kolumnie {column}: {text}.");
    }

    private static int Int(IReadOnlyDictionary<string, string> row, string column)
    {
        var text = Required(row, column);
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)) return value;
        throw new InvalidDataException($"Nieprawidłowa liczba całkowita w kolumnie {column}: {text}.");
    }

    private static bool Boolean(IReadOnlyDictionary<string, string> row, string column)
    {
        var text = Required(row, column);
        if (bool.TryParse(text, out var value)) return value;
        throw new InvalidDataException($"Nieprawidłowa wartość logiczna w kolumnie {column}: {text}.");
    }

    private static T EnumValue<T>(IReadOnlyDictionary<string, string> row, string column) where T : struct, Enum
    {
        var text = Required(row, column);
        if (Enum.TryParse<T>(text, ignoreCase: false, out var value) && Enum.IsDefined(value)) return value;
        throw new InvalidDataException($"Nieprawidłowa wartość w kolumnie {column}: {text}.");
    }

    private static void EnsureUnique(IEnumerable<string> keys, string label)
    {
        if (keys.GroupBy(key => key, StringComparer.Ordinal).Any(group => group.Count() > 1))
            throw new InvalidDataException($"Skoroszyt zawiera powtórzone klucze {label}.");
    }
}

internal sealed record ParsedWorkbook(CategoryRow[] Categories, ProductRow[] Products, StoreRow[] Stores, OfferRow[] Offers, RuleRow[] Rules);
internal sealed record CategoryRow(string CategoryCode, string Name);
internal sealed record ProductRow(string ProductCode, string Name, string CategoryCode);
internal sealed record StoreRow(string StoreCode, string Name);
internal sealed record OfferRow(string ProductCode, string StoreCode, decimal UnitPrice, int StockQuantity);
internal sealed record RuleRow(string RuleCode, string StoreCode, string Name, decimal DeliveryCost, int Priority,
    bool IsActive, DeliveryConditionType ConditionType, ComparisonOperator? Operator, decimal? Value, string? CategoryCode);

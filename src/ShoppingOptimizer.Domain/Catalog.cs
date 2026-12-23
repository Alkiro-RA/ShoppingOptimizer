namespace ShoppingOptimizer.Domain;

internal static class DomainGuard
{
    public static string Code(string value, string parameterName) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("Kod nie może być pusty.", parameterName) : value.Trim();

    public static string Name(string value, string parameterName) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("Nazwa nie może być pusta.", parameterName) : value.Trim();
}

public sealed class Category
{
    private Category() { }

    public Category(string categoryCode, string name)
    {
        CategoryCode = DomainGuard.Code(categoryCode, nameof(categoryCode));
        Name = DomainGuard.Name(name, nameof(name));
    }

    public int Id { get; private set; }
    public string CategoryCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;

    public void Rename(string name) => Name = DomainGuard.Name(name, nameof(name));

}

public sealed class Product
{
    private Product() { }

    public Product(string productCode, string name, Category category)
    {
        ProductCode = DomainGuard.Code(productCode, nameof(productCode));
        Name = DomainGuard.Name(name, nameof(name));
        Category = category ?? throw new ArgumentNullException(nameof(category));
    }

    public int Id { get; private set; }
    public string ProductCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public int CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;

    public void Rename(string name) => Name = DomainGuard.Name(name, nameof(name));

    public void ChangeCategory(Category category)
    {
        Category = category ?? throw new ArgumentNullException(nameof(category));
        CategoryId = category.Id;
    }
}

public sealed class Store
{
    private Store() { }

    public Store(string storeCode, string name)
    {
        StoreCode = DomainGuard.Code(storeCode, nameof(storeCode));
        Name = DomainGuard.Name(name, nameof(name));
    }

    public int Id { get; private set; }
    public string StoreCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;

    public void Rename(string name) => Name = DomainGuard.Name(name, nameof(name));
}

public sealed class Offer
{
    private Offer() { }

    public Offer(Product product, Store store, decimal unitPrice, int stockQuantity)
    {
        Product = product ?? throw new ArgumentNullException(nameof(product));
        Store = store ?? throw new ArgumentNullException(nameof(store));
        SetPriceAndStock(unitPrice, stockQuantity);
    }

    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public Product Product { get; private set; } = null!;
    public int StoreId { get; private set; }
    public Store Store { get; private set; } = null!;
    public decimal UnitPrice { get; private set; }
    public int StockQuantity { get; private set; }

    public void SetPriceAndStock(decimal unitPrice, int stockQuantity)
    {
        if (unitPrice < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice), "Cena nie może być ujemna.");
        if (stockQuantity < 0) throw new ArgumentOutOfRangeException(nameof(stockQuantity), "Stan nie może być ujemny.");
        UnitPrice = unitPrice;
        StockQuantity = stockQuantity;
    }
}

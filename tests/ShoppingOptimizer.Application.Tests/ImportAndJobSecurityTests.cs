using ClosedXML.Excel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ShoppingOptimizer.Domain;
using ShoppingOptimizer.Infrastructure.Persistence;
using ShoppingOptimizer.Infrastructure.Services;

namespace ShoppingOptimizer.Application.Tests;

public sealed class ImportAndJobSecurityTests
{
    [Fact]
    public async Task ImportUpsertsRowsAndLeavesMissingRecordsUntouched()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ShoppingOptimizerDbContext>().UseSqlite(connection).Options;
        await using var db = new ShoppingOptimizerDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var category = new Category("C1", "Stara kategoria");
        var firstStore = new Store("S1", "Sklep 1");
        var firstProduct = new Product("P1", "Stary produkt", category);
        var omittedProduct = new Product("P-OMIT", "Pozostaje w bazie", category);
        db.AddRange(category, firstStore, firstProduct, omittedProduct);
        db.Offers.AddRange(new Offer(firstProduct, firstStore, 5m, 4), new Offer(omittedProduct, firstStore, 7m, 8));
        db.DeliveryRules.Add(new DeliveryRule("DEFAULT", firstStore, "Standardowa", 9m, -100, true, DeliveryConditionType.Always));
        await db.SaveChangesAsync();

        var workbook = CreateWorkbook(
            [new[] { "C1", "Kategoria" }],
            [new[] { "P1", "Produkt zaktualizowany", "C1" }, new[] { "P2", "Nowy produkt", "C1" }],
            [new[] { "S1", "Sklep 1" }, new[] { "S2", "Sklep 2" }],
            [new[] { "P1", "S1", "0", "0" }, new[] { "P2", "S2", "3,25", "5" }],
            [new[] { "DEFAULT", "S1", "Standardowa", "9", "-100", "true", "Always", "", "", "" },
             new[] { "DEFAULT", "S2", "Standardowa", "8", "-100", "true", "Always", "", "", "" }]);

        var summary = await new AdministrationService(db).ImportWorkbookAsync(workbook, CancellationToken.None);

        Assert.Equal(1, summary.AddedProducts);
        Assert.Equal(1, summary.UpdatedProducts);
        Assert.Equal(1, summary.AddedOffers);
        Assert.Equal(1, summary.UpdatedOffers);
        Assert.Equal(1, summary.AddedRules);
        Assert.Equal(1, summary.UpdatedRules);
        Assert.Equal(3, await db.Products.CountAsync());
        Assert.Equal(3, await db.Offers.CountAsync());
        Assert.Equal(0, await db.Offers.Where(offer => offer.Product.ProductCode == "P1").Select(offer => offer.StockQuantity).SingleAsync());
        Assert.Equal(8, await db.Offers.Where(offer => offer.Product.ProductCode == "P-OMIT").Select(offer => offer.StockQuantity).SingleAsync());
        Assert.Equal(3.25m, await db.Offers.Where(offer => offer.Product.ProductCode == "P2").Select(offer => offer.UnitPrice).SingleAsync());
        Assert.Equal("Produkt zaktualizowany", await db.Products.Where(product => product.ProductCode == "P1").Select(product => product.Name).SingleAsync());
    }

    [Fact]
    public async Task InvalidImportRollsBackEarlierUpdates()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ShoppingOptimizerDbContext>().UseSqlite(connection).Options;
        await using var db = new ShoppingOptimizerDbContext(options);
        await db.Database.EnsureCreatedAsync();
        db.Categories.Add(new Category("C1", "Nazwa początkowa"));
        await db.SaveChangesAsync();

        var workbook = CreateWorkbook(
            [new[] { "C1", "Nazwa po imporcie" }],
            [new[] { "P1", "Produkt", "BRAK" }],
            [], [], []);

        await Assert.ThrowsAsync<InvalidDataException>(() => new AdministrationService(db).ImportWorkbookAsync(workbook, CancellationToken.None));
        db.ChangeTracker.Clear();
        Assert.Equal("Nazwa początkowa", await db.Categories.Select(category => category.Name).SingleAsync());
    }

    [Fact]
    public void InMemoryJobStoreDoesNotExposeAnotherUsersJob()
    {
        var store = new InMemoryOptimizationJobs();
        var id = Guid.NewGuid();
        store.Create(id, "user-1");

        Assert.Equal(ShoppingOptimizer.Application.OptimizationJobStatus.Queued, store.Get(id, "user-1")?.Status);
        Assert.Null(store.Get(id, "user-2"));
    }

    private static MemoryStream CreateWorkbook(string[][] categories, string[][] products, string[][] stores,
        string[][] offers, string[][] rules)
    {
        var stream = new MemoryStream();
        using (var workbook = new XLWorkbook())
        {
            AddSheet(workbook, "Categories", ["CategoryCode", "Name"], categories);
            AddSheet(workbook, "Products", ["ProductCode", "Name", "CategoryCode"], products);
            AddSheet(workbook, "Stores", ["StoreCode", "Name"], stores);
            AddSheet(workbook, "Offers", ["ProductCode", "StoreCode", "UnitPrice", "StockQuantity"], offers);
            AddSheet(workbook, "DeliveryRules", ["RuleCode", "StoreCode", "Name", "DeliveryCost", "Priority", "IsActive", "ConditionType", "Operator", "Value", "CategoryCode"], rules);
            workbook.SaveAs(stream);
        }

        stream.Position = 0;
        return stream;
    }

    private static void AddSheet(XLWorkbook workbook, string name, string[] headers, string[][] rows)
    {
        var worksheet = workbook.Worksheets.Add(name);
        for (var column = 0; column < headers.Length; column++) worksheet.Cell(1, column + 1).Value = headers[column];
        for (var row = 0; row < rows.Length; row++)
        {
            for (var column = 0; column < rows[row].Length; column++) worksheet.Cell(row + 2, column + 1).Value = rows[row][column];
        }
    }
}

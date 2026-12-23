using ClosedXML.Excel;
using ShoppingOptimizer.Infrastructure.Persistence;

var outputDirectory = Path.GetFullPath(args.Length > 0 ? args[0] : "design/sample-data", Environment.CurrentDirectory);
Directory.CreateDirectory(outputDirectory);
var data = DemoCatalogDataFactory.Create();

WriteWorkbook(Path.Combine(outputDirectory, "ShoppingOptimizer-sample-valid.xlsx"), data, invalid: false);
WriteWorkbook(Path.Combine(outputDirectory, "ShoppingOptimizer-sample-invalid.xlsx"), data, invalid: true);
Console.WriteLine($"Zapisano skoroszyty w {outputDirectory}");

static void WriteWorkbook(string path, DemoCatalogData data, bool invalid)
{
    using var workbook = new XLWorkbook();
    AddSheet(workbook, "Categories", ["CategoryCode", "Name"],
        data.Categories.Select(row => new object?[] { row.Code, row.Name }));
    AddSheet(workbook, "Products", ["ProductCode", "Name", "CategoryCode"],
        data.Products.Select(row => new object?[] { row.Code, row.Name, row.CategoryCode }));
    AddSheet(workbook, "Stores", ["StoreCode", "Name"],
        data.Stores.Select(row => new object?[] { row.Code, row.Name }));

    var offerRows = data.Offers.Select((row, index) => new object?[]
    {
        row.ProductCode, row.StoreCode, row.UnitPrice, invalid && index == 0 ? -1 : row.StockQuantity
    });
    AddSheet(workbook, "Offers", ["ProductCode", "StoreCode", "UnitPrice", "StockQuantity"], offerRows);
    AddSheet(workbook, "DeliveryRules",
        ["RuleCode", "StoreCode", "Name", "DeliveryCost", "Priority", "IsActive", "ConditionType", "Operator", "Value", "CategoryCode"],
        data.Rules.Select(row => new object?[]
        {
            row.Code,
            row.StoreCode,
            row.Name,
            row.DeliveryCost,
            row.Priority,
            row.IsActive,
            row.ConditionType.ToString(),
            row.Operator?.ToString(),
            row.Value,
            row.CategoryCode
        }));

    workbook.SaveAs(path);
}

static void AddSheet(XLWorkbook workbook, string name, string[] headers, IEnumerable<object?[]> rows)
{
    var sheet = workbook.Worksheets.Add(name);
    for (var column = 0; column < headers.Length; column++)
        sheet.Cell(1, column + 1).Value = headers[column];

    var rowNumber = 2;
    foreach (var row in rows)
    {
        for (var column = 0; column < row.Length; column++)
            if (row[column] is not null)
                sheet.Cell(rowNumber, column + 1).Value = XLCellValue.FromObject(row[column]);
        rowNumber++;
    }

    var header = sheet.Range(1, 1, 1, headers.Length);
    header.Style.Font.Bold = true;
    header.Style.Fill.BackgroundColor = XLColor.LightBlue;
    sheet.SheetView.FreezeRows(1);
    sheet.Columns().AdjustToContents();
}

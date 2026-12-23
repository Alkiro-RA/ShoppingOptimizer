using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoppingOptimizer.Application;
using ShoppingOptimizer.Domain;

namespace ShoppingOptimizer.Web.Pages.Admin;

[Authorize(Roles = "Administrator")]
public sealed class DeliveryRulesModel(IAdministrationReadService read, IProductCatalogService catalog,
    IAdministrationService write) : PageModel
{
    public IReadOnlyList<AdminDeliveryRuleDto> Rules { get; private set; } = [];
    public IReadOnlyList<CategoryDto> Categories { get; private set; } = [];
    [TempData] public string? Message { get; set; }
    [TempData] public string? Error { get; set; }

    public static string ConditionLabel(DeliveryConditionType conditionType) => conditionType switch
    {
        DeliveryConditionType.Always => "Zawsze",
        DeliveryConditionType.StoreOrderValue => "Wartość zamówienia sklepu",
        DeliveryConditionType.CategoryOrderValue => "Wartość kategorii w sklepie",
        _ => conditionType.ToString()
    };

    public static string OperatorLabel(ComparisonOperator comparisonOperator) => comparisonOperator switch
    {
        ComparisonOperator.GreaterThan => "większa niż",
        ComparisonOperator.GreaterThanOrEqual => "co najmniej",
        ComparisonOperator.Equal => "równa",
        ComparisonOperator.LessThan => "mniejsza niż",
        ComparisonOperator.LessThanOrEqual => "co najwyżej",
        _ => comparisonOperator.ToString()
    };

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Rules = await read.GetDeliveryRulesAsync(cancellationToken);
        Categories = await catalog.GetCategoriesAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostEditAsync(string storeCode, string ruleCode, string name, decimal deliveryCost,
        int priority, bool isActive, DeliveryConditionType conditionType, ComparisonOperator? @operator,
        decimal? value, string? categoryCode, CancellationToken cancellationToken)
    {
        try
        {
            await write.UpdateDeliveryRuleAsync(new UpdateDeliveryRuleRequest(storeCode, ruleCode, name, deliveryCost,
                priority, isActive, conditionType, @operator, value, categoryCode), cancellationToken);
            Message = "Reguła dostawy została zaktualizowana.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or KeyNotFoundException)
        {
            Error = exception.Message;
        }

        return RedirectToPage();
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoppingOptimizer.Application;

namespace ShoppingOptimizer.Web.Pages.Admin;

[Authorize(Roles = "Administrator")]
public sealed class ImportModel(IAdministrationService administration) : PageModel
{
    [BindProperty] public IFormFile? Workbook { get; set; }
    public ImportSummary? Summary { get; private set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (Workbook is null || Workbook.Length == 0)
        {
            Error = "Wybierz skoroszyt XLSX.";
            return Page();
        }
        if (!string.Equals(Path.GetExtension(Workbook.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            Error = "Import obsługuje pliki XLSX.";
            return Page();
        }

        try
        {
            await using var stream = Workbook.OpenReadStream();
            Summary = await administration.ImportWorkbookAsync(stream, cancellationToken);
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException or InvalidOperationException)
        {
            Error = exception.Message;
        }
        catch (Exception)
        {
            Error = "Nie udało się zaimportować skoroszytu. Żadne częściowe zmiany nie zostały zapisane.";
        }

        return Page();
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoppingOptimizer.Application;

namespace ShoppingOptimizer.Web.Pages.Admin;

[Authorize(Roles = "Administrator")]
public sealed class SettingsModel(IAdministrationService settings) : PageModel
{
    [BindProperty] public int EmailThreshold { get; set; } = 10;
    [TempData] public string? Message { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => EmailThreshold = await settings.GetEmailThresholdAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        try
        {
            await settings.SetEmailThresholdAsync(EmailThreshold, cancellationToken);
            Message = "Ustawienie zostało zapisane.";
        }
        catch (ArgumentOutOfRangeException exception)
        {
            Error = exception.Message;
        }

        return RedirectToPage();
    }
}

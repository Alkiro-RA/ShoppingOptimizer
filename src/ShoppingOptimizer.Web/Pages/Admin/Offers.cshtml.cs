using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoppingOptimizer.Application;

namespace ShoppingOptimizer.Web.Pages.Admin;

[Authorize(Roles = "Administrator")]
public sealed class OffersModel(IAdministrationReadService read, IAdministrationService write) : PageModel
{
    public IReadOnlyList<AdminOfferDto> Offers { get; private set; } = [];
    [TempData] public string? Message { get; set; }
    [TempData] public string? Error { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => Offers = await read.GetOffersAsync(cancellationToken);

    public async Task<IActionResult> OnPostUpdateAsync(string productCode, string storeCode, decimal unitPrice,
        int stockQuantity, CancellationToken cancellationToken)
    {
        try
        {
            await write.UpdateOfferAsync(new UpdateOfferRequest(productCode, storeCode, unitPrice, stockQuantity), cancellationToken);
            Message = "Oferta została zaktualizowana.";
        }
        catch (Exception exception) when (exception is ArgumentException or KeyNotFoundException)
        {
            Error = exception.Message;
        }

        return RedirectToPage();
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoppingOptimizer.Application;

namespace ShoppingOptimizer.Web.Pages.Admin;

[Authorize(Roles = "Administrator")]
public sealed class IndexModel(IAdministrationReadService admin, IAdministrationService settings) : PageModel
{
    public int ProductCount { get; private set; }
    public int StoreCount { get; private set; }
    public int OfferCount { get; private set; }
    public int EmailThreshold { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        ProductCount = (await admin.GetProductsAsync(cancellationToken)).Count;
        StoreCount = (await admin.GetStoresAsync(cancellationToken)).Count;
        OfferCount = (await admin.GetOffersAsync(cancellationToken)).Count;
        EmailThreshold = await settings.GetEmailThresholdAsync(cancellationToken);
    }
}

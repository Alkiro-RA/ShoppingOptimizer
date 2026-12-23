using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoppingOptimizer.Application;

namespace ShoppingOptimizer.Web.Pages.Admin;

[Authorize(Roles = "Administrator")]
public sealed class StoresModel(IAdministrationReadService admin) : PageModel
{
    public IReadOnlyList<AdminStoreDto> Stores { get; private set; } = [];
    public async Task OnGetAsync(CancellationToken cancellationToken) => Stores = await admin.GetStoresAsync(cancellationToken);
}

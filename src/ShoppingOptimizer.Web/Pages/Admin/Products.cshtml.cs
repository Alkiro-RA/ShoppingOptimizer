using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoppingOptimizer.Application;

namespace ShoppingOptimizer.Web.Pages.Admin;

[Authorize(Roles = "Administrator")]
public sealed class ProductsModel(IAdministrationReadService admin) : PageModel
{
    public IReadOnlyList<AdminProductDto> Products { get; private set; } = [];
    public async Task OnGetAsync(CancellationToken cancellationToken) => Products = await admin.GetProductsAsync(cancellationToken);
}

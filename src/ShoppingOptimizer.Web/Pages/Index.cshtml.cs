using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoppingOptimizer.Application;

namespace ShoppingOptimizer.Web.Pages;

public class IndexModel(IProductCatalogService catalog) : PageModel
{
    public ProductCatalogPageDto CatalogPage { get; private set; } = new([], 1, IProductCatalogService.PageSize, 0, 1);
    public IReadOnlyList<CategoryDto> Categories { get; private set; } = [];
    public string? Search { get; private set; }
    public string? CategoryCode { get; private set; }

    public async Task OnGetAsync(string? search, string? categoryCode, int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        Search = search;
        CategoryCode = categoryCode;
        CatalogPage = await catalog.SearchAsync(search, categoryCode, pageNumber, cancellationToken);
        Categories = await catalog.GetCategoriesAsync(cancellationToken);
    }
}

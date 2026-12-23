using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ShoppingOptimizer.Web.Pages;

public sealed class OptimizationModel : PageModel
{
    public Guid? JobId { get; private set; }

    public void OnGet(Guid? jobId) => JobId = jobId;
}

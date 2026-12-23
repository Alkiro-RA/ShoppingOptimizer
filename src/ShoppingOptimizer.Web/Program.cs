using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Serialization;
using ShoppingOptimizer.Application;
using ShoppingOptimizer.Infrastructure;
using ShoppingOptimizer.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddShoppingOptimizerInfrastructure(builder.Configuration);
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ShoppingOptimizerDbContext>()
    .AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});
builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddRazorPages();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShoppingOptimizerDbContext>();
    await db.Database.MigrateAsync();
    await InitialDataSeeder.SeedAsync(app.Services, app.Configuration);
    if (app.Environment.IsDevelopment())
        await DevelopmentDataSeeder.SeedAsync(db);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/catalog/products", async (int[]? ids,
    IProductCatalogService catalog, CancellationToken cancellationToken) =>
    Results.Ok(await catalog.GetByIdsAsync(ids ?? [], cancellationToken)));

app.MapPost("/api/cart/estimate", async (HttpContext context, IAntiforgery antiforgery,
    ICartEstimateService estimates, CancellationToken cancellationToken) =>
{
    try { await antiforgery.ValidateRequestAsync(context); }
    catch (AntiforgeryValidationException) { return Results.BadRequest(new { message = "Odśwież stronę i spróbuj ponownie." }); }

    var request = await context.Request.ReadFromJsonAsync<CartEstimateRequestBody>(cancellationToken);
    if (request?.Items is null) return Results.BadRequest(new { message = "Koszyk zawiera nieprawidłowe pozycje." });
    try { return Results.Ok(await estimates.EstimateAsync(request.Items, cancellationToken)); }
    catch (ArgumentException exception) { return Results.BadRequest(new { message = exception.Message }); }
})
    .RequireAuthorization(policy => policy.RequireRole("User"));

app.MapPost("/api/optimization/jobs", async (HttpContext context, IAntiforgery antiforgery,
    IOptimizationJobService jobs, CancellationToken cancellationToken) =>
{
    try
    {
        await antiforgery.ValidateRequestAsync(context);
    }
    catch (AntiforgeryValidationException)
    {
        return Results.BadRequest(new { message = "Odśwież stronę i spróbuj ponownie." });
    }

    var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    var email = context.User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
    var request = await context.Request.ReadFromJsonAsync<OptimizationRequestBody>(cancellationToken);
    if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(email) || request?.Items is null)
        return Results.BadRequest(new { message = "Nieprawidłowe żądanie optymalizacji." });

    try
    {
        var id = await jobs.StartAsync(userId, email,
            request.Items.Select(item => new OptimizationRequestItem(item.ProductId, item.Quantity)).ToArray(), cancellationToken);
        return Results.Accepted($"/api/optimization/jobs/{id}", new { id });
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { message = exception.Message });
    }
})
    .RequireAuthorization(policy => policy.RequireRole("User"));

app.MapGet("/api/optimization/jobs/{id:guid}", async (Guid id, HttpContext context,
    IOptimizationJobService jobs, CancellationToken cancellationToken) =>
{
    var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (userId is null) return Results.NotFound();
    var job = await jobs.GetAsync(id, userId, cancellationToken);
    return job is null ? Results.NotFound() : Results.Ok(job);
})
    .RequireAuthorization(policy => policy.RequireRole("User"));

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();

public sealed record OptimizationRequestBody(List<OptimizationRequestItem> Items);
public sealed record CartEstimateRequestBody(List<CartEstimateItemRequest> Items);

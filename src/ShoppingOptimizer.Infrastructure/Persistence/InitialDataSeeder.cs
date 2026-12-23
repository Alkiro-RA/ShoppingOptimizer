using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ShoppingOptimizer.Infrastructure.Persistence;

public static class InitialDataSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { "User", "Administrator" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded) throw new InvalidOperationException("Nie udało się utworzyć wymaganych ról Identity.");
            }
        }

        var email = configuration["BootstrapAdmin:Email"];
        var password = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is not null)
        {
            if (!await userManager.IsInRoleAsync(admin, "Administrator"))
                throw new InvalidOperationException("Adres BootstrapAdmin:Email należy już do konta bez roli Administrator.");
            return;
        }

        admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
        var createResult = await userManager.CreateAsync(admin, password);
        if (!createResult.Succeeded) throw new InvalidOperationException("Nie udało się utworzyć pierwszego administratora. Sprawdź konfigurację hasła.");
        var roleResult = await userManager.AddToRoleAsync(admin, "Administrator");
        if (!roleResult.Succeeded) throw new InvalidOperationException("Nie udało się przypisać roli Administrator.");
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace ShoppingOptimizer.Infrastructure.Persistence;

public sealed class ShoppingOptimizerDbContextFactory : IDesignTimeDbContextFactory<ShoppingOptimizerDbContext>
{
    public ShoppingOptimizerDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
        var connectionString = configuration.GetConnectionString("ShoppingOptimizer")
            ?? "Host=localhost;Database=shoppingoptimizer;Username=postgres";
        var options = new DbContextOptionsBuilder<ShoppingOptimizerDbContext>().UseNpgsql(connectionString).Options;
        return new ShoppingOptimizerDbContext(options);
    }
}

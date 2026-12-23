using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShoppingOptimizer.Application;
using ShoppingOptimizer.Infrastructure.Persistence;
using ShoppingOptimizer.Infrastructure.Services;
using ShoppingOptimizer.Optimization;

namespace ShoppingOptimizer.Infrastructure;

public static class InfrastructureRegistration
{
    public static IServiceCollection AddShoppingOptimizerInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("ShoppingOptimizer")
            ?? throw new InvalidOperationException("Ustaw ConnectionStrings__ShoppingOptimizer poza plikiem śledzonym przez Git.");
        services.AddDbContext<ShoppingOptimizerDbContext>(options => options.UseNpgsql(connectionString));

        services.Configure<SmtpOptions>(configuration.GetSection("Email:Smtp"));
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<ExactOptimizer>();
        services.AddSingleton<OptimizationJobQueue>();
        services.AddSingleton<InMemoryOptimizationJobs>();
        services.AddSingleton<EmailRetryQueue>();
        services.AddHostedService<OptimizationWorker>();
        services.AddHostedService<EmailRetryWorker>();
        services.AddScoped<IProductCatalogService, ProductCatalogService>();
        services.AddScoped<ICartEstimateService, CartEstimateService>();
        services.AddScoped<IAdministrationReadService, AdministrationReadService>();
        services.AddScoped<IOptimizationJobService, OptimizationJobService>();
        services.AddScoped<IAdministrationService, AdministrationService>();
        return services;
    }
}

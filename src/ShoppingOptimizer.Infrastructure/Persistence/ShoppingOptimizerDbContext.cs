using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ShoppingOptimizer.Domain;

namespace ShoppingOptimizer.Infrastructure.Persistence;

public sealed class ShoppingOptimizerDbContext(DbContextOptions<ShoppingOptimizerDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Store> Stores => Set<Store>();
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<DeliveryRule> DeliveryRules => Set<DeliveryRule>();
    public DbSet<ApplicationSetting> ApplicationSettings => Set<ApplicationSetting>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Category>(entity =>
        {
            entity.HasKey(category => category.Id);
            entity.HasIndex(category => category.CategoryCode).IsUnique();
            entity.Property(category => category.CategoryCode).HasMaxLength(100).IsRequired();
            entity.Property(category => category.Name).HasMaxLength(250).IsRequired();
        });

        builder.Entity<Product>(entity =>
        {
            entity.HasKey(product => product.Id);
            entity.HasIndex(product => product.ProductCode).IsUnique();
            entity.Property(product => product.ProductCode).HasMaxLength(100).IsRequired();
            entity.Property(product => product.Name).HasMaxLength(250).IsRequired();
            entity.HasOne(product => product.Category).WithMany().HasForeignKey(product => product.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Store>(entity =>
        {
            entity.HasKey(store => store.Id);
            entity.HasIndex(store => store.StoreCode).IsUnique();
            entity.Property(store => store.StoreCode).HasMaxLength(100).IsRequired();
            entity.Property(store => store.Name).HasMaxLength(250).IsRequired();
        });

        builder.Entity<Offer>(entity =>
        {
            entity.HasKey(offer => offer.Id);
            entity.HasIndex(offer => new { offer.ProductId, offer.StoreId }).IsUnique();
            entity.Property(offer => offer.UnitPrice).HasPrecision(18, 2);
            entity.ToTable(table => table.HasCheckConstraint("CK_Offers_UnitPrice_NonNegative", "\"UnitPrice\" >= 0"));
            entity.ToTable(table => table.HasCheckConstraint("CK_Offers_StockQuantity_NonNegative", "\"StockQuantity\" >= 0"));
            entity.HasOne(offer => offer.Product).WithMany().HasForeignKey(offer => offer.ProductId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(offer => offer.Store).WithMany().HasForeignKey(offer => offer.StoreId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<DeliveryRule>(entity =>
        {
            entity.HasKey(rule => rule.Id);
            entity.HasIndex(rule => new { rule.StoreId, rule.RuleCode }).IsUnique();
            entity.Property(rule => rule.RuleCode).HasMaxLength(100).IsRequired();
            entity.Property(rule => rule.Name).HasMaxLength(250).IsRequired();
            entity.Property(rule => rule.DeliveryCost).HasPrecision(18, 2);
            entity.Property(rule => rule.Value).HasPrecision(18, 2);
            entity.Property(rule => rule.ConditionType).HasConversion<string>().HasMaxLength(40);
            entity.Property(rule => rule.Operator).HasConversion<string>().HasMaxLength(40);
            entity.ToTable(table => table.HasCheckConstraint("CK_DeliveryRules_Cost_NonNegative", "\"DeliveryCost\" >= 0"));
            entity.HasOne(rule => rule.Store).WithMany().HasForeignKey(rule => rule.StoreId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(rule => rule.Category).WithMany().HasForeignKey(rule => rule.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ApplicationSetting>(entity =>
        {
            entity.HasKey(setting => setting.Key);
            entity.Property(setting => setting.Key).HasMaxLength(100);
            entity.Property(setting => setting.Value).HasMaxLength(1000).IsRequired();
        });
    }
}

public sealed class ApplicationSetting
{
    private ApplicationSetting() { }

    public ApplicationSetting(string key, string value)
    {
        Key = string.IsNullOrWhiteSpace(key) ? throw new ArgumentException("Klucz jest wymagany.", nameof(key)) : key;
        Value = value ?? throw new ArgumentNullException(nameof(value));
    }

    public string Key { get; private set; } = string.Empty;
    public string Value { get; private set; } = string.Empty;

    public void SetValue(string value) => Value = value ?? throw new ArgumentNullException(nameof(value));
}

using Microsoft.EntityFrameworkCore;
using SandwichOrders.Api.Domain;

namespace SandwichOrders.Api.Infrastructure;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<Store> Stores => Set<Store>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<PromotionMenuItem> PromotionMenuItems => Set<PromotionMenuItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Store>(entity =>
        {
            entity.ToTable("stores");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.CountryCode).HasMaxLength(2).IsRequired();
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.TimeZoneId).HasMaxLength(80).IsRequired();
        });
        model.Entity<MenuItem>(entity =>
        {
            entity.ToTable("menu_items", table => table.HasCheckConstraint("ck_menu_price", "\"PriceMinor\" >= 0"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.HasOne<Store>().WithMany().HasForeignKey(x => x.StoreId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<Promotion>(entity =>
        {
            entity.ToTable("promotions", table =>
            {
                table.HasCheckConstraint("ck_discount", "\"DiscountPercent\" BETWEEN 1 AND 100");
                table.HasCheckConstraint("ck_promotion_dates", "\"StartsOn\" <= \"EndsOn\"");
                table.HasCheckConstraint("ck_promotion_scope", "(\"Scope\" = 'National' AND \"StoreId\" IS NULL) OR (\"Scope\" = 'Local' AND \"StoreId\" IS NOT NULL)");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Scope).HasConversion<string>().HasMaxLength(12);
            entity.Property(x => x.Title).HasMaxLength(120).IsRequired();
            entity.Property(x => x.CountryCode).HasMaxLength(2).IsRequired();
            entity.HasOne<Store>().WithMany().HasForeignKey(x => x.StoreId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<PromotionMenuItem>(entity =>
        {
            entity.ToTable("promotion_menu_items");
            entity.HasKey(x => new { x.PromotionId, x.MenuItemId });
            entity.HasOne<Promotion>().WithMany(x => x.MenuItems).HasForeignKey(x => x.PromotionId);
            entity.HasOne<MenuItem>().WithMany().HasForeignKey(x => x.MenuItemId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<Order>(entity =>
        {
            entity.ToTable("orders", table =>
            {
                table.HasCheckConstraint("ck_order_total", "\"TotalMinor\" >= 0");
                table.HasCheckConstraint("ck_order_flow", "\"Fulfillment\" = 'Pickup' AND \"PaymentMethod\" = 'PayOnReceipt' AND \"Status\" = 'Created'");
            });
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Number).IsUnique();
            entity.Property(x => x.Number).HasMaxLength(34).IsRequired();
            entity.Property(x => x.ContactEmail).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.Fulfillment).HasMaxLength(20).IsRequired();
            entity.Property(x => x.PaymentMethod).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.HasOne<Store>().WithMany().HasForeignKey(x => x.StoreId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<OrderItem>(entity =>
        {
            entity.ToTable("order_items", table =>
            {
                table.HasCheckConstraint("ck_quantity", "\"Quantity\" BETWEEN 1 AND 99");
                table.HasCheckConstraint("ck_unit_price", "\"UnitPriceMinor\" >= 0");
            });
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.OrderId, x.MenuItemId }).IsUnique();
            entity.Property(x => x.NameSnapshot).HasMaxLength(120).IsRequired();
            entity.HasOne<Order>().WithMany(x => x.Items).HasForeignKey(x => x.OrderId);
            entity.HasOne<MenuItem>().WithMany().HasForeignKey(x => x.MenuItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Promotion>().WithMany().HasForeignKey(x => x.PromotionId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

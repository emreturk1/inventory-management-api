using InventoryApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace InventoryApi.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products { get; set; } = null!;

    public DbSet<Category> Categories { get; set; } = null!;

    public DbSet<StockMovement> StockMovements { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Unique product SKU
        modelBuilder.Entity<Product>()
            .HasIndex(p => p.SKU)
            .IsUnique();

        // Unique category name
        modelBuilder.Entity<Category>()
            .HasIndex(c => c.Name)
            .IsUnique();

        // Category - Product relationship
        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Product - StockMovement relationship
        modelBuilder.Entity<StockMovement>()
            .HasOne(m => m.Product)
            .WithMany()
            .HasForeignKey(m => m.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Store movement type as text
        modelBuilder.Entity<StockMovement>()
            .Property(m => m.Type)
            .HasConversion<string>();

        // Index for movement history queries
        modelBuilder.Entity<StockMovement>()
            .HasIndex(m => new { m.ProductId, m.CreatedAt });

        // Database-level validation
        modelBuilder.Entity<StockMovement>()
            .ToTable("StockMovements", table =>
            {
                table.HasCheckConstraint(
                    "CK_StockMovements_Quantity",
                    "Quantity > 0");

                table.HasCheckConstraint(
                    "CK_StockMovements_Type",
                    "Type IN ('In', 'Out')");

                table.HasCheckConstraint(
                    "CK_StockMovements_Stock",
                    "PreviousStock >= 0 AND NewStock >= 0");

                table.HasCheckConstraint(
                    "CK_StockMovements_Balance",
                    "(Type = 'In' AND NewStock = PreviousStock + Quantity) OR " +
                    "(Type = 'Out' AND NewStock = PreviousStock - Quantity)");
            });
    }
}

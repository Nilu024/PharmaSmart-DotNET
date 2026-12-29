using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Models;

namespace PharmaSmart.Api.Data;

public class PurchaseDbContext(DbContextOptions<PurchaseDbContext> options) : DbContext(options)
{
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<PurchaseItem> PurchaseItems => Set<PurchaseItem>();
    public DbSet<StockBatch> StockBatches => Set<StockBatch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Supplier>().HasIndex(x => x.Name);
        modelBuilder.Entity<Purchase>().HasIndex(x => x.PurchaseNumber).IsUnique();
        modelBuilder.Entity<Purchase>().Property(x => x.Status).HasConversion<string>();
        modelBuilder.Entity<Purchase>().HasOne(x => x.Supplier).WithMany(x => x.Purchases)
            .HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Purchase>().HasMany(x => x.Items).WithOne(x => x.Purchase)
            .HasForeignKey(x => x.PurchaseId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<StockBatch>().HasOne(x => x.Supplier).WithMany()
            .HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        foreach (var type in new[] { typeof(Purchase), typeof(PurchaseItem), typeof(StockBatch) })
        {
            // Monetary/quantity fields are decimals; SQLite stores them with numeric affinity.
        }
    }
}

using Microsoft.EntityFrameworkCore; using PharmaSmart.SalesBilling.Api.Models;
namespace PharmaSmart.SalesBilling.Api.Data;
public class SalesDbContext(DbContextOptions<SalesDbContext> o):DbContext(o){
public DbSet<Customer> Customers=>Set<Customer>(); public DbSet<Medicine> Medicines=>Set<Medicine>(); public DbSet<MedicineBatch> Batches=>Set<MedicineBatch>(); public DbSet<Sale> Sales=>Set<Sale>(); public DbSet<SaleItem> SaleItems=>Set<SaleItem>(); public DbSet<Payment> Payments=>Set<Payment>(); public DbSet<StockMovement> StockMovements=>Set<StockMovement>();
protected override void OnModelCreating(ModelBuilder b){b.Entity<Sale>().HasIndex(x=>x.InvoiceNumber).IsUnique();b.Entity<Sale>().HasMany(x=>x.Items).WithOne().HasForeignKey(x=>x.SaleId);b.Entity<Sale>().HasOne(x=>x.Payment).WithOne().HasForeignKey<Payment>(x=>x.SaleId);}
}

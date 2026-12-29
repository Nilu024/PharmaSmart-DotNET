using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Models;

namespace PharmaSmart.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<MedicineCategory> MedicineCategories => Set<MedicineCategory>();
    public DbSet<Manufacturer> Manufacturers => Set<Manufacturer>();
    public DbSet<ActiveIngredient> ActiveIngredients => Set<ActiveIngredient>();
    public DbSet<MedicineIngredient> MedicineIngredients => Set<MedicineIngredient>();
    public DbSet<MedicineUnit> MedicineUnits => Set<MedicineUnit>();
    public DbSet<MedicineUnitMapping> MedicineUnitMappings => Set<MedicineUnitMapping>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<MedicineCategory>().HasIndex(category => category.Name).IsUnique();
        b.Entity<Manufacturer>().HasIndex(manufacturer => manufacturer.Name).IsUnique();
        b.Entity<ActiveIngredient>().HasIndex(ingredient => ingredient.Name).IsUnique();
        b.Entity<MedicineUnit>().HasIndex(unit => unit.Name).IsUnique();
        b.Entity<Medicine>().HasIndex(medicine => medicine.Barcode).IsUnique();
        b.Entity<Medicine>().HasIndex(medicine => medicine.ProductCode).IsUnique();

        b.Entity<Medicine>().Property(medicine => medicine.LegacyCategory).HasColumnName("Category");
        b.Entity<Medicine>().Property(medicine => medicine.LegacyManufacturer).HasColumnName("Manufacturer");
        b.Entity<Medicine>().HasOne(medicine => medicine.Category)
            .WithMany(category => category.Medicines).HasForeignKey(medicine => medicine.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Medicine>().HasOne(medicine => medicine.Manufacturer)
            .WithMany(manufacturer => manufacturer.Medicines).HasForeignKey(medicine => medicine.ManufacturerId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<MedicineIngredient>().HasKey(mapping => new { mapping.MedicineId, mapping.ActiveIngredientId });
        b.Entity<MedicineIngredient>().Property(mapping => mapping.Strength).HasPrecision(12, 3);
        b.Entity<MedicineIngredient>().HasOne(mapping => mapping.Ingredient)
            .WithMany(ingredient => ingredient.Medicines).HasForeignKey(mapping => mapping.ActiveIngredientId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<MedicineUnitMapping>().HasKey(mapping => new { mapping.MedicineId, mapping.MedicineUnitId });
        b.Entity<MedicineUnitMapping>().Property(mapping => mapping.ConversionFactor).HasPrecision(14, 3);
        b.Entity<MedicineUnitMapping>().Property(mapping => mapping.Price).HasPrecision(12, 2);
        b.Entity<MedicineUnitMapping>().HasOne(mapping => mapping.Unit)
            .WithMany(unit => unit.Medicines).HasForeignKey(mapping => mapping.MedicineUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

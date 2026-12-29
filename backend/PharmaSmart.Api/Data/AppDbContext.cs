using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PharmaSmart.Api.Models;

namespace PharmaSmart.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<MedicineCategory> MedicineCategories => Set<MedicineCategory>();
    public DbSet<Manufacturer> Manufacturers => Set<Manufacturer>();
    public DbSet<ActiveIngredient> ActiveIngredients => Set<ActiveIngredient>();
    public DbSet<MedicineIngredient> MedicineIngredients => Set<MedicineIngredient>();
    public DbSet<MedicineUnit> MedicineUnits => Set<MedicineUnit>();
    public DbSet<MedicineUnitMapping> MedicineUnitMappings => Set<MedicineUnitMapping>();
    public DbSet<MedicineBatch> MedicineBatches => Set<MedicineBatch>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<FefoOverride> FefoOverrides => Set<FefoOverride>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptItem> GoodsReceiptItems => Set<GoodsReceiptItem>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<RestrictedDrugRegister> RestrictedDrugRegister => Set<RestrictedDrugRegister>();
    public DbSet<SalesReturn> SalesReturns => Set<SalesReturn>();
    public DbSet<SalesReturnItem> SalesReturnItems => Set<SalesReturnItem>();
    public DbSet<PurchaseReturn> PurchaseReturns => Set<PurchaseReturn>();
    public DbSet<PurchaseReturnItem> PurchaseReturnItems => Set<PurchaseReturnItem>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ReorderSuggestion> ReorderSuggestions => Set<ReorderSuggestion>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<ExpiryAction> ExpiryActions => Set<ExpiryAction>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureAuditAppendOnly();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        EnsureAuditAppendOnly();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        Table<User>(b, "users");
        Table<Role>(b, "roles");
        Table<UserRole>(b, "user_roles");
        Table<MedicineCategory>(b, "categories");
        Table<Manufacturer>(b, "manufacturers");
        Table<Medicine>(b, "medicines");
        Table<ActiveIngredient>(b, "active_ingredients");
        Table<MedicineIngredient>(b, "medicine_ingredients");
        Table<MedicineUnit>(b, "unit_catalog");
        Table<MedicineUnitMapping>(b, "medicine_units");
        Table<MedicineBatch>(b, "medicine_batches");
        Table<StockMovement>(b, "stock_movements");
        Table<FefoOverride>(b, "fefo_overrides");
        Table<Supplier>(b, "suppliers");
        Table<PurchaseOrder>(b, "purchase_orders");
        Table<PurchaseOrderItem>(b, "purchase_order_items");
        Table<GoodsReceipt>(b, "goods_receipts");
        Table<GoodsReceiptItem>(b, "goods_receipt_items");
        Table<Customer>(b, "customers");
        Table<Sale>(b, "sales");
        Table<SaleItem>(b, "sale_items");
        Table<Payment>(b, "payments");
        Table<Prescription>(b, "prescriptions");
        Table<PrescriptionItem>(b, "prescription_items");
        Table<RestrictedDrugRegister>(b, "restricted_drug_register");
        Table<SalesReturn>(b, "sales_returns");
        Table<SalesReturnItem>(b, "sales_return_items");
        Table<PurchaseReturn>(b, "purchase_returns");
        Table<PurchaseReturnItem>(b, "purchase_return_items");
        Table<Notification>(b, "notifications");
        Table<ReorderSuggestion>(b, "reorder_suggestions");
        Table<AuditLog>(b, "audit_logs");
        Table<SystemSetting>(b, "system_settings");
        Table<ExpiryAction>(b, "expiry_actions");

        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Role>().HasIndex(r => r.RoleName).IsUnique();
        b.Entity<UserRole>().HasKey(x => new { x.UserId, x.RoleId });
        b.Entity<UserRole>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<UserRole>().HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<MedicineCategory>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Manufacturer>().HasIndex(x => x.Name).IsUnique();
        b.Entity<ActiveIngredient>().HasIndex(x => x.Name).IsUnique();
        b.Entity<MedicineUnit>().HasIndex(x => x.Name).IsUnique();
        b.Entity<MedicineUnitMapping>().HasIndex(x => new { x.MedicineId, x.MedicineUnitId }).IsUnique();
        b.Entity<Medicine>().HasIndex(x => x.Barcode).IsUnique();
        b.Entity<Medicine>().HasIndex(x => x.ProductCode).IsUnique();
        b.Entity<Medicine>().HasIndex(x => new { x.CategoryId, x.ManufacturerId });
        b.Entity<MedicineBatch>().HasIndex(x => new { x.MedicineId, x.BatchNumber }).IsUnique();
        b.Entity<MedicineBatch>().Property(x => x.Version).IsConcurrencyToken();
        b.Entity<PurchaseOrder>().HasIndex(x => x.OrderNumber).IsUnique();
        b.Entity<GoodsReceipt>().HasIndex(x => x.ReceiptNumber).IsUnique();
        b.Entity<Prescription>().HasIndex(x => x.PrescriptionNumber).IsUnique();
        b.Entity<Sale>().HasIndex(x => x.InvoiceNumber).IsUnique();
        b.Entity<Sale>().HasIndex(x => x.IdempotencyKey).IsUnique();
        b.Entity<SalesReturn>().HasIndex(x => x.ReturnNumber).IsUnique();
        b.Entity<SystemSetting>().HasIndex(x => x.SettingKey).IsUnique();

        b.Entity<User>().Property(x => x.PasswordHash).HasColumnName("password");
        b.Entity<MedicineCategory>().Property(x => x.Name).HasColumnName("category_name");
        b.Entity<Manufacturer>().Property(x => x.Name).HasColumnName("manufacturer_name");
        b.Entity<ActiveIngredient>().Property(x => x.Name).HasColumnName("ingredient_name");
        b.Entity<Medicine>().Property(x => x.Name).HasColumnName("medicine_name");
        b.Entity<Medicine>().Property(x => x.Schedule).HasColumnName("prescription_category");
        b.Entity<MedicineIngredient>().HasKey(x => x.Id);
        b.Entity<MedicineIngredient>().HasIndex(x => new { x.MedicineId, x.ActiveIngredientId }).IsUnique();
        b.Entity<MedicineUnitMapping>().Property(x => x.ConversionFactor).HasColumnName("units_per_base_unit");
        b.Entity<AuditLog>().Property(x => x.OldValues).HasColumnType("json");
        b.Entity<AuditLog>().Property(x => x.NewValues).HasColumnType("json");
        b.Entity<Medicine>().HasOne(x => x.Category).WithMany(x => x.Medicines).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Medicine>().HasOne(x => x.Manufacturer).WithMany(x => x.Medicines).HasForeignKey(x => x.ManufacturerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<MedicineIngredient>().HasOne(x => x.Ingredient).WithMany(x => x.Medicines).HasForeignKey(x => x.ActiveIngredientId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<MedicineUnitMapping>().HasOne(x => x.Unit).WithMany(x => x.Medicines).HasForeignKey(x => x.MedicineUnitId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<MedicineBatch>().HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<StockMovement>().HasOne(x => x.Batch).WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<StockMovement>().HasOne(x => x.Performer).WithMany().HasForeignKey(x => x.PerformedBy).OnDelete(DeleteBehavior.SetNull);
        b.Entity<FefoOverride>().HasOne(x => x.SaleItem).WithMany().HasForeignKey(x => x.SaleItemId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<FefoOverride>().HasOne<MedicineBatch>().WithMany().HasForeignKey(x => x.SuggestedBatchId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<FefoOverride>().HasOne<MedicineBatch>().WithMany().HasForeignKey(x => x.ActualBatchId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<FefoOverride>().HasOne<User>().WithMany().HasForeignKey(x => x.ApprovedBy).OnDelete(DeleteBehavior.Restrict);

        b.Entity<PurchaseOrder>().HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PurchaseOrder>().HasOne(x => x.Creator).WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.SetNull);
        b.Entity<PurchaseOrderItem>().HasOne(x => x.PurchaseOrder).WithMany(x => x.Items).HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<PurchaseOrderItem>().HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<GoodsReceipt>().HasOne(x => x.PurchaseOrder).WithMany().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<GoodsReceipt>().HasOne(x => x.Receiver).WithMany().HasForeignKey(x => x.ReceivedBy).OnDelete(DeleteBehavior.SetNull);
        b.Entity<GoodsReceiptItem>().HasOne(x => x.GoodsReceipt).WithMany().HasForeignKey(x => x.GoodsReceiptId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<GoodsReceiptItem>().HasOne(x => x.PurchaseOrderItem).WithMany().HasForeignKey(x => x.PurchaseOrderItemId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<GoodsReceiptItem>().HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<GoodsReceiptItem>().HasOne(x => x.Batch).WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<Sale>().HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Sale>().HasOne(x => x.Cashier).WithMany().HasForeignKey(x => x.CashierId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<SaleItem>().HasOne(x => x.Sale).WithMany(x => x.Items).HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<SaleItem>().HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<SaleItem>().HasOne(x => x.Batch).WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Payment>().HasOne(x => x.Sale).WithMany().HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Prescription>().HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Prescription>().HasOne(x => x.Verifier).WithMany().HasForeignKey(x => x.VerifiedBy).OnDelete(DeleteBehavior.SetNull);
        b.Entity<PrescriptionItem>().HasOne(x => x.Prescription).WithMany(x => x.Items).HasForeignKey(x => x.PrescriptionId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<PrescriptionItem>().HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<RestrictedDrugRegister>().HasOne<Sale>().WithMany().HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RestrictedDrugRegister>().HasOne(x => x.SaleItem).WithMany().HasForeignKey(x => x.SaleItemId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RestrictedDrugRegister>().HasOne<Prescription>().WithMany().HasForeignKey(x => x.PrescriptionId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RestrictedDrugRegister>().HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RestrictedDrugRegister>().HasOne<MedicineBatch>().WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RestrictedDrugRegister>().HasOne<User>().WithMany().HasForeignKey(x => x.DispensedBy).OnDelete(DeleteBehavior.Restrict);

        b.Entity<SalesReturn>().HasOne(x => x.Sale).WithMany().HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<SalesReturn>().HasOne<User>().WithMany().HasForeignKey(x => x.ReturnedBy).OnDelete(DeleteBehavior.SetNull);
        b.Entity<SalesReturnItem>().HasOne(x => x.SalesReturn).WithMany().HasForeignKey(x => x.SalesReturnId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<SalesReturnItem>().HasOne(x => x.SaleItem).WithMany().HasForeignKey(x => x.SaleItemId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<SalesReturnItem>().HasOne<MedicineBatch>().WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PurchaseReturn>().HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PurchaseReturn>().HasOne<PurchaseOrder>().WithMany().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<PurchaseReturnItem>().HasOne(x => x.PurchaseReturn).WithMany().HasForeignKey(x => x.PurchaseReturnId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<PurchaseReturnItem>().HasOne(x => x.Batch).WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Notification>().HasOne<User>().WithMany().HasForeignKey(x => x.RecipientId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<ReorderSuggestion>().HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ReorderSuggestion>().HasOne(x => x.SuggestedSupplier).WithMany().HasForeignKey(x => x.SuggestedSupplierId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<ReorderSuggestion>().HasOne<User>().WithMany().HasForeignKey(x => x.ReviewedBy).OnDelete(DeleteBehavior.SetNull);
        b.Entity<AuditLog>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<SystemSetting>().HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedBy).OnDelete(DeleteBehavior.SetNull);
        b.Entity<ExpiryAction>().HasOne(x => x.Batch).WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ExpiryAction>().HasOne<User>().WithMany().HasForeignKey(x => x.DecidedBy).OnDelete(DeleteBehavior.SetNull);

        foreach (var property in b.Model.GetEntityTypes().SelectMany(x => x.GetProperties()).Where(x => x.ClrType == typeof(decimal)))
            property.SetPrecision(12);
        foreach (var property in b.Model.GetEntityTypes().SelectMany(x => x.GetProperties()).Where(x => x.ClrType == typeof(decimal)))
            property.SetScale(3);

        foreach (var type in new[] {
            typeof(MedicineBatch), typeof(PurchaseOrderItem), typeof(GoodsReceipt), typeof(GoodsReceiptItem),
            typeof(Sale), typeof(SaleItem), typeof(Payment), typeof(SalesReturn), typeof(SalesReturnItem),
            typeof(PurchaseReturn), typeof(PurchaseReturnItem), typeof(ExpiryAction)
        })
            foreach (var property in b.Entity(type).Metadata.GetProperties().Where(x => x.ClrType == typeof(decimal)
                         && (x.Name.Contains("Price") || x.Name.Contains("Amount") || x.Name.Contains("Mrp") || x.Name.Contains("Value"))))
                property.SetScale(2);

        foreach (var property in b.Model.GetEntityTypes().SelectMany(x => x.GetProperties()))
            property.SetColumnName(ToSnakeCase(property.Name));

        var dateOnlyConverter = new ValueConverter<DateOnly, DateTime>(
            value => value.ToDateTime(TimeOnly.MinValue),
            value => DateOnly.FromDateTime(value));
        var nullableDateOnlyConverter = new ValueConverter<DateOnly?, DateTime?>(
            value => value.HasValue ? value.Value.ToDateTime(TimeOnly.MinValue) : (DateTime?)null,
            value => value.HasValue ? DateOnly.FromDateTime(value.Value) : (DateOnly?)null);
        foreach (var property in b.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()))
        {
            if (property.ClrType == typeof(DateOnly))
            {
                property.SetValueConverter(dateOnlyConverter);
                property.SetColumnType("date");
            }
            else if (property.ClrType == typeof(DateOnly?))
            {
                property.SetValueConverter(nullableDateOnlyConverter);
                property.SetColumnType("date");
            }
        }

        b.Entity<User>().Property(x => x.PasswordHash).HasColumnName("password");
        b.Entity<MedicineCategory>().Property(x => x.Name).HasColumnName("category_name");
        b.Entity<Manufacturer>().Property(x => x.Name).HasColumnName("manufacturer_name");
        b.Entity<ActiveIngredient>().Property(x => x.Name).HasColumnName("ingredient_name");
        b.Entity<Medicine>().Property(x => x.Name).HasColumnName("medicine_name");
        b.Entity<Medicine>().Property(x => x.Schedule).HasColumnName("prescription_category");
        b.Entity<MedicineUnitMapping>().Property(x => x.ConversionFactor).HasColumnName("units_per_base_unit");
        b.Entity<Medicine>().Property(x => x.GstRate).HasPrecision(5, 2);
    }

    private static void Table<TEntity>(ModelBuilder builder, string name) where TEntity : class =>
        builder.Entity<TEntity>().ToTable(name);

    private static string ToSnakeCase(string value)
    {
        var result = new System.Text.StringBuilder(value.Length + 8);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (char.IsUpper(character) && index > 0)
                result.Append('_');
            result.Append(char.ToLowerInvariant(character));
        }
        return result.ToString();
    }

    private void EnsureAuditAppendOnly()
    {
        if (ChangeTracker.Entries<AuditLog>().Any(entry =>
                entry.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Audit log records are append-only and cannot be changed or deleted.");
    }
}

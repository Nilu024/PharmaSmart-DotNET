using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Models;

namespace PharmaSmart.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(PurchaseDbContext db)
    {
        if (await db.Suppliers.AnyAsync()) return;
        db.Suppliers.AddRange(
            new Supplier { Name = "Medico Distributors", ContactPerson = "Amit Kumar", Phone = "9876543210", Email = "sales@medico.example", Address = "Patna, Bihar", GstNumber = "10ABCDE1234F1Z5" },
            new Supplier { Name = "HealthPlus Pharma", ContactPerson = "Neha Singh", Phone = "9123456780", Email = "orders@healthplus.example", Address = "Patna, Bihar", GstNumber = "10FGHIJ5678K1Z2" }
        );
        await db.SaveChangesAsync();
    }
}

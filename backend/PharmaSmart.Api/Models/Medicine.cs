namespace PharmaSmart.Api.Models;

public class Medicine
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public string? GenericName { get; set; }
    public string? BrandName { get; set; }
    public long CategoryId { get; set; }
    public MedicineCategory Category { get; set; } = null!;
    public long? ManufacturerId { get; set; }
    public Manufacturer? Manufacturer { get; set; }
    public required string Strength { get; set; }
    public required string DosageForm { get; set; }
    public string Schedule { get; set; } = "OTC";
    public string? Barcode { get; set; }
    public string? ProductCode { get; set; }
    public decimal ReorderLevel { get; set; }
    public decimal UnitPrice { get; set; }
    public bool RequiresPrescription { get; set; }
    public string? HsnCode { get; set; }
    public decimal GstRate { get; set; }
    public int PackSize { get; set; } = 1;
    public string Status { get; set; } = "Active";
    public string? Description { get; set; }
    public ICollection<MedicineIngredient> Ingredients { get; set; } = [];
    public ICollection<MedicineUnitMapping> Units { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

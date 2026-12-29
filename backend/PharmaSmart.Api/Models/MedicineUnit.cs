namespace PharmaSmart.Api.Models;

public class MedicineUnit
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public string? Abbreviation { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<MedicineUnitMapping> Medicines { get; set; } = [];
}

public class MedicineUnitMapping
{
    public long Id { get; set; }
    public long MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;
    public long MedicineUnitId { get; set; }
    public MedicineUnit Unit { get; set; } = null!;
    public decimal ConversionFactor { get; set; }
    public decimal Price { get; set; }
    public bool IsBaseUnit { get; set; }
    public bool IsSellable { get; set; } = true;
}

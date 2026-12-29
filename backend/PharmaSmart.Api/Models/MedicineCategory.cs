namespace PharmaSmart.Api.Models;

public class MedicineCategory
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Medicine> Medicines { get; set; } = [];
}

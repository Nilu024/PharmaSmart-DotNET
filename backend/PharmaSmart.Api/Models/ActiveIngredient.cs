namespace PharmaSmart.Api.Models;

public class ActiveIngredient
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public string? StandardName { get; set; }
    public string? Description { get; set; }
    public ICollection<MedicineIngredient> Medicines { get; set; } = [];
}

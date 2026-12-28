namespace PharmaSmart.Api.Models;

public class ActiveIngredient
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public ICollection<MedicineIngredient> Medicines { get; set; } = [];
}

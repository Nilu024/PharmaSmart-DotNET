namespace PharmaSmart.Api.Models;

public class MedicineIngredient
{
    public long Id { get; set; }
    public long MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;
    public long ActiveIngredientId { get; set; }
    public ActiveIngredient Ingredient { get; set; } = null!;
    public decimal Strength { get; set; }
    public required string StrengthUnit { get; set; }
}

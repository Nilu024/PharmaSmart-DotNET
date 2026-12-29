using System.ComponentModel.DataAnnotations;

namespace PharmaSmart.Api.Models;

public class MedicineRequest : IValidatableObject
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string GenericName { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string BrandName { get; set; } = string.Empty;

    [Range(1, long.MaxValue)]
    public long CategoryId { get; set; }

    [Range(1, long.MaxValue)]
    public long ManufacturerId { get; set; }

    [Required, StringLength(100)]
    public string Strength { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string DosageForm { get; set; } = string.Empty;

    [Required, RegularExpression("^(OTC|H|H1|X)$")]
    public string Schedule { get; set; } = "OTC";

    [Required, StringLength(80), RegularExpression("^[A-Za-z0-9-]{1,80}$")]
    public string Barcode { get; set; } = string.Empty;

    [StringLength(80)]
    public string? ProductCode { get; set; }

    [Required, Range(typeof(decimal), "0", "100000000")]
    public decimal? ReorderLevel { get; set; }

    [Range(typeof(decimal), "0.01", "100000000")]
    public decimal UnitPrice { get; set; }

    public bool RequiresPrescription { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(20)]
    public string? HsnCode { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal GstRate { get; set; }

    [Range(1, 100000)]
    public int PackSize { get; set; } = 1;

    private List<MedicineIngredientRequest> _ingredients = [];
    private List<MedicineUnitRequest> _units = [];

    public List<MedicineIngredientRequest> Ingredients
    {
        get => _ingredients;
        set => _ingredients = value ?? [];
    }

    public List<MedicineUnitRequest> Units
    {
        get => _units;
        set => _units = value ?? [];
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(GenericName)
            || string.IsNullOrWhiteSpace(BrandName) || string.IsNullOrWhiteSpace(Barcode)
            || string.IsNullOrWhiteSpace(Strength) || string.IsNullOrWhiteSpace(DosageForm))
            yield return new ValidationResult("Name, generic name, brand name, barcode, strength, and dosage form cannot be blank.");

        if (Units.Any(unit => unit is null) || Units.Count == 0 || Units.Count(unit => unit.IsBaseUnit) != 1)
            yield return new ValidationResult("Add at least one medicine unit and mark exactly one as the base unit.");
        else
        {
            var baseUnit = Units.Single(unit => unit.IsBaseUnit);
            if (baseUnit.ConversionFactor != 1m)
                yield return new ValidationResult("The base unit conversion factor must be 1.");
            if (baseUnit.Price != UnitPrice)
                yield return new ValidationResult("The base unit price must match the medicine unit price.");
        }

        if (Units.Any(unit => unit is null || unit.ConversionFactor < 0.001m || unit.ConversionFactor > 100000000m
            || unit.Price < 0.01m || unit.Price > 100000000m))
            yield return new ValidationResult("Medicine unit conversion factors and prices must be within the supported ranges.");

        if (Ingredients.Any(ingredient => ingredient is null || ingredient.Strength < 0.001m
            || ingredient.Strength > 100000000m || string.IsNullOrWhiteSpace(ingredient.StrengthUnit)))
            yield return new ValidationResult("Ingredient strengths and units must be valid.");

        if (Ingredients.All(ingredient => ingredient is not null)
            && Ingredients.GroupBy(ingredient => ingredient.ActiveIngredientId).Any(group => group.Count() > 1))
            yield return new ValidationResult("An active ingredient can only be listed once per medicine.");

        if (Units.All(unit => unit is not null)
            && Units.GroupBy(unit => unit.MedicineUnitId).Any(group => group.Count() > 1))
            yield return new ValidationResult("A medicine unit can only be listed once per medicine.");
    }
}

public class MedicineIngredientRequest
{
    [Range(1, long.MaxValue)]
    public long ActiveIngredientId { get; set; }

    [Range(typeof(decimal), "0.001", "100000000")]
    public decimal Strength { get; set; }

    [Required, StringLength(30)]
    public string StrengthUnit { get; set; } = string.Empty;
}

public class MedicineUnitRequest
{
    [Range(1, long.MaxValue)]
    public long MedicineUnitId { get; set; }

    [Range(typeof(decimal), "0.001", "100000000")]
    public decimal ConversionFactor { get; set; }

    [Range(typeof(decimal), "0.01", "100000000")]
    public decimal Price { get; set; }

    public bool IsBaseUnit { get; set; }
    public bool IsSellable { get; set; } = true;
}

public record MedicineIngredientDto(long ActiveIngredientId, string Name, decimal Strength, string StrengthUnit);
public record MedicineUnitDto(long MedicineUnitId, string Name, string? Abbreviation, decimal ConversionFactor, decimal Price, bool IsBaseUnit, bool IsSellable);

public record MedicineDto(
    long Id,
    string Name,
    string GenericName,
    string BrandName,
    long CategoryId,
    string CategoryName,
    long ManufacturerId,
    string ManufacturerName,
    string Strength,
    string DosageForm,
    string Schedule,
    string? Barcode,
    string? ProductCode,
    decimal ReorderLevel,
    decimal UnitPrice,
    bool RequiresPrescription,
    string? Description,
    string? HsnCode,
    decimal GstRate,
    int PackSize,
    string Status,
    IReadOnlyList<MedicineIngredientDto> Ingredients,
    IReadOnlyList<MedicineUnitDto> Units,
    DateTime CreatedAt,
    DateTime UpdatedAt);

using System.ComponentModel.DataAnnotations;

namespace PharmaSmart.Api.Models;

public class MedicineCategoryRequest : IValidatableObject
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    [Required]
    public bool? IsActive { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name))
            yield return new ValidationResult("Category name cannot be blank.", [nameof(Name)]);
    }
}

public class ManufacturerRequest : IValidatableObject
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string ContactPerson { get; set; } = string.Empty;

    [Required, RegularExpression(@"^(?=(?:\D*\d){7,15}\D*$)\+?[0-9\s().-]{7,30}$", ErrorMessage = "Phone must contain 7 to 15 digits and may use +, spaces, parentheses, periods, or hyphens.")]
    public string Phone { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(300, MinimumLength = 2)]
    public string Address { get; set; } = string.Empty;

    [Required]
    public bool? IsActive { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name))
            yield return new ValidationResult("Manufacturer name cannot be blank.", [nameof(Name)]);
    }
}

public class ActiveIngredientRequest : IValidatableObject
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(150)]
    public string? StandardName { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name))
            yield return new ValidationResult("Active ingredient name cannot be blank.", [nameof(Name)]);
    }
}

public class MedicineUnitCatalogRequest : IValidatableObject
{
    [Required, StringLength(80, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(20, MinimumLength = 1)]
    public string Abbreviation { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    [Required]
    public bool? IsActive { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name))
            yield return new ValidationResult("Medicine unit name cannot be blank.", [nameof(Name)]);
        if (string.IsNullOrWhiteSpace(Abbreviation))
            yield return new ValidationResult("Medicine unit abbreviation cannot be blank.", [nameof(Abbreviation)]);
    }
}

public record MedicineCategoryDto(long Id, string Name, string? Description, bool IsActive);
public record ManufacturerDto(long Id, string Name, string? ContactPerson, string? Phone, string? Email, string? Address, bool IsActive);
public record ActiveIngredientDto(long Id, string Name, string? StandardName, string? Description);
public record MedicineUnitCatalogDto(long Id, string Name, string? Abbreviation, string? Description, bool IsActive);

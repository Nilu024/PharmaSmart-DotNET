using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Data;
using PharmaSmart.Api.Models;

namespace PharmaSmart.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/medicine-catalog")]
public class MedicineCatalogController(AppDbContext db) : ControllerBase
{
    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<MedicineCategoryDto>>> GetCategories(CancellationToken cancellationToken) =>
        Ok(await db.MedicineCategories.AsNoTracking().OrderBy(item => item.Name)
            .Select(item => new MedicineCategoryDto(item.Id, item.Name, item.Description, item.IsActive))
            .ToListAsync(cancellationToken));

    [HttpPost("categories")]
    public async Task<ActionResult<MedicineCategoryDto>> CreateCategory(MedicineCategoryRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await db.MedicineCategories.AnyAsync(item => item.Name.ToLower() == name.ToLower(), cancellationToken))
            return Conflict(new { message = "A category with this name already exists." });

        var category = new MedicineCategory { Name = name, Description = Normalize(request.Description), IsActive = request.IsActive!.Value };
        db.MedicineCategories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetCategories), new MedicineCategoryDto(category.Id, category.Name, category.Description, category.IsActive));
    }

    [HttpPut("categories/{id:long}")]
    public async Task<ActionResult<MedicineCategoryDto>> UpdateCategory(long id, MedicineCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await db.MedicineCategories.FindAsync([id], cancellationToken);
        if (category is null) return NotFound();
        var name = request.Name.Trim();
        if (await db.MedicineCategories.AnyAsync(item => item.Id != id && item.Name.ToLower() == name.ToLower(), cancellationToken))
            return Conflict(new { message = "A category with this name already exists." });

        category.Name = name;
        category.Description = Normalize(request.Description);
        category.IsActive = request.IsActive!.Value;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new MedicineCategoryDto(category.Id, category.Name, category.Description, category.IsActive));
    }

    [HttpDelete("categories/{id:long}")]
    public async Task<IActionResult> DeleteCategory(long id, CancellationToken cancellationToken)
    {
        var category = await db.MedicineCategories.FindAsync([id], cancellationToken);
        if (category is null) return NotFound();
        if (await db.Medicines.AnyAsync(medicine => medicine.CategoryId == id, cancellationToken))
            return Conflict(new { message = "This category is used by medicines. Deactivate it instead." });
        db.MedicineCategories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("manufacturers")]
    public async Task<ActionResult<IReadOnlyList<ManufacturerDto>>> GetManufacturers(CancellationToken cancellationToken) =>
        Ok(await db.Manufacturers.AsNoTracking().OrderBy(item => item.Name)
            .Select(item => new ManufacturerDto(item.Id, item.Name, item.ContactPerson, item.Phone, item.Email, item.Address, item.IsActive))
            .ToListAsync(cancellationToken));

    [HttpPost("manufacturers")]
    public async Task<ActionResult<ManufacturerDto>> CreateManufacturer(ManufacturerRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await db.Manufacturers.AnyAsync(item => item.Name.ToLower() == name.ToLower(), cancellationToken))
            return Conflict(new { message = "A manufacturer with this name already exists." });

        var manufacturer = new Manufacturer { Name = name };
        ApplyManufacturer(manufacturer, request);
        db.Manufacturers.Add(manufacturer);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetManufacturers), new ManufacturerDto(manufacturer.Id, manufacturer.Name, manufacturer.ContactPerson, manufacturer.Phone, manufacturer.Email, manufacturer.Address, manufacturer.IsActive));
    }

    [HttpPut("manufacturers/{id:long}")]
    public async Task<ActionResult<ManufacturerDto>> UpdateManufacturer(long id, ManufacturerRequest request, CancellationToken cancellationToken)
    {
        var manufacturer = await db.Manufacturers.FindAsync([id], cancellationToken);
        if (manufacturer is null) return NotFound();
        var name = request.Name.Trim();
        if (await db.Manufacturers.AnyAsync(item => item.Id != id && item.Name.ToLower() == name.ToLower(), cancellationToken))
            return Conflict(new { message = "A manufacturer with this name already exists." });

        manufacturer.Name = name;
        ApplyManufacturer(manufacturer, request);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new ManufacturerDto(manufacturer.Id, manufacturer.Name, manufacturer.ContactPerson, manufacturer.Phone, manufacturer.Email, manufacturer.Address, manufacturer.IsActive));
    }

    [HttpDelete("manufacturers/{id:long}")]
    public async Task<IActionResult> DeleteManufacturer(long id, CancellationToken cancellationToken)
    {
        var manufacturer = await db.Manufacturers.FindAsync([id], cancellationToken);
        if (manufacturer is null) return NotFound();
        if (await db.Medicines.AnyAsync(medicine => medicine.ManufacturerId == id, cancellationToken))
            return Conflict(new { message = "This manufacturer is used by medicines. Deactivate it instead." });
        db.Manufacturers.Remove(manufacturer);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("ingredients")]
    public async Task<ActionResult<IReadOnlyList<ActiveIngredientDto>>> GetIngredients(CancellationToken cancellationToken) =>
        Ok(await db.ActiveIngredients.AsNoTracking().OrderBy(item => item.Name)
            .Select(item => new ActiveIngredientDto(item.Id, item.Name, item.StandardName, item.Description))
            .ToListAsync(cancellationToken));

    [HttpPost("ingredients")]
    public async Task<ActionResult<ActiveIngredientDto>> CreateIngredient(ActiveIngredientRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await db.ActiveIngredients.AnyAsync(item => item.Name.ToLower() == name.ToLower(), cancellationToken))
            return Conflict(new { message = "An active ingredient with this name already exists." });
        var ingredient = new ActiveIngredient
        {
            Name = name,
            StandardName = Normalize(request.StandardName),
            Description = Normalize(request.Description)
        };
        db.ActiveIngredients.Add(ingredient);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetIngredients), new ActiveIngredientDto(ingredient.Id, ingredient.Name, ingredient.StandardName, ingredient.Description));
    }

    [HttpPut("ingredients/{id:long}")]
    public async Task<ActionResult<ActiveIngredientDto>> UpdateIngredient(long id, ActiveIngredientRequest request, CancellationToken cancellationToken)
    {
        var ingredient = await db.ActiveIngredients.FindAsync([id], cancellationToken);
        if (ingredient is null) return NotFound();
        var name = request.Name.Trim();
        if (await db.ActiveIngredients.AnyAsync(item => item.Id != id && item.Name.ToLower() == name.ToLower(), cancellationToken))
            return Conflict(new { message = "An active ingredient with this name already exists." });
        ingredient.Name = name;
        ingredient.StandardName = Normalize(request.StandardName);
        ingredient.Description = Normalize(request.Description);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new ActiveIngredientDto(ingredient.Id, ingredient.Name, ingredient.StandardName, ingredient.Description));
    }

    [HttpDelete("ingredients/{id:long}")]
    public async Task<IActionResult> DeleteIngredient(long id, CancellationToken cancellationToken)
    {
        var ingredient = await db.ActiveIngredients.FindAsync([id], cancellationToken);
        if (ingredient is null) return NotFound();
        if (await db.MedicineIngredients.AnyAsync(mapping => mapping.ActiveIngredientId == id, cancellationToken))
            return Conflict(new { message = "This active ingredient is used by medicines and cannot be deleted." });
        db.ActiveIngredients.Remove(ingredient);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("units")]
    public async Task<ActionResult<IReadOnlyList<MedicineUnitCatalogDto>>> GetUnits(CancellationToken cancellationToken) =>
        Ok(await db.MedicineUnits.AsNoTracking().OrderBy(item => item.Name)
            .Select(item => new MedicineUnitCatalogDto(item.Id, item.Name, item.Abbreviation, item.Description, item.IsActive))
            .ToListAsync(cancellationToken));

    [HttpPost("units")]
    public async Task<ActionResult<MedicineUnitCatalogDto>> CreateUnit(MedicineUnitCatalogRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await db.MedicineUnits.AnyAsync(item => item.Name.ToLower() == name.ToLower(), cancellationToken))
            return Conflict(new { message = "A medicine unit with this name already exists." });
        var unit = new MedicineUnit { Name = name };
        ApplyUnit(unit, request);
        db.MedicineUnits.Add(unit);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetUnits), new MedicineUnitCatalogDto(unit.Id, unit.Name, unit.Abbreviation, unit.Description, unit.IsActive));
    }

    [HttpPut("units/{id:long}")]
    public async Task<ActionResult<MedicineUnitCatalogDto>> UpdateUnit(long id, MedicineUnitCatalogRequest request, CancellationToken cancellationToken)
    {
        var unit = await db.MedicineUnits.FindAsync([id], cancellationToken);
        if (unit is null) return NotFound();
        var name = request.Name.Trim();
        if (await db.MedicineUnits.AnyAsync(item => item.Id != id && item.Name.ToLower() == name.ToLower(), cancellationToken))
            return Conflict(new { message = "A medicine unit with this name already exists." });
        unit.Name = name;
        ApplyUnit(unit, request);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new MedicineUnitCatalogDto(unit.Id, unit.Name, unit.Abbreviation, unit.Description, unit.IsActive));
    }

    [HttpDelete("units/{id:long}")]
    public async Task<IActionResult> DeleteUnit(long id, CancellationToken cancellationToken)
    {
        var unit = await db.MedicineUnits.FindAsync([id], cancellationToken);
        if (unit is null) return NotFound();
        if (await db.MedicineUnitMappings.AnyAsync(mapping => mapping.MedicineUnitId == id, cancellationToken))
            return Conflict(new { message = "This unit is used by medicines and cannot be deleted." });
        db.MedicineUnits.Remove(unit);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static void ApplyManufacturer(Manufacturer manufacturer, ManufacturerRequest request)
    {
        manufacturer.ContactPerson = Normalize(request.ContactPerson);
        manufacturer.Phone = Normalize(request.Phone);
        manufacturer.Email = Normalize(request.Email);
        manufacturer.Address = request.Address.Trim();
        manufacturer.IsActive = request.IsActive!.Value;
    }

    private static void ApplyUnit(MedicineUnit unit, MedicineUnitCatalogRequest request)
    {
        unit.Abbreviation = request.Abbreviation.Trim();
        unit.Description = Normalize(request.Description);
        unit.IsActive = request.IsActive!.Value;
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

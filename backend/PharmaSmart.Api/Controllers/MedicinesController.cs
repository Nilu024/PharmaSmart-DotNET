using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Data;
using PharmaSmart.Api.Models;

namespace PharmaSmart.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/medicines")]
public class MedicinesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MedicineDto>>> GetAll(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var query = GetMedicineQuery().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(medicine => medicine.Name.Contains(term)
                || (medicine.GenericName != null && medicine.GenericName.Contains(term))
                || (medicine.BrandName != null && medicine.BrandName.Contains(term))
                || medicine.Category.Name.Contains(term)
                || (medicine.Manufacturer != null && medicine.Manufacturer.Name.Contains(term))
                || medicine.Ingredients.Any(mapping => mapping.Ingredient.Name.Contains(term)));
        }

        var medicines = await query.OrderBy(medicine => medicine.Name).ToListAsync(cancellationToken);
        return Ok(medicines.Select(ToDto).ToList());
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<MedicineDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var medicine = await GetMedicineQuery().AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return medicine is null ? NotFound() : Ok(ToDto(medicine));
    }

    [HttpGet("{id:long}/alternatives")]
    public async Task<IActionResult> GetAlternatives(long id, CancellationToken cancellationToken)
    {
        var source = await GetMedicineQuery().AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id && item.Status == "Active", cancellationToken);
        if (source is null)
            return NotFound();
        if (source.Ingredients.Count == 0)
            return Ok(Array.Empty<object>());

        var candidates = await GetMedicineQuery().AsNoTracking()
            .Where(item => item.Id != id && item.Status == "Active" && item.DosageForm == source.DosageForm)
            .ToListAsync(cancellationToken);
        var alternatives = candidates
            .Where(candidate => SameComposition(source, candidate))
            .OrderBy(candidate => candidate.UnitPrice)
            .Select(candidate => new
            {
                candidate.Id,
                candidate.Name,
                candidate.BrandName,
                candidate.GenericName,
                candidate.Strength,
                candidate.DosageForm,
                candidate.UnitPrice,
                Ingredients = candidate.Ingredients.Select(item => new
                {
                    Name = item.Ingredient.StandardName ?? item.Ingredient.Name,
                    item.Strength,
                    item.StrengthUnit
                })
            }).ToList();
        return Ok(alternatives);
    }

    [HttpPost]
    public async Task<ActionResult<MedicineDto>> Create(MedicineRequest request, CancellationToken cancellationToken)
    {
        var category = await db.MedicineCategories.FirstOrDefaultAsync(
            item => item.Id == request.CategoryId && item.IsActive, cancellationToken);
        if (category is null)
            ModelState.AddModelError(nameof(request.CategoryId), "Select an active medicine category.");

        var manufacturer = await db.Manufacturers.FirstOrDefaultAsync(
            item => item.Id == request.ManufacturerId && item.IsActive, cancellationToken);
        if (manufacturer is null)
            ModelState.AddModelError(nameof(request.ManufacturerId), "Select an active manufacturer.");

        if (!await ValidateMappings(request, cancellationToken))
            return ValidationProblem(ModelState);
        if (category is null || manufacturer is null)
            return ValidationProblem(ModelState);
        if (!await ValidateUniqueCodes(request, null, cancellationToken))
            return ValidationProblem(ModelState);

        var medicine = new Medicine
        {
            Name = request.Name.Trim(),
            Strength = request.Strength.Trim(),
            DosageForm = request.DosageForm.Trim(),
            CategoryId = category.Id,
            Category = category,
            ManufacturerId = manufacturer.Id,
            Manufacturer = manufacturer
        };
        ApplyRequest(medicine, request, category, manufacturer);
        AddMappings(medicine, request);
        db.Medicines.Add(medicine);
        await db.SaveChangesAsync(cancellationToken);

        var created = await GetMedicineQuery().AsNoTracking().FirstAsync(item => item.Id == medicine.Id, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = medicine.Id }, ToDto(created));
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<MedicineDto>> Update(long id, MedicineRequest request, CancellationToken cancellationToken)
    {
        var medicine = await GetMedicineQuery().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (medicine is null)
            return NotFound();

        var category = await db.MedicineCategories.FirstOrDefaultAsync(
            item => item.Id == request.CategoryId && (item.IsActive || item.Id == medicine.CategoryId), cancellationToken);
        if (category is null)
            ModelState.AddModelError(nameof(request.CategoryId), "Select an active medicine category.");

        var manufacturer = await db.Manufacturers.FirstOrDefaultAsync(
            item => item.Id == request.ManufacturerId && (item.IsActive || item.Id == medicine.ManufacturerId), cancellationToken);
        if (manufacturer is null)
            ModelState.AddModelError(nameof(request.ManufacturerId), "Select an active manufacturer.");

        if (!await ValidateMappings(request, cancellationToken))
            return ValidationProblem(ModelState);
        if (category is null || manufacturer is null)
            return ValidationProblem(ModelState);
        if (!await ValidateUniqueCodes(request, id, cancellationToken))
            return ValidationProblem(ModelState);

        ApplyRequest(medicine, request, category, manufacturer);
        var oldIngredients = medicine.Ingredients.ToList();
        var oldUnits = medicine.Units.ToList();
        medicine.Ingredients.Clear();
        medicine.Units.Clear();
        db.MedicineIngredients.RemoveRange(oldIngredients);
        db.MedicineUnitMappings.RemoveRange(oldUnits);
        AddMappings(medicine, request);
        medicine.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var updated = await GetMedicineQuery().AsNoTracking().FirstAsync(item => item.Id == id, cancellationToken);
        return Ok(ToDto(updated));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var medicine = await db.Medicines.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (medicine is null)
            return NotFound();
        medicine.Status = "Inactive";
        medicine.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private IQueryable<Medicine> GetMedicineQuery() => db.Medicines.AsSplitQuery()
        .Include(medicine => medicine.Category)
        .Include(medicine => medicine.Manufacturer)
        .Include(medicine => medicine.Ingredients).ThenInclude(mapping => mapping.Ingredient)
        .Include(medicine => medicine.Units).ThenInclude(mapping => mapping.Unit);

    private async Task<bool> ValidateMappings(MedicineRequest request, CancellationToken cancellationToken)
    {
        var ingredientIds = request.Ingredients.Select(item => item.ActiveIngredientId).Distinct().ToArray();
        if (ingredientIds.Length > 0)
        {
            var ingredientCount = await db.ActiveIngredients.CountAsync(
                item => ingredientIds.Contains(item.Id), cancellationToken);
            if (ingredientCount != ingredientIds.Length)
                ModelState.AddModelError(nameof(request.Ingredients), "One or more selected active ingredients do not exist.");
        }

        var unitIds = request.Units.Select(item => item.MedicineUnitId).Distinct().ToArray();
        var activeUnitCount = await db.MedicineUnits.CountAsync(
            item => unitIds.Contains(item.Id) && item.IsActive, cancellationToken);
        if (activeUnitCount != unitIds.Length)
            ModelState.AddModelError(nameof(request.Units), "One or more selected medicine units are inactive or do not exist.");

        return ModelState.IsValid;
    }

    private async Task<bool> ValidateUniqueCodes(MedicineRequest request, long? medicineId, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.Barcode)
            && await db.Medicines.AnyAsync(item => item.Id != medicineId && item.Barcode == request.Barcode.Trim(), cancellationToken))
            ModelState.AddModelError(nameof(request.Barcode), "This barcode is already assigned to another medicine.");

        if (!string.IsNullOrWhiteSpace(request.ProductCode)
            && await db.Medicines.AnyAsync(item => item.Id != medicineId && item.ProductCode == request.ProductCode.Trim(), cancellationToken))
            ModelState.AddModelError(nameof(request.ProductCode), "This product code is already assigned to another medicine.");

        return ModelState.IsValid;
    }

    private static void ApplyRequest(Medicine medicine, MedicineRequest request, MedicineCategory category, Manufacturer manufacturer)
    {
        medicine.Name = request.Name.Trim();
        medicine.GenericName = NormalizeOptional(request.GenericName);
        medicine.BrandName = NormalizeOptional(request.BrandName);
        medicine.CategoryId = category.Id;
        medicine.Category = category;
        medicine.ManufacturerId = manufacturer.Id;
        medicine.Manufacturer = manufacturer;
        medicine.Strength = request.Strength.Trim();
        medicine.DosageForm = request.DosageForm.Trim();
        medicine.Schedule = request.Schedule;
        medicine.Barcode = NormalizeOptional(request.Barcode);
        medicine.ProductCode = NormalizeOptional(request.ProductCode);
        medicine.ReorderLevel = request.ReorderLevel!.Value;
        medicine.UnitPrice = request.UnitPrice;
        medicine.RequiresPrescription = request.RequiresPrescription;
        medicine.Description = NormalizeOptional(request.Description);
        medicine.HsnCode = NormalizeOptional(request.HsnCode);
        medicine.GstRate = request.GstRate;
        medicine.PackSize = request.PackSize;
        medicine.Status = "Active";
    }

    private static void AddMappings(Medicine medicine, MedicineRequest request)
    {
        foreach (var ingredient in request.Ingredients)
            medicine.Ingredients.Add(new MedicineIngredient
            {
                Medicine = medicine,
                ActiveIngredientId = ingredient.ActiveIngredientId,
                Strength = ingredient.Strength,
                StrengthUnit = ingredient.StrengthUnit.Trim()
            });

        foreach (var unit in request.Units)
            medicine.Units.Add(new MedicineUnitMapping
            {
                Medicine = medicine,
                MedicineUnitId = unit.MedicineUnitId,
                ConversionFactor = unit.ConversionFactor,
                Price = unit.Price,
                IsBaseUnit = unit.IsBaseUnit,
                IsSellable = unit.IsSellable
            });
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool SameComposition(Medicine source, Medicine candidate)
    {
        if (source.Ingredients.Count != candidate.Ingredients.Count)
            return false;
        static IEnumerable<(string Name, decimal Strength, string Unit)> Composition(Medicine medicine) =>
            medicine.Ingredients
                .Select(item => (
                    (item.Ingredient.StandardName ?? item.Ingredient.Name).Trim().ToUpperInvariant(),
                    item.Strength,
                    item.StrengthUnit.Trim().ToUpperInvariant()))
                .OrderBy(item => item.Item1)
                .ThenBy(item => item.Strength)
                .ThenBy(item => item.Item3);
        return Composition(source).SequenceEqual(Composition(candidate));
    }

    private static MedicineDto ToDto(Medicine medicine) => new(
        medicine.Id,
        medicine.Name,
        medicine.GenericName ?? string.Empty,
        medicine.BrandName ?? string.Empty,
        medicine.CategoryId,
        medicine.Category.Name,
        medicine.ManufacturerId ?? 0,
        medicine.Manufacturer?.Name ?? string.Empty,
        medicine.Strength,
        medicine.DosageForm,
        medicine.Schedule,
        medicine.Barcode,
        medicine.ProductCode,
        medicine.ReorderLevel,
        medicine.UnitPrice,
        medicine.RequiresPrescription,
        medicine.Description,
        medicine.HsnCode,
        medicine.GstRate,
        medicine.PackSize,
        medicine.Status,
        medicine.Ingredients.OrderBy(item => item.Ingredient.Name)
            .Select(item => new MedicineIngredientDto(item.ActiveIngredientId, item.Ingredient.Name, item.Strength, item.StrengthUnit)).ToList(),
        medicine.Units.OrderBy(item => item.Unit.Name)
            .Select(item => new MedicineUnitDto(item.MedicineUnitId, item.Unit.Name, item.Unit.Abbreviation,
                item.ConversionFactor, item.Price, item.IsBaseUnit, item.IsSellable)).ToList(),
        medicine.CreatedAt,
        medicine.UpdatedAt);
}

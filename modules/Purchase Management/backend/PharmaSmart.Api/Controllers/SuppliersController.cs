using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Data;
using PharmaSmart.Api.Dtos;
using PharmaSmart.Api.Models;

namespace PharmaSmart.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SuppliersController(PurchaseDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await db.Suppliers.OrderBy(x => x.Name).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create(SupplierCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) return BadRequest("Supplier name is required.");
        var supplier = new Supplier {
            Name = dto.Name.Trim(), ContactPerson = dto.ContactPerson ?? "",
            Phone = dto.Phone ?? "", Email = dto.Email ?? "", Address = dto.Address ?? "",
            GstNumber = dto.GstNumber ?? ""
        };
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetAll), new { id = supplier.Id }, supplier);
    }
}

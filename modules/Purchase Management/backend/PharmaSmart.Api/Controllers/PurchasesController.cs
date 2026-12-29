using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Data;
using PharmaSmart.Api.Dtos;
using PharmaSmart.Api.Models;

namespace PharmaSmart.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PurchasesController(PurchaseDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var purchases = await db.Purchases.Include(x => x.Supplier).Include(x => x.Items)
            .OrderByDescending(x => x.PurchaseDate).ToListAsync();
        return Ok(purchases);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var purchase = await db.Purchases.Include(x => x.Supplier).Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id);
        return purchase is null ? NotFound() : Ok(purchase);
    }

    [HttpPost]
    public async Task<IActionResult> Create(PurchaseCreateDto dto)
    {
        if (dto.Items is null || dto.Items.Count == 0) return BadRequest("Add at least one medicine item.");
        if (!await db.Suppliers.AnyAsync(x => x.Id == dto.SupplierId && x.IsActive))
            return BadRequest("Select an active supplier.");
        if (dto.Items.Any(x => string.IsNullOrWhiteSpace(x.MedicineName) || x.Quantity <= 0 || x.UnitPrice < 0 || x.TaxPercent < 0))
            return BadRequest("Check medicine names, quantities, prices and tax percentages.");

        var purchase = new Purchase {
            PurchaseNumber = $"PUR-{DateTime.UtcNow:yyyyMMddHHmmssfff}",
            SupplierId = dto.SupplierId, ExpectedDate = dto.ExpectedDate,
            InvoiceNumber = dto.InvoiceNumber ?? "", Notes = dto.Notes ?? "",
            Status = PurchaseStatus.Ordered
        };
        foreach (var line in dto.Items)
        {
            var subtotal = decimal.Round(line.Quantity * line.UnitPrice, 2);
            var tax = decimal.Round(subtotal * line.TaxPercent / 100m, 2);
            purchase.Items.Add(new PurchaseItem {
                MedicineName = line.MedicineName.Trim(), MedicineCode = line.MedicineCode ?? "",
                Unit = string.IsNullOrWhiteSpace(line.Unit) ? "Unit" : line.Unit!,
                Quantity = line.Quantity, UnitPrice = line.UnitPrice, TaxPercent = line.TaxPercent,
                LineSubtotal = subtotal, TaxAmount = tax, LineTotal = subtotal + tax
            });
            purchase.Subtotal += subtotal;
            purchase.TaxTotal += tax;
        }
        purchase.GrandTotal = purchase.Subtotal + purchase.TaxTotal;
        db.Purchases.Add(purchase);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = purchase.Id }, purchase);
    }

    [HttpPost("{id:int}/receive")]
    public async Task<IActionResult> Receive(int id, ReceivePurchaseDto dto)
    {
        var purchase = await db.Purchases.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        if (purchase is null) return NotFound();
        if (purchase.Status == PurchaseStatus.Received || purchase.Status == PurchaseStatus.Cancelled)
            return BadRequest("This purchase cannot be received in its current status.");
        if (dto.Lines.Count != purchase.Items.Count) return BadRequest("Provide batch details for every purchase line.");

        foreach (var item in purchase.Items)
        {
            var line = dto.Lines.FirstOrDefault(x => x.PurchaseItemId == item.Id);
            if (line is null || string.IsNullOrWhiteSpace(line.BatchNumber) || line.ReceivedQuantity <= 0)
                return BadRequest($"Valid batch number and received quantity are required for {item.MedicineName}.");
            if (line.ExpiryDate.Date <= DateTime.UtcNow.Date)
                return BadRequest($"Expiry date for {item.MedicineName} must be in the future.");
            item.ReceivedQuantity = line.ReceivedQuantity;
            db.StockBatches.Add(new StockBatch {
                MedicineName = item.MedicineName, MedicineCode = item.MedicineCode,
                BatchNumber = line.BatchNumber.Trim(), ExpiryDate = line.ExpiryDate.Date,
                AvailableQuantity = line.ReceivedQuantity, PurchasePrice = item.UnitPrice,
                SupplierId = purchase.SupplierId, PurchaseId = purchase.Id
            });
        }
        purchase.Status = PurchaseStatus.Received;
        await db.SaveChangesAsync();
        return Ok(new { message = "Purchase received and stock batches created.", purchase.Id });
    }
}

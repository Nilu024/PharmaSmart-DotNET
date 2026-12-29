using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Data;
using PharmaSmart.Api.Models;
using PharmaSmart.Api.Services;

namespace PharmaSmart.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class SalesController(AppDbContext db) : ControllerBase
{
    [HttpGet("sales")]
    public async Task<IActionResult> GetSales(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        var query = db.Sales.AsNoTracking().Include(sale => sale.Customer).AsQueryable();
        if (from.HasValue)
            query = query.Where(sale => sale.SaleDate >= from.Value.ToDateTime(TimeOnly.MinValue));
        if (to.HasValue)
            query = query.Where(sale => sale.SaleDate < to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));

        return Ok(await query.OrderByDescending(sale => sale.SaleDate).Take(500)
            .Select(sale => new
            {
                sale.Id, sale.InvoiceNumber, sale.SaleDate,
                CustomerName = sale.Customer == null ? "Walk-in" : sale.Customer.CustomerName,
                sale.Subtotal, sale.DiscountAmount, sale.TaxAmount, sale.GrandTotal,
                sale.PaymentStatus, sale.SaleStatus
            }).ToListAsync(cancellationToken));
    }

    [HttpGet("sales/{id:long}")]
    public async Task<IActionResult> GetSale(long id, CancellationToken cancellationToken)
    {
        var sale = await db.Sales.AsNoTracking().Include(item => item.Customer)
            .Include(item => item.Cashier).Include(item => item.Items).ThenInclude(item => item.Medicine)
            .ThenInclude(item => item.Units).ThenInclude(item => item.Unit)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return sale is null ? NotFound() : Ok(ToInvoice(sale));
    }

    [HttpPost("sales")]
    public async Task<IActionResult> CreateSale(SaleRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey) || request.IdempotencyKey.Length > 100)
            return BadRequest(new { message = "A unique idempotency key (up to 100 characters) is required." });
        if (request.Items is null || request.Items.Count == 0
            || request.Items.Any(item => item.MedicineId <= 0 || item.Quantity <= 0
                || string.IsNullOrWhiteSpace(item.Unit)))
            return BadRequest(new { message = "Add at least one valid medicine line to the sale." });
        if (request.DiscountAmount < 0)
            return BadRequest(new { message = "Discount cannot be negative." });
        if (!new[] { "Cash", "UPI", "Card", "Other" }.Contains(request.PaymentMethod, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "Choose Cash, UPI, Card, or Other as the payment method." });

        var priorSale = await db.Sales.AsNoTracking().Include(sale => sale.Customer)
            .Include(sale => sale.Items).ThenInclude(item => item.Medicine)
            .FirstOrDefaultAsync(sale => sale.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (priorSale is not null)
            return Ok(new { duplicate = true, invoice = ToInvoice(priorSale) });

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        priorSale = await db.Sales.AsNoTracking().Include(sale => sale.Customer)
            .Include(sale => sale.Items).ThenInclude(item => item.Medicine)
            .FirstOrDefaultAsync(sale => sale.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (priorSale is not null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Ok(new { duplicate = true, invoice = ToInvoice(priorSale) });
        }

        var customer = request.CustomerId.HasValue
            ? await db.Customers.FirstOrDefaultAsync(item => item.Id == request.CustomerId.Value, cancellationToken)
            : null;
        if (request.CustomerId.HasValue && customer is null)
            return BadRequest(new { message = "The selected customer does not exist." });

        var medicineIds = request.Items.Select(item => item.MedicineId).Distinct().ToArray();
        var medicines = await db.Medicines.Include(medicine => medicine.Units).ThenInclude(unit => unit.Unit)
            .Where(medicine => medicineIds.Contains(medicine.Id) && medicine.Status == "Active")
            .ToDictionaryAsync(medicine => medicine.Id, cancellationToken);
        if (medicines.Count != medicineIds.Length)
            return BadRequest(new { message = "One or more selected medicines are inactive or do not exist." });

        var restricted = request.Items.Any(item =>
            medicines[item.MedicineId].RequiresPrescription || medicines[item.MedicineId].Schedule != "OTC");
        Prescription? prescription = null;
        if (request.PrescriptionId.HasValue)
        {
            prescription = await db.Prescriptions.Include(item => item.Items)
                .FirstOrDefaultAsync(item => item.Id == request.PrescriptionId.Value, cancellationToken);
            if (prescription is null || prescription.VerificationStatus != "Verified"
                || prescription.CustomerId != request.CustomerId
                || prescription.PrescriptionDate > DateOnly.FromDateTime(DateTime.UtcNow))
                return BadRequest(new { message = "Select a verified prescription for this customer." });
        }
        if (restricted && prescription is null)
            return BadRequest(new { message = "A verified prescription is required for every prescription-category medicine." });

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var plannedItems = new List<PlannedSaleItem>();
        var prescriptionDispensed = new Dictionary<long, decimal>();
        foreach (var line in request.Items)
        {
            var medicine = medicines[line.MedicineId];
            var unit = medicine.Units.FirstOrDefault(mapping => mapping.IsSellable
                && (string.Equals(mapping.Unit.Name, line.Unit.Trim(), StringComparison.OrdinalIgnoreCase)
                    || string.Equals(mapping.Unit.Abbreviation, line.Unit.Trim(), StringComparison.OrdinalIgnoreCase)));
            if (unit is null || unit.ConversionFactor <= 0 || unit.Price <= 0)
                return BadRequest(new { message = $"Choose an active selling unit for {medicine.Name}." });
            if (line.Quantity > 100000)
                return BadRequest(new { message = "A sale line exceeds the supported quantity." });

            var baseQuantity = line.Quantity * unit.ConversionFactor;
            if (baseQuantity > 999999999.999m)
                return BadRequest(new { message = $"Quantity for {medicine.Name} exceeds the supported inventory limit." });
            if (medicine.Schedule != "OTC" || medicine.RequiresPrescription)
            {
                if (prescription is null)
                    return BadRequest(new { message = $"A verified prescription is required for {medicine.Name}." });
                var prescribed = prescription.Items.Where(item => item.MedicineId == medicine.Id)
                    .Sum(item => item.PrescribedQuantity);
                var dispensed = prescriptionDispensed.GetValueOrDefault(medicine.Id);
                if (prescribed <= 0 || dispensed + baseQuantity > prescribed)
                    return BadRequest(new { message = $"The sale exceeds the verified prescription quantity for {medicine.Name}." });
                prescriptionDispensed[medicine.Id] = dispensed + baseQuantity;
            }

            var eligible = await db.MedicineBatches
                .Where(batch => batch.MedicineId == medicine.Id && batch.Status == "Active"
                    && batch.ExpiryDate >= today && batch.AvailableQuantity - batch.ReservedQuantity > 0)
                .OrderBy(batch => batch.ExpiryDate).ThenBy(batch => batch.Id)
                .ToListAsync(cancellationToken);
            if (eligible.Count == 0)
                return Conflict(new { message = $"No unexpired stock is available for {medicine.Name}." });

            var selected = line.BatchId.HasValue
                ? eligible.FirstOrDefault(batch => batch.Id == line.BatchId.Value)
                : null;
            if (line.BatchId.HasValue && selected is null)
                return Conflict(new { message = "The selected batch is unavailable or expired." });
            var isOverride = selected is not null && selected.Id != eligible[0].Id;
            if (isOverride && (string.IsNullOrWhiteSpace(line.OverrideReason)
                || !(User.IsInRole("Admin") || User.IsInRole("Pharmacist"))))
                return Forbid();

            var batches = selected is null ? eligible : [selected];
            var remaining = baseQuantity;
            var allocations = new List<(MedicineBatch Batch, decimal BaseQuantity)>();
            foreach (var batch in batches)
            {
                var available = batch.AvailableQuantity - batch.ReservedQuantity;
                var allocated = Math.Min(remaining, available);
                if (allocated <= 0)
                    continue;
                allocations.Add((batch, allocated));
                remaining -= allocated;
                if (remaining <= 0)
                    break;
            }
            if (remaining > 0)
                return Conflict(new { message = $"Insufficient stock for {medicine.Name}." });

            var remainingSellingQuantity = line.Quantity;
            for (var index = 0; index < allocations.Count; index++)
            {
                var (batch, allocatedBaseQuantity) = allocations[index];
                var sellingQuantity = index == allocations.Count - 1
                    ? remainingSellingQuantity
                    : Math.Min(remainingSellingQuantity, allocatedBaseQuantity / unit.ConversionFactor);
                sellingQuantity = decimal.Round(sellingQuantity, 3, MidpointRounding.AwayFromZero);
                remainingSellingQuantity -= sellingQuantity;

                batch.AvailableQuantity -= allocatedBaseQuantity;
                batch.Version++;
                plannedItems.Add(new PlannedSaleItem(
                    medicine, unit, batch, sellingQuantity, allocatedBaseQuantity,
                    unit.Price, medicine.GstRate, line.OverrideReason?.Trim(), isOverride ? eligible[0].Id : null));
            }
        }

        var subtotal = decimal.Round(plannedItems.Sum(item => item.Gross), 2, MidpointRounding.AwayFromZero);
        if (subtotal > 9999999999.99m)
            return BadRequest(new { message = "Sale subtotal exceeds the supported billing limit." });
        if (request.DiscountAmount > subtotal)
            return BadRequest(new { message = "Discount cannot exceed the sale subtotal." });
        var discount = decimal.Round(request.DiscountAmount, 2, MidpointRounding.AwayFromZero);
        var allocatedDiscount = 0m;
        var taxTotal = 0m;
        for (var index = 0; index < plannedItems.Count; index++)
        {
            var item = plannedItems[index];
            item.Discount = index == plannedItems.Count - 1
                ? discount - allocatedDiscount
                : Math.Min(discount - allocatedDiscount,
                    decimal.Round(discount * item.Gross / subtotal, 2, MidpointRounding.AwayFromZero));
            allocatedDiscount += item.Discount;
            item.Tax = decimal.Round((item.Gross - item.Discount) * item.TaxRate / 100m, 2, MidpointRounding.AwayFromZero);
            taxTotal += item.Tax;
        }

        var sale = new Sale
        {
            InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..29],
            CustomerId = customer?.Id,
            CashierId = CurrentUserId(),
            Subtotal = subtotal,
            DiscountAmount = discount,
            TaxAmount = taxTotal,
            GrandTotal = subtotal - discount + taxTotal,
            IdempotencyKey = request.IdempotencyKey.Trim(),
            PaymentStatus = "Paid",
            SaleStatus = "Completed"
        };
        db.Sales.Add(sale);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Conflict(new { message = "Stock changed during checkout. Refresh inventory and try the sale again." });
        }

        foreach (var item in plannedItems)
        {
            var saleItem = new SaleItem
            {
                SaleId = sale.Id,
                MedicineId = item.Medicine.Id,
                BatchId = item.Batch.Id,
                UnitSold = item.Unit.Unit.Abbreviation ?? item.Unit.Unit.Name,
                Quantity = item.Quantity,
                BaseQuantity = item.BaseQuantity,
                UnitPrice = item.UnitPrice,
                DiscountAmount = item.Discount,
                TaxRate = item.TaxRate,
                HsnCode = item.Medicine.HsnCode,
                CgstAmount = decimal.Round(item.Tax / 2m, 2, MidpointRounding.AwayFromZero),
                SgstAmount = item.Tax - decimal.Round(item.Tax / 2m, 2, MidpointRounding.AwayFromZero),
                TotalAmount = item.Gross - item.Discount + item.Tax
            };
            db.SaleItems.Add(saleItem);
            db.StockMovements.Add(new StockMovement
            {
                BatchId = item.Batch.Id,
                MovementType = "Sale",
                Quantity = -item.BaseQuantity,
                PreviousQuantity = item.Batch.AvailableQuantity + item.BaseQuantity,
                NewQuantity = item.Batch.AvailableQuantity,
                ReferenceType = "Sale",
                ReferenceId = sale.Id,
                PerformedBy = sale.CashierId,
                Reason = sale.InvoiceNumber
            });
            if (item.SuggestedBatchId.HasValue && item.SuggestedBatchId != item.Batch.Id)
            {
                db.FefoOverrides.Add(new FefoOverride
                {
                    SaleItem = saleItem,
                    SuggestedBatchId = item.SuggestedBatchId.Value,
                    ActualBatchId = item.Batch.Id,
                    Reason = item.OverrideReason!,
                    ApprovedBy = sale.CashierId
                });
            }
            if (item.Medicine.RequiresPrescription || item.Medicine.Schedule != "OTC")
            {
                db.RestrictedDrugRegister.Add(new RestrictedDrugRegister
                {
                    SaleId = sale.Id,
                    SaleItem = saleItem,
                    PrescriptionId = prescription!.Id,
                    MedicineId = item.Medicine.Id,
                    BatchId = item.Batch.Id,
                    PatientName = Normalize(request.PatientName) ?? customer!.CustomerName,
                    PrescriberName = prescription.DoctorName,
                    PrescriberRegistrationNo = prescription.DoctorRegistrationNumber,
                    QuantityDispensed = item.BaseQuantity,
                    DispensedBy = sale.CashierId
                });
            }
        }
        db.Payments.Add(new Payment
        {
            SaleId = sale.Id,
            PaymentMethod = request.PaymentMethod.Trim(),
            Amount = sale.GrandTotal,
            TransactionReference = Normalize(request.TransactionReference)
        });
        AuditTrail.Record(db, sale.CashierId, "Create sale", "Sale", sale.Id, ClientIp,
            new { sale.InvoiceNumber, sale.GrandTotal, ItemCount = plannedItems.Count });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Conflict(new { message = "Stock changed during checkout. Refresh inventory and try the sale again." });
        }
        await transaction.CommitAsync(cancellationToken);

        var completed = await db.Sales.AsNoTracking().Include(item => item.Customer)
            .Include(item => item.Items).ThenInclude(item => item.Medicine)
            .ThenInclude(item => item.Units).ThenInclude(item => item.Unit)
            .FirstAsync(item => item.Id == sale.Id, cancellationToken);
        return CreatedAtAction(nameof(GetSale), new { id = sale.Id }, new { duplicate = false, invoice = ToInvoice(completed) });
    }

    [HttpPost("sales/{id:long}/returns")]
    public async Task<IActionResult> ReturnSale(long id, ReturnRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Items is null || request.Items.Count == 0
            || request.Items.Any(item => item.Quantity <= 0 || item.RestockQuantity < 0
                || string.IsNullOrWhiteSpace(item.Condition)))
            return BadRequest(new { message = "Provide a return reason and valid return line quantities and conditions." });

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var sale = await db.Sales.Include(item => item.Items).ThenInclude(item => item.Medicine)
            .ThenInclude(item => item.Units).ThenInclude(item => item.Unit)
            .Include(item => item.Items).ThenInclude(item => item.Batch)
            .FirstOrDefaultAsync(item => item.Id == id && item.SaleStatus == "Completed", cancellationToken);
        if (sale is null)
            return NotFound();

        var itemIds = request.Items.Select(item => item.SaleItemId).Distinct().ToArray();
        if (itemIds.Length != request.Items.Count)
            return BadRequest(new { message = "A sale line can appear only once in a return." });
        var saleItems = sale.Items.Where(item => itemIds.Contains(item.Id)).ToDictionary(item => item.Id);
        if (saleItems.Count != itemIds.Length)
            return BadRequest(new { message = "A return line does not belong to this sale." });
        var priorReturns = await db.SalesReturnItems.Where(item => itemIds.Contains(item.SaleItemId))
            .GroupBy(item => item.SaleItemId)
            .Select(group => new { Id = group.Key, Quantity = group.Sum(item => item.ReturnQuantity) })
            .ToDictionaryAsync(item => item.Id, item => item.Quantity, cancellationToken);

        var totalRefund = 0m;
        var validated = new List<(ReturnLineRequest Request, SaleItem SaleItem, MedicineUnitMapping Unit, decimal BaseReturn, decimal Refund)>();
        foreach (var line in request.Items)
        {
            var sold = saleItems[line.SaleItemId];
            var previouslyReturned = priorReturns.GetValueOrDefault(sold.Id);
            if (line.Quantity + previouslyReturned > sold.Quantity)
                return Conflict(new { message = $"Return quantity exceeds the remaining amount for {sold.Medicine.Name}." });
            var unit = sold.Medicine.Units.FirstOrDefault(mapping =>
                string.Equals(mapping.Unit.Abbreviation ?? mapping.Unit.Name, sold.UnitSold, StringComparison.OrdinalIgnoreCase));
            if (unit is null)
                return Conflict(new { message = $"The sold unit mapping no longer exists for {sold.Medicine.Name}." });
            var baseReturn = line.Quantity * unit.ConversionFactor;
            if (line.RestockQuantity > baseReturn)
                return BadRequest(new { message = "Restock quantity cannot exceed the returned base quantity." });
            if (line.RestockQuantity > 0
                && (!string.Equals(line.Condition, "Sealed", StringComparison.OrdinalIgnoreCase)
                    || sold.Batch.ExpiryDate < DateOnly.FromDateTime(DateTime.UtcNow)
                    || sold.Batch.Status != "Active"))
                return BadRequest(new { message = "Only unexpired, sealed stock can be restocked." });

            var refund = decimal.Round(sold.TotalAmount * line.Quantity / sold.Quantity, 2, MidpointRounding.AwayFromZero);
            totalRefund += refund;
            validated.Add((line, sold, unit, baseReturn, refund));
        }

        var returnRecord = new SalesReturn
        {
            ReturnNumber = $"RET-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..29],
            SaleId = sale.Id,
            ReturnedBy = CurrentUserId(),
            TotalRefund = totalRefund,
            Reason = request.Reason.Trim(),
            Status = "Completed"
        };
        db.SalesReturns.Add(returnRecord);
        foreach (var (line, saleItem, _, _, refund) in validated)
        {
            db.SalesReturnItems.Add(new SalesReturnItem
            {
                SalesReturn = returnRecord,
                SaleItemId = saleItem.Id,
                BatchId = saleItem.BatchId,
                ReturnQuantity = line.Quantity,
                Condition = line.Condition.Trim(),
                RestockQuantity = line.RestockQuantity
            });
            if (line.RestockQuantity <= 0)
                continue;

            var batch = await db.MedicineBatches.FirstAsync(item => item.Id == saleItem.BatchId, cancellationToken);
            var previous = batch.AvailableQuantity;
            batch.AvailableQuantity += line.RestockQuantity;
            batch.Version++;
            db.StockMovements.Add(new StockMovement
            {
                BatchId = batch.Id,
                MovementType = "Return",
                Quantity = line.RestockQuantity,
                PreviousQuantity = previous,
                NewQuantity = batch.AvailableQuantity,
                ReferenceType = "SalesReturn",
                PerformedBy = CurrentUserId(),
                Reason = returnRecord.ReturnNumber
            });
        }

        var fullReturn = sale.Items.All(item =>
            priorReturns.GetValueOrDefault(item.Id) + validated.Where(line => line.SaleItem.Id == item.Id).Sum(line => line.Request.Quantity)
            >= item.Quantity);
        sale.SaleStatus = fullReturn ? "Returned" : "PartiallyReturned";
        sale.PaymentStatus = fullReturn ? "Refunded" : "PartiallyRefunded";
        var payment = await db.Payments.FirstOrDefaultAsync(item => item.SaleId == sale.Id, cancellationToken);
        if (payment is not null)
            payment.PaymentStatus = sale.PaymentStatus;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Conflict(new { message = "Stock changed during the return. Refresh the invoice and try again." });
        }
        AuditTrail.Record(db, CurrentUserId(), "Return sale", "SalesReturn", returnRecord.Id, ClientIp,
            new { returnRecord.ReturnNumber, returnRecord.TotalRefund, returnRecord.Reason });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new { returnRecord.Id, returnRecord.ReturnNumber, returnRecord.TotalRefund, returnRecord.Status });
    }

    [HttpGet("compliance/restricted-drugs"), Authorize(Roles = "Admin,Pharmacist")]
    public async Task<IActionResult> GetRestrictedDrugRegister(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        var query = db.RestrictedDrugRegister.AsNoTracking().AsQueryable();
        if (from.HasValue)
            query = query.Where(item => item.DispensedAt >= from.Value.ToDateTime(TimeOnly.MinValue));
        if (to.HasValue)
            query = query.Where(item => item.DispensedAt < to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return Ok(await query.OrderByDescending(item => item.DispensedAt).Take(1000)
            .Select(item => new
            {
                item.Id, item.SaleId, item.SaleItemId, item.PrescriptionId, item.MedicineId,
                MedicineName = item.Medicine.Name, item.BatchId, item.PatientName,
                item.PrescriberName, item.PrescriberRegistrationNo, item.QuantityDispensed,
                item.DispensedBy, item.DispensedAt
            }).ToListAsync(cancellationToken));
    }

    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    private static object ToInvoice(Sale sale) => new
    {
        sale.Id, sale.InvoiceNumber, sale.SaleDate,
        Customer = sale.Customer?.CustomerName ?? "Walk-in",
        Cashier = sale.Cashier?.FullName,
        sale.Subtotal, sale.DiscountAmount, sale.TaxAmount, sale.GrandTotal,
        sale.PaymentStatus, sale.SaleStatus,
        Items = sale.Items.Select(item => new
        {
            item.Id, item.MedicineId, item.BatchId, MedicineName = item.Medicine.Name, item.UnitSold,
            ConversionFactor = item.Medicine.Units.FirstOrDefault(unit =>
                string.Equals(unit.Unit.Abbreviation ?? unit.Unit.Name, item.UnitSold, StringComparison.OrdinalIgnoreCase))?.ConversionFactor ?? 1m,
            item.Quantity, item.BaseQuantity, item.UnitPrice, item.DiscountAmount,
            item.TaxRate, item.TotalAmount
        })
    };

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed class PlannedSaleItem(
        Medicine medicine,
        MedicineUnitMapping unit,
        MedicineBatch batch,
        decimal quantity,
        decimal baseQuantity,
        decimal unitPrice,
        decimal taxRate,
        string? overrideReason,
        long? suggestedBatchId)
    {
        public Medicine Medicine { get; } = medicine;
        public MedicineUnitMapping Unit { get; } = unit;
        public MedicineBatch Batch { get; } = batch;
        public decimal Quantity { get; } = quantity;
        public decimal BaseQuantity { get; } = baseQuantity;
        public decimal UnitPrice { get; } = unitPrice;
        public decimal TaxRate { get; } = taxRate;
        public string? OverrideReason { get; } = overrideReason;
        public long? SuggestedBatchId { get; } = suggestedBatchId;
        public decimal Gross => decimal.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);
        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
    }
}

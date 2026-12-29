using System.Security.Claims;
using System.Text;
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
public class InsightsController(AppDbContext db, IWebHostEnvironment environment, IConfiguration configuration) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var today = now.Date;
        var todaySales = await db.Sales.AsNoTracking()
            .Where(sale => sale.SaleDate >= today && sale.SaleStatus == "Completed")
            .Select(sale => new { sale.GrandTotal, sale.TaxAmount })
            .ToListAsync(cancellationToken);
        var lastSevenDays = await db.Sales.AsNoTracking()
            .Where(sale => sale.SaleDate >= today.AddDays(-6) && sale.SaleDate < today.AddDays(1)
                && sale.SaleStatus == "Completed")
            .Select(sale => new { sale.SaleDate, sale.GrandTotal })
            .ToListAsync(cancellationToken);
        var dailySales = lastSevenDays.GroupBy(item => DateOnly.FromDateTime(item.SaleDate))
            .ToDictionary(group => group.Key, group => group.Sum(item => item.GrandTotal));
        var trend = Enumerable.Range(0, 7)
            .Select(offset => DateOnly.FromDateTime(today.AddDays(offset - 6)))
            .Select(date => new { date, total = dailySales.GetValueOrDefault(date) })
            .ToList();

        var dateToday = DateOnly.FromDateTime(now);
        var expiringIn = dateToday.AddDays(30);
        var stockByMedicine = await db.MedicineBatches.AsNoTracking()
            .Where(batch => batch.Status == "Active" && batch.ExpiryDate >= dateToday)
            .GroupBy(batch => batch.MedicineId)
            .Select(group => new { MedicineId = group.Key, Quantity = group.Sum(batch => batch.AvailableQuantity - batch.ReservedQuantity) })
            .ToDictionaryAsync(item => item.MedicineId, item => item.Quantity, cancellationToken);
        var medicines = await db.Medicines.AsNoTracking().Where(item => item.Status == "Active").ToListAsync(cancellationToken);
        var lowStock = medicines.Count(medicine =>
            medicine.ReorderLevel > 0 && stockByMedicine.GetValueOrDefault(medicine.Id) <= medicine.ReorderLevel);
        var expiringCount = await db.MedicineBatches.AsNoTracking()
            .CountAsync(batch => batch.Status == "Active" && batch.AvailableQuantity > batch.ReservedQuantity
                && batch.ExpiryDate <= expiringIn, cancellationToken);
        var inventoryValue = await db.MedicineBatches.AsNoTracking()
            .Where(batch => batch.Status == "Active")
            .SumAsync(batch => (decimal?)((batch.AvailableQuantity - batch.ReservedQuantity) * batch.PurchasePrice), cancellationToken) ?? 0;
        var unreadNotifications = await db.Notifications.AsNoTracking()
            .CountAsync(item => !item.IsRead && (item.RecipientId == null || item.RecipientId == CurrentUserId()), cancellationToken);
        var recentSales = await db.Sales.AsNoTracking().Include(sale => sale.Customer)
            .Where(sale => sale.SaleDate >= today.AddDays(-30))
            .OrderByDescending(sale => sale.SaleDate).Take(6)
            .Select(sale => new
            {
                sale.Id, sale.InvoiceNumber, sale.SaleDate,
                Customer = sale.Customer == null ? "Walk-in" : sale.Customer.CustomerName,
                sale.GrandTotal, sale.SaleStatus
            }).ToListAsync(cancellationToken);

        return Ok(new
        {
            todaySales = todaySales.Sum(item => item.GrandTotal),
            todayTransactions = todaySales.Count,
            lowStockCount = lowStock,
            expiringBatchCount = expiringCount,
            inventoryValue,
            unreadNotifications,
            last7Days = trend,
            recentSales
        });
    }

    [HttpGet("prescriptions")]
    public async Task<IActionResult> GetPrescriptions(CancellationToken cancellationToken) =>
        Ok(await db.Prescriptions.AsNoTracking().Include(item => item.Customer).Include(item => item.Items)
            .ThenInclude(item => item.Medicine).OrderByDescending(item => item.CreatedAt).Take(500)
            .Select(item => new
            {
                item.Id, item.PrescriptionNumber, item.CustomerId,
                CustomerName = item.Customer.CustomerName, item.DoctorName,
                item.DoctorRegistrationNumber, item.PrescriptionDate, item.DocumentPath,
                item.VerificationStatus, item.VerifiedBy, item.CreatedAt,
                Items = item.Items.Select(line => new
                {
                    line.MedicineId, MedicineName = line.Medicine.Name,
                    line.PrescribedQuantity, line.DosageInstructions, line.Duration
                })
            }).ToListAsync(cancellationToken));

    [HttpPost("prescriptions")]
    public async Task<IActionResult> CreatePrescription(PrescriptionRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.PrescriptionNumber) || request.PrescriptionNumber.Length > 50
            || string.IsNullOrWhiteSpace(request.DoctorName) || request.DoctorName.Length > 150
            || request.Items is null || request.Items.Count == 0
            || request.Items.Any(item => item.MedicineId <= 0 || item.Quantity <= 0))
            return BadRequest(new { message = "Provide prescription number, prescriber, and at least one valid medicine line." });

        if (request.PrescriptionDate > DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest(new { message = "Prescription date cannot be in the future." });
        if (await db.Prescriptions.AnyAsync(item => item.PrescriptionNumber == request.PrescriptionNumber.Trim(), cancellationToken))
            return Conflict(new { message = "This prescription number is already recorded." });
        if (!await db.Customers.AnyAsync(customer => customer.Id == request.CustomerId, cancellationToken))
            return BadRequest(new { message = "Select an existing customer for the prescription." });
        var medicineIds = request.Items.Select(item => item.MedicineId).Distinct().ToArray();
        if (await db.Medicines.CountAsync(medicine => medicineIds.Contains(medicine.Id), cancellationToken) != medicineIds.Length)
            return BadRequest(new { message = "One or more prescribed medicines do not exist." });

        var prescription = new Prescription
        {
            PrescriptionNumber = request.PrescriptionNumber.Trim(),
            CustomerId = request.CustomerId,
            DoctorName = request.DoctorName.Trim(),
            DoctorRegistrationNumber = Normalize(request.DoctorRegistrationNumber),
            PrescriptionDate = request.PrescriptionDate
        };
        db.Prescriptions.Add(prescription);
        foreach (var line in request.Items)
            db.PrescriptionItems.Add(new PrescriptionItem
            {
                Prescription = prescription,
                MedicineId = line.MedicineId,
                PrescribedQuantity = line.Quantity,
                DosageInstructions = Normalize(line.DosageInstructions),
                Duration = Normalize(line.Duration)
            });
        await db.SaveChangesAsync(cancellationToken);
        AuditTrail.Record(db, CurrentUserId(), "Create", "Prescription", prescription.Id, ClientIp,
            new { prescription.PrescriptionNumber, prescription.CustomerId });
        await db.SaveChangesAsync(cancellationToken);
        return Created($"/api/prescriptions/{prescription.Id}", new { prescription.Id, prescription.PrescriptionNumber, prescription.VerificationStatus });
    }

    [HttpPut("prescriptions/{id:long}/verification"), Authorize(Roles = "Admin,Pharmacist")]
    public async Task<IActionResult> VerifyPrescription(
        long id,
        PrescriptionVerificationRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Status is not ("Verified" or "Rejected"))
            return BadRequest(new { message = "Verification status must be Verified or Rejected." });
        var prescription = await db.Prescriptions.FindAsync([id], cancellationToken);
        if (prescription is null)
            return NotFound();
        if (prescription.VerificationStatus != "Pending")
            return Conflict(new { message = "Only pending prescriptions can be verified." });
        var previous = prescription.VerificationStatus;
        prescription.VerificationStatus = request.Status;
        prescription.VerifiedBy = CurrentUserId();
        AuditTrail.Record(db, CurrentUserId(), "Verify prescription", "Prescription", id, ClientIp,
            new { prescription.VerificationStatus, request.Reason }, new { previous });
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { prescription.Id, prescription.VerificationStatus, prescription.VerifiedBy });
    }

    [HttpPost("prescriptions/{id:long}/document")]
    [RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> UploadPrescriptionDocument(
        long id,
        IFormFile document,
        CancellationToken cancellationToken)
    {
        if (document is null || document.Length is <= 0 or > 5_000_000)
            return BadRequest(new { message = "Upload a non-empty PDF, JPEG, or PNG file no larger than 5 MB." });
        var extension = Path.GetExtension(document.FileName).ToLowerInvariant();
        if (extension is not (".pdf" or ".jpg" or ".jpeg" or ".png"))
            return BadRequest(new { message = "Only PDF, JPEG, and PNG prescription documents are accepted." });
        var prescription = await db.Prescriptions.FindAsync([id], cancellationToken);
        if (prescription is null)
            return NotFound();

        await using var content = new MemoryStream();
        await document.CopyToAsync(content, cancellationToken);
        var bytes = content.ToArray();
        if (!HasValidSignature(bytes, extension))
            return BadRequest(new { message = "The uploaded file content does not match its file type." });

        var configuredPath = configuration["Storage:PrescriptionPath"];
        var root = Path.GetFullPath(configuredPath ?? Path.Combine(environment.ContentRootPath, "App_Data", "prescriptions"));
        Directory.CreateDirectory(root);
        var filename = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(root, filename);
        await System.IO.File.WriteAllBytesAsync(fullPath, bytes, cancellationToken);
        prescription.DocumentPath = filename;
        AuditTrail.Record(db, CurrentUserId(), "Upload prescription document", "Prescription", id, ClientIp,
            new { FileType = extension, document.Length });
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { prescription.Id, documentStored = true });
    }

    [HttpGet("prescriptions/{id:long}/document"), Authorize(Roles = "Admin,Pharmacist")]
    public async Task<IActionResult> DownloadPrescriptionDocument(long id, CancellationToken cancellationToken)
    {
        var prescription = await db.Prescriptions.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (prescription?.DocumentPath is null)
            return NotFound();
        if (Path.GetFileName(prescription.DocumentPath) != prescription.DocumentPath)
            return Problem("The stored prescription document reference is invalid.");

        var configuredPath = configuration["Storage:PrescriptionPath"];
        var root = Path.GetFullPath(configuredPath ?? Path.Combine(environment.ContentRootPath, "App_Data", "prescriptions"));
        var fullPath = Path.Combine(root, prescription.DocumentPath);
        if (!System.IO.File.Exists(fullPath))
            return NotFound();
        var type = Path.GetExtension(fullPath).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => "application/octet-stream"
        };
        return PhysicalFile(fullPath, type, enableRangeProcessing: false);
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> GetNotifications([FromQuery] bool unreadOnly, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var query = db.Notifications.AsNoTracking()
            .Where(item => item.RecipientId == null || item.RecipientId == userId);
        if (unreadOnly)
            query = query.Where(item => !item.IsRead);
        return Ok(await query.OrderByDescending(item => item.CreatedAt).Take(200).ToListAsync(cancellationToken));
    }

    [HttpPut("notifications/{id:long}/read")]
    public async Task<IActionResult> MarkNotificationRead(long id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var notification = await db.Notifications.FirstOrDefaultAsync(
            item => item.Id == id && (item.RecipientId == null || item.RecipientId == userId), cancellationToken);
        if (notification is null)
            return NotFound();
        notification.IsRead = true;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("expiry-actions"), Authorize(Roles = "Admin,Inventory Manager,Pharmacist")]
    public async Task<IActionResult> GetExpiryActions(CancellationToken cancellationToken) =>
        Ok(await db.ExpiryActions.AsNoTracking().Include(item => item.Batch).ThenInclude(item => item.Medicine)
            .OrderByDescending(item => item.Id).Take(500)
            .Select(item => new
            {
                item.Id, item.BatchId, MedicineName = item.Batch.Medicine.Name, item.Batch.BatchNumber,
                item.ActionType, item.ValueAtRisk, item.Status, item.DecidedBy, item.DecisionDate, item.Remarks
            }).ToListAsync(cancellationToken));

    [HttpPost("expiry-actions"), Authorize(Roles = "Admin,Inventory Manager,Pharmacist")]
    public async Task<IActionResult> CreateExpiryAction(ExpiryActionRequest request, CancellationToken cancellationToken)
    {
        var validActions = new[] { "SupplierReturn", "Discount", "Transfer", "WriteOff" };
        if (!validActions.Contains(request.ActionType, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "Choose SupplierReturn, Discount, Transfer, or WriteOff." });
        if (!new[] { "Open", "Planned", "Completed" }.Contains(request.Status, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "Expiry action status must be Open, Planned, or Completed." });
        var actionType = validActions.First(item => item.Equals(request.ActionType, StringComparison.OrdinalIgnoreCase));
        var actionStatus = new[] { "Open", "Planned", "Completed" }
            .First(item => item.Equals(request.Status, StringComparison.OrdinalIgnoreCase));
        var batch = await db.MedicineBatches.Include(item => item.Medicine)
            .FirstOrDefaultAsync(item => item.Id == request.BatchId, cancellationToken);
        if (batch is null)
            return NotFound();

        var action = new ExpiryAction
        {
            BatchId = batch.Id,
            ActionType = actionType,
            Status = actionStatus,
            ValueAtRisk = batch.AvailableQuantity * batch.PurchasePrice,
            DecidedBy = CurrentUserId(),
            DecisionDate = DateTime.UtcNow,
            Remarks = Normalize(request.Remarks)
        };
        if (actionStatus == "Completed" && (actionType is "SupplierReturn" or "WriteOff"))
        {
            var previous = batch.AvailableQuantity;
            batch.AvailableQuantity = batch.ReservedQuantity;
            batch.Status = actionType == "WriteOff" ? "Expired" : "Quarantined";
            batch.Version++;
            db.StockMovements.Add(new StockMovement
            {
                BatchId = batch.Id,
                MovementType = actionType == "WriteOff" ? "Damage" : "PurchaseReturn",
                Quantity = batch.AvailableQuantity - previous,
                PreviousQuantity = previous,
                NewQuantity = batch.AvailableQuantity,
                PerformedBy = CurrentUserId(),
                Reason = request.Remarks
            });
        }
        db.ExpiryActions.Add(action);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { message = "Stock changed while recording the expiry action. Refresh and try again." });
        }
        AuditTrail.Record(db, CurrentUserId(), "Record expiry action", "ExpiryAction", action.Id, ClientIp,
            new { action.BatchId, action.ActionType, action.Status, action.ValueAtRisk });
        await db.SaveChangesAsync(cancellationToken);
        return Created($"/api/expiry-actions/{action.Id}", new { action.Id, action.Status, action.ValueAtRisk });
    }

    [HttpGet("reorder-suggestions"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> GetReorderSuggestions(CancellationToken cancellationToken) =>
        Ok(await db.ReorderSuggestions.AsNoTracking().Include(item => item.Medicine)
            .OrderBy(item => item.Status).ThenByDescending(item => item.GeneratedAt).Take(500)
            .Select(item => new
            {
                item.Id, item.MedicineId, MedicineName = item.Medicine.Name, item.SuggestedQuantity,
                item.CurrentStock, item.AverageDailySales, item.LeadTimeDays,
                item.SuggestedSupplierId, item.Status, item.GeneratedAt
            }).ToListAsync(cancellationToken));

    [HttpPut("reorder-suggestions/{id:long}"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> UpdateReorderSuggestion(long id, ReorderSuggestionUpdate request, CancellationToken cancellationToken)
    {
        if (request.Status is not ("Reviewed" or "Ordered" or "Dismissed"))
            return BadRequest(new { message = "Suggestion status must be Reviewed, Ordered, or Dismissed." });
        var suggestion = await db.ReorderSuggestions.FindAsync([id], cancellationToken);
        if (suggestion is null)
            return NotFound();
        suggestion.Status = request.Status;
        suggestion.ReviewedBy = CurrentUserId();
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { suggestion.Id, suggestion.Status });
    }

    [HttpGet("reports/sales")]
    public async Task<IActionResult> SalesReport(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
    {
        if (from == default || to == default || to < from || to.DayNumber - from.DayNumber > 366)
            return BadRequest(new { message = "Provide a valid date range of no more than 367 days." });
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var sales = await db.Sales.AsNoTracking()
            .Where(sale => sale.SaleDate >= start && sale.SaleDate < end && sale.SaleStatus != "Cancelled")
            .ToListAsync(cancellationToken);
        var salesIds = sales.Select(sale => sale.Id).ToArray();
        var items = await db.SaleItems.AsNoTracking().Where(item => salesIds.Contains(item.SaleId))
            .GroupBy(item => item.Medicine.Name)
            .Select(group => new { medicine = group.Key, quantity = group.Sum(item => item.BaseQuantity), revenue = group.Sum(item => item.TotalAmount) })
            .OrderByDescending(item => item.revenue).Take(20).ToListAsync(cancellationToken);
        return Ok(new
        {
            from, to, transactions = sales.Count,
            subtotal = sales.Sum(sale => sale.Subtotal),
            discounts = sales.Sum(sale => sale.DiscountAmount),
            tax = sales.Sum(sale => sale.TaxAmount),
            total = sales.Sum(sale => sale.GrandTotal),
            topMedicines = items
        });
    }

    [HttpGet("reports/purchases"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> PurchasesReport(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
    {
        if (from == default || to == default || to < from || to.DayNumber - from.DayNumber > 366)
            return BadRequest(new { message = "Provide a valid date range of no more than 367 days." });
        var orders = await db.PurchaseOrders.AsNoTracking().Include(order => order.Supplier)
            .Where(order => order.OrderDate >= from && order.OrderDate <= to)
            .OrderByDescending(order => order.OrderDate)
            .Select(order => new { order.OrderNumber, Supplier = order.Supplier.SupplierName, order.OrderDate, order.TotalAmount, order.Status })
            .ToListAsync(cancellationToken);
        return Ok(new { from, to, total = orders.Sum(order => order.TotalAmount), orders });
    }

    [HttpGet("reports/inventory"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> InventoryReport(CancellationToken cancellationToken)
    {
        var rows = await db.MedicineBatches.AsNoTracking().Include(batch => batch.Medicine)
            .Where(batch => batch.Status == "Active")
            .GroupBy(batch => new { batch.MedicineId, batch.Medicine.Name, batch.Medicine.ReorderLevel })
            .Select(group => new
            {
                medicineId = group.Key.MedicineId,
                medicine = group.Key.Name,
                reorderLevel = group.Key.ReorderLevel,
                quantity = group.Sum(batch => batch.AvailableQuantity),
                costValue = group.Sum(batch => batch.AvailableQuantity * batch.PurchasePrice),
                retailValue = group.Sum(batch => batch.AvailableQuantity * batch.SellingPrice),
                batches = group.Count()
            })
            .OrderBy(row => row.medicine)
            .ToListAsync(cancellationToken);
        return Ok(new
        {
            medicineCount = rows.Count(row => row.quantity > 0),
            lowStockCount = rows.Count(row => row.quantity <= row.reorderLevel),
            totalQuantity = rows.Sum(row => row.quantity),
            totalCostValue = rows.Sum(row => row.costValue),
            totalRetailValue = rows.Sum(row => row.retailValue),
            medicines = rows
        });
    }

    [HttpGet("reports/profit"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> ProfitReport(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
    {
        if (from == default || to == default || to < from || to.DayNumber - from.DayNumber > 366)
            return BadRequest(new { message = "Provide a valid date range of no more than 367 days." });
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var sales = await db.Sales.AsNoTracking()
            .Where(sale => sale.SaleDate >= start && sale.SaleDate < end && sale.SaleStatus != "Cancelled")
            .Select(sale => new { sale.Id, sale.GrandTotal, sale.TaxAmount })
            .ToListAsync(cancellationToken);
        var saleIds = sales.Select(sale => sale.Id).ToArray();
        var soldCost = await db.SaleItems.AsNoTracking().Where(item => saleIds.Contains(item.SaleId))
            .SumAsync(item => item.BaseQuantity * item.Batch.PurchasePrice, cancellationToken);
        var returnedSales = await db.SalesReturns.AsNoTracking()
            .Where(item => item.ReturnDate >= start && item.ReturnDate < end && item.Status == "Completed")
            .Select(item => new { item.Id, item.TotalRefund })
            .ToListAsync(cancellationToken);
        var returnIds = returnedSales.Select(item => item.Id).ToArray();
        var returnItems = await db.SalesReturnItems.AsNoTracking()
            .Where(item => returnIds.Contains(item.SalesReturnId))
            .Select(item => new
            {
                item.RestockQuantity,
                item.ReturnQuantity,
                item.SaleItem.Quantity,
                item.SaleItem.TotalAmount,
                Tax = item.SaleItem.CgstAmount + item.SaleItem.SgstAmount + item.SaleItem.IgstAmount,
                Cost = item.SaleItem.Batch.PurchasePrice
            })
            .ToListAsync(cancellationToken);
        var restockedCost = returnItems.Sum(item => item.RestockQuantity * item.Cost);
        var returnedRevenueExcludingTax = returnItems.Sum(item =>
            item.ReturnQuantity * (item.TotalAmount - item.Tax) / item.Quantity);
        var revenueExcludingTax = sales.Sum(sale => sale.GrandTotal - sale.TaxAmount) -
            returnedRevenueExcludingTax;
        var netCostOfGoods = soldCost - restockedCost;
        return Ok(new
        {
            from, to, transactions = sales.Count,
            grossSalesInclTax = sales.Sum(sale => sale.GrandTotal),
            taxCollected = sales.Sum(sale => sale.TaxAmount),
            refunds = returnedSales.Sum(item => item.TotalRefund),
            revenueExcludingTax,
            costOfGoodsSold = netCostOfGoods,
            estimatedGrossProfit = revenueExcludingTax - netCostOfGoods
        });
    }

    [HttpGet("reports/expiry"), Authorize(Roles = "Admin,Inventory Manager,Pharmacist")]
    public async Task<IActionResult> ExpiryReport([FromQuery] int days = 90, CancellationToken cancellationToken = default)
    {
        if (days is < 1 or > 365)
            return BadRequest(new { message = "Expiry window must be between 1 and 365 days." });
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var cutoff = today.AddDays(days);
        var rows = await db.MedicineBatches.AsNoTracking().Include(batch => batch.Medicine)
            .Where(batch => batch.ExpiryDate <= cutoff && batch.AvailableQuantity > batch.ReservedQuantity)
            .OrderBy(batch => batch.ExpiryDate)
            .Select(batch => new
            {
                batch.Id, Medicine = batch.Medicine.Name, batch.BatchNumber, batch.ExpiryDate,
                Quantity = batch.AvailableQuantity - batch.ReservedQuantity,
                batch.PurchasePrice,
                ValueAtRisk = (batch.AvailableQuantity - batch.ReservedQuantity) * batch.PurchasePrice,
                batch.Status
            }).ToListAsync(cancellationToken);
        return Ok(new { today, days, totalValueAtRisk = rows.Sum(row => row.ValueAtRisk), batches = rows });
    }

    [HttpGet("reports/sales.csv")]
    public async Task<IActionResult> ExportSales(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
    {
        if (from == default || to == default || to < from || to.DayNumber - from.DayNumber > 366)
            return BadRequest(new { message = "Provide a valid date range of no more than 367 days." });
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var sales = await db.Sales.AsNoTracking().Include(sale => sale.Customer)
            .Where(sale => sale.SaleDate >= start && sale.SaleDate < end)
            .OrderBy(sale => sale.SaleDate)
            .ToListAsync(cancellationToken);
        var csv = new StringBuilder("Invoice,Date,Customer,Subtotal,Discount,Tax,Total,Status\r\n");
        foreach (var sale in sales)
        {
            var fields = new[]
            {
                sale.InvoiceNumber, sale.SaleDate.ToString("yyyy-MM-dd HH:mm:ss"),
                sale.Customer?.CustomerName ?? "Walk-in", sale.Subtotal.ToString("0.00"),
                sale.DiscountAmount.ToString("0.00"), sale.TaxAmount.ToString("0.00"),
                sale.GrandTotal.ToString("0.00"), sale.SaleStatus
            };
            csv.AppendLine(string.Join(",", fields.Select(Csv)));
        }
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8", $"pharmasmart-sales-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
    }

    [HttpGet("audit-logs"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAuditLogs(CancellationToken cancellationToken) =>
        Ok(await db.AuditLogs.AsNoTracking().OrderByDescending(item => item.CreatedAt).Take(500)
            .Select(item => new
            {
                item.Id, item.UserId, item.Action, item.EntityName, item.EntityId,
                item.OldValues, item.NewValues, item.IpAddress, item.CreatedAt
            }).ToListAsync(cancellationToken));

    [HttpGet("settings"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken) =>
        Ok(await db.SystemSettings.AsNoTracking().OrderBy(item => item.SettingKey).ToListAsync(cancellationToken));

    [HttpPut("settings/{key}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateSetting(string key, SystemSettingRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > 100 || request.SettingValue is null || request.SettingValue.Length > 4000)
            return BadRequest(new { message = "Setting key and value are required; the key is limited to 100 characters and the value to 4,000." });
        var setting = await db.SystemSettings.FirstOrDefaultAsync(item => item.SettingKey == key, cancellationToken);
        if (setting is null)
        {
            setting = new SystemSetting { SettingKey = key };
            db.SystemSettings.Add(setting);
        }
        setting.SettingValue = request.SettingValue;
        setting.Description = Normalize(request.Description);
        setting.UpdatedBy = CurrentUserId();
        setting.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        AuditTrail.Record(db, CurrentUserId(), "Update setting", "SystemSetting", setting.Id, ClientIp,
            new { setting.SettingKey, setting.SettingValue });
        await db.SaveChangesAsync(cancellationToken);
        return Ok(setting);
    }

    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool HasValidSignature(byte[] bytes, string extension) => extension switch
    {
        ".pdf" => bytes.Length >= 4 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46,
        ".jpg" or ".jpeg" => bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
        ".png" => bytes.Length >= 8 && bytes.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
        _ => false
    };

    private static string Csv(string value) => $"\"{value.Replace("\"", "\"\"")}\"";
}

public record PrescriptionVerificationRequest(string Status, string? Reason);
public record ReorderSuggestionUpdate(string Status);

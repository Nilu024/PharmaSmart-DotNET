using System.ComponentModel.DataAnnotations;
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
public class InventoryController(AppDbContext db) : ControllerBase
{
    [HttpGet("suppliers")]
    public async Task<IActionResult> GetSuppliers(CancellationToken cancellationToken) =>
        Ok(await db.Suppliers.AsNoTracking().OrderBy(item => item.SupplierName)
            .Select(item => new
            {
                item.Id, item.SupplierName, item.ContactPerson, item.Phone, item.Email,
                item.GstNumber, item.Address, item.Status
            }).ToListAsync(cancellationToken));

    [HttpPost("suppliers"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> CreateSupplier(SupplierRequest request, CancellationToken cancellationToken)
    {
        if (!ValidSupplier(request, out var error))
            return BadRequest(new { message = error });

        var supplier = new Supplier { SupplierName = request.SupplierName.Trim() };
        ApplySupplier(supplier, request);
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync(cancellationToken);
        AuditTrail.Record(db, CurrentUserId(), "Create", "Supplier", supplier.Id, ClientIp,
            new { supplier.SupplierName, supplier.GstNumber });
        await db.SaveChangesAsync(cancellationToken);
        return Created($"/api/suppliers/{supplier.Id}", supplier);
    }

    [HttpPut("suppliers/{id:long}"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> UpdateSupplier(long id, SupplierRequest request, CancellationToken cancellationToken)
    {
        if (!ValidSupplier(request, out var error))
            return BadRequest(new { message = error });

        var supplier = await db.Suppliers.FindAsync([id], cancellationToken);
        if (supplier is null)
            return NotFound();
        var previous = new { supplier.SupplierName, supplier.Phone, supplier.Email, supplier.GstNumber, supplier.Status };
        supplier.SupplierName = request.SupplierName.Trim();
        ApplySupplier(supplier, request);
        AuditTrail.Record(db, CurrentUserId(), "Update", "Supplier", supplier.Id, ClientIp,
            new { supplier.SupplierName, supplier.Phone, supplier.Email, supplier.GstNumber }, previous);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(supplier);
    }

    [HttpDelete("suppliers/{id:long}"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> DeactivateSupplier(long id, CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.FindAsync([id], cancellationToken);
        if (supplier is null)
            return NotFound();
        supplier.Status = "Inactive";
        AuditTrail.Record(db, CurrentUserId(), "Deactivate", "Supplier", id, ClientIp, new { supplier.Status });
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers([FromQuery] string? search, CancellationToken cancellationToken)
    {
        var query = db.Customers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(customer => customer.CustomerName.Contains(term)
                || (customer.Phone != null && customer.Phone.Contains(term))
                || (customer.Email != null && customer.Email.Contains(term)));
        }

        return Ok(await query.OrderBy(customer => customer.CustomerName).Take(200).ToListAsync(cancellationToken));
    }

    [HttpPost("customers")]
    public async Task<IActionResult> CreateCustomer(CustomerRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName) || request.CustomerName.Trim().Length > 150)
            return BadRequest(new { message = "Customer name is required and must be 150 characters or fewer." });
        if (!string.IsNullOrWhiteSpace(request.Email) && !new EmailAddressAttribute().IsValid(request.Email))
            return BadRequest(new { message = "Enter a valid customer email address." });

        var customer = new Customer
        {
            CustomerName = request.CustomerName.Trim(),
            Phone = Normalize(request.Phone),
            Email = Normalize(request.Email),
            Address = Normalize(request.Address)
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        AuditTrail.Record(db, CurrentUserId(), "Create", "Customer", customer.Id, ClientIp, new { customer.CustomerName });
        await db.SaveChangesAsync(cancellationToken);
        return Created($"/api/customers/{customer.Id}", customer);
    }

    [HttpGet("inventory/batches")]
    public async Task<IActionResult> GetBatches(
        [FromQuery] string? search,
        [FromQuery] bool includeExpired = false,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var query = db.MedicineBatches.AsNoTracking().Include(batch => batch.Medicine).AsQueryable();
        if (!includeExpired)
            query = query.Where(batch => batch.ExpiryDate >= today && batch.Status == "Active");
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(batch => batch.Medicine.Name.Contains(term) || batch.BatchNumber.Contains(term));
        }

        var batches = await query.OrderBy(batch => batch.ExpiryDate)
            .Select(batch => new
            {
                batch.Id, batch.MedicineId, MedicineName = batch.Medicine.Name,
                batch.BatchNumber, batch.ManufacturingDate, batch.ExpiryDate,
                batch.PurchasePrice, batch.Mrp, batch.SellingPrice,
                batch.AvailableQuantity, batch.ReservedQuantity,
                QuantityOnHand = batch.AvailableQuantity - batch.ReservedQuantity,
                batch.Status, batch.Version
            }).ToListAsync(cancellationToken);
        return Ok(batches);
    }

    [HttpGet("inventory/movements")]
    public async Task<IActionResult> GetStockMovements(
        [FromQuery] long? batchId,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        var query = db.StockMovements.AsNoTracking().Include(item => item.Batch)
            .ThenInclude(batch => batch.Medicine).Include(item => item.Performer).AsQueryable();
        if (batchId.HasValue)
            query = query.Where(item => item.BatchId == batchId.Value);
        if (from.HasValue)
            query = query.Where(item => item.CreatedAt >= from.Value.ToDateTime(TimeOnly.MinValue));
        if (to.HasValue)
            query = query.Where(item => item.CreatedAt < to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return Ok(await query.OrderByDescending(item => item.CreatedAt).Take(1000)
            .Select(item => new
            {
                item.Id, item.BatchId, MedicineName = item.Batch.Medicine.Name,
                item.Batch.BatchNumber, item.MovementType, item.Quantity,
                item.PreviousQuantity, item.NewQuantity, item.ReferenceType,
                item.ReferenceId, item.Reason, PerformedBy = item.Performer == null ? "System" : item.Performer.FullName,
                item.CreatedAt
            }).ToListAsync(cancellationToken));
    }

    [HttpPost("inventory/adjustments"), Authorize(Roles = "Admin,Inventory Manager,Pharmacist")]
    public async Task<IActionResult> AdjustStock(BatchAdjustmentRequest request, CancellationToken cancellationToken)
    {
        if (request.QuantityDelta == 0 || string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(new { message = "A non-zero adjustment and an audit reason are required." });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var batch = await db.MedicineBatches.FirstOrDefaultAsync(item => item.Id == request.BatchId, cancellationToken);
        if (batch is null)
            return NotFound();
        var previous = batch.AvailableQuantity;
        if (previous + request.QuantityDelta < batch.ReservedQuantity)
            return Conflict(new { message = "The adjustment would reduce stock below the reserved quantity." });

        batch.AvailableQuantity += request.QuantityDelta;
        batch.Version++;
        db.StockMovements.Add(new StockMovement
        {
            BatchId = batch.Id,
            MovementType = "Adjustment",
            Quantity = request.QuantityDelta,
            PreviousQuantity = previous,
            NewQuantity = batch.AvailableQuantity,
            PerformedBy = CurrentUserId(),
            Reason = request.Reason.Trim()
        });
        AuditTrail.Record(db, CurrentUserId(), "Adjust stock", "MedicineBatch", batch.Id, ClientIp,
            new { batch.AvailableQuantity, request.Reason }, new { previous });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Conflict(new { message = "Stock changed during the adjustment. Refresh inventory and try again." });
        }
        await transaction.CommitAsync(cancellationToken);
        return Ok(new { batch.Id, batch.AvailableQuantity, batch.Version });
    }

    [HttpGet("purchases"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> GetPurchaseOrders(CancellationToken cancellationToken) =>
        Ok(await db.PurchaseOrders.AsNoTracking().Include(order => order.Supplier)
            .Include(order => order.Items)
            .OrderByDescending(order => order.OrderDate)
            .Select(order => new
            {
                order.Id, order.OrderNumber, order.SupplierId, SupplierName = order.Supplier.SupplierName,
                order.OrderDate, order.ExpectedDeliveryDate, order.TotalAmount, order.Status,
                Items = order.Items.Select(item => new
                {
                    item.Id, item.MedicineId, MedicineName = item.Medicine.Name,
                    item.OrderedQuantity, item.UnitPurchasePrice, item.ExpectedMrp, item.TaxRate, item.TotalAmount
                })
            }).ToListAsync(cancellationToken));

    [HttpPost("purchases"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> CreatePurchaseOrder(PurchaseOrderRequest request, CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0
            || request.Items.Any(item => item.MedicineId <= 0 || item.Quantity <= 0
                || item.UnitPurchasePrice < 0 || item.ExpectedMrp <= 0
                || item.TaxRate is < 0 or > 100))
            return BadRequest(new { message = "Add at least one valid purchase line with positive quantity and MRP." });

        var supplier = await db.Suppliers.FirstOrDefaultAsync(
            item => item.Id == request.SupplierId && item.Status == "Active", cancellationToken);
        if (supplier is null)
            return BadRequest(new { message = "Choose an active supplier." });
        var medicineIds = request.Items.Select(item => item.MedicineId).Distinct().ToArray();
        var activeCount = await db.Medicines.CountAsync(
            medicine => medicineIds.Contains(medicine.Id) && medicine.Status == "Active", cancellationToken);
        if (activeCount != medicineIds.Length)
            return BadRequest(new { message = "One or more selected medicines are inactive or do not exist." });

        var order = new PurchaseOrder
        {
            OrderNumber = $"PO-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..25],
            SupplierId = supplier.Id,
            OrderDate = DateOnly.FromDateTime(DateTime.UtcNow),
            ExpectedDeliveryDate = request.ExpectedDeliveryDate,
            CreatedBy = CurrentUserId(),
            TotalAmount = request.Items.Sum(item => Math.Round(
                item.Quantity * item.UnitPurchasePrice * (1 + item.TaxRate / 100m), 2))
        };
        db.PurchaseOrders.Add(order);
        foreach (var item in request.Items)
        {
            db.PurchaseOrderItems.Add(new PurchaseOrderItem
            {
                PurchaseOrder = order,
                MedicineId = item.MedicineId,
                OrderedQuantity = item.Quantity,
                UnitPurchasePrice = item.UnitPurchasePrice,
                ExpectedMrp = item.ExpectedMrp,
                TaxRate = item.TaxRate,
                TotalAmount = Math.Round(item.Quantity * item.UnitPurchasePrice * (1 + item.TaxRate / 100m), 2)
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        AuditTrail.Record(db, CurrentUserId(), "Create", "PurchaseOrder", order.Id, ClientIp,
            new { order.OrderNumber, order.SupplierId, order.TotalAmount });
        await db.SaveChangesAsync(cancellationToken);
        return Created($"/api/purchases/{order.Id}", new { order.Id, order.OrderNumber, order.TotalAmount, order.Status });
    }

    [HttpPost("purchases/{id:long}/receive"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> ReceivePurchase(
        long id,
        GoodsReceiptRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
            return BadRequest(new { message = "Add at least one batch to the goods receipt." });
        if (request.Items.Any(item => string.IsNullOrWhiteSpace(item.BatchNumber)
            || item.ReceivedQuantity <= 0 || item.AcceptedQuantity < 0
            || item.AcceptedQuantity > item.ReceivedQuantity || item.PurchasePrice < 0
            || item.Mrp <= 0 || item.ExpiryDate <= DateOnly.FromDateTime(DateTime.UtcNow)))
            return BadRequest(new { message = "Batch, quantities, prices, and a future expiry date must be valid." });

        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        var order = await db.PurchaseOrders.Include(item => item.Items).ThenInclude(item => item.Medicine)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (order is null)
            return NotFound();

        var orderItems = order.Items.ToDictionary(item => item.Id);
        if (request.Items.Any(item => !orderItems.ContainsKey(item.PurchaseOrderItemId)))
            return BadRequest(new { message = "A receipt line does not belong to this purchase order." });
        var lineIds = request.Items.Select(item => item.PurchaseOrderItemId).Distinct().ToArray();
        var alreadyReceived = await db.GoodsReceiptItems.Where(item => lineIds.Contains(item.PurchaseOrderItemId))
            .GroupBy(item => item.PurchaseOrderItemId)
            .Select(group => new { Id = group.Key, Quantity = group.Sum(item => item.AcceptedQuantity) })
            .ToDictionaryAsync(item => item.Id, item => item.Quantity, cancellationToken);
        foreach (var group in request.Items.GroupBy(item => item.PurchaseOrderItemId))
        {
            var total = group.Sum(item => item.AcceptedQuantity) + alreadyReceived.GetValueOrDefault(group.Key);
            if (total > orderItems[group.Key].OrderedQuantity)
                return Conflict(new { message = $"Accepted quantity exceeds the ordered quantity for item {group.Key}." });
        }

        var medicinesByOrderItem = order.Items.ToDictionary(item => item.Id, item => item.MedicineId);
        var names = request.Items.Select(item => (MedicineId: medicinesByOrderItem[item.PurchaseOrderItemId], Batch: item.BatchNumber.Trim())).ToArray();
        if (names.Distinct().Count() != names.Length)
            return BadRequest(new { message = "A medicine batch may appear only once in a single receipt." });
        foreach (var item in names)
        {
            if (await db.MedicineBatches.AnyAsync(batch =>
                    batch.MedicineId == item.MedicineId && batch.BatchNumber == item.Batch, cancellationToken))
                return Conflict(new { message = $"Batch {item.Batch} already exists for the selected medicine." });
        }

        var receipt = new GoodsReceipt
        {
            ReceiptNumber = $"GR-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..25],
            PurchaseOrderId = order.Id,
            SupplierInvoiceNumber = Normalize(request.SupplierInvoiceNumber),
            ReceivedDate = DateOnly.FromDateTime(DateTime.UtcNow),
            ReceivedBy = CurrentUserId(),
            TotalReceivedValue = request.Items.Sum(item => item.AcceptedQuantity * item.PurchasePrice),
            Status = "Received"
        };
        db.GoodsReceipts.Add(receipt);

        foreach (var line in request.Items)
        {
            var orderItem = orderItems[line.PurchaseOrderItemId];
            var medicineId = medicinesByOrderItem[line.PurchaseOrderItemId];
            MedicineBatch? batch = null;
            if (line.AcceptedQuantity > 0)
            {
                batch = new MedicineBatch
                {
                    MedicineId = medicineId,
                    BatchNumber = line.BatchNumber.Trim(),
                    ManufacturingDate = line.ManufacturingDate,
                    ExpiryDate = line.ExpiryDate,
                    PurchasePrice = line.PurchasePrice,
                    Mrp = line.Mrp,
                    SellingPrice = orderItem.Medicine.UnitPrice,
                    AvailableQuantity = line.AcceptedQuantity,
                    Status = "Active"
                };
                db.MedicineBatches.Add(batch);
                db.StockMovements.Add(new StockMovement
                {
                    Batch = batch,
                    MovementType = "Purchase",
                    Quantity = line.AcceptedQuantity,
                    PreviousQuantity = 0,
                    NewQuantity = line.AcceptedQuantity,
                    ReferenceType = "GoodsReceipt",
                    PerformedBy = CurrentUserId(),
                    Reason = $"Received from purchase order {order.OrderNumber}"
                });
            }

            db.GoodsReceiptItems.Add(new GoodsReceiptItem
            {
                GoodsReceipt = receipt,
                PurchaseOrderItemId = orderItem.Id,
                MedicineId = medicineId,
                BatchNumber = line.BatchNumber.Trim(),
                ManufacturingDate = line.ManufacturingDate,
                ExpiryDate = line.ExpiryDate,
                ReceivedQuantity = line.ReceivedQuantity,
                AcceptedQuantity = line.AcceptedQuantity,
                RejectedQuantity = line.ReceivedQuantity - line.AcceptedQuantity,
                PurchasePrice = line.PurchasePrice,
                Mrp = line.Mrp,
                Batch = batch
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        var allOrderItems = order.Items.Select(item => item.Id).ToArray();
        var nowReceived = await db.GoodsReceiptItems.Where(item => allOrderItems.Contains(item.PurchaseOrderItemId))
            .GroupBy(item => item.PurchaseOrderItemId)
            .Select(group => new { Id = group.Key, Quantity = group.Sum(item => item.AcceptedQuantity) })
            .ToDictionaryAsync(item => item.Id, item => item.Quantity, cancellationToken);
        order.Status = order.Items.All(item => nowReceived.GetValueOrDefault(item.Id) >= item.OrderedQuantity)
            ? "Received" : "PartiallyReceived";
        AuditTrail.Record(db, CurrentUserId(), "Receive goods", "GoodsReceipt", receipt.Id, ClientIp,
            new { receipt.ReceiptNumber, receipt.PurchaseOrderId, receipt.TotalReceivedValue, order.Status });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new { receipt.Id, receipt.ReceiptNumber, receipt.Status, PurchaseOrderStatus = order.Status });
    }

    [HttpGet("purchase-returns"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> GetPurchaseReturns(CancellationToken cancellationToken) =>
        Ok(await db.PurchaseReturns.AsNoTracking().Include(item => item.Supplier)
            .OrderByDescending(item => item.ReturnDate).Take(500)
            .Select(item => new
            {
                item.Id, item.ReturnNumber, item.SupplierId, SupplierName = item.Supplier.SupplierName,
                item.PurchaseOrderId, item.ReturnDate, item.Reason, item.TotalAmount, item.Status
            }).ToListAsync(cancellationToken));

    [HttpPost("purchase-returns"), Authorize(Roles = "Admin,Inventory Manager")]
    public async Task<IActionResult> CreatePurchaseReturn(PurchaseReturnRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Items is null || request.Items.Count == 0
            || request.Items.Any(item => item.BatchId <= 0 || item.Quantity <= 0 || item.UnitPrice < 0))
            return BadRequest(new { message = "Provide a reason and valid batch quantities for the supplier return." });
        if (request.Items.Select(item => item.BatchId).Distinct().Count() != request.Items.Count)
            return BadRequest(new { message = "A batch can appear only once in a supplier return." });

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var supplier = await db.Suppliers.FirstOrDefaultAsync(item => item.Id == request.SupplierId, cancellationToken);
        if (supplier is null)
            return BadRequest(new { message = "The selected supplier does not exist." });
        if (request.PurchaseOrderId.HasValue
            && !await db.PurchaseOrders.AnyAsync(order => order.Id == request.PurchaseOrderId
                && order.SupplierId == supplier.Id, cancellationToken))
            return BadRequest(new { message = "The purchase order does not belong to this supplier." });

        var batchIds = request.Items.Select(item => item.BatchId).ToArray();
        var batches = await db.MedicineBatches.Where(batch => batchIds.Contains(batch.Id))
            .ToDictionaryAsync(batch => batch.Id, cancellationToken);
        if (batches.Count != batchIds.Length)
            return BadRequest(new { message = "One or more selected batches do not exist." });
        foreach (var line in request.Items)
        {
            var batch = batches[line.BatchId];
            if (batch.AvailableQuantity - batch.ReservedQuantity < line.Quantity)
                return Conflict(new { message = $"Batch {batch.BatchNumber} does not have enough unreserved stock to return." });
            if (request.PurchaseOrderId.HasValue
                && !await db.GoodsReceiptItems.AnyAsync(receiptItem =>
                    receiptItem.BatchId == batch.Id && receiptItem.GoodsReceipt.PurchaseOrderId == request.PurchaseOrderId,
                    cancellationToken))
                return BadRequest(new { message = $"Batch {batch.BatchNumber} was not received on the selected purchase order." });
        }

        var returnRecord = new PurchaseReturn
        {
            SupplierId = supplier.Id,
            PurchaseOrderId = request.PurchaseOrderId,
            ReturnNumber = $"PRET-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..30],
            ReturnDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Reason = request.Reason.Trim(),
            TotalAmount = request.Items.Sum(item => Math.Round(item.Quantity * item.UnitPrice, 2)),
            Status = "Completed"
        };
        db.PurchaseReturns.Add(returnRecord);
        foreach (var line in request.Items)
        {
            var batch = batches[line.BatchId];
            var previous = batch.AvailableQuantity;
            batch.AvailableQuantity -= line.Quantity;
            batch.Version++;
            db.PurchaseReturnItems.Add(new PurchaseReturnItem
            {
                PurchaseReturn = returnRecord,
                BatchId = batch.Id,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                TotalAmount = Math.Round(line.Quantity * line.UnitPrice, 2)
            });
            db.StockMovements.Add(new StockMovement
            {
                BatchId = batch.Id,
                MovementType = "PurchaseReturn",
                Quantity = -line.Quantity,
                PreviousQuantity = previous,
                NewQuantity = batch.AvailableQuantity,
                ReferenceType = "PurchaseReturn",
                PerformedBy = CurrentUserId(),
                Reason = returnRecord.ReturnNumber
            });
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Conflict(new { message = "Stock changed during the return. Refresh inventory and try again." });
        }
        AuditTrail.Record(db, CurrentUserId(), "Return purchase", "PurchaseReturn", returnRecord.Id, ClientIp,
            new { returnRecord.ReturnNumber, returnRecord.SupplierId, returnRecord.TotalAmount });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Created($"/api/purchase-returns/{returnRecord.Id}",
            new { returnRecord.Id, returnRecord.ReturnNumber, returnRecord.TotalAmount, returnRecord.Status });
    }

    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    private static bool ValidSupplier(SupplierRequest request, out string error)
    {
        if (string.IsNullOrWhiteSpace(request.SupplierName) || request.SupplierName.Trim().Length > 150)
            error = "Supplier name is required and must be 150 characters or fewer.";
        else if (!string.IsNullOrWhiteSpace(request.Email) && !new EmailAddressAttribute().IsValid(request.Email))
            error = "Enter a valid supplier email address.";
        else
        {
            error = string.Empty;
            return true;
        }
        return false;
    }

    private static void ApplySupplier(Supplier supplier, SupplierRequest request)
    {
        supplier.ContactPerson = Normalize(request.ContactPerson);
        supplier.Phone = Normalize(request.Phone);
        supplier.Email = Normalize(request.Email);
        supplier.GstNumber = Normalize(request.GstNumber);
        supplier.Address = Normalize(request.Address);
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public record BatchAdjustmentRequest(long BatchId, decimal QuantityDelta, string Reason);

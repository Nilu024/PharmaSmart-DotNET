namespace PharmaSmart.Api.Models;

public class Role
{
    public long Id { get; set; }
    public required string RoleName { get; set; }
    public string? Description { get; set; }
}

public class UserRole
{
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public long RoleId { get; set; }
    public Role Role { get; set; } = null!;
}

public class MedicineBatch
{
    public long Id { get; set; }
    public long MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;
    public required string BatchNumber { get; set; }
    public DateOnly? ManufacturingDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal Mrp { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public long Version { get; set; }
    public string Status { get; set; } = "Active";
}

public class StockMovement
{
    public long Id { get; set; }
    public long BatchId { get; set; }
    public MedicineBatch Batch { get; set; } = null!;
    public required string MovementType { get; set; }
    public decimal Quantity { get; set; }
    public string? ReferenceType { get; set; }
    public long? ReferenceId { get; set; }
    public decimal PreviousQuantity { get; set; }
    public decimal NewQuantity { get; set; }
    public long? PerformedBy { get; set; }
    public User? Performer { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class FefoOverride
{
    public long Id { get; set; }
    public long SaleItemId { get; set; }
    public SaleItem SaleItem { get; set; } = null!;
    public long SuggestedBatchId { get; set; }
    public long ActualBatchId { get; set; }
    public required string Reason { get; set; }
    public long ApprovedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Supplier
{
    public long Id { get; set; }
    public required string SupplierName { get; set; }
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? GstNumber { get; set; }
    public string? Address { get; set; }
    public string Status { get; set; } = "Active";
}

public class PurchaseOrder
{
    public long Id { get; set; }
    public required string OrderNumber { get; set; }
    public long SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public DateOnly OrderDate { get; set; }
    public DateOnly? ExpectedDeliveryDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Ordered";
    public long? CreatedBy { get; set; }
    public User? Creator { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<PurchaseOrderItem> Items { get; set; } = [];
}

public class PurchaseOrderItem
{
    public long Id { get; set; }
    public long PurchaseOrderId { get; set; }
    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public long MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;
    public decimal OrderedQuantity { get; set; }
    public decimal UnitPurchasePrice { get; set; }
    public decimal ExpectedMrp { get; set; }
    public decimal TaxRate { get; set; }
    public decimal TotalAmount { get; set; }
}

public class GoodsReceipt
{
    public long Id { get; set; }
    public required string ReceiptNumber { get; set; }
    public long PurchaseOrderId { get; set; }
    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public string? SupplierInvoiceNumber { get; set; }
    public DateOnly ReceivedDate { get; set; }
    public long? ReceivedBy { get; set; }
    public User? Receiver { get; set; }
    public decimal TotalReceivedValue { get; set; }
    public string Status { get; set; } = "Received";
}

public class GoodsReceiptItem
{
    public long Id { get; set; }
    public long GoodsReceiptId { get; set; }
    public GoodsReceipt GoodsReceipt { get; set; } = null!;
    public long PurchaseOrderItemId { get; set; }
    public PurchaseOrderItem PurchaseOrderItem { get; set; } = null!;
    public long MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;
    public required string BatchNumber { get; set; }
    public DateOnly? ManufacturingDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal AcceptedQuantity { get; set; }
    public decimal RejectedQuantity { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal Mrp { get; set; }
    public long? BatchId { get; set; }
    public MedicineBatch? Batch { get; set; }
}

public class Customer
{
    public long Id { get; set; }
    public required string CustomerName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Sale
{
    public long Id { get; set; }
    public required string InvoiceNumber { get; set; }
    public long? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public long CashierId { get; set; }
    public User Cashier { get; set; } = null!;
    public DateTime SaleDate { get; set; } = DateTime.UtcNow;
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public string PaymentStatus { get; set; } = "Paid";
    public string SaleStatus { get; set; } = "Completed";
    public required string IdempotencyKey { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<SaleItem> Items { get; set; } = [];
}

public class SaleItem
{
    public long Id { get; set; }
    public long SaleId { get; set; }
    public Sale Sale { get; set; } = null!;
    public long MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;
    public long BatchId { get; set; }
    public MedicineBatch Batch { get; set; } = null!;
    public required string UnitSold { get; set; }
    public decimal Quantity { get; set; }
    public decimal BaseQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxRate { get; set; }
    public string? HsnCode { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalAmount { get; set; }
}

public class Payment
{
    public long Id { get; set; }
    public long SaleId { get; set; }
    public Sale Sale { get; set; } = null!;
    public required string PaymentMethod { get; set; }
    public decimal Amount { get; set; }
    public string? TransactionReference { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public string PaymentStatus { get; set; } = "Completed";
}

public class Prescription
{
    public long Id { get; set; }
    public required string PrescriptionNumber { get; set; }
    public long CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public required string DoctorName { get; set; }
    public string? DoctorRegistrationNumber { get; set; }
    public DateOnly PrescriptionDate { get; set; }
    public string? DocumentPath { get; set; }
    public long? VerifiedBy { get; set; }
    public User? Verifier { get; set; }
    public string VerificationStatus { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<PrescriptionItem> Items { get; set; } = [];
}

public class PrescriptionItem
{
    public long Id { get; set; }
    public long PrescriptionId { get; set; }
    public Prescription Prescription { get; set; } = null!;
    public long MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;
    public decimal PrescribedQuantity { get; set; }
    public string? DosageInstructions { get; set; }
    public string? Duration { get; set; }
}

public class RestrictedDrugRegister
{
    public long Id { get; set; }
    public long SaleId { get; set; }
    public long SaleItemId { get; set; }
    public SaleItem SaleItem { get; set; } = null!;
    public long PrescriptionId { get; set; }
    public long MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;
    public long BatchId { get; set; }
    public required string PatientName { get; set; }
    public required string PrescriberName { get; set; }
    public string? PrescriberRegistrationNo { get; set; }
    public decimal QuantityDispensed { get; set; }
    public long DispensedBy { get; set; }
    public DateTime DispensedAt { get; set; } = DateTime.UtcNow;
}

public class SalesReturn
{
    public long Id { get; set; }
    public required string ReturnNumber { get; set; }
    public long SaleId { get; set; }
    public Sale Sale { get; set; } = null!;
    public long? ReturnedBy { get; set; }
    public DateTime ReturnDate { get; set; } = DateTime.UtcNow;
    public decimal TotalRefund { get; set; }
    public required string Reason { get; set; }
    public string Status { get; set; } = "Completed";
}

public class SalesReturnItem
{
    public long Id { get; set; }
    public long SalesReturnId { get; set; }
    public SalesReturn SalesReturn { get; set; } = null!;
    public long SaleItemId { get; set; }
    public SaleItem SaleItem { get; set; } = null!;
    public long BatchId { get; set; }
    public decimal ReturnQuantity { get; set; }
    public required string Condition { get; set; }
    public decimal RestockQuantity { get; set; }
}

public class PurchaseReturn
{
    public long Id { get; set; }
    public long SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public long? PurchaseOrderId { get; set; }
    public string? ReturnNumber { get; set; }
    public DateOnly ReturnDate { get; set; }
    public string? Reason { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Pending";
}

public class PurchaseReturnItem
{
    public long Id { get; set; }
    public long PurchaseReturnId { get; set; }
    public PurchaseReturn PurchaseReturn { get; set; } = null!;
    public long BatchId { get; set; }
    public MedicineBatch Batch { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalAmount { get; set; }
}

public class Notification
{
    public long Id { get; set; }
    public required string Title { get; set; }
    public required string Message { get; set; }
    public required string NotificationType { get; set; }
    public long? RecipientId { get; set; }
    public string? ReferenceType { get; set; }
    public long? ReferenceId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ReorderSuggestion
{
    public long Id { get; set; }
    public long MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;
    public decimal SuggestedQuantity { get; set; }
    public decimal CurrentStock { get; set; }
    public decimal AverageDailySales { get; set; }
    public int LeadTimeDays { get; set; }
    public long? SuggestedSupplierId { get; set; }
    public Supplier? SuggestedSupplier { get; set; }
    public string Status { get; set; } = "New";
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public long? ReviewedBy { get; set; }
}

public class AuditLog
{
    public long Id { get; set; }
    public long? UserId { get; set; }
    public required string Action { get; set; }
    public required string EntityName { get; set; }
    public long? EntityId { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SystemSetting
{
    public long Id { get; set; }
    public required string SettingKey { get; set; }
    public string? SettingValue { get; set; }
    public string? Description { get; set; }
    public long? UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class ExpiryAction
{
    public long Id { get; set; }
    public long BatchId { get; set; }
    public MedicineBatch Batch { get; set; } = null!;
    public required string ActionType { get; set; }
    public decimal ValueAtRisk { get; set; }
    public string Status { get; set; } = "Open";
    public long? DecidedBy { get; set; }
    public DateTime? DecisionDate { get; set; }
    public string? Remarks { get; set; }
}

public record SupplierRequest(
    string SupplierName,
    string? ContactPerson,
    string? Phone,
    string? Email,
    string? GstNumber,
    string? Address);

public record CustomerRequest(string CustomerName, string? Phone, string? Email, string? Address);

public record PurchaseOrderRequest(
    long SupplierId,
    DateOnly? ExpectedDeliveryDate,
    IReadOnlyList<PurchaseOrderLineRequest> Items);

public record PurchaseOrderLineRequest(long MedicineId, decimal Quantity, decimal UnitPurchasePrice, decimal ExpectedMrp, decimal TaxRate);

public record GoodsReceiptRequest(
    string? SupplierInvoiceNumber,
    IReadOnlyList<GoodsReceiptLineRequest> Items);

public record GoodsReceiptLineRequest(
    long PurchaseOrderItemId,
    string BatchNumber,
    DateOnly? ManufacturingDate,
    DateOnly ExpiryDate,
    decimal ReceivedQuantity,
    decimal AcceptedQuantity,
    decimal PurchasePrice,
    decimal Mrp);

public record PurchaseReturnRequest(
    long SupplierId,
    long? PurchaseOrderId,
    string Reason,
    IReadOnlyList<PurchaseReturnLineRequest> Items);

public record PurchaseReturnLineRequest(long BatchId, decimal Quantity, decimal UnitPrice);

public record BatchReceiptRequest(
    long MedicineId,
    string BatchNumber,
    DateOnly? ManufacturingDate,
    DateOnly ExpiryDate,
    decimal PurchasePrice,
    decimal Mrp,
    decimal SellingPrice,
    decimal Quantity,
    long? SupplierId,
    string? Reason);

public record SaleRequest(
    string IdempotencyKey,
    long? CustomerId,
    string PaymentMethod,
    string? TransactionReference,
    decimal DiscountAmount,
    IReadOnlyList<SaleLineRequest> Items,
    long? PrescriptionId,
    string? PatientName);

public record SaleLineRequest(long MedicineId, string Unit, decimal Quantity, long? BatchId, string? OverrideReason);

public record ReturnRequest(string Reason, IReadOnlyList<ReturnLineRequest> Items);

public record ReturnLineRequest(long SaleItemId, decimal Quantity, string Condition, decimal RestockQuantity);

public record PrescriptionRequest(
    long CustomerId,
    string PrescriptionNumber,
    string DoctorName,
    string? DoctorRegistrationNumber,
    DateOnly PrescriptionDate,
    IReadOnlyList<PrescriptionLineRequest> Items);

public record PrescriptionLineRequest(long MedicineId, decimal Quantity, string? DosageInstructions, string? Duration);

public record ExpiryActionRequest(long BatchId, string ActionType, string Status, string? Remarks);

public record SystemSettingRequest(string SettingValue, string? Description);

public record UserUpdateRequest(string FullName, string? Phone, string Role, string Status);

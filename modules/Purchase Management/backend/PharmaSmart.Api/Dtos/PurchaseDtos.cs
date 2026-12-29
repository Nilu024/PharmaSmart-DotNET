namespace PharmaSmart.Api.Dtos;

public record SupplierCreateDto(string Name, string? ContactPerson, string? Phone,
    string? Email, string? Address, string? GstNumber);

public record PurchaseItemCreateDto(string MedicineName, string? MedicineCode, string? Unit,
    decimal Quantity, decimal UnitPrice, decimal TaxPercent);

public record PurchaseCreateDto(int SupplierId, DateTime? ExpectedDate, string? InvoiceNumber,
    string? Notes, List<PurchaseItemCreateDto> Items);

public record ReceiveLineDto(int PurchaseItemId, string BatchNumber, DateTime ExpiryDate,
    decimal ReceivedQuantity);

public record ReceivePurchaseDto(List<ReceiveLineDto> Lines);

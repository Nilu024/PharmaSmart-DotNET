namespace PharmaSmart.Api.Models;

public class StockBatch
{
    public int Id { get; set; }
    public string MedicineName { get; set; } = "";
    public string MedicineCode { get; set; } = "";
    public string BatchNumber { get; set; } = "";
    public DateTime ExpiryDate { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal PurchasePrice { get; set; }
    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public int PurchaseId { get; set; }
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
}

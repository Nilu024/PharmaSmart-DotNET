namespace PharmaSmart.Api.Models;

public enum PurchaseStatus { Draft, Ordered, Received, Cancelled }

public class Purchase
{
    public int Id { get; set; }
    public string PurchaseNumber { get; set; } = "";
    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public DateTime PurchaseDate { get; set; } = DateTime.UtcNow;
    public DateTime? ExpectedDate { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public string Notes { get; set; } = "";
    public PurchaseStatus Status { get; set; } = PurchaseStatus.Ordered;
    public decimal Subtotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<PurchaseItem> Items { get; set; } = [];
}

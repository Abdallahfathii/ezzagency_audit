using System.ComponentModel.DataAnnotations;

namespace EzzAgencyPOS.Models;

public class Product
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    public double CostPrice { get; set; }

    [Required]
    public double SellPrice { get; set; }

    public int Quantity { get; set; }

    [MaxLength(20)]
    public string ProductType { get; set; } = "physical";

    [MaxLength(50)]
    public string? Barcode { get; set; }

    [MaxLength(500)]
    public string? ImagePath { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasImage => !string.IsNullOrEmpty(ImagePath);

    public bool IsActive { get; set; } = true;

    public bool IsCurtain { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();
    public ICollection<PurchaseOrderItem> PurchaseOrderItems { get; set; } = new List<PurchaseOrderItem>();
}

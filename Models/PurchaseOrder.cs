using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EzzAgencyPOS.Models;

public class PurchaseOrder
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string OrderNumber { get; set; } = string.Empty;

    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    public double Total { get; set; }
    public double PaidAmount { get; set; }

    [MaxLength(20)]
    public string Status { get; set; } = "pending";

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<PurchaseOrderItem> PurchaseOrderItems { get; set; } = new List<PurchaseOrderItem>();

    [NotMapped]
    public double RemainingAmount => Total - PaidAmount;

    [NotMapped]
    public string StatusText => Status switch
    {
        "received" => "مكتملة / خالصة",
        "cancelled" => "ملغي",
        _ => "غير مكتملة"
    };

    [NotMapped]
    public string ProductsSummary
    {
        get
        {
            if (PurchaseOrderItems == null || PurchaseOrderItems.Count == 0)
                return "لا توجد منتجات";

            var items = PurchaseOrderItems.Select(item =>
            {
                var product = item.Product;
                if (product?.IsCurtain == true)
                    return $"{product.Name} ({item.Quantity:N2} م²)";
                return $"{product?.Name ?? "منتج"} ({item.Quantity:N0})";
            });

            var result = string.Join(" • ", items);
            return result;
        }
    }
}

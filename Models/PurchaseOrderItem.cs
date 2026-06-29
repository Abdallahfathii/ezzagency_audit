using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EzzAgencyPOS.Models;

public class PurchaseOrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public double Quantity { get; set; }
    public double UnitCost { get; set; }
    public double Total { get; set; }

    [NotMapped]
    public string QuantityDisplay
    {
        get
        {
            if (Product?.IsCurtain == true)
                return $"{Quantity:N2} م²";
            return $"{Quantity:N0} قطعة";
        }
    }

    [NotMapped]
    public double TotalPrice => Quantity * UnitCost;
}

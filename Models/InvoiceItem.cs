using System.ComponentModel.DataAnnotations;

namespace EzzAgencyPOS.Models;

public class InvoiceItem
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int Quantity { get; set; }
    public double UnitPrice { get; set; }
    public double Discount { get; set; }
    public double Total { get; set; }

    public double? Height { get; set; }
    public double? Width { get; set; }
    public double? TotalSquareMeters { get; set; }
    public bool IsCurtain { get; set; }
    public double? PricePerMeter { get; set; }
}

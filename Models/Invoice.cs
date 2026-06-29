using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EzzAgencyPOS.Models;

public class Invoice
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string InvoiceNumber { get; set; } = string.Empty;

    public int ClientId { get; set; }
    public Client? Client { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public double Subtotal { get; set; }
    public double Discount { get; set; }

    [MaxLength(10)]
    public string DiscountType { get; set; } = "amount";

    public double Tax { get; set; }
    public double Total { get; set; }
    public double ServicePrice { get; set; }
    public double PaidAmount { get; set; }
    public double OperatingExpenses { get; set; }

    [MaxLength(500)]
    public string? OperatingExpenseDescription { get; set; }

    [MaxLength(50)]
    public string? ServiceName { get; set; }

    [MaxLength(20)]
    public string PaymentMethod { get; set; } = "cash";

    [MaxLength(20)]
    public string Status { get; set; } = "paid";

    [MaxLength(500)]
    public string? Notes { get; set; }

    public bool IsCurtainInvoice { get; set; }
    public bool IsMedalInvoice { get; set; }

    [MaxLength(200)]
    public string? SupplierName { get; set; }
    public double SupplierCost { get; set; }
    public double AccountOperatingCost { get; set; }

    [MaxLength(500)]
    public string? AccountOperatingDescription { get; set; }
    public bool IsWithdrawn { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();

    [NotMapped]
    public double RemainingAmount => Total - PaidAmount;

    [NotMapped]
    public string OperatingExpensesDisplay
    {
        get
        {
            if (OperatingExpenses <= 0) return "—";
            var desc = !string.IsNullOrWhiteSpace(OperatingExpenseDescription) ? $"\n{OperatingExpenseDescription}" : "";
            return $"{OperatingExpenses:N2} ج{desc}";
        }
    }

    [NotMapped]
    public bool HasOperatingExpenses => OperatingExpenses > 0;

    [NotMapped]
    public double AccountProfit => Total - (SupplierCost + AccountOperatingCost);

    [NotMapped]
    public bool HasAccountData => IsWithdrawn;

    [NotMapped]
    public string ProductsSummary
    {
        get
        {
            if (InvoiceItems == null || InvoiceItems.Count == 0)
                return "لا توجد منتجات";

            var items = InvoiceItems.Select(item =>
            {
                var product = item.Product;
                if (product?.IsCurtain == true)
                    return $"{product.Name} ({item.Quantity:N2} م²)";
                return $"{product?.Name ?? "منتج"} ({item.Quantity:N0})";
            }).ToList();

            if (OperatingExpenses > 0)
                items.Add($"مصروفات: {OperatingExpenseDescription ?? ""} ({OperatingExpenses:N2})");

            return string.Join(" • ", items);
        }
    }
}

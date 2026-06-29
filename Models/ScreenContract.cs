using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EzzAgencyPOS.Models;

public class ScreenContract
{
    public int Id { get; set; }

    [MaxLength(200)]
    public string? AdName { get; set; }

    [Required, MaxLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? PhoneNumber { get; set; }

    [MaxLength(200)]
    public string? Email { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public double ContractTotal { get; set; }
    public double FirstPayment { get; set; }

    public DateTime? NextPaymentDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<RefundPayment> RefundPayments { get; set; } = new List<RefundPayment>();

    [NotMapped]
    public double TotalPaid => FirstPayment + (RefundPayments?.Sum(r => r.Amount) ?? 0);

    [NotMapped]
    public double RemainingBalance => ContractTotal - TotalPaid;

    [NotMapped]
    public string DurationDisplay => $"{StartDate:yyyy/MM/dd} → {EndDate:yyyy/MM/dd}";
}

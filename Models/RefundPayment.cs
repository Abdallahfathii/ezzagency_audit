using System.ComponentModel.DataAnnotations;

namespace EzzAgencyPOS.Models;

public class RefundPayment
{
    public int Id { get; set; }

    public int ScreenContractId { get; set; }
    public ScreenContract? ScreenContract { get; set; }

    public double Amount { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.Now;

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

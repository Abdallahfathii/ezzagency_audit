using System.ComponentModel.DataAnnotations;

namespace EzzAgencyPOS.Models;

public class Payment
{
    public int Id { get; set; }

    public int ClientId { get; set; }
    public Client? Client { get; set; }

    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    [Required, MaxLength(20)]
    public string Type { get; set; } = string.Empty;

    public int ReferenceId { get; set; }
    public double Amount { get; set; }

    [MaxLength(20)]
    public string PaymentMethod { get; set; } = "cash";

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

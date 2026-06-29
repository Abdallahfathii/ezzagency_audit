using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EzzAgencyPOS.Models;

public class TreasuryTransaction
{
    public int Id { get; set; }

    public DateTime DateTime { get; set; } = DateTime.Now;

    [Required, MaxLength(10)]
    public string Type { get; set; } = "";

    [Required, MaxLength(50)]
    public string Category { get; set; } = "";

    public double Amount { get; set; }

    public double BalanceAfter { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [NotMapped]
    public bool IsInflow => Type == "in";

    [NotMapped]
    public string DirectionLabel => Type == "in" ? "IN" : "OUT";
}

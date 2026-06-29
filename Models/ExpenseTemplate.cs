using System.ComponentModel.DataAnnotations;

namespace EzzAgencyPOS.Models;

public class ExpenseTemplate
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? EmployeeName { get; set; }

    public double Amount { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [MaxLength(100)]
    public string? Channel { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

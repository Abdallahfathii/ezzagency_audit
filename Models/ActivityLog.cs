using System.ComponentModel.DataAnnotations;

namespace EzzAgencyPOS.Models;

public class ActivityLog
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    [Required, MaxLength(200)]
    public string Action { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Details { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

using System.ComponentModel.DataAnnotations;

namespace EzzAgencyPOS.Models;

public enum ExpenseCategory
{
    Salary,
    MonthlyObligation,
    Marketing
}

public class Expense
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string? Category { get; set; }

    [MaxLength(100)]
    public string? EmployeeName { get; set; }

    public double Amount { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsConfirmed { get; set; }

    public bool IsRecurring { get; set; }

    public DateTime ExpenseDate { get; set; } = DateTime.Now;

    public int CreatedBy { get; set; } = 1;

    public int? UserId { get; set; }
    public User? User { get; set; }

    public int? CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string DetailsDisplay => Category switch
    {
        "راتب" => EmployeeName ?? Description ?? "",
        "تسويق" => $"قناة: {Channel ?? ""} | {Description ?? ""}".Trim(' ', '|'),
        _ => Description ?? ""
    };

    [MaxLength(100)]
    public string? Channel { get; set; }

    public static string CategoryToArabic(ExpenseCategory cat) => cat switch
    {
        ExpenseCategory.Salary => "راتب",
        ExpenseCategory.MonthlyObligation => "التزام شهري",
        ExpenseCategory.Marketing => "تسويق",
        _ => "مصروف"
    };

    public static ExpenseCategory ArabicToCategory(string? arabic) => arabic switch
    {
        "راتب" => ExpenseCategory.Salary,
        "التزام شهري" => ExpenseCategory.MonthlyObligation,
        "تسويق" => ExpenseCategory.Marketing,
        _ => ExpenseCategory.Salary
    };
}

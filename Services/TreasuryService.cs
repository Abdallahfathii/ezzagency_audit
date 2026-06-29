using CommunityToolkit.Mvvm.Messaging;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Messages;
using EzzAgencyPOS.Models;

namespace EzzAgencyPOS.Services;

public static class TreasuryService
{
    public static double GetBalance()
    {
        using var db = new AppDbContext();
        return db.TreasuryTransactions
            .Sum(t => t.Type == "in" ? t.Amount : -t.Amount);
    }

    public static bool CanAfford(double amount)
    {
        return GetBalance() >= amount;
    }

    public static List<TreasuryTransaction> GetRecentTransactions(int count = 100)
    {
        using var db = new AppDbContext();
        return db.TreasuryTransactions
            .OrderByDescending(t => t.DateTime)
            .Take(count)
            .ToList();
    }

    public static double GetNonCapitalBalance()
    {
        using var db = new AppDbContext();
        return db.TreasuryTransactions
            .Where(t => t.Category != "Capital")
            .Sum(t => t.Type == "in" ? t.Amount : -t.Amount);
    }

    public static double GetCapital()
    {
        using var db = new AppDbContext();
        return db.TreasuryTransactions
            .Where(t => t.Category == "Capital")
            .Sum(t => t.Type == "in" ? t.Amount : -t.Amount);
    }

    public static void RecordTransaction(string type, string category, double amount, string description)
    {
        if (type == "out" && amount > 0 && !CanAfford(amount))
            throw new InvalidOperationException(
                "تحذير: الرصيد غير كافٍ في الخزينة لإتمام هذه المعاملة.");

        using var db = new AppDbContext();
        var balance = db.TreasuryTransactions
            .Sum(t => t.Type == "in" ? t.Amount : -t.Amount);

        balance = type == "in" ? balance + amount : balance - amount;

        db.TreasuryTransactions.Add(new TreasuryTransaction
        {
            DateTime = DateTime.Now,
            Type = type,
            Category = category,
            Amount = amount,
            BalanceAfter = balance,
            Description = description
        });
        db.SaveChanges();

        try { WeakReferenceMessenger.Default.Send(new TreasuryUpdateMessage()); }
        catch { }
    }
}

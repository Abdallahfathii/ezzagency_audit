using EzzAgencyPOS.Data;
using EzzAgencyPOS.Models;

namespace EzzAgencyPOS.Services;

public class ActivityService
{
    public void Log(int userId, string action, string? details = null)
    {
        using var db = new AppDbContext();
        db.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = action,
            Details = details
        });
        db.SaveChanges();
    }

    public async Task LogAsync(int userId, string action, string? details = null)
    {
        await using var db = new AppDbContext();
        db.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = action,
            Details = details
        });
        await db.SaveChangesAsync();
    }
}

using EzzAgencyPOS.Data;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.Services;

public class AgencyService
{
    public string GetSetting(string key, string defaultValue = "")
    {
        using var db = new AppDbContext();
        return db.Settings.Where(s => s.Key == key).Select(s => s.Value!).FirstOrDefault() ?? defaultValue;
    }

    public async Task<string> GetSettingAsync(string key, string defaultValue = "")
    {
        await using var db = new AppDbContext();
        return await db.Settings.Where(s => s.Key == key).Select(s => s.Value!).FirstOrDefaultAsync() ?? defaultValue;
    }

    public void SaveSetting(string key, string value)
    {
        using var db = new AppDbContext();
        var setting = db.Settings.FirstOrDefault(s => s.Key == key);
        if (setting == null)
        {
            db.Settings.Add(new Models.Setting { Key = key, Value = value });
        }
        else
        {
            setting.Value = value;
        }
        db.SaveChanges();
    }

    public async Task SaveSettingAsync(string key, string value)
    {
        await using var db = new AppDbContext();
        var setting = await db.Settings.FirstOrDefaultAsync(s => s.Key == key);
        if (setting == null)
        {
            db.Settings.Add(new Models.Setting { Key = key, Value = value });
        }
        else
        {
            setting.Value = value;
        }
        await db.SaveChangesAsync();
    }

    // Agency Main Capital
    public double GetAgencyMainCapital()
    {
        var val = GetSetting("AgencyMainCapital", "0");
        return double.TryParse(val, out var result) ? result : 0;
    }

    public void SetAgencyMainCapital(double amount)
    {
        SaveSetting("AgencyMainCapital", amount.ToString("F2"));
    }

    // Screen Ads Capital
    public double GetScreenAdsCapital()
    {
        var val = GetSetting("ScreenAdsCapital", "0");
        return double.TryParse(val, out var result) ? result : 0;
    }

    public void SetScreenAdsCapital(double amount)
    {
        SaveSetting("ScreenAdsCapital", amount.ToString("F2"));
    }

    // Department Capitals
    public double GetVeloraCapital()
    {
        var val = GetSetting("VeloraCapital", "0");
        return double.TryParse(val, out var result) ? result : 0;
    }

    public void SetVeloraCapital(double amount)
    {
        SaveSetting("VeloraCapital", amount.ToString("F2"));
    }

    public double GetMedalsCapital()
    {
        var val = GetSetting("MedalsCapital", "0");
        return double.TryParse(val, out var result) ? result : 0;
    }

    public void SetMedalsCapital(double amount)
    {
        SaveSetting("MedalsCapital", amount.ToString("F2"));
    }
}

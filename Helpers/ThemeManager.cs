using System.Windows;
using System.Windows.Media;

namespace EzzAgencyPOS.Helpers;

public static class ThemeManager
{
    private static readonly Dictionary<string, ThemeColors> Themes = new()
    {
        ["Orange"] = new ThemeColors("#FF7A1A", "#FF8A4D", "#C4511A", "#FFFFFF", "#E0E0E0", "#FDF0E9", "#FAE0D3"),
        ["Blue"] = new ThemeColors("#1976D2", "#42A5F5", "#0D47A1", "#FFFFFF", "#E0E0E0", "#E3F2FD", "#BBDEFB"),
        ["Green"] = new ThemeColors("#2E7D32", "#4CAF50", "#1B5E20", "#FFFFFF", "#E0E0E0", "#E8F5E9", "#C8E6C9"),
        ["Purple"] = new ThemeColors("#7B1FA2", "#9C27B0", "#4A148C", "#FFFFFF", "#E0E0E0", "#F3E5F5", "#E1BEE7"),
        ["Red"] = new ThemeColors("#D32F2F", "#EF5350", "#B71C1C", "#FFFFFF", "#E0E0E0", "#FFEBEE", "#FFCDD2"),
        ["Teal"] = new ThemeColors("#00796B", "#26A69A", "#004D40", "#FFFFFF", "#E0E0E0", "#E0F2F1", "#B2DFDB"),
        ["Pink"] = new ThemeColors("#C2185B", "#EC407A", "#880E4F", "#FFFFFF", "#E0E0E0", "#FCE4EC", "#F8BBD0"),
        ["Indigo"] = new ThemeColors("#303F9F", "#5C6BC0", "#1A237E", "#FFFFFF", "#E0E0E0", "#E8EAF6", "#C5CAE9")
    };

    public static string CurrentTheme { get; private set; } = "Orange";

    public static string? AgencyLogoPath { get; private set; }
    public static string? CurtainDeptLogoPath { get; private set; }
    public static event Action? LogoChanged;

    public static void UpdateCurtainDeptLogoPath(string? path)
    {
        CurtainDeptLogoPath = string.IsNullOrEmpty(path) ? null : path;
    }

    public static void UpdateLogoPath(string? path)
    {
        AgencyLogoPath = string.IsNullOrEmpty(path) ? null : path;
        LogoChanged?.Invoke();
    }

    private const string ThemeDictKey = "__ThemeDictionary";

    public static void ApplyTheme(string themeName)
    {
        if (!Themes.ContainsKey(themeName)) themeName = "Orange";
        CurrentTheme = themeName;
        var t = Themes[themeName];

        var dict = new ResourceDictionary();
        dict["PrimaryColor"] = ColorConverter.ConvertFromString(t.Primary) ?? Colors.Orange;
        dict["PrimaryLightColor"] = ColorConverter.ConvertFromString(t.Light) ?? Colors.OrangeRed;
        dict["PrimaryDarkColor"] = ColorConverter.ConvertFromString(t.Dark) ?? Colors.DarkOrange;
        dict["PrimaryBrush"] = new SolidColorBrush((Color)dict["PrimaryColor"]);
        dict["PrimaryLightBrush"] = new SolidColorBrush((Color)dict["PrimaryLightColor"]);
        dict["PrimaryDarkBrush"] = new SolidColorBrush((Color)dict["PrimaryDarkColor"]);
        dict["Primary50Brush"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(t.Shade50)!);
        dict["Primary100Brush"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(t.Shade100)!);

        var merged = Application.Current.Resources.MergedDictionaries;

        for (int i = merged.Count - 1; i >= 0; i--)
        {
            if (merged[i].Contains(ThemeDictKey))
            {
                merged.RemoveAt(i);
                break;
            }
        }
        dict.Add(ThemeDictKey, true);
        merged.Insert(0, dict);
    }

    private record ThemeColors(string Primary, string Light, string Dark, string Text, string Border, string Shade50, string Shade100);
}

using EzzAgencyPOS.Models;

namespace EzzAgencyPOS.Helpers;

public static class CurrentUser
{
    public static User? User { get; set; }
    public static bool IsAdmin => User?.Role == "admin";
    public static bool IsEmployee => User?.Role == "employee";
}

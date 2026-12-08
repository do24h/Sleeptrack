using System.Security.Cryptography;
using System.Text;

namespace Sleeptrack_SaaS.Services;

/// <summary>Builds browser-cookie names for preferences that belong to one account.</summary>
public static class UserPreferenceCookieNames
{
    public static string DisplayName(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var accountKey = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(userId)));
        return $"Sleeptrack.DisplayName.{accountKey}";
    }
}

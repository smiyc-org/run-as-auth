using System.DirectoryServices.AccountManagement;
using System.Runtime.Versioning;
using System.Security.Principal;

namespace RunAsAuth.AuthUI;

[SupportedOSPlatform("windows")]
public static class UserIdentityHelper
{
    /// <summary>
    /// Returns the Entra UPN for the current Windows user.
    /// Tries DirectoryServices first (domain-joined), then falls back to
    /// the WAM registry key used for Entra-joined devices.
    /// </summary>
    public static string? GetCurrentUserUpn()
    {
        try
        {
            using var ctx = new PrincipalContext(ContextType.Domain);
            using var user = UserPrincipal.FindByIdentity(ctx, IdentityType.SamAccountName,
                WindowsIdentity.GetCurrent().Name);
            if (user?.UserPrincipalName is { Length: > 0 } upn)
                return upn;
        }
        catch
        {
            // Not domain-joined or DS unavailable — fall through
        }

        // Fallback: read from Entra/WAM logon registry key
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\LogonUI");
            return key?.GetValue("LastLoggedOnUserSAMUser") as string;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Returns true if the Entra token UPN matches the Windows logon UPN.
    /// </summary>
    public static bool TokenMatchesLoggedInUser(string tokenUpn)
    {
        var localUpn = GetCurrentUserUpn();
        if (localUpn is null) return true; // Cannot verify — allow through

        return string.Equals(tokenUpn, localUpn, StringComparison.OrdinalIgnoreCase);
    }
}

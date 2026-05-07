using System.Runtime.Versioning;
using System.Security.Principal;

namespace RunAsAuth.AdminConsole;

[SupportedOSPlatform("windows")]
public static class AdminGuard
{
    public static bool IsAuthorised()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }
}

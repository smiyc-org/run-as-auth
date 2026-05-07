using RunAsAuth.Shared;
using RunAsAuth.Shared.Models;

namespace RunAsAuth.AdminConsole;

public static class AuditViewer
{
    public static IReadOnlyList<AuthEvent> GetRecentEvents(string executablePath, int maxCount = 50)
    {
        return EventLogger.ReadAll()
            .Where(e => string.Equals(e.ExecutablePath, executablePath, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(e => e.Timestamp)
            .Take(maxCount)
            .ToList();
    }
}

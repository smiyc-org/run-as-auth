using System.Text.Json;
using RunAsAuth.Shared.Models;

namespace RunAsAuth.Shared;

public static class EventLogger
{
    private static readonly object _lock = new();

    public static void Write(AuthEvent evt)
    {
        try
        {
            Directory.CreateDirectory(Constants.LogDirectory);

            lock (_lock)
            {
                RotateIfNeeded();
                File.AppendAllText(Constants.LogFile, JsonSerializer.Serialize(evt) + "\n");
            }
        }
        catch
        {
            // Log file write failure must never crash the calling process
        }
    }

    public static IReadOnlyList<AuthEvent> ReadAll()
    {
        var events = new List<AuthEvent>();
        foreach (var file in new[] { Constants.LogFile, Constants.LogFileRotated })
        {
            if (!File.Exists(file)) continue;
            try
            {
                foreach (var line in File.ReadLines(file))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var evt = JsonSerializer.Deserialize<AuthEvent>(line);
                    if (evt is not null) events.Add(evt);
                }
            }
            catch { }
        }
        return events;
    }

    private static void RotateIfNeeded()
    {
        if (!File.Exists(Constants.LogFile)) return;

        int lineCount = File.ReadLines(Constants.LogFile).Count();
        if (lineCount < Constants.LogRotationLineLimit) return;

        if (File.Exists(Constants.LogFileRotated))
            File.Delete(Constants.LogFileRotated);

        File.Move(Constants.LogFile, Constants.LogFileRotated);
    }
}

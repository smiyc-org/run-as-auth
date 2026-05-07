using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using RunAsAuth.Shared;
using RunAsAuth.Shared.Models;

namespace RunAsAuth.AdminConsole;

public static class ConfigManager
{
    public static ProtectedAppConfig Load()
    {
        if (!File.Exists(Constants.ConfigFile))
            return new ProtectedAppConfig();

        try
        {
            var json = File.ReadAllText(Constants.ConfigFile);
            return JsonSerializer.Deserialize<ProtectedAppConfig>(json) ?? new ProtectedAppConfig();
        }
        catch
        {
            return new ProtectedAppConfig();
        }
    }

    public static void Save(ProtectedAppConfig config)
    {
        Directory.CreateDirectory(Constants.DataDirectory);
        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Constants.ConfigFile, json);
    }

    public static string ExportJson(ProtectedAppConfig config) =>
        JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });

    public static ProtectedApp BuildEntry(InstalledApp app, string adminUpn) => new()
    {
        DisplayName = app.DisplayName,
        ExecutablePath = app.ExecutablePath,
        ExeHashSha256 = ComputeHash(app.ExecutablePath),
        Enabled = true,
        AddedBy = adminUpn,
        AddedAt = DateTimeOffset.UtcNow
    };

    private static string ComputeHash(string path)
    {
        try
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(path);
            return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
        }
        catch
        {
            return string.Empty;
        }
    }
}

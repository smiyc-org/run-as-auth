using System.Text.Json;
using RunAsAuth.Shared.Models;

namespace RunAsAuth.Tests;

public class ConfigStoreTests
{
    [Fact]
    public void ProtectedAppConfig_Deserialises_ValidJson()
    {
        var json = """
            {
              "version": "1.0",
              "protected_apps": [
                {
                  "display_name": "VS Code",
                  "executable_path": "C:\\Users\\*\\AppData\\Local\\Programs\\Microsoft VS Code\\Code.exe",
                  "exe_hash_sha256": "abc123",
                  "enabled": true,
                  "added_by": "admin@contoso.com",
                  "added_at": "2026-05-08T12:00:00Z"
                }
              ]
            }
            """;

        var config = JsonSerializer.Deserialize<ProtectedAppConfig>(json)!;

        Assert.Equal("1.0", config.Version);
        Assert.Single(config.ProtectedApps);
        Assert.Equal("VS Code", config.ProtectedApps[0].DisplayName);
        Assert.True(config.ProtectedApps[0].Enabled);
    }

    [Fact]
    public void ProtectedAppConfig_EmptyAppList_Deserialises()
    {
        var json = """{"version":"1.0","protected_apps":[]}""";
        var config = JsonSerializer.Deserialize<ProtectedAppConfig>(json)!;
        Assert.Empty(config.ProtectedApps);
    }

    [Fact]
    public void AppSettings_Deserialises_ValidJson()
    {
        var json = """
            {
              "tenant_id": "aaaa-bbbb-cccc",
              "client_id": "dddd-eeee-ffff",
              "auth_timeout_seconds": 90,
              "no_session_action": "terminate"
            }
            """;

        var settings = JsonSerializer.Deserialize<AppSettings>(json)!;

        Assert.Equal("aaaa-bbbb-cccc", settings.TenantId);
        Assert.Equal("dddd-eeee-ffff", settings.ClientId);
        Assert.Equal(90, settings.AuthTimeoutSeconds);
        Assert.Equal("terminate", settings.NoSessionAction);
    }

    [Fact]
    public void AppSettings_Defaults_AreCorrect()
    {
        var settings = new AppSettings();
        Assert.Equal(120, settings.AuthTimeoutSeconds);
        Assert.Equal("allow", settings.NoSessionAction);
    }

    [Fact]
    public void ProtectedAppConfig_RoundTrip_PreservesAllFields()
    {
        var original = new ProtectedAppConfig
        {
            Version = "1.0",
            ProtectedApps = new List<ProtectedApp>
            {
                new()
                {
                    DisplayName = "Android Studio",
                    ExecutablePath = @"C:\Program Files\Android\Android Studio\bin\studio64.exe",
                    ExeHashSha256 = "deadbeef",
                    Enabled = false,
                    AddedBy = "admin@contoso.com",
                    AddedAt = new DateTimeOffset(2026, 5, 8, 12, 0, 0, TimeSpan.Zero)
                }
            }
        };

        var json = JsonSerializer.Serialize(original);
        var restored = JsonSerializer.Deserialize<ProtectedAppConfig>(json)!;

        Assert.Equal(original.Version, restored.Version);
        Assert.Single(restored.ProtectedApps);
        Assert.Equal("Android Studio", restored.ProtectedApps[0].DisplayName);
        Assert.False(restored.ProtectedApps[0].Enabled);
        Assert.Equal("deadbeef", restored.ProtectedApps[0].ExeHashSha256);
    }
}

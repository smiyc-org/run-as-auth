using System.Text.Json.Serialization;

namespace RunAsAuth.Shared.Models;

public class ProtectedAppConfig
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    [JsonPropertyName("protected_apps")]
    public List<ProtectedApp> ProtectedApps { get; set; } = new();
}

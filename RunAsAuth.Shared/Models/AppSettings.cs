using System.Text.Json.Serialization;

namespace RunAsAuth.Shared.Models;

public class AppSettings
{
    [JsonPropertyName("tenant_id")]
    public string TenantId { get; set; } = string.Empty;

    [JsonPropertyName("client_id")]
    public string ClientId { get; set; } = string.Empty;

    [JsonPropertyName("auth_timeout_seconds")]
    public int AuthTimeoutSeconds { get; set; } = 120;

    // "allow" or "terminate"
    [JsonPropertyName("no_session_action")]
    public string NoSessionAction { get; set; } = "allow";
}

using System.Text.Json.Serialization;

namespace RunAsAuth.Shared.Models;

public class ProtectedApp
{
    [JsonPropertyName("display_name")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("executable_path")]
    public string ExecutablePath { get; set; } = string.Empty;

    [JsonPropertyName("exe_hash_sha256")]
    public string ExeHashSha256 { get; set; } = string.Empty;

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("added_by")]
    public string AddedBy { get; set; } = string.Empty;

    [JsonPropertyName("added_at")]
    public DateTimeOffset AddedAt { get; set; } = DateTimeOffset.UtcNow;
}

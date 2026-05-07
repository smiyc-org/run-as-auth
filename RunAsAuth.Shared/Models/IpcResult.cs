using System.Text.Json.Serialization;

namespace RunAsAuth.Shared.Models;

public class IpcResult
{
    [JsonPropertyName("outcome")]
    public string Outcome { get; set; } = AuthOutcome.Failure;

    [JsonPropertyName("upn")]
    public string? Upn { get; set; }
}

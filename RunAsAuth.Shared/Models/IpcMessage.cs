using System.Text.Json.Serialization;

namespace RunAsAuth.Shared.Models;

public class IpcMessage
{
    [JsonPropertyName("pid")]
    public int Pid { get; set; }

    [JsonPropertyName("executable_path")]
    public string ExecutablePath { get; set; } = string.Empty;

    [JsonPropertyName("display_name")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("icon_path")]
    public string IconPath { get; set; } = string.Empty;
}

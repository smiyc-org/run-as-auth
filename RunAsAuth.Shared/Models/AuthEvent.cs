using System.Text.Json.Serialization;

namespace RunAsAuth.Shared.Models;

public record AuthEvent(
    [property: JsonPropertyName("timestamp")] DateTimeOffset Timestamp,
    [property: JsonPropertyName("app_name")] string AppName,
    [property: JsonPropertyName("executable_path")] string ExecutablePath,
    [property: JsonPropertyName("windows_user")] string WindowsUser,
    [property: JsonPropertyName("entra_upn")] string? EntraUpn,
    [property: JsonPropertyName("outcome")] string Outcome,
    [property: JsonPropertyName("error_detail")] string? ErrorDetail
);

public static class AuthOutcome
{
    public const string Success = "success";
    public const string Failure = "failure";
    public const string Cancelled = "cancelled";
    public const string Timeout = "timeout";
    public const string AllowedNoSession = "allowed_no_session";
    public const string TerminatedNoSession = "terminated_no_session";
    public const string AllowedHashMismatch = "allowed_hash_mismatch";
}

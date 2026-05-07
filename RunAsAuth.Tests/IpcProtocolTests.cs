using System.Text.Json;
using RunAsAuth.Shared.Models;

namespace RunAsAuth.Tests;

public class IpcProtocolTests
{
    [Fact]
    public void IpcMessage_RoundTrip()
    {
        var msg = new IpcMessage
        {
            Pid = 1234,
            ExecutablePath = @"C:\App\app.exe",
            DisplayName = "My App",
            IconPath = @"C:\App\app.exe"
        };

        var json = JsonSerializer.Serialize(msg);
        var restored = JsonSerializer.Deserialize<IpcMessage>(json)!;

        Assert.Equal(msg.Pid, restored.Pid);
        Assert.Equal(msg.ExecutablePath, restored.ExecutablePath);
        Assert.Equal(msg.DisplayName, restored.DisplayName);
        Assert.Equal(msg.IconPath, restored.IconPath);
    }

    [Fact]
    public void IpcResult_RoundTrip_Success()
    {
        var result = new IpcResult { Outcome = AuthOutcome.Success, Upn = "user@contoso.com" };

        var json = JsonSerializer.Serialize(result);
        var restored = JsonSerializer.Deserialize<IpcResult>(json)!;

        Assert.Equal(AuthOutcome.Success, restored.Outcome);
        Assert.Equal("user@contoso.com", restored.Upn);
    }

    [Fact]
    public void IpcResult_RoundTrip_Failure_NullUpn()
    {
        var result = new IpcResult { Outcome = AuthOutcome.Failure, Upn = null };

        var json = JsonSerializer.Serialize(result);
        var restored = JsonSerializer.Deserialize<IpcResult>(json)!;

        Assert.Equal(AuthOutcome.Failure, restored.Outcome);
        Assert.Null(restored.Upn);
    }

    [Fact]
    public void IpcMessage_JsonPropertyNames_UseCamelSnakeCase()
    {
        var msg = new IpcMessage { Pid = 42 };
        var json = JsonSerializer.Serialize(msg);

        Assert.Contains("\"pid\"", json);
        Assert.Contains("\"executable_path\"", json);
        Assert.Contains("\"display_name\"", json);
        Assert.Contains("\"icon_path\"", json);
    }
}

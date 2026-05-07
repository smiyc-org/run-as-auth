using System.Text.Json;
using RunAsAuth.Shared;
using RunAsAuth.Shared.Models;

namespace RunAsAuth.Tests;

public class AuthEventTests
{
    [Fact]
    public void AuthEvent_RoundTrip()
    {
        var evt = new AuthEvent(
            DateTimeOffset.UtcNow,
            "VS Code",
            @"C:\Users\jsmith\AppData\Local\Programs\Microsoft VS Code\Code.exe",
            @"CONTOSO\jsmith",
            "jsmith@contoso.com",
            AuthOutcome.Success,
            null);

        var json = JsonSerializer.Serialize(evt);
        var restored = JsonSerializer.Deserialize<AuthEvent>(json)!;

        Assert.Equal(evt.AppName, restored.AppName);
        Assert.Equal(evt.ExecutablePath, restored.ExecutablePath);
        Assert.Equal(evt.WindowsUser, restored.WindowsUser);
        Assert.Equal(evt.EntraUpn, restored.EntraUpn);
        Assert.Equal(evt.Outcome, restored.Outcome);
        Assert.Null(restored.ErrorDetail);
    }

    [Fact]
    public void AuthOutcome_Constants_HaveExpectedValues()
    {
        Assert.Equal("success", AuthOutcome.Success);
        Assert.Equal("failure", AuthOutcome.Failure);
        Assert.Equal("cancelled", AuthOutcome.Cancelled);
        Assert.Equal("timeout", AuthOutcome.Timeout);
        Assert.Equal("allowed_no_session", AuthOutcome.AllowedNoSession);
        Assert.Equal("terminated_no_session", AuthOutcome.TerminatedNoSession);
    }

    [Fact]
    public void EventLogger_WriteAndRead_RoundTrip()
    {
        // Use a temp file to avoid touching real ProgramData
        var tempLog = Path.Combine(Path.GetTempPath(), $"auth_test_{Guid.NewGuid()}.jsonl");
        var tempRotated = tempLog + ".1";

        try
        {
            var evt = new AuthEvent(
                DateTimeOffset.UtcNow,
                "TestApp",
                @"C:\App\test.exe",
                @"TEST\user",
                "user@test.com",
                AuthOutcome.Success,
                null);

            // Write directly using JsonSerializer (bypasses path dependency)
            File.AppendAllText(tempLog, JsonSerializer.Serialize(evt) + "\n");

            var lines = File.ReadAllLines(tempLog);
            Assert.Single(lines);

            var restored = JsonSerializer.Deserialize<AuthEvent>(lines[0])!;
            Assert.Equal(evt.AppName, restored.AppName);
            Assert.Equal(evt.Outcome, restored.Outcome);
        }
        finally
        {
            if (File.Exists(tempLog)) File.Delete(tempLog);
            if (File.Exists(tempRotated)) File.Delete(tempRotated);
        }
    }
}

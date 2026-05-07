using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.Json;
using RunAsAuth.Shared;
using RunAsAuth.Shared.Models;

namespace RunAsAuth.Service;

[SupportedOSPlatform("windows")]
internal class AuthOrchestrator
{
    // Keyed by normalized executable path — prevents double prompts for concurrent launches
    private readonly ConcurrentDictionary<string, Task<IpcResult>> _pending = new();
    private readonly ConfigStore _config;
    private readonly ILogger<AuthOrchestrator> _logger;
    private readonly string _authUiExe;

    public AuthOrchestrator(ConfigStore config, ILogger<AuthOrchestrator> logger)
    {
        _config = config;
        _logger = logger;
        _authUiExe = Path.Combine(
            Path.GetDirectoryName(Environment.ProcessPath) ?? Constants.InstallDirectory,
            "RunAsAuth.AuthUI.exe");
    }

    public async Task HandleProcessAsync(int pid, string executablePath, string displayName, string iconPath)
    {
        var key = executablePath.ToUpperInvariant();

        // If auth is already in progress for this app, wait for the same result
        if (_pending.TryGetValue(key, out var existingTask))
        {
            _logger.LogInformation("Auth already in progress for {App} — awaiting shared result for PID {Pid}", displayName, pid);
            var sharedResult = await existingTask;
            ApplyResult(pid, displayName, sharedResult);
            return;
        }

        var task = RunAuthFlowAsync(pid, executablePath, displayName, iconPath);
        _pending[key] = task;

        try
        {
            var result = await task;
            ApplyResult(pid, displayName, result);
        }
        finally
        {
            _pending.TryRemove(key, out _);
        }
    }

    private async Task<IpcResult> RunAuthFlowAsync(int pid, string executablePath, string displayName, string iconPath)
    {
        var settings = _config.GetSettings();
        var sessionId = NativeMethods.WTSGetActiveConsoleSessionId();

        if (sessionId == NativeMethods.NO_ACTIVE_SESSION)
        {
            var action = settings.NoSessionAction;
            _logger.LogWarning("No active session for PID {Pid} — action: {Action}", pid, action);
            var outcome = action == "terminate" ? AuthOutcome.TerminatedNoSession : AuthOutcome.AllowedNoSession;
            EventLogger.Write(new AuthEvent(DateTimeOffset.UtcNow, displayName, executablePath,
                Environment.UserName, null, outcome, null));
            return new IpcResult { Outcome = outcome };
        }

        var pipeName = $"{Constants.IpcPipePrefix}{pid}";
        var resultPipeName = $"{Constants.IpcPipePrefix}{pid}_result";
        var timeout = TimeSpan.FromSeconds(settings.AuthTimeoutSeconds + 10);

        using var cts = new CancellationTokenSource(timeout);

        // Start server pipes before launching UI so the UI can connect
        var requestPipeTask = ServeRequestAsync(pipeName,
            new IpcMessage { Pid = pid, ExecutablePath = executablePath, DisplayName = displayName, IconPath = iconPath },
            cts.Token);

        var resultPipeTask = ReceiveResultAsync(resultPipeName, cts.Token);

        LaunchAuthUiAsInteractiveUser(sessionId, pipeName);

        await requestPipeTask;
        var result = await resultPipeTask;

        EventLogger.Write(new AuthEvent(DateTimeOffset.UtcNow, displayName, executablePath,
            Environment.UserName, result.Upn, result.Outcome, null));

        return result;
    }

    private void ApplyResult(int pid, string displayName, IpcResult result)
    {
        switch (result.Outcome)
        {
            case AuthOutcome.Success:
                ResumeProcess(pid);
                _logger.LogInformation("Auth SUCCESS for {App} (PID {Pid}) by {Upn}", displayName, pid, result.Upn);
                break;

            default:
                TerminateProcess(pid);
                _logger.LogWarning("Auth {Outcome} for {App} (PID {Pid})", result.Outcome, displayName, pid);
                break;
        }
    }

    private static async Task ServeRequestAsync(string pipeName, IpcMessage msg, CancellationToken ct)
    {
        using var pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut,
            1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        await pipe.WaitForConnectionAsync(ct);

        using var writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
        await writer.WriteLineAsync(JsonSerializer.Serialize(msg));
    }

    private static async Task<IpcResult> ReceiveResultAsync(string resultPipeName, CancellationToken ct)
    {
        using var pipe = new NamedPipeServerStream(resultPipeName, PipeDirection.In,
            1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);

        try
        {
            await pipe.WaitForConnectionAsync(ct);
            using var reader = new StreamReader(pipe, leaveOpen: true);
            var json = await reader.ReadLineAsync(ct);
            return JsonSerializer.Deserialize<IpcResult>(json ?? "{}") ?? new IpcResult { Outcome = AuthOutcome.Failure };
        }
        catch (OperationCanceledException)
        {
            return new IpcResult { Outcome = AuthOutcome.Timeout };
        }
    }

    private void LaunchAuthUiAsInteractiveUser(uint sessionId, string pipeName)
    {
        if (!NativeMethods.WTSQueryUserToken(sessionId, out var userToken))
        {
            _logger.LogError("WTSQueryUserToken failed: {Error}", Marshal.GetLastWin32Error());
            return;
        }

        try
        {
            NativeMethods.CreateEnvironmentBlock(out var envBlock, userToken, false);

            var si = new NativeMethods.STARTUPINFO { cb = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.STARTUPINFO>() };
            si.lpDesktop = "winsta0\\default";

            var cmdLine = $"\"{_authUiExe}\" {pipeName}";

            NativeMethods.CreateProcessAsUserW(userToken, null, cmdLine,
                IntPtr.Zero, IntPtr.Zero, false,
                NativeMethods.CREATE_UNICODE_ENVIRONMENT | NativeMethods.NORMAL_PRIORITY_CLASS,
                envBlock, null, ref si, out var pi);

            if (pi.hProcess != IntPtr.Zero) NativeMethods.CloseHandle(pi.hProcess);
            if (pi.hThread != IntPtr.Zero) NativeMethods.CloseHandle(pi.hThread);
            NativeMethods.DestroyEnvironmentBlock(envBlock);
        }
        finally
        {
            NativeMethods.CloseHandle(userToken);
        }
    }

    private void ResumeProcess(int pid)
    {
        var handle = NativeMethods.OpenProcess(NativeMethods.PROCESS_SUSPEND_RESUME, false, pid);
        if (handle == IntPtr.Zero) return;
        try { NativeMethods.NtResumeProcess(handle); }
        finally { NativeMethods.CloseHandle(handle); }
    }

    private void TerminateProcess(int pid)
    {
        var handle = NativeMethods.OpenProcess(NativeMethods.PROCESS_TERMINATE, false, pid);
        if (handle == IntPtr.Zero) return;
        try { NativeMethods.TerminateProcess(handle, 1); }
        finally { NativeMethods.CloseHandle(handle); }
    }
}

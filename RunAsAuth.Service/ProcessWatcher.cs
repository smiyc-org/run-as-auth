using System.Diagnostics;
using System.Management;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using RunAsAuth.Shared;
using RunAsAuth.Shared.Models;

namespace RunAsAuth.Service;

[SupportedOSPlatform("windows")]
internal class ProcessWatcher : IDisposable
{
    private ManagementEventWatcher? _watcher;
    private readonly ConfigStore _config;
    private readonly AuthOrchestrator _orchestrator;
    private readonly ILogger<ProcessWatcher> _logger;

    public ProcessWatcher(ConfigStore config, AuthOrchestrator orchestrator, ILogger<ProcessWatcher> logger)
    {
        _config = config;
        _orchestrator = orchestrator;
        _logger = logger;
    }

    public void Start()
    {
        TerminateOrphanedSuspendedProcesses();

        // WMI Win32_ProcessStartTrace fires synchronously on process creation
        var query = new WqlEventQuery("SELECT * FROM Win32_ProcessStartTrace");
        _watcher = new ManagementEventWatcher(query);
        _watcher.EventArrived += OnProcessCreated;
        _watcher.Start();
        _logger.LogInformation("ProcessWatcher started");
    }

    private void OnProcessCreated(object sender, EventArrivedEventArgs e)
    {
        try
        {
            var pid = Convert.ToInt32(e.NewEvent["ProcessID"]);
            var exePath = e.NewEvent["ProcessName"]?.ToString() ?? string.Empty;

            // WMI ProcessName is just the filename — get the full path from the process handle
            var fullPath = GetProcessPath(pid);
            if (string.IsNullOrEmpty(fullPath)) return;

            var matched = FindMatch(fullPath);
            if (matched is null) return;

            // Suspend immediately
            SuspendProcess(pid);

            if (!string.IsNullOrEmpty(matched.ExeHashSha256))
                VerifyHash(fullPath, matched.ExeHashSha256, matched.DisplayName);

            _logger.LogInformation("Intercepted {App} (PID {Pid})", matched.DisplayName, pid);

            // Fire-and-forget: orchestrator handles resume/terminate async
            _ = _orchestrator.HandleProcessAsync(pid, fullPath, matched.DisplayName, fullPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling process creation event");
        }
    }

    private ProtectedApp? FindMatch(string fullPath)
    {
        foreach (var app in _config.GetProtectedApps())
        {
            if (PathMatcher.Matches(app.ExecutablePath, fullPath))
                return app;
        }
        return null;
    }

    private void SuspendProcess(int pid)
    {
        var handle = NativeMethods.OpenProcess(NativeMethods.PROCESS_SUSPEND_RESUME, false, pid);
        if (handle == IntPtr.Zero) return;
        try { NativeMethods.NtSuspendProcess(handle); }
        finally { NativeMethods.CloseHandle(handle); }
    }

    private void VerifyHash(string path, string expectedHash, string displayName)
    {
        try
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(path);
            var actual = Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
            if (!string.Equals(actual, expectedHash, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Hash mismatch for {App} — possible tampering. Expected {Expected}, got {Actual}",
                    displayName, expectedHash, actual);

                EventLogger.Write(new AuthEvent(DateTimeOffset.UtcNow, displayName, path,
                    Environment.UserName, null, "hash_mismatch_warning", null));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Hash verification failed for {App}", displayName);
        }
    }

    /// <summary>
    /// On service startup, terminate any processes that were left suspended from a prior crash.
    /// </summary>
    private void TerminateOrphanedSuspendedProcesses()
    {
        var apps = _config.GetProtectedApps();
        if (!apps.Any()) return;

        foreach (var proc in Process.GetProcesses())
        {
            try
            {
                var path = GetProcessPath(proc.Id);
                if (string.IsNullOrEmpty(path)) continue;

                if (!apps.Any(a => PathMatcher.Matches(a.ExecutablePath, path))) continue;

                // Check if all threads are suspended (SuspendCount > 0 for every thread)
                bool allSuspended = proc.Threads.Cast<ProcessThread>()
                    .All(t => t.ThreadState == System.Diagnostics.ThreadState.Wait &&
                              t.WaitReason == ThreadWaitReason.Suspended);

                if (allSuspended)
                {
                    _logger.LogWarning("Terminating orphaned suspended process {Name} (PID {Pid})",
                        proc.ProcessName, proc.Id);
                    proc.Kill();
                }
            }
            catch { }
        }
    }

    private static string? GetProcessPath(int pid)
    {
        try
        {
            return Process.GetProcessById(pid).MainModule?.FileName;
        }
        catch { return null; }
    }

    public void Dispose()
    {
        _watcher?.Stop();
        _watcher?.Dispose();
    }
}

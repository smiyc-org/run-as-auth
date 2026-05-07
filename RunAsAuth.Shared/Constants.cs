namespace RunAsAuth.Shared;

public static class Constants
{
    public static readonly string DataDirectory = @"C:\ProgramData\RunAsAuth";
    public static readonly string SettingsFile = @"C:\ProgramData\RunAsAuth\settings.json";
    public static readonly string ConfigFile = @"C:\ProgramData\RunAsAuth\config.json";
    public static readonly string LogDirectory = @"C:\ProgramData\RunAsAuth\logs";
    public static readonly string LogFile = @"C:\ProgramData\RunAsAuth\logs\auth_events.jsonl";
    public static readonly string LogFileRotated = @"C:\ProgramData\RunAsAuth\logs\auth_events.jsonl.1";
    public static readonly string InstallDirectory = @"C:\Program Files\RunAsAuth";
    public static readonly string ServiceExe = @"C:\Program Files\RunAsAuth\RunAsAuthService.exe";

    public const string ServiceName = "RunAsAuthService";
    public const string ServiceDisplayName = "RunAsAuth Identity Verification Service";
    public const string EventLogSource = "RunAsAuth";
    public const string EventLogName = "Application";

    public const string IpcPipePrefix = "RunAsAuthIPC_";
    public const int LogRotationLineLimit = 10_000;
}

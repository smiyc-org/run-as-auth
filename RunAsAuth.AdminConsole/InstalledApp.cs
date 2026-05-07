namespace RunAsAuth.AdminConsole;

public class InstalledApp
{
    public string DisplayName { get; init; } = string.Empty;
    public string Publisher { get; init; } = string.Empty;
    public string InstallPath { get; init; } = string.Empty;
    public string ExecutablePath { get; init; } = string.Empty;
    public bool IsProtected { get; set; }
}

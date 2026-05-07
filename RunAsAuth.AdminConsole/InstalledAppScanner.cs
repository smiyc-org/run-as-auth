using System.IO;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace RunAsAuth.AdminConsole;

[SupportedOSPlatform("windows")]
public static class InstalledAppScanner
{
    private static readonly string[] UninstallKeys =
    [
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
    ];

    public static IReadOnlyList<InstalledApp> Scan()
    {
        var apps = new Dictionary<string, InstalledApp>(StringComparer.OrdinalIgnoreCase);

        foreach (var keyPath in UninstallKeys)
            ScanRegistryKey(keyPath, apps);

        ScanStartMenuShortcuts(apps);

        return apps.Values
            .Where(a => !string.IsNullOrEmpty(a.DisplayName))
            .OrderBy(a => a.DisplayName)
            .ToList();
    }

    private static void ScanRegistryKey(string keyPath, Dictionary<string, InstalledApp> apps)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(keyPath);
            if (key is null) return;

            foreach (var subName in key.GetSubKeyNames())
            {
                try
                {
                    using var sub = key.OpenSubKey(subName);
                    if (sub is null) continue;

                    var name = sub.GetValue("DisplayName") as string;
                    if (string.IsNullOrWhiteSpace(name)) continue;

                    var installLoc = sub.GetValue("InstallLocation") as string ?? string.Empty;
                    var publisher = sub.GetValue("Publisher") as string ?? string.Empty;

                    var exePath = FindExecutable(installLoc, name);

                    var app = new InstalledApp
                    {
                        DisplayName = name,
                        Publisher = publisher,
                        InstallPath = installLoc,
                        ExecutablePath = exePath
                    };

                    apps.TryAdd(name, app);
                }
                catch { }
            }
        }
        catch { }
    }

    private static void ScanStartMenuShortcuts(Dictionary<string, InstalledApp> apps)
    {
        var startMenu = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
        var programsDir = Path.Combine(startMenu, "Programs");
        if (!Directory.Exists(programsDir)) return;

        foreach (var lnkFile in Directory.EnumerateFiles(programsDir, "*.lnk", SearchOption.AllDirectories))
        {
            try
            {
                var target = ResolveShortcut(lnkFile);
                if (string.IsNullOrEmpty(target) || !File.Exists(target)) continue;

                var name = Path.GetFileNameWithoutExtension(lnkFile);
                if (apps.ContainsKey(name)) continue;

                apps.TryAdd(name, new InstalledApp
                {
                    DisplayName = name,
                    Publisher = string.Empty,
                    InstallPath = Path.GetDirectoryName(target) ?? string.Empty,
                    ExecutablePath = target
                });
            }
            catch { }
        }
    }

    private static string FindExecutable(string installDir, string appName)
    {
        if (string.IsNullOrEmpty(installDir) || !Directory.Exists(installDir))
            return string.Empty;

        // Look for an exe matching the app name first, then any exe
        var sanitized = SanitizeName(appName);
        foreach (var exe in Directory.EnumerateFiles(installDir, "*.exe", SearchOption.TopDirectoryOnly))
        {
            if (Path.GetFileNameWithoutExtension(exe)
                .Contains(sanitized, StringComparison.OrdinalIgnoreCase))
                return exe;
        }

        return Directory.EnumerateFiles(installDir, "*.exe", SearchOption.TopDirectoryOnly)
                        .FirstOrDefault() ?? string.Empty;
    }

    private static string SanitizeName(string name) =>
        new string(name.Where(c => char.IsLetterOrDigit(c)).ToArray());

    private static string? ResolveShortcut(string lnkPath)
    {
        try
        {
            // Use COM Shell32 to resolve .lnk targets
            Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null) return null;

            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic shortcut = shell.CreateShortcut(lnkPath);
            return shortcut.TargetPath as string;
        }
        catch { return null; }
    }
}

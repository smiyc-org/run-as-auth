using System.Text.Json;
using RunAsAuth.Shared;
using RunAsAuth.Shared.Models;

namespace RunAsAuth.Service;

public class ConfigStore : IDisposable
{
    private ProtectedAppConfig _config = new();
    private AppSettings _settings = new();
    private readonly object _lock = new();
    private FileSystemWatcher? _configWatcher;
    private FileSystemWatcher? _settingsWatcher;
    private readonly ILogger<ConfigStore> _logger;

    public ConfigStore(ILogger<ConfigStore> logger)
    {
        _logger = logger;
    }

    public void Load()
    {
        ReloadConfig();
        ReloadSettings();
        StartWatchers();
    }

    public IReadOnlyList<ProtectedApp> GetProtectedApps()
    {
        lock (_lock) return _config.ProtectedApps.Where(a => a.Enabled).ToList();
    }

    public AppSettings GetSettings()
    {
        lock (_lock) return _settings;
    }

    private void ReloadConfig()
    {
        try
        {
            if (!File.Exists(Constants.ConfigFile)) return;
            var json = File.ReadAllText(Constants.ConfigFile);
            var config = JsonSerializer.Deserialize<ProtectedAppConfig>(json);
            if (config is null) return;
            lock (_lock) _config = config;
            _logger.LogInformation("Config reloaded — {Count} protected apps", _config.ProtectedApps.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reload config.json");
        }
    }

    private void ReloadSettings()
    {
        try
        {
            if (!File.Exists(Constants.SettingsFile)) return;
            var json = File.ReadAllText(Constants.SettingsFile);
            var settings = JsonSerializer.Deserialize<AppSettings>(json);
            if (settings is null) return;
            lock (_lock) _settings = settings;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reload settings.json");
        }
    }

    private void StartWatchers()
    {
        var dir = Constants.DataDirectory;
        if (!Directory.Exists(dir)) return;

        _configWatcher = CreateWatcher(dir, "config.json", _ => ReloadConfig());
        _settingsWatcher = CreateWatcher(dir, "settings.json", _ => ReloadSettings());
    }

    private static FileSystemWatcher CreateWatcher(string dir, string file, Action<FileSystemEventArgs> handler)
    {
        var w = new FileSystemWatcher(dir, file)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
            EnableRaisingEvents = true
        };
        w.Changed += (_, e) => handler(e);
        return w;
    }

    public void Dispose()
    {
        _configWatcher?.Dispose();
        _settingsWatcher?.Dispose();
    }
}

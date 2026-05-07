using System.Runtime.Versioning;

namespace RunAsAuth.Service;

[SupportedOSPlatform("windows")]
public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ConfigStore _config;
    private ProcessWatcher? _watcher;

    public Worker(ILogger<Worker> logger, ILoggerFactory loggerFactory, ConfigStore config)
    {
        _logger = logger;
        _loggerFactory = loggerFactory;
        _config = config;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("RunAsAuth Service starting");
        _config.Load();

        var orchestrator = new AuthOrchestrator(_config, _loggerFactory.CreateLogger<AuthOrchestrator>());
        _watcher = new ProcessWatcher(_config, orchestrator, _loggerFactory.CreateLogger<ProcessWatcher>());
        _watcher.Start();

        _logger.LogInformation("RunAsAuth Service running");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("RunAsAuth Service stopping");
        _watcher?.Dispose();
        _config.Dispose();
        return base.StopAsync(cancellationToken);
    }
}

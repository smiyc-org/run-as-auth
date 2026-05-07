using Microsoft.Extensions.Logging.EventLog;
using RunAsAuth.Service;
using RunAsAuth.Shared;

var host = Host.CreateDefaultBuilder(args)
    .UseWindowsService(options => options.ServiceName = Constants.ServiceName)
    .ConfigureServices(services =>
    {
        services.AddSingleton<ConfigStore>();
        services.AddHostedService<Worker>();
    })
    .ConfigureLogging(logging =>
    {
        logging.AddEventLog(settings =>
        {
            settings.SourceName = Constants.EventLogSource;
            settings.LogName = Constants.EventLogName;
        });
    })
    .Build();

host.Run();

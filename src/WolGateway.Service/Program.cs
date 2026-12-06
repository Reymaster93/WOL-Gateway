using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using WolGateway.Core;
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(o => o.ServiceName = "WolGateway");
builder.Services.AddHostedService<Worker>();
await builder.Build().RunAsync();
class Worker(ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WolGateway", "config.json");
            var config = JsonSerializer.Deserialize<Configuration>(await File.ReadAllTextAsync(path, stoppingToken)) ?? throw new InvalidDataException("Missing configuration");
            await Relay.Run(config, s => logger.LogInformation("{Message}", s), stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        catch (Exception e) { logger.LogCritical(e, "Relay stopped"); Environment.Exit(1); }
    }
}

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
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WolGateway");
        void Log(string message)
        {
            logger.LogInformation("{Message}", message);
            try
            {
                var log = Path.Combine(directory, "logs", "relay.log");
                if (File.Exists(log) && new FileInfo(log).Length > 1024 * 1024) File.Move(log, log + ".1", true);
                File.AppendAllText(log, $"{DateTimeOffset.Now:O} {message}{Environment.NewLine}");
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        try
        {
            var config = JsonSerializer.Deserialize<Configuration>(await File.ReadAllTextAsync(Path.Combine(directory, "config.json"), stoppingToken)) ?? throw new InvalidDataException("Missing configuration");
            // Interfaces may take time to acquire addresses during startup.
            for (int attempt = 0; ; attempt++)
            {
                try { Relay.Validate(config); break; }
                catch (ArgumentException) when (attempt < 12) { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); }
            }
            await Relay.Run(config, Log, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        catch (Exception e) { Log("Relay stopped: " + e.Message); Environment.Exit(1); }
    }
}

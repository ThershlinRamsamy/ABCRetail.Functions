using Azure.Data.Tables;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Azure.Storage.Files.Shares;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

static string ReadRequired(IConfiguration cfg, string primaryKey, string? altKey = null)
{
    // Try plain key, then Values:key, then environment variables.
    string? value =
        cfg[primaryKey] ??
        (altKey is not null ? cfg[altKey] : null) ??
        Environment.GetEnvironmentVariable(primaryKey) ??
        (altKey is not null ? Environment.GetEnvironmentVariable(altKey.Replace(':', '_')) : null);

    if (string.IsNullOrWhiteSpace(value))
    {
        var tried = altKey is null ? primaryKey : $"{primaryKey} or {altKey}";
        throw new InvalidOperationException(
            $"Missing configuration value: {tried}. " +
            $"Add it to local.settings.json under \"Values\" or at the root, or set it as an environment variable.");
    }
    return value.Trim();
}

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureAppConfiguration(cfg =>
    {
        cfg.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
           .AddJsonFile("local.settings.json", optional: true, reloadOnChange: true)
           .AddEnvironmentVariables();
    })
    .ConfigureServices((ctx, services) =>
    {
        var cfg = ctx.Configuration;

        // Read storage strings robustly (supports both root and Values:*).
        var storage = ReadRequired(cfg, "AzureWebJobsStorage", "Values:AzureWebJobsStorage");
        var tablesConn = cfg["TablesConnection"] ?? cfg["Values:TablesConnection"] ?? storage;

        // Register Azure SDK clients
        services.AddSingleton(new BlobServiceClient(storage));
        services.AddSingleton(new QueueServiceClient(storage));
        services.AddSingleton(new ShareServiceClient(storage));
        services.AddSingleton(new TableServiceClient(tablesConn));
    })
    .Build();

host.Run();

using AzureStorageEventRelay;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration((_, builder) =>
    {
        builder.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);
        builder.AddEnvironmentVariables();
    })
    .ConfigureServices((context, services) =>
    {
        services.Configure<IntegrationEventsFanOutOptions>(
            context.Configuration.GetSection(IntegrationEventsFanOutOptions.SectionName));
        services.AddHostedService<FanOutWorker>();
    })
    .Build();

await host.RunAsync().ConfigureAwait(false);

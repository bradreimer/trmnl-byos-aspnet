// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using Microsoft.Extensions.Options;
using TrmnlByos.Dashboard.Sources;
using TrmnlByos.Metrics;

namespace TrmnlByos.Dashboard;

public static class DashboardServiceCollectionExtensions
{
    /// <summary>
    /// Registers the dashboard settings (checked at startup), the metric store, and the sources.
    /// The source list below is the registry: adding a source is one class and one line here.
    /// </summary>
    public static IServiceCollection AddDashboards(this IServiceCollection services, IConfiguration configuration, StorageOptions storage)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(storage);

        services.AddOptions<DashboardOptions>()
            .Bind(configuration.GetSection(DashboardOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<DashboardOptions>, DashboardOptionsValidator>();

        services.AddHttpClient(DashboardService.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("trmnl-byos-aspnet");
        });

        var metricsPath = Path.Combine(storage.DataDirectory, "metrics.jsonl");
        services.AddSingleton(sp => new MetricStore(metricsPath, sp.GetRequiredService<TimeProvider>(), sp.GetRequiredService<ILogger<MetricStore>>()));
        services.AddSingleton<HomeAssistantClient>();

        services.AddSingleton<IDashboardSource, MetricsSource>();
        services.AddSingleton<IDashboardSource, OpenMeteoWeatherSource>();
        services.AddSingleton<IDashboardSource, HomeStateSource>();
        services.AddSingleton<IDashboardSource, DogTaggerSource>();
        services.AddSingleton<IDashboardSource, FloppySchnauzerSource>();
        services.AddSingleton<IDashboardSource, ServiceChecksSource>();
        services.AddSingleton<IDashboardSource, CountdownSource>();

        services.AddSingleton<DashboardService>();
        return services;
    }
}

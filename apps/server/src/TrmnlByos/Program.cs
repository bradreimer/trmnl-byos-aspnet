// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using Microsoft.AspNetCore.HttpOverrides;
using TrmnlByos;
using TrmnlByos.Dashboard;
using TrmnlByos.Firmware;
using TrmnlByos.Metrics;
using TrmnlByos.Screens;

// "TrmnlByos healthcheck" checks the running server and exits. Docker's HEALTHCHECK uses it.
if (args is [HealthCheck.Command])
{
    return await HealthCheck.RunLocalAsync().ConfigureAwait(false);
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedHost | ForwardedHeaders.XForwardedProto);

var storage = StorageOptions.Resolve(builder.Configuration);
builder.Services.AddSingleton(storage);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ScreenStore>();
builder.Services.AddDashboards(builder.Configuration, storage);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

app.UseForwardedHeaders();

// One line per request, with the device ID the firmware sends.
app.Use(async (context, next) =>
{
    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
    var deviceId = context.Request.Headers["ID"].FirstOrDefault() ?? "unknown";
    await next(context).ConfigureAwait(false);
    logger.LogInformation("{Method} {Path} -> {StatusCode} (Device: {DeviceId})",
        context.Request.Method, context.Request.Path, context.Response.StatusCode, deviceId);
});

app.UseSwagger();
app.UseSwaggerUI();

app.MapFirmware();
app.MapDashboards();
app.MapMetrics();

app.MapGet("/", (ScreenStore store, DashboardService dashboards, TimeProvider time) =>
    Results.Content(
        LandingPage.Build(store.Screens.Values.ToList(), store.StartedAt, time.GetUtcNow(), HealthCheck.Version, dashboards.LayoutIds),
        "text/html; charset=utf-8"));
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "trmnl-byod-dotnet", version = HealthCheck.Version }));

await app.RunAsync().ConfigureAwait(false);
return 0;

/// <summary>The entry point. Public so that tests can start the server with <c>WebApplicationFactory</c>.</summary>
public partial class Program;

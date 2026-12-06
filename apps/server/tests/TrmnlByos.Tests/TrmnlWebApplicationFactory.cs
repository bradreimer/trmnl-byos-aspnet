// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TrmnlByos.Tests;

/// <summary>Starts the server with its own data directory, a 1 KB upload limit, and any extra settings.</summary>
public class TrmnlWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly IReadOnlyDictionary<string, string?> m_settings;

    public TrmnlWebApplicationFactory()
        : this(new Dictionary<string, string?>())
    {
    }

    /// <param name="settings">Extra configuration, such as <c>Dashboard:Demo</c>, keyed with colons.</param>
    public TrmnlWebApplicationFactory(IReadOnlyDictionary<string, string?> settings)
    {
        m_settings = settings;
        DataDirectory = Path.Combine(Path.GetTempPath(), "trmnl-tests", Guid.NewGuid().ToString());
    }

    /// <summary>Where this server saves images and metrics.</summary>
    public string DataDirectory { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Storage:DataDirectory", DataDirectory);
        builder.UseSetting("Uploads:MaxImageBytes", "1024");
        foreach (var (key, value) in m_settings)
        {
            builder.UseSetting(key, value);
        }
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (Directory.Exists(DataDirectory))
        {
            Directory.Delete(DataDirectory, recursive: true);
        }

        GC.SuppressFinalize(this);
    }
}

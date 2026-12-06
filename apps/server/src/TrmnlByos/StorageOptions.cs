// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos;

/// <summary>
/// The data directory: images and metric history live here. In the container it's <c>/data</c>, a
/// volume, so they survive a new image. See ADR-007.
/// </summary>
public sealed class StorageOptions
{
    private StorageOptions(string dataDirectory) => DataDirectory = dataDirectory;

    /// <summary>The directory, which exists.</summary>
    public string DataDirectory { get; }

    /// <summary>
    /// Uses <c>Storage:DataDirectory</c> when it's set, else <c>/data</c> when it exists, else a
    /// <c>trmnl-data</c> folder in the temp directory, and creates it. A directory that can't be
    /// created stops the server.
    /// </summary>
    public static StorageOptions Resolve(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var directory = configuration["Storage:DataDirectory"]
            ?? (Directory.Exists("/data") ? "/data" : Path.Combine(Path.GetTempPath(), "trmnl-data"));
        Directory.CreateDirectory(directory);
        return new StorageOptions(directory);
    }
}

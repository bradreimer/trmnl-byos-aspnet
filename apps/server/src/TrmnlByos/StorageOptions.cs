// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

namespace TrmnlByos;

/// <summary>
/// The data directory: images and metric history live here. In the container it's <c>/data</c>, a
/// volume, so they survive a new image. See ADR-007.
/// </summary>
public sealed class StorageOptions
{
    private StorageOptions(string dataDirectory) => DataDirectory = dataDirectory;

    /// <summary>The directory, which exists and is writable.</summary>
    public string DataDirectory { get; }

    /// <summary>
    /// Uses <c>Storage:DataDirectory</c>, then <c>TEST_DATA_DIR</c>, then <c>/data</c> when it
    /// exists, then a folder in the temp directory. Creates the directory.
    /// </summary>
    public static StorageOptions Resolve(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var fallback = Path.Combine(Path.GetTempPath(), "trmnl-data");
        var chosen = configuration["Storage:DataDirectory"]
            ?? Environment.GetEnvironmentVariable("TEST_DATA_DIR")
            ?? (Directory.Exists("/data") ? "/data" : fallback);
        try
        {
            Directory.CreateDirectory(chosen);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            chosen = fallback;
            Directory.CreateDirectory(chosen);
        }

        return new StorageOptions(chosen);
    }
}

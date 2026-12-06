// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Collections.Concurrent;
using System.Security.Cryptography;
using TrmnlByos.Models;

namespace TrmnlByos.Screens;

/// <summary>
/// The devices the server has seen, kept in memory, and their images, kept on disk under the data
/// directory. Images are named by their SHA-256 hash, so a new image means a new file name and the
/// firmware redraws. Each device keeps its last <see cref="MaxImagesPerDevice"/> images.
/// </summary>
public sealed class ScreenStore
{
    private readonly ConcurrentDictionary<string, List<string>> m_historyByDevice = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, int> m_usageCounts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock m_trackingLock = new();
    private readonly ILogger<ScreenStore> m_logger;
    private readonly TimeProvider m_timeProvider;

    public ScreenStore(StorageOptions storage, IConfiguration configuration, ILogger<ScreenStore> logger, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(configuration);
        DataDirectory = storage.DataDirectory;
        MaxImageBytes = configuration.GetValue<int?>("Uploads:MaxImageBytes") ?? 10 * 1024 * 1024;
        MaxImagesPerDevice = configuration.GetValue<int?>("Uploads:MaxImagesPerDevice") ?? 10;
        m_logger = logger;
        m_timeProvider = timeProvider;
        StartedAt = timeProvider.GetUtcNow();
    }

    /// <summary>Where images are saved.</summary>
    public string DataDirectory { get; }

    /// <summary>The largest upload accepted, in bytes.</summary>
    public int MaxImageBytes { get; }

    /// <summary>How many images each device keeps.</summary>
    public int MaxImagesPerDevice { get; }

    /// <summary>When the server started.</summary>
    public DateTimeOffset StartedAt { get; }

    /// <summary>Every device the server has seen since it started, keyed by lowercase ID.</summary>
    public ConcurrentDictionary<string, ScreenInfo> Screens { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Saves image bytes under a content-hash name, points the device at it, and deletes images
    /// that fell out of the device's retention window.
    /// </summary>
    public async Task<ScreenInfo> StoreImageAsync(string normalizedId, string deviceId, byte[] imageBytes, string extension)
    {
        var hash = Convert.ToHexString(SHA256.HashData(imageBytes)).ToLowerInvariant();
        var newImagePath = $"/screens/{hash}{extension}";
        var newFilePath = Path.Combine(DataDirectory, $"{hash}{extension}");

        if (!File.Exists(newFilePath))
        {
            await File.WriteAllBytesAsync(newFilePath, imageBytes).ConfigureAwait(false);
        }

        var staleImagePaths = new List<string>();
        lock (m_trackingLock)
        {
            var history = m_historyByDevice.GetOrAdd(normalizedId, static _ => []);

            // Re-uploads of the same bytes keep the same file name, so only a change of image counts.
            if (history.Count == 0 || !string.Equals(history[^1], newImagePath, StringComparison.Ordinal))
            {
                history.Add(newImagePath);
                m_usageCounts.AddOrUpdate(newImagePath, 1, static (_, count) => count + 1);
            }

            while (history.Count > MaxImagesPerDevice)
            {
                var removed = history[0];
                history.RemoveAt(0);

                if (!m_usageCounts.TryGetValue(removed, out var usage))
                {
                    m_logger.LogWarning("Image usage count missing for path {ImagePath}", removed);
                    continue;
                }

                if (usage > 1)
                {
                    m_usageCounts[removed] = usage - 1;
                }
                else
                {
                    m_usageCounts.TryRemove(removed, out _);
                    staleImagePaths.Add(removed);
                }
            }
        }

        foreach (var stale in staleImagePaths)
        {
            var staleFile = Path.Combine(DataDirectory, Path.GetFileName(stale));
            try
            {
                File.Delete(staleFile);
            }
            catch (IOException ex)
            {
                m_logger.LogWarning(ex, "Failed to delete stale image file {FilePath}", staleFile);
            }
            catch (UnauthorizedAccessException ex)
            {
                m_logger.LogWarning(ex, "Failed to delete stale image file {FilePath}", staleFile);
            }
        }

        var now = m_timeProvider.GetUtcNow();
        return Screens.AddOrUpdate(
            normalizedId,
            static (key, state) => new ScreenInfo(
                Id: key,
                Name: $"Screen {key}",
                Description: null,
                LastUpdated: state.Now,
                LastScreenFetched: DateTimeOffset.MinValue,
                ImagePath: state.Path,
                DeviceId: state.DeviceId,
                Model: null,
                Firmware: null,
                RefreshRate: null,
                LastSeen: state.Now),
            static (_, existing, state) => existing with { LastUpdated = state.Now, ImagePath = state.Path, LastSeen = state.Now },
            (Now: now, Path: newImagePath, DeviceId: deviceId));
    }
}

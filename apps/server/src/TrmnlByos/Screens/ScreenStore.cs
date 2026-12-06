// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Collections.Concurrent;
using System.Security.Cryptography;
using TrmnlByos.Models;

namespace TrmnlByos.Screens;

/// <summary>
/// The devices the server has seen and the images drawn for them, both in memory. An image is
/// named by the first 16 hex digits of its SHA-256 hash, so a new image means a new file name and
/// the firmware redraws; the same image keeps its name and the firmware shows its cached copy. The
/// name with <c>.png</c> is 20 characters, which fits the firmware's 31-character file names. Each device keeps its last
/// <see cref="ImagesPerDevice"/> images, so the one it was just told to fetch is always there.
/// Nothing is kept on disk: after a restart, the next poll draws a new image.
/// </summary>
public sealed class ScreenStore(TimeProvider timeProvider)
{
    /// <summary>How many drawn images each device keeps.</summary>
    public const int ImagesPerDevice = 2;

    private readonly ConcurrentDictionary<string, ScreenInfo> m_screens = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte[]> m_images = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Queue<string>> m_imagesByDevice = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock m_imagesLock = new();

    /// <summary>When the server started.</summary>
    public DateTimeOffset StartedAt { get; } = timeProvider.GetUtcNow();

    /// <summary>Every device seen since the server started.</summary>
    public IReadOnlyCollection<ScreenInfo> Screens => m_screens.Values.ToList();

    /// <summary>Records a call from a device. A header it didn't send keeps its last value.</summary>
    public ScreenInfo Record(ScreenInfo seen) =>
        m_screens.AddOrUpdate(seen.Id, seen, (_, old) => seen with
        {
            Name = seen.Name ?? old.Name,
            Model = seen.Model ?? old.Model,
            Firmware = seen.Firmware ?? old.Firmware,
            BatteryVoltage = seen.BatteryVoltage ?? old.BatteryVoltage,
            WifiRssi = seen.WifiRssi ?? old.WifiRssi,
            Layout = seen.Layout ?? old.Layout,
            ImagePath = seen.ImagePath ?? old.ImagePath,
        });

    /// <summary>Keeps a PNG drawn for a device, and returns its path, <c>/screens/{hash}.png</c>.</summary>
    public string AddImage(string deviceId, byte[] png)
    {
        ArgumentNullException.ThrowIfNull(png);
        var name = Convert.ToHexStringLower(SHA256.HashData(png))[..16];
        lock (m_imagesLock)
        {
            m_images[name] = png;
            var recent = m_imagesByDevice.TryGetValue(deviceId, out var queue) ? queue : m_imagesByDevice[deviceId] = new();
            if (!recent.Contains(name))
            {
                recent.Enqueue(name);
            }

            while (recent.Count > ImagesPerDevice)
            {
                var old = recent.Dequeue();
                if (!m_imagesByDevice.Values.Any(q => q.Contains(old)))
                {
                    m_images.TryRemove(old, out _);
                }
            }
        }

        return $"/screens/{name}.png";
    }

    /// <summary>The PNG with this hash, or null when no device holds it.</summary>
    public byte[]? FindImage(string name) => m_images.TryGetValue(name, out var png) ? png : null;
}

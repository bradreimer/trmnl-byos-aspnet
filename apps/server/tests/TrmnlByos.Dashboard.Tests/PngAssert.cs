// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Buffers.Binary;

namespace TrmnlByos.Dashboard.Tests;

internal static class PngAssert
{
    /// <summary>Checks the signature and the header: 800 × 480, 1-bit grayscale.</summary>
    public static void IsOneBitPanelImage(byte[] png)
    {
        byte[] signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        CollectionAssert.AreEqual(signature, png[..8]);
        Assert.AreEqual(DashboardRenderer.Width, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)));
        Assert.AreEqual(DashboardRenderer.Height, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));
        Assert.AreEqual(1, png[24], "bit depth");
        Assert.AreEqual(0, png[25], "color type");
    }
}

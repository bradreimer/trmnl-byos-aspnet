// Copyright (c) 2026 Brad Reimer. Licensed under the MIT License.

using System.Buffers.Binary;
using System.IO.Compression;
using TrmnlByos.Dashboard.Drawing;

namespace TrmnlByos.Dashboard.Tests;

[TestClass]
public class MonochromePngTests
{
    [TestMethod]
    public void Encode_BlackAndWhite_PacksOneBitPerPixel()
    {
        // 9 × 1: black, then white, then black..., so the row needs two bytes.
        var rgba = new byte[9 * 4];
        for (var x = 0; x < 9; x++)
        {
            var v = (byte)(x % 2 == 0 ? 0 : 255);
            rgba[x * 4] = rgba[(x * 4) + 1] = rgba[(x * 4) + 2] = v;
            rgba[(x * 4) + 3] = 255;
        }

        var png = MonochromePng.Encode(rgba, 9, 1);

        Assert.AreEqual(9, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)));
        var raw = Inflate(IdatPayload(png));
        CollectionAssert.AreEqual(new byte[] { 0, 0b0101_0101, 0b0000_0000 }, raw, "filter byte, then 1 = white");
    }

    private static byte[] IdatPayload(byte[] png)
    {
        var offset = 8;
        using var payload = new MemoryStream();
        while (offset < png.Length)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset));
            var type = System.Text.Encoding.ASCII.GetString(png, offset + 4, 4);
            if (type == "IDAT")
            {
                payload.Write(png, offset + 8, length);
            }

            offset += 12 + length;
        }

        return payload.ToArray();
    }

    private static byte[] Inflate(byte[] zlib)
    {
        using var input = new ZLibStream(new MemoryStream(zlib), CompressionMode.Decompress);
        using var output = new MemoryStream();
        input.CopyTo(output);
        return output.ToArray();
    }
}

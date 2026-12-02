using System.Buffers.Binary;
using System.IO.Compression;

namespace School.Host.Api.Seeding;

/// <summary>
/// Generates crisp 128x128 illustrated PNG portraits for demo students and staff
/// using pure .NET ZLibStream (no external image libraries or internet required).
/// </summary>
public static class DemoAvatarGenerator
{
    public static void EnsureDemoAvatars(string uploadsRoot)
    {
        var demoDir = Path.Combine(uploadsRoot, "photos", "demo");
        Directory.CreateDirectory(demoDir);

        // 4 distinct kid portraits + 3 distinct staff portraits
        var presets = new (string FileName, (byte R, byte G, byte B) Bg, (byte R, byte G, byte B) Skin, (byte R, byte G, byte B) Hair, (byte R, byte G, byte B) Shirt, bool IsAdult)[]
        {
            ("kid_1.png", (219, 234, 254), (241, 194, 155), (45, 32, 28), (37, 99, 235), false),
            ("kid_2.png", (252, 231, 243), (246, 205, 169), (62, 39, 35), (219, 39, 119), false),
            ("kid_3.png", (220, 252, 231), (224, 172, 130), (30, 27, 24), (22, 163, 74), false),
            ("kid_4.png", (254, 243, 199), (245, 201, 165), (78, 52, 46), (217, 119, 6), false),
            ("staff_1.png", (224, 231, 255), (235, 185, 145), (38, 38, 42), (67, 56, 202), true),
            ("staff_2.png", (209, 250, 229), (220, 168, 128), (50, 42, 38), (15, 118, 110), true),
            ("staff_3.png", (255, 237, 213), (244, 198, 162), (42, 30, 26), (194, 65, 12), true),
        };

        foreach (var p in presets)
        {
            var path = Path.Combine(demoDir, p.FileName);
            if (!File.Exists(path))
            {
                var png = RenderPortraitPng(128, 128, p.Bg, p.Skin, p.Hair, p.Shirt, p.IsAdult);
                File.WriteAllBytes(path, png);
            }
        }
    }

    private static byte[] RenderPortraitPng(
        int width,
        int height,
        (byte R, byte G, byte B) bg,
        (byte R, byte G, byte B) skin,
        (byte R, byte G, byte B) hair,
        (byte R, byte G, byte B) shirt,
        bool isAdult)
    {
        // Raw scanlines: 1 filter byte (0) + width * 4 (RGBA)
        var stride = 1 + width * 4;
        var raw = new byte[height * stride];

        double cx = width / 2.0;
        double headCy = isAdult ? height * 0.41 : height * 0.44;
        double headRx = isAdult ? width * 0.22 : width * 0.24;
        double headRy = isAdult ? height * 0.24 : height * 0.25;

        for (int y = 0; y < height; y++)
        {
            int rowStart = y * stride;
            raw[rowStart] = 0; // Filter None

            for (int x = 0; x < width; x++)
            {
                var (r, g, b) = bg;

                // Subtle soft radial vignette on background
                double dxBg = (x - cx) / (width * 0.5);
                double dyBg = (y - height * 0.5) / (height * 0.5);
                double distBg = Math.Sqrt(dxBg * dxBg + dyBg * dyBg);
                if (distBg < 0.85)
                {
                    r = (byte)Math.Min(255, r + 8);
                    g = (byte)Math.Min(255, g + 8);
                    b = (byte)Math.Min(255, b + 8);
                }

                // Shoulders / Shirt (rounded dome at bottom)
                double shDx = (x - cx) / (width * (isAdult ? 0.38 : 0.34));
                double shDy = (y - height * 1.02) / (height * 0.34);
                if (shDx * shDx + shDy * shDy <= 1.0)
                {
                    (r, g, b) = shirt;
                    // White collar V-notch
                    if (y < height * 0.80 && Math.Abs(x - cx) < width * 0.08)
                    {
                        (r, g, b) = (250, 250, 252);
                    }
                }

                // Neck
                if (Math.Abs(x - cx) <= headRx * 0.34 && y >= headCy + headRy * 0.75 && y <= height * 0.78)
                {
                    r = (byte)Math.Max(0, skin.R - 14);
                    g = (byte)Math.Max(0, skin.G - 14);
                    b = (byte)Math.Max(0, skin.B - 14);
                }

                // Hair back/top cap
                double hDx = (x - cx) / (headRx * 1.08);
                double hDy = (y - (headCy - headRy * 0.16)) / (headRy * 1.04);
                if (hDx * hDx + hDy * hDy <= 1.0 && y <= headCy + headRy * 0.25)
                {
                    (r, g, b) = hair;
                }

                // Face ellipse
                double fDx = (x - cx) / headRx;
                double fDy = (y - headCy) / headRy;
                if (fDx * fDx + fDy * fDy <= 1.0)
                {
                    (r, g, b) = skin;

                    // Hair bangs at top of forehead
                    if (y < headCy - headRy * 0.42)
                    {
                        (r, g, b) = hair;
                    }

                    // Eyes
                    double eyeY = headCy - headRy * 0.05;
                    double eyeOffset = headRx * 0.36;
                    double eyeR = Math.Max(2.2, width * 0.025);
                    if (double.Hypot(x - (cx - eyeOffset), y - eyeY) <= eyeR ||
                        double.Hypot(x - (cx + eyeOffset), y - eyeY) <= eyeR)
                    {
                        (r, g, b) = (35, 30, 30);
                    }

                    // Rosy cheeks
                    double cheekY = headCy + headRy * 0.20;
                    double cheekOffset = headRx * 0.52;
                    if (double.Hypot(x - (cx - cheekOffset), y - cheekY) <= width * 0.04 ||
                        double.Hypot(x - (cx + cheekOffset), y - cheekY) <= width * 0.04)
                    {
                        r = (byte)Math.Min(255, r + 15);
                        g = (byte)Math.Max(0, g - 10);
                        b = (byte)Math.Max(0, b - 10);
                    }

                    // Gentle smile arc
                    double smileDx = (x - cx) / (headRx * 0.36);
                    double smileY = headCy + headRy * 0.36 + (1.0 - smileDx * smileDx) * (headRy * 0.14);
                    if (Math.Abs(smileDx) <= 1.0 && Math.Abs(y - smileY) <= 1.4)
                    {
                        (r, g, b) = (175, 72, 72);
                    }
                }

                int px = rowStart + 1 + x * 4;
                raw[px] = r;
                raw[px + 1] = g;
                raw[px + 2] = b;
                raw[px + 3] = 255;
            }
        }

        using var ms = new MemoryStream();
        // PNG Signature
        ms.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

        // IHDR
        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0, 4), width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4, 4), height);
        ihdr[8] = 8; // bit depth
        ihdr[9] = 6; // RGBA
        WriteChunk(ms, "IHDR", ihdr);

        // IDAT
        using (var compressed = new MemoryStream())
        {
            using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
            {
                zlib.Write(raw, 0, raw.Length);
            }
            WriteChunk(ms, "IDAT", compressed.ToArray());
        }

        // IEND
        WriteChunk(ms, "IEND", []);
        return ms.ToArray();
    }

    private static void WriteChunk(Stream output, string type, byte[] data)
    {
        Span<byte> lenBuf = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(lenBuf, data.Length);
        output.Write(lenBuf);

        var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
        output.Write(typeBytes);
        output.Write(data);

        uint crc = Crc32(typeBytes, data);
        Span<byte> crcBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBuf, crc);
        output.Write(crcBuf);
    }

    private static uint Crc32(byte[] typeBytes, byte[] data)
    {
        uint crc = 0xFFFF_FFFF;
        foreach (var b in typeBytes) crc = UpdateCrc(crc, b);
        foreach (var b in data) crc = UpdateCrc(crc, b);
        return crc ^ 0xFFFF_FFFF;
    }

    private static uint UpdateCrc(uint crc, byte b)
    {
        crc ^= b;
        for (int i = 0; i < 8; i++)
        {
            crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB8_8320 : crc >> 1;
        }
        return crc;
    }
}

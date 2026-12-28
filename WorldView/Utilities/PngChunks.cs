using System;
using System.Buffers.Binary;
using System.Drawing;
using System.IO;
using System.IO.Compression;

namespace MoreTerra.Utilities;

// MoreTerra writes non-interlaced 8-bit RGB terrain and RGBA marker images.
// Only that subset, without profiles, text or animation, is passed to GDI+.
internal static class PngChunks
{
    internal const int MaxImage = 80 * 1024 * 1024;
    internal const int MaxMetadata = 16 * 1024 * 1024;
    internal const int MaxIconSide = 256;
    private static readonly uint[] CrcTable = CreateCrcTable();

    private static uint[] CreateCrcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < table.Length; i++)
        {
            uint value = i;
            for (int bit = 0; bit < 8; bit++)
                value = (value >> 1) ^ ((value & 1) == 0 ? 0 : 0xedb88320u);
            table[i] = value;
        }
        return table;
    }

    private static uint Update(uint crc, ReadOnlySpan<byte> bytes)
    {
        foreach (byte b in bytes)
            crc = CrcTable[(crc ^ b) & 255] ^ (crc >> 8);
        return crc;
    }

    internal static void Write(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> payload)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, payload.Length);
        output.Write(number);
        output.Write(type);
        output.Write(payload);
        BinaryPrimitives.WriteUInt32BigEndian(number, ~Update(Update(uint.MaxValue, type), payload));
        output.Write(number);
    }

    internal static void CheckSize(int width, int height)
    {
        if (width is < 1 or > 16384 || height is < 1 or > 16384 || (long)width * height > 24_000_000)
            throw new InvalidDataException("Unsupported MoreTerra Enhanced PNG dimensions.");
    }

    internal static (Size size, byte[] terrain, byte[] metadata) Read(ReadOnlySpan<byte> bytes,
        bool outer = false, bool icon = false)
    {
        if (!bytes.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            throw new InvalidDataException("Not a PNG image.");
        bytes = bytes[8..];
        Size size = default;
        byte[] terrain = null, metadata = null;
        using var compressed = new ImageData();
        int chunks = 0;
        bool afterData = false;
        while (bytes.Length >= 12 && ++chunks <= 32768)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(bytes);
            if (length < 0 || length > MaxImage || length > bytes.Length - 12)
                throw new InvalidDataException("Invalid PNG chunk length.");
            var type = bytes.Slice(4, 4);
            var payload = bytes.Slice(8, length);
            uint stored = BinaryPrimitives.ReadUInt32BigEndian(bytes[(8 + length)..]);
            if (stored != ~Update(uint.MaxValue, bytes.Slice(4, length + 4)))
                throw new InvalidDataException("Damaged PNG: chunk checksum mismatch.");
            bytes = bytes[(12 + length)..];
            if (chunks == 1)
            {
                if (!type.SequenceEqual("IHDR"u8) || length != 13 ||
                    !payload[8..].SequenceEqual(icon ? "\x08\x06\0\0\0"u8 : "\x08\x02\0\0\0"u8))
                    throw new InvalidDataException("Not a supported MoreTerra Enhanced PNG.");
                size = new Size(BinaryPrimitives.ReadInt32BigEndian(payload), BinaryPrimitives.ReadInt32BigEndian(payload[4..]));
                // Allow only the extra public rows. Load checks the exact size for the file version.
                int credit = outer ? PngCredits.Height(size.Width) : 0;
                CheckSize(size.Width, size.Height > credit ? size.Height - credit : size.Height);
                if (icon && (size.Width > MaxIconSide || size.Height > MaxIconSide))
                    throw new InvalidDataException("Marker image is too large.");
                continue;
            }
            if (type.SequenceEqual("IDAT"u8))
            {
                if (afterData || compressed.Length + length > MaxImage)
                    throw new InvalidDataException("Invalid PNG image data.");
                compressed.Write(payload);
                continue;
            }
            afterData = compressed.Length != 0;
            if (type.SequenceEqual("IEND"u8) && length == 0 && bytes.IsEmpty && afterData)
            {
                if (outer && (terrain == null || metadata == null))
                    throw new InvalidDataException("No MoreTerra Enhanced PNG data found. This may be an ordinary PNG or its layers were stripped.");
                ValidateScanlines(compressed, size, icon ? 4 : 3);
                return (size, terrain, metadata);
            }
            if (outer && type.SequenceEqual("mtTR"u8) && terrain == null && afterData)
                terrain = payload.ToArray();
            else if (outer && type.SequenceEqual("mtMP"u8) && metadata == null && afterData && length is > 0 and <= MaxMetadata)
                metadata = payload.ToArray();
            else if (!afterData && ((type.SequenceEqual("sRGB"u8) && length == 1 && payload[0] <= 3) ||
                (type.SequenceEqual("gAMA"u8) && length == 4 && BinaryPrimitives.ReadUInt32BigEndian(payload) == 45455) ||
                (type.SequenceEqual("pHYs"u8) && length == 9 && payload[8] == 1 &&
                    BinaryPrimitives.ReadUInt32BigEndian(payload) is >= 1000 and <= 100000 &&
                    BinaryPrimitives.ReadUInt32BigEndian(payload[4..]) is >= 1000 and <= 100000)))
                continue;
            else
                throw new InvalidDataException("Invalid or unsupported MoreTerra Enhanced PNG chunk.");
        }
        throw new InvalidDataException("Incomplete PNG image.");
    }

    // ZLibStream can report end of input even when the checksum trailer is missing.
    // A complete zlib stream finishes without needing a read past the final byte.
    private sealed class ImageData : MemoryStream
    {
        public override int Read(byte[] buffer, int offset, int count) =>
            Position < Length ? base.Read(buffer, offset, count) : throw new InvalidDataException("Truncated PNG image data.");
    }

    private static void ValidateScanlines(MemoryStream compressed, Size size, int channels)
    {
        compressed.Position = 0;
        using var input = new ZLibStream(compressed, CompressionMode.Decompress);
        byte[] row = new byte[1 + size.Width * channels];
        for (int y = 0; y < size.Height; y++)
        {
            if (input.ReadAtLeast(row, row.Length, throwOnEndOfStream: false) != row.Length)
                throw new InvalidDataException("Incomplete PNG row.");
            if (row[0] > 4)
                throw new InvalidDataException("Invalid PNG row filter.");
        }
        if (input.ReadByte() != -1 || compressed.Position != compressed.Length)
            throw new InvalidDataException("Extra PNG image data.");
    }
}

using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using static KingdomZombies.Core.Content.PackFields;
using static KingdomZombies.Core.ContentPack;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Checks the PNG images and the icon of the pack: the signature, chunk order and CRCs, the declared
/// extent of each named image, and the decoded pixel rows with their digest.
/// </summary>
internal static class PngCheck
{
    internal static void CompletedIcon(byte[] bytes)
    {
        if (bytes.Length != 13342 || BinaryPrimitives.ReadUInt16LittleEndian(source: bytes.AsSpan(
                start: 0, length: 2)) != 0 || BinaryPrimitives.ReadUInt16LittleEndian(source: bytes.AsSpan(
                        start: 2, length: 2)) != 1 || BinaryPrimitives.ReadUInt16LittleEndian(source: bytes.AsSpan(
                                start: 4, length: 2)) != 7)
        {
            throw new FormatException(message: "exact ICO extent/type/seven-frame directory required");
        }

        int[] sizes = [16, 24, 32, 48, 64, 128, 256];
        long end = 118;
        for (int index = 0; index < sizes.Length; index++)
        {
            int position = 6 + index * 16, expected = sizes[index];
            int width = bytes[position] == 0 ? 256 : bytes[position];
            int height = bytes[position + 1] == 0 ? 256 : bytes[position + 1];
            uint count = BinaryPrimitives.ReadUInt32LittleEndian(source: bytes.AsSpan(
                    start: position + 8, length: 4));
            uint offset = BinaryPrimitives.ReadUInt32LittleEndian(source: bytes.AsSpan(
                    start: position + 12, length: 4));
            if (width != expected || height != expected || bytes[position + 2] != 0 || bytes[position + 3] != 0
                    || BinaryPrimitives.ReadUInt16LittleEndian(source: bytes.AsSpan(
                            start: position + 4, length: 2)) != 1
                    || BinaryPrimitives.ReadUInt16LittleEndian(source: bytes.AsSpan(
                            start: position + 6, length: 2)) != 32
                    || count < 33 || offset != end || (long)offset + count > bytes.Length)
            {
                throw new FormatException(message: "ICO frame identity/offset/length/overlap bound");
            }

            CompletedIconPng(bytes: bytes.AsSpan(start: (int)offset, length: (int)count), expected: expected);
            CompletedPng(bytes: bytes.AsSpan(start: (int)offset, length: (int)count).ToArray(),
                    width: expected, height: expected);
            end = (long)offset + count;
        }

        if (end != bytes.Length || !StringComparer.Ordinal.Equals(x: Digest(bytes: bytes),
                y: "5ca0170350b621993b7ed6c8d2e501360e677371b3f04df798092e2003b01c21"))
        {
            throw new FormatException(message: "exact retained ICO hash/extent required");
        }
    }

    internal static (int Width, int Height) CompletedPngSize(string path)
    {
        return path switch
        {
            "assets/buildings/defenses.png" or "assets/buildings/main-tiers.png" => (1024, 512),
            "assets/characters/bodies-a.png" => (768, 520),
            "assets/characters/bodies-b.png" => (768, 480),
            "assets/characters/bodies-c.png" => (768, 320),
            "assets/characters/identity-wildlife.png" => (512, 108),
            "assets/characters/structural-guard.png" or "assets/ui/identity-symbols.png" => (256, 64),
            "assets/characters/work-special.png" => (128, 64),
            "assets/common/bow.png" => (16, 18),
            "assets/common/donor-kit.png" => (2048, 2763),
            "assets/common/scale-pilot.png" => (512, 128),
            "assets/effects/effects.png" => (2048, 2048),
            "assets/equipment/items-01-10.png" or "assets/equipment/items-11-24.png" => (512, 256),
            "assets/ui/kingdom-zombies-icon.png" => (256, 256),
            "assets/world/environment.png" => (2048, 1024),
            _ => throw new FormatException(message: "unknown completed PNG identity"),
        };
    }

    internal static string CompletedPng(byte[] bytes, int width, int height)
    {
        if (bytes.Length < 45 || !bytes.AsSpan(start: 0, length: 8).SequenceEqual(
                other: new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
        {
            throw new FormatException(message: "actual PNG signature/extent required");
        }

        using var compressed = new MemoryStream();
        int position = 8, chunks = 0;
        bool ended = false;
        while (position + 12 <= bytes.Length)
        {
            uint length = BinaryPrimitives.ReadUInt32BigEndian(source: bytes.AsSpan(start: position, length: 4));
            if (length > MaxResourceBytes || (long)position + 12 + length > bytes.Length)
            {
                throw new FormatException(message: "PNG chunk extent bound");
            }

            string kind = Encoding.ASCII.GetString(bytes: bytes, index: position + 4, count: 4);
            ReadOnlySpan<byte> payload = bytes.AsSpan(start: position + 8, length: (int)length);
            if (CompletedCrc(bytes: bytes.AsSpan(start: position + 4, length: (int)length + 4))
                    != BinaryPrimitives.ReadUInt32BigEndian(source: bytes.AsSpan(
                            start: position + 8 + (int)length, length: 4)))
            {
                throw new FormatException(message: "PNG chunk CRC mismatch");
            }

            CompletedPngChunk(kind: kind, payload: payload, chunks: chunks, width: width, height: height,
                    compressed: compressed);
            position += 12 + (int)length;
            chunks++;
            if (kind is "IEND")
            {
                ended = length == 0 && position == bytes.Length;
                break;
            }
        }

        if (!ended || compressed.Length < 6)
        {
            throw new FormatException(message: "PNG complete data/IEND required");
        }

        return CompletedPngPixels(compressed: compressed, width: width, height: height);
    }

    private static void CompletedIconPng(ReadOnlySpan<byte> bytes, int expected)
    {
        if (bytes.Length < 45 || !bytes[..8].SequenceEqual(other:
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
                || BinaryPrimitives.ReadUInt32BigEndian(source: bytes.Slice(start: 8, length: 4)) != 13
                || Encoding.ASCII.GetString(bytes: bytes.Slice(start: 12, length: 4)) is not "IHDR"
                || BinaryPrimitives.ReadUInt32BigEndian(source: bytes.Slice(start: 16, length: 4)) != expected
                || BinaryPrimitives.ReadUInt32BigEndian(source: bytes.Slice(start: 20, length: 4)) != expected
                || bytes[24] != 8 || bytes[25] != 6 || bytes[26] != 0 || bytes[27] != 0 || bytes[28] != 0)
        {
            throw new FormatException(message: "ICO PNG dimensions/format inconsistent with directory");
        }

        int position = 8;
        bool data = false, ended = false;
        while (position + 12 <= bytes.Length)
        {
            uint length = BinaryPrimitives.ReadUInt32BigEndian(source: bytes.Slice(start: position, length: 4));
            if (length > int.MaxValue || (long)position + 12 + length > bytes.Length)
            {
                throw new FormatException(message: "ICO PNG chunk extent bound");
            }

            string kind = Encoding.ASCII.GetString(bytes: bytes.Slice(start: position + 4, length: 4));
            uint crc = CompletedCrc(bytes: bytes.Slice(start: position + 4, length: (int)length + 4));
            if (crc != BinaryPrimitives.ReadUInt32BigEndian(source: bytes.Slice(
                    start: position + 8 + (int)length, length: 4)))
            {
                throw new FormatException(message: "ICO PNG chunk CRC mismatch");
            }

            data |= kind is "IDAT" && length > 0;
            position += 12 + (int)length;
            if (kind is "IEND")
            {
                ended = length == 0 && position == bytes.Length;
                break;
            }
        }

        if (!data || !ended)
        {
            throw new FormatException(message: "ICO PNG data/IEND extent required");
        }
    }

    private static uint CompletedCrc(ReadOnlySpan<byte> bytes)
    {
        uint crc = uint.MaxValue;
        foreach (byte value in bytes)
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? 0xedb88320U ^ (crc >> 1) : crc >> 1;
            }
        }

        return crc ^ uint.MaxValue;
    }

    private static void CompletedPngChunk(string kind, ReadOnlySpan<byte> payload, int chunks,
            int width, int height, MemoryStream compressed)
    {
        if (chunks == 0)
        {
            if (kind is not "IHDR" || payload.Length != 13
                    || BinaryPrimitives.ReadUInt32BigEndian(source: payload[..4]) != width
                    || BinaryPrimitives.ReadUInt32BigEndian(source: payload.Slice(start: 4, length: 4)) != height
                    || payload[8] != 8 || payload[9] != 6 || payload[10] != 0 || payload[11] != 0 || payload[12] != 0)
            {
                throw new FormatException(message: "exact current RGBA8 PNG dimensions/header required");
            }
        }
        else if (kind is "IDAT" && payload.Length > 0)
        {
            if (compressed.Length + payload.Length > MaxResourceBytes)
            {
                throw new FormatException(message: "PNG encoded stream bound");
            }

            compressed.Write(buffer: payload);
        }
        else if (kind is not "IEND")
        {
            throw new FormatException(message: "unexpected current PNG chunk/order");
        }
    }

    private static string CompletedPngPixels(MemoryStream compressed, int width, int height)
    {
        compressed.Position = 0;
        try
        {
            using var decoder = new ZLibStream(stream: compressed, mode: CompressionMode.Decompress,
                    leaveOpen: true);
            using var pixels = IncrementalHash.CreateHash(hashAlgorithm: HashAlgorithmName.SHA256);
            byte[] row = new byte[width * 4 + 1], previous = new byte[width * 4];
            uint first = 1, second = 0;
            for (int index = 0; index < height; index++)
            {
                decoder.ReadExactly(buffer: row);
                foreach (byte value in row)
                {
                    first = (first + value) % 65521;
                    second = (second + first) % 65521;
                }

                CompletedPngRow(row: row, previous: previous);
                row.AsSpan(start: 1).CopyTo(destination: previous);
                pixels.AppendData(data: previous);
            }

            byte[] encoded = compressed.GetBuffer();
            uint expected = BinaryPrimitives.ReadUInt32BigEndian(source: encoded.AsSpan(
                    start: (int)compressed.Length - 4, length: 4));
            if (decoder.ReadByte() != -1 || expected != (second << 16 | first))
            {
                throw new FormatException(message: "PNG decoded extent/Adler mismatch");
            }

            return Convert.ToHexStringLower(inArray: pixels.GetHashAndReset());
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            throw new FormatException(message: "PNG compressed pixel stream invalid", innerException: error);
        }
    }

    private static void CompletedPngRow(byte[] row, byte[] previous)
    {
        int filter = row[0];
        if (filter > 4)
        {
            throw new FormatException(message: "PNG row filter outside supported RGBA8 contract");
        }

        for (int index = 1; index < row.Length; index++)
        {
            int left = index > 4 ? row[index - 4] : 0, above = previous[index - 1];
            int corner = index > 4 ? previous[index - 5] : 0;
            int delta = filter switch
            {
                1 => left,
                2 => above,
                3 => (left + above) / 2,
                4 => CompletedPaeth(left: left, above: above, corner: corner),
                _ => 0,
            };
            row[index] = (byte)((row[index] + delta) & 255);
        }
    }

    private static int CompletedPaeth(int left, int above, int corner)
    {
        int prediction = left + above - corner;
        int a = Math.Abs(value: prediction - left), b = Math.Abs(value: prediction - above);
        int c = Math.Abs(value: prediction - corner);
        return a <= b && a <= c ? left : b <= c ? above : corner;
    }
}

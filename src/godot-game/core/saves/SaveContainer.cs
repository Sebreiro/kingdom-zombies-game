using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Core.Saves;

/// <summary>
/// Writes and reads the one byte form of a save: a mark, the length of the header, the header, its check sum, and the
/// packed run. The mark, the length, the check sum and the meaning of the two version numbers never change, so every
/// later release can say what a file is.
/// </summary>
public static class SaveContainer
{
    /// <summary>The largest size of a file in bytes.</summary>
    public const int MaximumFileBytes = 33_554_432;

    /// <summary>The largest size of the unpacked run in bytes.</summary>
    public const int MaximumBodyBytes = 67_108_864;

    /// <summary>Writes a run and its facts as the bytes of one file.</summary>
    public static byte[] Write(SaveHeader header, SavedRun run)
    {
        ArgumentNullException.ThrowIfNull(argument: header);
        ArgumentNullException.ThrowIfNull(argument: run);
        byte[] body = run.ToBody();
        byte[] packed = Pack(body: body);
        byte[] text = SaveHeaderText.Write(header: header with
        {
            Format = Format,
            Compatibility = Compatibility,
            BodyLength = packed.Length,
            BodyLimit = body.Length,
            BodySha256 = Convert.ToHexStringLower(inArray: SHA256.HashData(source: packed)),
        });
        byte[] length = new byte[LengthBytes];
        BinaryPrimitives.WriteInt32LittleEndian(destination: length, value: text.Length);
        return [.. Mark, .. length, .. text, .. SHA256.HashData(source: text), .. packed];
    }

    /// <summary>Checks a whole file without opening the run. It gives the facts and what is wrong.</summary>
    public static (SaveHeader? header, SaveReason reason) Check(ReadOnlyMemory<byte> file)
    {
        ReadOnlySpan<byte> bytes = file.Span;
        if (bytes.Length < StartBytes || !bytes.StartsWith(value: Mark))
        {
            return (null, SaveReason.Changed);
        }

        int length = BinaryPrimitives.ReadInt32LittleEndian(source: bytes[Mark.Length..]);
        ReadOnlySpan<byte> text = bytes.Slice(start: StartBytes, length: length);
        ReadOnlySpan<byte> packed = bytes[(StartBytes + length + SHA256.HashSizeInBytes)..];
        if (!SHA256.HashData(source: text).AsSpan().SequenceEqual(other: bytes.Slice(start: StartBytes + length,
                length: SHA256.HashSizeInBytes)))
        {
            return (null, SaveReason.Changed);
        }

        SaveHeader header = SaveHeaderText.Read(json: file.Slice(start: StartBytes, length: length));
        return (header, StringComparer.Ordinal.Equals(x: header.BodySha256, y: Convert.ToHexStringLower(
                inArray: SHA256.HashData(source: packed))) ? SaveReason.None : SaveReason.Changed);
    }

    /// <summary>
    /// Reads the run of a file with every check of a load. A file that is wrong is refused with a
    /// <see cref="SaveException"/>.
    /// </summary>
    public static SavedRun Read(ReadOnlyMemory<byte> file, SaveConversions? conversions = null)
    {
        (SaveHeader? header, SaveReason reason) = Check(file: file);
        if (header is null || reason is not SaveReason.None)
        {
            throw new SaveException(message: "SAVE_FILE") { Reason = reason };
        }

        var run = SavedRun.FromBody(json: Unpack(packed: file[^header.BodyLength..]));
        _ = RunSnapshotCodec.Decode(data: RunSnapshotCodec.Encode(document: run.Run),
                definitions: run.Documents.Definitions);
        return run;
    }

    /// <summary>The number of the present form of the file.</summary>
    internal const int Format = 1;

    /// <summary>The number that stays until a release may refuse older saves.</summary>
    internal const int Compatibility = 1;

    private const int LengthBytes = 4;
    private const int StartBytes = 12;

    private static ReadOnlySpan<byte> Mark => "KZSAVE01"u8;

    private static byte[] Pack(byte[] body)
    {
        using var packed = new MemoryStream();
        using (var stream = new GZipStream(stream: packed, compressionLevel: CompressionLevel.Optimal))
        {
            stream.Write(buffer: body);
        }

        return packed.ToArray();
    }

    private static byte[] Unpack(ReadOnlyMemory<byte> packed)
    {
        using var source = new MemoryStream(buffer: packed.ToArray());
        using var stream = new GZipStream(stream: source, mode: CompressionMode.Decompress);
        using var body = new MemoryStream();
        stream.CopyTo(destination: body);
        return body.ToArray();
    }
}

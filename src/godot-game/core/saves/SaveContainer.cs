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
    /// <summary>
    /// The largest size of a file in bytes. A later release may have a higher limit, never a lower one. So a larger
    /// file whose header is whole is from another release and not damaged.
    /// </summary>
    public const int MaximumFileBytes = 33_554_432;

    /// <summary>The largest size of the unpacked run in bytes.</summary>
    public const int MaximumBodyBytes = 67_108_864;

    /// <summary>
    /// Writes a run and its facts as the bytes of one file. Facts outside their limits and a run that is too large are
    /// refused with a <see cref="SaveException"/>.
    /// </summary>
    public static byte[] Write(SaveHeader header, SavedRun run)
    {
        ArgumentNullException.ThrowIfNull(argument: header);
        ArgumentNullException.ThrowIfNull(argument: run);
        byte[] body = run.ToBody();
        byte[] packed = body.Length <= MaximumBodyBytes ? Pack(body: body)
                : throw Refusal(problem: BodySize, reason: SaveReason.Write);
        SaveHeader whole = header with
        {
            Format = Format,
            Compatibility = Compatibility,
            BodyLength = packed.Length,
            BodyLimit = body.Length,
            BodySha256 = Digits(bytes: packed),
        };
        if (SaveHeaderText.Problem(header: whole) is { } problem)
        {
            throw Refusal(problem: problem, reason: SaveReason.Write);
        }

        byte[] text = SaveHeaderText.Write(header: whole);
        if (packed.Length > MaximumFileBytes - StartBytes - text.Length - SHA256.HashSizeInBytes)
        {
            throw Refusal(problem: FileSize, reason: SaveReason.Write);
        }

        byte[] length = new byte[StartBytes - Mark.Length];
        BinaryPrimitives.WriteInt32LittleEndian(destination: length, value: text.Length);
        return [.. Mark, .. length, .. text, .. SHA256.HashData(source: text), .. packed];
    }

    /// <summary>
    /// Checks a whole file without opening the run. It gives the facts, as far as the file shows them, and what is
    /// wrong. An older format is good when <paramref name="conversions"/>, or without them
    /// <see cref="SaveConversions.Shipped"/>, has every step from it to the present one. It never throws.
    /// </summary>
    public static (SaveHeader? header, SaveReason reason) Check(ReadOnlyMemory<byte> file,
            SaveConversions? conversions = null)
    {
        (SaveHeader? header, SaveReason reason, _) = Inspect(file: file,
                conversions: conversions ?? SaveConversions.Shipped);
        return (header, reason);
    }

    /// <summary>
    /// Reads the run of a file with every check of a load. The content of an older format goes through the steps of
    /// <paramref name="conversions"/> first and is then checked like any other; the file itself stays as it is. A file
    /// that is wrong is refused with a <see cref="SaveException"/>. When a reader of the content refused it, its
    /// exception is the inner one.
    /// </summary>
    public static SavedRun Read(ReadOnlyMemory<byte> file, SaveConversions? conversions = null)
    {
        SaveConversions steps = conversions ?? SaveConversions.Shipped;
        (SaveHeader? header, SaveReason reason, string problem) = Inspect(file: file, conversions: steps);
        if (header is null || reason is not SaveReason.None)
        {
            throw Refusal(problem: problem, reason: reason);
        }

        try
        {
            using var body = new MemoryStream();
            Unpack(packed: file[^header.BodyLength..], limit: header.BodyLimit, body: body);
            var run = SavedRun.FromBody(json: header.Format == Format
                    ? body.GetBuffer().AsMemory(start: 0, length: header.BodyLimit)
                    : Converted(conversions: steps, format: header.Format, body: body.ToArray()));
            _ = RunSnapshotCodec.Decode(data: RunSnapshotCodec.Encode(document: run.Run),
                    definitions: run.Documents.Definitions);
            return run;
        }
        catch (Exception error) when (error is InvalidDataException || SavedRun.IsRefusal(error: error))
        {
            throw new SaveException(message: error.Message, innerException: error)
            {
                Reason = IsUnknownContent(problem: error.Message) ? SaveReason.UnknownContent : SaveReason.Changed,
            };
        }
    }

    /// <summary>The number of the present form of the file.</summary>
    internal const int Format = 1;

    /// <summary>The number that stays until a release may refuse older saves.</summary>
    internal const int Compatibility = 1;

    /// <summary>What is wrong with a file that is larger than this release allows.</summary>
    internal const string FileSize = "SAVE_FILE_SIZE";

    /// <summary>
    /// Unpacks the content of a file into a stream. It must have exactly this many bytes, and it is read in small
    /// steps, so a content that is larger stops one byte behind the limit.
    /// </summary>
    internal static void Unpack(ReadOnlyMemory<byte> packed, int limit, Stream body)
    {
        using var source = new MemoryStream(buffer: packed.ToArray());
        using var stream = new GZipStream(stream: source, mode: CompressionMode.Decompress);
        byte[] step = new byte[StepBytes];
        int left = limit;
        while (left >= 0 && stream.Read(buffer: step, offset: 0, count: Math.Min(val1: StepBytes, val2: left + 1))
                is > 0 and int count)
        {
            body.Write(buffer: step, offset: 0, count: count);
            left -= count;
        }

        if (left != 0)
        {
            throw Refusal(problem: BodySize, reason: SaveReason.Changed);
        }
    }

    private const int StartBytes = 12;
    private const int StepBytes = 65_536;
    private const string HeaderLength = "SAVE_HEADER_LENGTH";
    private const string HeaderCut = "SAVE_HEADER_CUT";
    private const string BodySize = "SAVE_BODY_SIZE";

    private static ReadOnlySpan<byte> Mark => "KZSAVE01"u8;

    /// <summary>
    /// Checks the parts of a file in their order and stops at the first one that is wrong. A length in the file is
    /// compared with the size of the file before anything is read there.
    /// </summary>
    private static (SaveHeader? header, SaveReason reason, string problem) Inspect(ReadOnlyMemory<byte> file,
            SaveConversions conversions)
    {
        if (Start(bytes: file.Span) is { } start)
        {
            return (null, start.reason, start.problem);
        }

        int length = BinaryPrimitives.ReadInt32LittleEndian(source: file.Span[Mark.Length..]);
        ReadOnlyMemory<byte> text = file.Slice(start: StartBytes, length: length);
        ReadOnlySpan<byte> rest = file.Span[(StartBytes + length)..];
        if (rest.Length < SHA256.HashSizeInBytes)
        {
            return (null, SaveReason.Cut, HeaderCut);
        }

        if (!rest[..SHA256.HashSizeInBytes].SequenceEqual(other: SHA256.HashData(source: text.Span)))
        {
            return (null, SaveReason.Changed, file.Length > MaximumFileBytes ? FileSize
                    : length > SaveHeaderText.MaximumBytes ? HeaderLength : "SAVE_HEADER_CHECK");
        }

        (SaveHeader? header, SaveReason reason, string problem) = SaveHeaderText.Read(json: text,
                conversions: conversions, room: MaximumFileBytes - StartBytes - SHA256.HashSizeInBytes - length);
        if (header is null || reason is not SaveReason.None)
        {
            return (header, reason, problem);
        }

        ReadOnlySpan<byte> packed = rest[SHA256.HashSizeInBytes..];
        if (packed.Length != header.BodyLength)
        {
            return packed.Length < header.BodyLength ? (header, SaveReason.Cut, "SAVE_BODY_CUT")
                    : (header, SaveReason.Changed, "SAVE_BODY_LONG");
        }

        return StringComparer.Ordinal.Equals(x: header.BodySha256, y: Digits(bytes: packed))
                ? (header, SaveReason.None, "") : (header, SaveReason.Changed, "SAVE_BODY_CHECK");
    }

    /// <summary>Checks the part before the header, or gives null when the whole header text is there.</summary>
    private static (SaveReason reason, string problem)? Start(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < StartBytes)
        {
            return bytes.IsEmpty ? (SaveReason.Empty, "SAVE_FILE_EMPTY") : (SaveReason.Cut, "SAVE_FILE_SHORT");
        }

        if (!bytes.StartsWith(value: Mark))
        {
            return (SaveReason.Changed, "SAVE_FILE_MARK");
        }

        uint length = BinaryPrimitives.ReadUInt32LittleEndian(source: bytes[Mark.Length..]);
        if (length is 0 || (length > SaveHeaderText.MaximumBytes
                && length > (long)bytes.Length - StartBytes - SHA256.HashSizeInBytes))
        {
            return (SaveReason.Changed, bytes.Length > MaximumFileBytes ? FileSize : HeaderLength);
        }

        return length > bytes.Length - StartBytes ? (SaveReason.Cut, HeaderCut) : null;
    }

    /// <summary>Gives the content of an older format in the present form. The limit of its size holds here too.
    /// </summary>
    private static byte[] Converted(SaveConversions conversions, int format, byte[] body)
    {
        byte[] present = conversions.Convert(format: format, body: body);
        return present.Length <= MaximumBodyBytes ? present
                : throw Refusal(problem: BodySize, reason: SaveReason.Changed);
    }

    private static SaveException Refusal(string problem, SaveReason reason)
    {
        return new SaveException(message: problem) { Reason = reason };
    }

    /// <summary>Says whether the run names an item, a building site or a clearing that its files lack.</summary>
    private static bool IsUnknownContent(string problem)
    {
        return problem.StartsWith(value: "RUN_SNAPSHOT_DEFINITION ", comparisonType: StringComparison.Ordinal)
                || problem is "RUN_SNAPSHOT_CAMP_STRUCTURE_SITE" or "RUN_SNAPSHOT_CAMP_CLEARING_UNKNOWN";
    }

    private static string Digits(ReadOnlySpan<byte> bytes)
    {
        return Convert.ToHexStringLower(inArray: SHA256.HashData(source: bytes));
    }

    private static byte[] Pack(byte[] body)
    {
        using var packed = new MemoryStream();
        using (var stream = new GZipStream(stream: packed, compressionLevel: CompressionLevel.Optimal))
        {
            stream.Write(buffer: body);
        }

        return packed.ToArray();
    }
}

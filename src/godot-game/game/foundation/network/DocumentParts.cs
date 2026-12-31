using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Network;

/// <summary>
/// The rule files of a host on their way to a guest. The host packs each file with gzip and cuts it into small parts,
/// and an object of this class puts them together again on the guest. The session file is not one of them, because the
/// time limits of a player come from its own computer.
/// </summary>
internal sealed class DocumentParts
{
    /// <summary>The most packed bytes in one part. As text they fit into one message.</summary>
    internal const int MaximumPartBytes = 16000;

    /// <summary>The most parts of one file.</summary>
    internal const int MaximumParts = 5;

    /// <summary>
    /// Gets how many bytes were unpacked for the largest file so far. It never passes the limit of a file by more than
    /// one.
    /// </summary>
    internal int MostUnpacked { get; private set; }

    /// <summary>Gets the message bodies for all rule files, in the order in which a guest must get them.</summary>
    internal static ImmutableArray<JsonElement> Of(RunDocuments documents)
    {
        ImmutableArray<JsonElement>.Builder bodies = ImmutableArray.CreateBuilder<JsonElement>();
        foreach (string path in RunDocuments.RulePaths)
        {
            byte[] packed = Pack(bytes: documents.Bytes(path: path, limit: RunDocuments.MaximumDocumentBytes)
                    ?? throw new InvalidDataException(message: "DOCUMENT_MISSING " + path));
            int count = (packed.Length + MaximumPartBytes - 1) / MaximumPartBytes;
            if (count > MaximumParts)
            {
                throw new InvalidDataException(message: "DOCUMENT_SIZE " + path);
            }

            for (int index = 0; index < count; index++)
            {
                int start = index * MaximumPartBytes;
                int length = Math.Min(val1: MaximumPartBytes, val2: packed.Length - start);
                bodies.Add(item: JsonSerializer.SerializeToElement(value: new
                {
                    File = path,
                    Index = index,
                    Count = count,
                    Data = Convert.ToBase64String(inArray: packed, offset: start, length: length),
                }));
            }
        }

        return bodies.ToImmutable();
    }


    /// <summary>
    /// Takes the next part. With the last one it gives all files, before that null. The first part of the first file
    /// starts over, whatever came before it. Our host sends the files only once for each visit. Every other part must
    /// be the next one; anything else is refused with an <see cref="InvalidDataException"/>.
    /// </summary>
    internal ImmutableDictionary<string, byte[]>? Offer(FoundationRunFrame frame)
    {
        (string file, int index, int count, byte[] data) = Read(frame: frame);
        if (index == 0 && StringComparer.Ordinal.Equals(x: file, y: RunDocuments.RulePaths[index: 0]))
        {
            _files.Clear();
            _packed.Clear();
            _parts = 0;
        }

        if (_files.Count >= RunDocuments.RulePaths.Length
                || !StringComparer.Ordinal.Equals(x: file, y: RunDocuments.RulePaths[index: _files.Count])
                || index != _parts || (index > 0 && count != _count))
        {
            throw new InvalidDataException(message: "DOCUMENT_ORDER");
        }

        _count = count;
        _packed.AddRange(collection: data);
        if (++_parts < count)
        {
            return null;
        }

        _files.Add(key: file, value: Unpack());
        _packed.Clear();
        _parts = 0;
        return _files.Count == RunDocuments.RulePaths.Length
                ? _files.ToImmutableDictionary(keyComparer: StringComparer.Ordinal) : null;
    }

    private readonly Dictionary<string, byte[]> _files = new(comparer: StringComparer.Ordinal);
    private readonly List<byte> _packed = [];
    private int _parts;
    private int _count;

    private static byte[] Pack(byte[] bytes)
    {
        using var target = new MemoryStream();
        using (var gzip = new GZipStream(stream: target, compressionLevel: CompressionLevel.SmallestSize))
        {
            gzip.Write(buffer: bytes, offset: 0, count: bytes.Length);
        }

        return target.ToArray();
    }

    /// <summary>Checks one part by itself: nothing but its four fields, a known file and the sizes.</summary>
    private static (string file, int index, int count, byte[] data) Read(FoundationRunFrame frame)
    {
        if (frame.Body is not { } body || frame.Epoch != 0 || !frame.Rows.IsEmpty
                || !ProtocolFrame.NoViewScope(frame: frame) || !ProtocolFrame.NoActionFields(frame: frame))
        {
            throw new InvalidDataException(message: "DOCUMENT_FRAME");
        }

        FoundationProtocol.Shape(value: body, names: ["File", "Index", "Count", "Data"]);
        JsonElement text = body.GetProperty(propertyName: "Data");
        if (!body.GetProperty(propertyName: "Index").TryGetInt32(value: out int index)
                || !body.GetProperty(propertyName: "Count").TryGetInt32(value: out int count)
                || count is < 1 or > MaximumParts || index < 0 || index >= count
                || text.ValueKind is not JsonValueKind.String
                || !text.TryGetBytesFromBase64(value: out byte[]? data)
                || data.Length is < 1 or > MaximumPartBytes)
        {
            throw new InvalidDataException(message: "DOCUMENT_PART");
        }

        return (file: FoundationProtocol.Text(value: body, name: "File"), index, count, data);
    }

    /// <summary>Unpacks the present file and stops one byte behind the limit, however much would follow.</summary>
    private byte[] Unpack()
    {
        byte[] bytes = new byte[RunDocuments.MaximumDocumentBytes + 1];
        int length = 0;
        using (var packed = new MemoryStream(buffer: [.. _packed]))
        using (var gzip = new GZipStream(stream: packed, mode: CompressionMode.Decompress))
        {
            try
            {
                int read;
                do
                {
                    read = gzip.Read(buffer: bytes, offset: length, count: bytes.Length - length);
                    length += read;
                }
                while (read > 0);
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException(message: "DOCUMENT_PACKED", innerException: error);
            }
        }

        MostUnpacked = Math.Max(val1: MostUnpacked, val2: length);
        return length <= RunDocuments.MaximumDocumentBytes ? bytes[..length]
                : throw new InvalidDataException(message: "DOCUMENT_SIZE");
    }
}

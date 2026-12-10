using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Checks the TrueType fonts of the pack: the table directory and checksums, the required tables, the
/// metrics, the character mappings and every glyph outline with its composite graph.
/// </summary>
internal static class FontCheck
{
    internal static void CompletedFont(byte[] bytes)
    {
        if (bytes.Length < 12 || BinaryPrimitives.ReadUInt32BigEndian(source: bytes.AsSpan(
                start: 0, length: 4)) != 0x00010000)
        {
            throw new FormatException(message: "actual TrueType sfnt required");
        }

        int count = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.AsSpan(start: 4, length: 2));
        if (count is < 1 or > 64 || 12 + count * 16 > bytes.Length)
        {
            throw new FormatException(message: "TrueType bounded directory required");
        }

        var tables = new Dictionary<string, ReadOnlyMemory<byte>>(comparer: StringComparer.Ordinal);
        var extents = new List<(long Start, long End)>();
        for (int index = 0; index < count; index++)
        {
            int position = 12 + index * 16;
            string tag = Encoding.ASCII.GetString(bytes: bytes, index: position, count: 4);
            uint offset = BinaryPrimitives.ReadUInt32BigEndian(source: bytes.AsSpan(
                    start: position + 8, length: 4));
            uint length = BinaryPrimitives.ReadUInt32BigEndian(source: bytes.AsSpan(
                    start: position + 12, length: 4));
            long end = (long)offset + length;
            if (tables.ContainsKey(key: tag) || offset < 12 + count * 16 || offset % 4 != 0 || length == 0
                    || end > bytes.Length || extents.Any(predicate: item => offset < item.End && end > item.Start))
            {
                throw new FormatException(message: "TrueType duplicate/table extent/overlap contract");
            }

            extents.Add(item: (offset, end));
            ReadOnlyMemory<byte> block = bytes.AsMemory(start: (int)offset, length: (int)length);
            uint expected = BinaryPrimitives.ReadUInt32BigEndian(source: bytes.AsSpan(
                    start: position + 4, length: 4));
            if (CompletedFontSum(bytes: block.Span, head: tag is "head") != expected)
            {
                throw new FormatException(message: "TrueType table checksum mismatch " + tag);
            }

            tables.Add(key: tag, value: block);
            CompletedFontTable(tag: tag, bytes: bytes.AsSpan(start: (int)offset, length: (int)length));
        }

        if (_completedRequiredFontTables.Any(predicate: tag => !tables.ContainsKey(key: tag)))
        {
            throw new FormatException(message: "TrueType required outline/metric/name/mapping tables missing");
        }

        if (CompletedFontSum(bytes: bytes, head: false) != 0xb1b0afba)
        {
            throw new FormatException(message: "TrueType whole-font checksum adjustment mismatch");
        }

        int glyphs = BinaryPrimitives.ReadUInt16BigEndian(source: tables["maxp"].Span.Slice(start: 4, length: 2));
        CompletedFontMetrics(tables: tables, glyphs: glyphs);
        CompletedFontMappings(bytes: tables["cmap"].Span, glyphs: glyphs);
        CompletedFontOutlines(tables: tables, glyphs: glyphs);
    }

    private static readonly string[] _completedRequiredFontTables =
            ["cmap", "head", "hhea", "hmtx", "maxp", "name", "loca", "glyf"];

    private static uint CompletedFontSum(ReadOnlySpan<byte> bytes, bool head)
    {
        uint sum = 0;
        for (int position = 0; position < bytes.Length; position += 4)
        {
            uint word = 0;
            for (int index = 0; index < 4; index++)
            {
                int offset = position + index;
                byte value = offset < bytes.Length && !(head && offset is >= 8 and < 12) ? bytes[offset] : (byte)0;
                word = word << 8 | value;
            }

            sum = unchecked(sum + word);
        }

        return sum;
    }

    private static void CompletedFontMetrics(Dictionary<string, ReadOnlyMemory<byte>> tables, int glyphs)
    {
        ReadOnlySpan<byte> hhea = tables["hhea"].Span, maxp = tables["maxp"].Span;
        if (hhea.Length < 36 || maxp.Length < 32
                || BinaryPrimitives.ReadUInt32BigEndian(source: hhea[..4]) != 0x00010000
                || BinaryPrimitives.ReadUInt32BigEndian(source: maxp[..4]) != 0x00010000)
        {
            throw new FormatException(message: "TrueType outline/metric table versions/extents required");
        }

        int count = BinaryPrimitives.ReadUInt16BigEndian(source: hhea.Slice(start: 34, length: 2));
        if (count <= 0 || count > glyphs || tables["hmtx"].Length < count * 4 + (glyphs - count) * 2)
        {
            throw new FormatException(message: "TrueType glyph/metric count relationship invalid");
        }
    }

    private static void CompletedFontMappings(ReadOnlySpan<byte> bytes, int glyphs)
    {
        int count = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: 2, length: 2));
        if (count <= 0 || 4L + count * 8 > bytes.Length)
        {
            throw new FormatException(message: "TrueType cmap encoding directory extent invalid");
        }

        var encodings = new HashSet<(int Platform, int Encoding)>();
        for (int index = 0; index < count; index++)
        {
            int position = 4 + index * 8;
            int platform = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: position, length: 2));
            int encoding = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: position + 2, length: 2));
            uint offset = BinaryPrimitives.ReadUInt32BigEndian(source: bytes.Slice(start: position + 4, length: 4));
            if (!encodings.Add(item: (platform, encoding)) || offset < 4 + count * 8
                    || (long)offset + 6 > bytes.Length)
            {
                throw new FormatException(message: "TrueType cmap duplicate encoding/subtable offset invalid");
            }

            int format = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: (int)offset, length: 2));
            int length = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: (int)offset + 2, length: 2));
            if (length < 10 || (long)offset + length > bytes.Length)
            {
                throw new FormatException(message: "TrueType cmap subtable length invalid");
            }

            ReadOnlySpan<byte> subtable = bytes.Slice(start: (int)offset, length: length);
            if (platform is 0 && encoding is 3 || platform is 3 && encoding is 1)
            {
                if (format != 4)
                {
                    throw new FormatException(message: "TrueType supported Unicode format4 required");
                }

                CompletedCmapSegments(bytes: subtable, glyphs: glyphs);
            }
            else if (platform is 1 && encoding is 0 && format is 6)
            {
                CompletedCmapTrimmed(bytes: subtable, glyphs: glyphs);
            }
            else
            {
                throw new FormatException(message: "unsupported current TrueType cmap encoding/format");
            }
        }

        if (!encodings.Contains(item: (0, 3)) || !encodings.Contains(item: (3, 1)))
        {
            throw new FormatException(message: "TrueType current Unicode mapping authority missing");
        }
    }

    private static void CompletedCmapSegments(ReadOnlySpan<byte> bytes, int glyphs)
    {
        if (bytes.Length < 24)
        {
            throw new FormatException(message: "TrueType cmap format4 header truncated");
        }

        int doubled = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: 6, length: 2));
        int count = doubled / 2;
        if (doubled == 0 || doubled % 2 != 0 || 16L + count * 8 > bytes.Length
                || BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: 14 + count * 2, length: 2)) != 0)
        {
            throw new FormatException(message: "TrueType cmap segment array extent/reserved value invalid");
        }

        int previous = -1;
        for (int index = 0; index < count; index++)
        {
            int end = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: 14 + index * 2, length: 2));
            int start = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(
                    start: 16 + count * 2 + index * 2, length: 2));
            int delta = BinaryPrimitives.ReadInt16BigEndian(source: bytes.Slice(
                    start: 16 + count * 4 + index * 2, length: 2));
            int rangePosition = 16 + count * 6 + index * 2;
            int range = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: rangePosition, length: 2));
            if (start > end || start <= previous || range % 2 != 0)
            {
                throw new FormatException(message: "TrueType cmap segment ordering/offset invalid");
            }

            for (int code = start; code <= end; code++)
            {
                int glyph = CompletedCmapGlyph(bytes: bytes, code: code, start: start, delta: delta,
                        position: rangePosition, range: range, arrayStart: 16 + count * 8);
                if (glyph >= glyphs)
                {
                    throw new FormatException(message: "TrueType cmap references nonexistent glyph");
                }
            }

            previous = end;
        }

        if (previous != ushort.MaxValue)
        {
            throw new FormatException(message: "TrueType cmap final sentinel missing");
        }
    }

    private static int CompletedCmapGlyph(ReadOnlySpan<byte> bytes, int code, int start, int delta,
            int position, int range, int arrayStart)
    {
        if (range == 0)
        {
            return (code + delta) & ushort.MaxValue;
        }

        int offset = position + range + (code - start) * 2;
        if (offset < arrayStart || offset + 2 > bytes.Length)
        {
            throw new FormatException(message: "TrueType cmap glyph-array reference outside subtable");
        }

        int glyph = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: offset, length: 2));
        return glyph == 0 ? 0 : (glyph + delta) & ushort.MaxValue;
    }

    private static void CompletedCmapTrimmed(ReadOnlySpan<byte> bytes, int glyphs)
    {
        int first = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: 6, length: 2));
        int count = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: 8, length: 2));
        if (10L + count * 2 != bytes.Length || (long)first + count > 65536)
        {
            throw new FormatException(message: "TrueType cmap format6 extent/range invalid");
        }

        for (int index = 0; index < count; index++)
        {
            if (BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(
                    start: 10 + index * 2, length: 2)) >= glyphs)
            {
                throw new FormatException(message: "TrueType cmap format6 references nonexistent glyph");
            }
        }
    }

    private static void CompletedFontOutlines(Dictionary<string, ReadOnlyMemory<byte>> tables, int glyphs)
    {
        short format = BinaryPrimitives.ReadInt16BigEndian(source: tables["head"].Span.Slice(start: 50, length: 2));
        int stride = format == 0 ? 2 : 4;
        if (format is not 0 and not 1 || tables["loca"].Length != (glyphs + 1) * stride)
        {
            throw new FormatException(message: "TrueType loca format/entry count invalid");
        }

        ReadOnlySpan<byte> loca = tables["loca"].Span, glyf = tables["glyf"].Span;
        var components = new Dictionary<int, HashSet<int>>();
        uint previous = 0;
        for (int index = 0; index <= glyphs; index++)
        {
            uint offset = format == 0 ? (uint)BinaryPrimitives.ReadUInt16BigEndian(source: loca.Slice(
                    start: index * 2, length: 2)) * 2 : BinaryPrimitives.ReadUInt32BigEndian(source: loca.Slice(
                            start: index * 4, length: 4));
            if (offset < previous || offset > glyf.Length || index == 0 && offset != 0)
            {
                throw new FormatException(message: "TrueType loca ordering/glyph extent invalid");
            }

            if (index > 0)
            {
                components.Add(key: index - 1, value: CompletedGlyph(bytes: glyf.Slice(
                        start: (int)previous, length: (int)(offset - previous)), glyphs: glyphs));
            }

            previous = offset;
        }

        CompletedGlyphGraph(components: components);
    }

    private static HashSet<int> CompletedGlyph(ReadOnlySpan<byte> bytes, int glyphs)
    {
        if (bytes.Length == 0)
        {
            return [];
        }

        if (bytes.Length < 10 || BinaryPrimitives.ReadInt16BigEndian(source: bytes.Slice(start: 2, length: 2))
                > BinaryPrimitives.ReadInt16BigEndian(source: bytes.Slice(start: 6, length: 2))
                || BinaryPrimitives.ReadInt16BigEndian(source: bytes.Slice(start: 4, length: 2))
                        > BinaryPrimitives.ReadInt16BigEndian(source: bytes.Slice(start: 8, length: 2)))
        {
            throw new FormatException(message: "TrueType glyph header/bounding box invalid");
        }

        short contours = BinaryPrimitives.ReadInt16BigEndian(source: bytes[..2]);
        if (contours >= 0)
        {
            CompletedSimpleGlyph(bytes: bytes, contours: contours);
            return [];
        }

        if (contours != -1)
        {
            throw new FormatException(message: "TrueType composite contour marker invalid");
        }

        return CompletedCompositeGlyph(bytes: bytes, glyphs: glyphs);
    }

    private static void CompletedSimpleGlyph(ReadOnlySpan<byte> bytes, int contours)
    {
        int position = 10 + contours * 2;
        if (position + 2 > bytes.Length)
        {
            if (contours == 0 && bytes.Length == 10)
            {
                return;
            }

            throw new FormatException(message: "TrueType simple glyph contour/instruction extent invalid");
        }

        int previous = -1;
        for (int index = 0; index < contours; index++)
        {
            int end = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: 10 + index * 2, length: 2));
            if (end <= previous)
            {
                throw new FormatException(message: "TrueType contour point order invalid");
            }

            previous = end;
        }

        int instructions = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: position, length: 2));
        position += 2 + instructions;
        int points = previous + 1;
        int coordinates = 0, covered = 0;
        while (covered < points && position < bytes.Length)
        {
            byte flags = bytes[position++];
            int repeat = 1;
            if ((flags & 8) != 0)
            {
                if (position >= bytes.Length)
                {
                    throw new FormatException(message: "TrueType glyph flag repeat truncated");
                }

                repeat += bytes[position++];
            }

            coordinates += repeat * (((flags & 2) != 0 ? 1 : (flags & 16) != 0 ? 0 : 2)
                    + ((flags & 4) != 0 ? 1 : (flags & 32) != 0 ? 0 : 2));
            covered += repeat;
        }

        if (covered != points || position > bytes.Length || position + coordinates > bytes.Length)
        {
            throw new FormatException(message: "TrueType glyph point/coordinate extent invalid");
        }
    }

    private static HashSet<int> CompletedCompositeGlyph(ReadOnlySpan<byte> bytes, int glyphs)
    {
        var components = new HashSet<int>();
        int position = 10;
        ushort flags;
        do
        {
            if (position + 4 > bytes.Length)
            {
                throw new FormatException(message: "TrueType composite glyph header truncated");
            }

            flags = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: position, length: 2));
            int glyph = BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: position + 2, length: 2));
            if (glyph >= glyphs || ((flags & 8) != 0 ? 1 : 0) + ((flags & 64) != 0 ? 1 : 0)
                    + ((flags & 128) != 0 ? 1 : 0) > 1)
            {
                throw new FormatException(message: "TrueType composite glyph reference/transform invalid");
            }

            components.Add(item: glyph);
            position += 4 + ((flags & 1) != 0 ? 4 : 2) + ((flags & 8) != 0 ? 2
                    : (flags & 64) != 0 ? 4 : (flags & 128) != 0 ? 8 : 0);
            if (position > bytes.Length)
            {
                throw new FormatException(message: "TrueType composite glyph argument extent invalid");
            }
        }
        while ((flags & 32) != 0);

        if ((flags & 256) != 0)
        {
            if (position + 2 > bytes.Length || position + 2 + BinaryPrimitives.ReadUInt16BigEndian(
                    source: bytes.Slice(start: position, length: 2)) > bytes.Length)
            {
                throw new FormatException(message: "TrueType composite glyph instruction extent invalid");
            }
        }

        return components;
    }

    private static void CompletedGlyphGraph(Dictionary<int, HashSet<int>> components)
    {
        var pending = new Queue<int>();
        var incoming = components.ToDictionary(keySelector: pair => pair.Key,
                elementSelector: pair => pair.Value.Count);
        var parents = components.Keys.ToDictionary(keySelector: key => key, elementSelector: _ => new List<int>());
        foreach ((int parent, HashSet<int> children) in components)
        {
            foreach (int child in children)
            {
                parents[child].Add(item: parent);
            }
        }

        foreach ((int glyph, int count) in incoming)
        {
            if (count == 0)
            {
                pending.Enqueue(item: glyph);
            }
        }

        int processed = 0;
        while (pending.TryDequeue(result: out int glyph))
        {
            processed++;
            foreach (int parent in parents[glyph])
            {
                incoming[parent]--;
                if (incoming[parent] == 0)
                {
                    pending.Enqueue(item: parent);
                }
            }
        }

        if (processed != components.Count)
        {
            throw new FormatException(message: "TrueType composite glyph dependency cycle");
        }
    }

    private static void CompletedFontTable(string tag, ReadOnlySpan<byte> bytes)
    {
        if (tag is "head" && (bytes.Length < 54 || BinaryPrimitives.ReadUInt32BigEndian(
                source: bytes.Slice(start: 12, length: 4)) != 0x5f0f3cf5
                || BinaryPrimitives.ReadUInt16BigEndian(source: bytes.Slice(start: 18, length: 2)) is < 16 or > 16384)
                || tag is "maxp" && (bytes.Length < 6 || BinaryPrimitives.ReadUInt16BigEndian(
                        source: bytes.Slice(start: 4, length: 2)) == 0)
                || tag is "cmap" && (bytes.Length < 12 || BinaryPrimitives.ReadUInt16BigEndian(
                        source: bytes[..2]) != 0 || BinaryPrimitives.ReadUInt16BigEndian(
                                source: bytes.Slice(start: 2, length: 2)) == 0))
        {
            throw new FormatException(message: "TrueType actual header/glyph/mapping semantics invalid");
        }
    }
}

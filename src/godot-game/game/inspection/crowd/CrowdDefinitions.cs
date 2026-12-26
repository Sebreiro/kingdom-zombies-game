using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Inspection.Crowd;

/// <summary>Loads and validates the documents of the crowd preview: fixture, identities, corpses and packs.</summary>
internal sealed class CrowdDefinitions
{
    internal CrowdDefinitions(Func<string, byte[]?> read)
    {
        _read = file => Cached(read: read, file: file);
        _fixture = Definition(path: "content/fixtures/crowds.json", id: "crowds");
        Verify(bindings: _fixture.GetProperty(propertyName: "bindings"));
        _identities = Definition(path: "content/packs/player-identities.json", id: "player-identities");
        Verify(bindings: _identities.GetProperty(propertyName: "sourceBindings"));
        _definition = Definition(path: "content/packs/corpses-wildlife.json", id: "corpses-wildlife");
        ItemPacks = [.. CorpsePreview.ItemPacks.Select(selector: id =>
                Definition(path: "content/packs/" + id + ".json", id: id))];
        using var common = JsonDocument.Parse(utf8Json: _read(arg: "content/packs/common.json")
                ?? throw new InvalidDataException(message: "CROWD_COMMON_MISSING"),
                options: new JsonDocumentOptions { MaxDepth = 32 });
        Common = common.RootElement.Clone();
        Validate();
    }

    internal Func<string, byte[]?> Read => _read;

    internal JsonElement Fixture => _fixture;

    internal JsonElement Identities => _identities;

    internal JsonElement CorpseDefinition => _definition;

    internal JsonElement Common { get; }

    /// <summary>Gets the packs with the icons of the items, in the order of <see cref="CorpsePreview.ItemPacks"/>.
    /// </summary>
    internal ImmutableArray<JsonElement> ItemPacks { get; }

    internal static string Text(JsonElement row, string name)
    {
        return row.GetProperty(propertyName: name).GetString()
                ?? throw new InvalidDataException(message: "CROWD_STRING " + name);
    }

    private readonly Func<string, byte[]?> _read;
    private readonly Dictionary<string, byte[]> _bytes = new(comparer: StringComparer.Ordinal);
    private readonly JsonElement _fixture;
    private readonly JsonElement _identities;
    private readonly JsonElement _definition;

    private byte[] Cached(Func<string, byte[]?> read, string file)
    {
        if (!_bytes.TryGetValue(key: file, value: out byte[]? data))
        {
            byte[] source = read(arg: file) ?? throw new InvalidDataException(message: "CROWD_MISSING " + file);
            if (source.Length is 0 or > 16777216 || _bytes.Count >= 48)
            {
                throw new InvalidDataException(message: "CROWD_SOURCE_BOUND");
            }

            data = (byte[])source.Clone();
            _bytes.Add(key: file, value: data);
        }

        return data;
    }

    private JsonElement Definition(string path, string id)
    {
        return DefinitionReader.Read(bytes: _read(arg: path)
                ?? throw new InvalidDataException(message: "CROWD_MISSING " + path), expectedId: id);
    }

    private void Verify(JsonElement bindings)
    {
        if (bindings.GetArrayLength() is 0 or > 32)
        {
            throw new InvalidDataException(message: "CROWD_BINDING_COUNT");
        }

        var names = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement binding in bindings.EnumerateArray())
        {
            string file = Text(row: binding, name: "file");
            if (!names.Add(item: file) || file.Contains(value: "..", comparisonType: StringComparison.Ordinal)
                    || file.Contains(value: ':') || file.Contains(value: '\\')
                    || !(file.StartsWith(value: "content/", comparisonType: StringComparison.Ordinal)
                            || file.StartsWith(value: "assets/", comparisonType: StringComparison.Ordinal)))
            {
                throw new InvalidDataException(message: "CROWD_BINDING_PATH");
            }

            byte[] data = _read(arg: file) ?? throw new InvalidDataException(message: "CROWD_BINDING_MISSING");
            if (!StringComparer.Ordinal.Equals(x: Convert.ToHexStringLower(inArray: SHA256.HashData(source: data)),
                    y: Text(row: binding, name: "sha256")))
            {
                throw new InvalidDataException(message: "CROWD_BINDING_HASH " + file);
            }
        }
    }

    private void Validate()
    {
        JsonElement rows = _fixture.GetProperty(propertyName: "actors");
        if (rows.GetArrayLength() != 600 || _identities.GetProperty(propertyName: "players").GetArrayLength() != 4)
        {
            throw new InvalidDataException(message: "CROWD_ACTUAL_COUNTS");
        }

        JsonElement players = Definition(path: "content/packs/ui-identity.json", id: "ui-identity")
                .GetProperty(propertyName: "players");
        if (!StringComparer.Ordinal.Equals(x: JsonSerializer.Serialize(value: players),
                y: JsonSerializer.Serialize(value: _identities.GetProperty(propertyName: "players"))))
        {
            throw new InvalidDataException(message: "CROWD_EXACT_IDENTITIES");
        }

        var state = new AppearanceState(definition: System.Text.Encoding.UTF8.GetBytes(s: _definition.GetRawText()));
        var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
        int index = 0;
        foreach (JsonElement row in rows.EnumerateArray())
        {
            string prefix = index < 100 ? "survivor" : index < 400 ? "zombie" : index < 500 ? "corpse" : "pile";
            int ordinal = index < 100 ? index : index < 400 ? index - 100 : index < 500 ? index - 400 : index - 500;
            string id = prefix + "-" + ordinal.ToString(format: "D3", provider: CultureInfo.InvariantCulture);
            string kind = index < 400 ? "alive" : index < 500 ? "corpse" : "pile";
            string body = Text(row: row, name: "body");
            JsonElement position = row.GetProperty(propertyName: "position");
            if (!StringComparer.Ordinal.Equals(x: Text(row: row, name: "id"), y: id) || !ids.Add(item: id)
                    || !StringComparer.Ordinal.Equals(x: Text(row: row, name: "kind"), y: kind)
                    || index < 100 && body is not "CH-01" || index is >= 100 and < 400 && body is "CH-01"
                    || position.GetArrayLength() != 2 || position.EnumerateArray().Any(predicate: value =>
                            value.GetDouble() is < 0 or > 2048) || row.GetProperty(propertyName: "equipment")
                                    .EnumerateObject().Count() < 3)
            {
                throw new InvalidDataException(message: "CROWD_ACTUAL_ROW " + id);
            }

            state.Restore(body: body, kind: kind, equipment: row.GetProperty(propertyName: "equipment"),
                    selected: false);
            if (row.GetProperty(propertyName: "facing").GetInt32() is not (-1 or 1))
            {
                throw new InvalidDataException(message: "CROWD_FACING");
            }

            index++;
        }

        ValidateIdentityDefinitions();
    }

    private void ValidateIdentityDefinitions()
    {
        JsonElement atlas = Field(row: _identities, name: "atlas", kind: JsonValueKind.Object);
        const string AtlasPath = "assets/characters/identity-wildlife.png";
        if (!StringComparer.Ordinal.Equals(x: IdentityText(row: atlas, name: "path"), y: AtlasPath))
        {
            throw new InvalidDataException(message: "CROWD_ATLAS_PATH");
        }

        byte[] pixels = _read(arg: AtlasPath)
                ?? throw new InvalidDataException(message: "CROWD_ATLAS_MISSING");
        if (!StringComparer.Ordinal.Equals(x: Convert.ToHexStringLower(inArray: SHA256.HashData(source: pixels)),
                y: IdentityText(row: atlas, name: "sha256")))
        {
            throw new InvalidDataException(message: "CROWD_ATLAS_HASH");
        }

        if (pixels.Length < 33 || !pixels.AsSpan(start: 0, length: 16).SequenceEqual(other:
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82 }))
        {
            throw new InvalidDataException(message: "CROWD_ATLAS_PNG");
        }

        uint width = BinaryPrimitives.ReadUInt32BigEndian(source: pixels.AsSpan(start: 16, length: 4));
        uint height = BinaryPrimitives.ReadUInt32BigEndian(source: pixels.AsSpan(start: 20, length: 4));
        if (width is 0 or > 16384 || height is 0 or > 16384
                || !Field(row: atlas, name: "width", kind: JsonValueKind.Number).TryGetUInt32(
                        value: out uint declaredWidth)
                || !Field(row: atlas, name: "height", kind: JsonValueKind.Number).TryGetUInt32(
                        value: out uint declaredHeight)
                || width != declaredWidth || height != declaredHeight)
        {
            throw new InvalidDataException(message: "CROWD_ATLAS_DIMENSIONS");
        }

        HashSet<string> parts = ValidateParts(width: width, height: height);
        HashSet<string> clips = ValidateClips(parts: parts);
        ValidateWildlife(parts: parts, clips: clips);
        ValidatePolygons(bound: Math.Max(val1: width, val2: height));
    }

    private static JsonElement Field(JsonElement row, string name, JsonValueKind kind)
    {
        if (row.ValueKind is not JsonValueKind.Object || !row.TryGetProperty(propertyName: name,
                value: out JsonElement value) || value.ValueKind != kind)
        {
            throw new InvalidDataException(message: "CROWD_IDENTITY_FIELD " + name);
        }

        return value;
    }

    private static string IdentityText(JsonElement row, string name)
    {
        string value = Field(row: row, name: name, kind: JsonValueKind.String).GetString()
                ?? throw new InvalidDataException(message: "CROWD_IDENTITY_TEXT " + name);
        if (value.Length is 0 or > 160 || value.Any(predicate: char.IsControl))
        {
            throw new InvalidDataException(message: "CROWD_IDENTITY_TEXT " + name);
        }

        return value;
    }

    private static JsonElement Rows(JsonElement row, string name, int minimum)
    {
        JsonElement rows = Field(row: row, name: name, kind: JsonValueKind.Array);
        if (rows.GetArrayLength() < minimum || rows.GetArrayLength() > 4096)
        {
            throw new InvalidDataException(message: "CROWD_IDENTITY_COUNT " + name);
        }

        return rows;
    }

    private static double Number(JsonElement value, double minimum, double maximum, string diagnostic)
    {
        if (value.ValueKind is not JsonValueKind.Number || !value.TryGetDouble(value: out double number)
                || !double.IsFinite(d: number) || number < minimum || number > maximum)
        {
            throw new InvalidDataException(message: diagnostic);
        }

        return number;
    }

    // Fractional registration retains the usable span of the authenticated atlas.
    private HashSet<string> ValidateParts(uint width, uint height)
    {
        var parts = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement part in Rows(row: _identities, name: "parts", minimum: 1).EnumerateArray())
        {
            if (!parts.Add(item: IdentityText(row: part, name: "id")))
            {
                throw new InvalidDataException(message: "CROWD_PART_DUPLICATE");
            }

            JsonElement rect = Field(row: part, name: "atlasRect", kind: JsonValueKind.Array);
            if (rect.GetArrayLength() != 4 || rect.EnumerateArray().Any(predicate: coordinate =>
                    coordinate.ValueKind is not JsonValueKind.Number) || !rect[0].TryGetInt32(value: out int x)
                    || !rect[1].TryGetInt32(value: out int y) || !rect[2].TryGetInt32(value: out int w)
                    || !rect[3].TryGetInt32(value: out int h) || x < 0 || y < 0 || w <= 0 || h <= 0
                    || (long)x + w > width || (long)y + h > height)
            {
                throw new InvalidDataException(message: "CROWD_PART_RECT");
            }

            JsonElement registration = Field(row: part, name: "registration", kind: JsonValueKind.Object);
            JsonElement offset = Field(row: registration, name: "offsetTopLeftExact", kind: JsonValueKind.Array);
            if (offset.GetArrayLength() != 2)
            {
                throw new InvalidDataException(message: "CROWD_PART_OFFSET");
            }

            foreach (JsonElement coordinate in offset.EnumerateArray())
            {
                _ = Number(value: coordinate, minimum: -Math.Max(val1: width, val2: height),
                        maximum: Math.Max(val1: width, val2: height), diagnostic: "CROWD_PART_OFFSET");
            }
        }

        return parts;
    }

    // The existing preview clock accepts 0..60 seconds, including exact death endpoints.
    private HashSet<string> ValidateClips(HashSet<string> parts)
    {
        var clips = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement clip in Rows(row: _identities, name: "clips", minimum: 1).EnumerateArray())
        {
            if (!clips.Add(item: IdentityText(row: clip, name: "name")))
            {
                throw new InvalidDataException(message: "CROWD_CLIP_DUPLICATE");
            }

            double stop = Number(value: Field(row: clip, name: "stop", kind: JsonValueKind.Number),
                    minimum: double.Epsilon, maximum: 60, diagnostic: "CROWD_CLIP_STOP");
            if (!clip.TryGetProperty(propertyName: "loop", value: out JsonElement loop)
                    || loop.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                throw new InvalidDataException(message: "CROWD_CLIP_LOOP");
            }

            double previous = -1;
            foreach (JsonElement frame in Rows(row: clip, name: "frames", minimum: 1).EnumerateArray())
            {
                double time = Number(value: Field(row: frame, name: "time", kind: JsonValueKind.Number),
                        minimum: 0, maximum: stop, diagnostic: "CROWD_FRAME_TIME");
                if (previous < 0 && time != 0 || previous >= 0 && time <= previous)
                {
                    throw new InvalidDataException(message: "CROWD_FRAME_ORDER");
                }

                if (!parts.Contains(item: IdentityText(row: frame, name: "part")))
                {
                    throw new InvalidDataException(message: "CROWD_FRAME_PART");
                }

                previous = time;
            }
        }

        return clips;
    }

    private void ValidateWildlife(HashSet<string> parts, HashSet<string> clips)
    {
        JsonElement wildlife = Field(row: _identities, name: "wildlife", kind: JsonValueKind.Object);
        foreach (string body in new[] { "rabbit", "deer" })
        {
            JsonElement actions = Field(row: wildlife, name: body, kind: JsonValueKind.Object);
            string[] required = body is "rabbit" ? ["idle", "move", "flee", "hit", "death", "corpse"]
                    : ["idle", "look", "eat", "move", "flee", "hit", "death", "corpse"];
            foreach (string action in required)
            {
                _ = IdentityText(row: actions, name: action);
            }

            foreach (JsonProperty action in actions.EnumerateObject())
            {
                string reference = IdentityText(row: actions, name: action.Name);
                if (!(action.Name is "corpse" ? parts : clips).Contains(item: reference))
                {
                    throw new InvalidDataException(message: "CROWD_WILDLIFE_REFERENCE " + body + "/" + action.Name);
                }
            }
        }
    }

    private void ValidatePolygons(double bound)
    {
        JsonElement polygons = Field(row: _identities, name: "shapePolygons", kind: JsonValueKind.Object);
        foreach (string shape in new[] { "square", "triangle", "diamond", "cross" })
        {
            JsonElement polygon = Rows(row: polygons, name: shape, minimum: 3);
            var points = new List<double[]>();
            foreach (JsonElement point in polygon.EnumerateArray())
            {
                if (point.ValueKind is not JsonValueKind.Array || point.GetArrayLength() != 2)
                {
                    throw new InvalidDataException(message: "CROWD_POLYGON_POINT " + shape);
                }

                double x = Number(value: point[0], minimum: -bound, maximum: bound,
                        diagnostic: "CROWD_POLYGON_POINT " + shape);
                double y = Number(value: point[1], minimum: -bound, maximum: bound,
                        diagnostic: "CROWD_POLYGON_POINT " + shape);
                points.Add(item: [x, y]);
            }

            ValidateGeometry(points: points, shape: shape);
        }
    }

    private static void ValidateGeometry(List<double[]> points, string shape)
    {
        double area = 0;
        for (int i = 0; i < points.Count; i++)
        {
            double[] a = points[i];
            double[] b = points[(i + 1) % points.Count];
            area += a[0] * b[1] - b[0] * a[1];
            for (int j = i + 1; j < points.Count; j++)
            {
                double[] c = points[j];
                double[] d = points[(j + 1) % points.Count];
                if (a.SequenceEqual(second: c) || j != i + 1 && (i != 0 || j != points.Count - 1)
                        && Intersects(a: a, b: b, c: c, d: d))
                {
                    throw new InvalidDataException(message: "CROWD_POLYGON_SIMPLE " + shape);
                }
            }
        }

        if (area == 0)
        {
            throw new InvalidDataException(message: "CROWD_POLYGON_AREA " + shape);
        }
    }

    private static double Cross(double[] a, double[] b, double[] c)
    {
        return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]);
    }

    private static bool OnSegment(double[] a, double[] b, double[] point)
    {
        return point[0] >= Math.Min(val1: a[0], val2: b[0]) && point[0] <= Math.Max(val1: a[0], val2: b[0])
                && point[1] >= Math.Min(val1: a[1], val2: b[1]) && point[1] <= Math.Max(val1: a[1], val2: b[1]);
    }

    private static bool Intersects(double[] a, double[] b, double[] c, double[] d)
    {
        double abC = Cross(a: a, b: b, c: c);
        double abD = Cross(a: a, b: b, c: d);
        double cdA = Cross(a: c, b: d, c: a);
        double cdB = Cross(a: c, b: d, c: b);
        return abC == 0 && OnSegment(a: a, b: b, point: c) || abD == 0 && OnSegment(a: a, b: b, point: d)
                || cdA == 0 && OnSegment(a: c, b: d, point: a) || cdB == 0 && OnSegment(a: c, b: d, point: b)
                || (abC < 0 && abD > 0 || abC > 0 && abD < 0) && (cdA < 0 && cdB > 0 || cdA > 0 && cdB < 0);
    }
}

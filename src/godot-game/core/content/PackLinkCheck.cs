using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using static KingdomZombies.Core.Content.PackFields;
using static KingdomZombies.Core.Content.PngCheck;
using static KingdomZombies.Core.ContentPack;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Checks the links of the completed documents: every bound resource path, the atlas and its regions, and
/// the region sources of themes and items. A document whose links fail is removed with a diagnostic.
/// </summary>
internal static class PackLinkCheck
{
    internal static void CompletedLinks(Dictionary<string, JsonElement> files,
            Dictionary<string, JsonElement> documents, Dictionary<string, string> pixels, List<string> errors)
    {
        int remaining = documents.Count;
        bool changed = true;
        while (changed && remaining-- > 0)
        {
            changed = false;
            var paths = files.Values.ToDictionary(keySelector: row =>
                    Text(row: row, field: "path"), elementSelector: row => row, comparer: StringComparer.Ordinal);
            foreach ((string id, JsonElement value) in documents.ToArray())
            {
                JsonElement reference = files[id];
                string path = Text(row: reference, field: "path");
                try
                {
                    CompletedBoundTree(value: value, paths: paths, pixels: pixels, pointer: "", source: path);
                    if (value.TryGetProperty(propertyName: "atlas", value: out JsonElement atlas))
                    {
                        string key = CompletedBoundPath(path: Text(row: atlas, field: "path"));
                        bool vector = key.EndsWith(value: ".svg", comparisonType: StringComparison.Ordinal);
                        (int width, int height) = vector
                                ? CompletedVectorExtent(atlas: atlas, path: key, paths: paths)
                                : CompletedPngSize(path: ResourcePath(path: key));
                        CompletedAtlas(value: atlas, width: width, height: height);
                        Dictionary<string, (int Width, int Height)> contexts = CompletedRegionSources(
                                path: path, value: value, files: files, documents: documents);
                        CompletedRegions(value: value, width: width, height: height,
                                contexts: contexts, pointer: "");
                    }
                }
                catch (FormatException error)
                {
                    errors.Add(item: Diagnostic(id: id, path: path, field: "dependencies", value: id,
                            reason: error.Message));
                    files.Remove(key: id);
                    documents.Remove(key: id);
                    changed = true;
                }
            }
        }
    }

    internal static string CompletedBoundPath(string path)
    {
        if (path.StartsWith(value: "res://", comparisonType: StringComparison.Ordinal))
        {
            return "src/godot-game/" + path[6..];
        }

        return path.StartsWith(value: "assets/", comparisonType: StringComparison.Ordinal)
                || path.StartsWith(value: "content/", comparisonType: StringComparison.Ordinal)
                || path.StartsWith(value: "inspection/", comparisonType: StringComparison.Ordinal)
                ? "src/godot-game/" + path : path;
    }

    private const int MaxVectorExtent = 16384;

    // The fourteen source bundles deleted with quick task 261218-h68; the published assets are the source of truth.
    // Packs may still name them with their last hash. Every other unindexed production/phase4/ reference is refused.
    private static readonly FrozenSet<string> _retiredBundles = new[]
    {
        "audio-actions", "audio-interface-ambience", "bodies-a", "bodies-b", "bodies-c", "common-selected",
        "defenses", "items-01-10", "items-11-24", "main-buildings", "scale-pilot", "ui-identity", "work-special",
        "world",
    }.Select(selector: name => "production/phase4/" + name + ".zip").ToFrozenSet(comparer: StringComparer.Ordinal);

    private static void CompletedBoundTree(JsonElement value, Dictionary<string, JsonElement> paths,
            Dictionary<string, string> pixels, string pointer, string source)
    {
        if (value.ValueKind is JsonValueKind.Object)
        {
            if (value.TryGetProperty(propertyName: "sha256", value: out _)
                    && (value.TryGetProperty(propertyName: "path", value: out _)
                            || value.TryGetProperty(propertyName: "file", value: out _))
                    && !(source is "src/godot-game/content/packs/scale-pilot.json"
                            && pointer.StartsWith(value: "/resources/", comparisonType: StringComparison.Ordinal)))
            {
                string raw = value.TryGetProperty(propertyName: "path", value: out _)
                        ? Text(row: value, field: "path") : Text(row: value, field: "file");
                string path = CompletedBoundPath(path: raw);
                if (paths.TryGetValue(key: path, value: out JsonElement target))
                {
                    if (!StringComparer.Ordinal.Equals(x: Text(row: value, field: "sha256"),
                            y: Text(row: target, field: "sha256")))
                    {
                        throw new FormatException(message: "actual dependency hash mismatch " + pointer + " " + raw);
                    }

                    if (value.TryGetProperty(propertyName: "rgbaSha256", value: out _)
                            && pixels.TryGetValue(key: path, value: out string? rgba)
                            && !StringComparer.Ordinal.Equals(x: rgba, y: Text(row: value, field: "rgbaSha256")))
                    {
                        throw new FormatException(message: "actual decoded RGBA identity mismatch " + raw);
                    }
                }
                else if (path.StartsWith(value: "src/godot-game/", comparisonType: StringComparison.Ordinal)
                        || (path.StartsWith(value: "production/phase4/", comparisonType: StringComparison.Ordinal)
                                && !_retiredBundles.Contains(item: path)))
                {
                    throw new FormatException(message: "actual dependency unavailable " + pointer + " " + raw);
                }
            }

            foreach (JsonProperty child in value.EnumerateObject())
            {
                CompletedBoundTree(value: child.Value, paths: paths, pixels: pixels,
                        pointer: pointer + "/" + child.Name, source: source);
            }
        }
        else if (value.ValueKind is JsonValueKind.Array)
        {
            int index = 0;
            foreach (JsonElement child in value.EnumerateArray())
            {
                CompletedBoundTree(value: child, paths: paths, pixels: pixels,
                        pointer: pointer + "/" + index.ToString(provider: CultureInfo.InvariantCulture),
                        source: source);
                index++;
            }
        }
    }

    private static void CompletedAtlas(JsonElement value, int width, int height)
    {
        if (value.TryGetProperty(propertyName: "size", value: out JsonElement size))
        {
            if (size.ValueKind is not JsonValueKind.Array || size.GetArrayLength() != 2
                    || !size[0].TryGetInt32(value: out int x) || !size[1].TryGetInt32(value: out int y)
                    || x != width || y != height)
            {
                throw new FormatException(message: "atlas dimensions disagree with actual decoded PNG");
            }
        }
        else if (Integer(row: value, field: "width") != width || Integer(row: value, field: "height") != height)
        {
            throw new FormatException(message: "atlas extent disagrees with actual decoded PNG");
        }
    }

    // A vector sheet has no decoded pixel size, so the pack names the extent and the index vouches for the sheet.
    private static (int Width, int Height) CompletedVectorExtent(JsonElement atlas, string path,
            Dictionary<string, JsonElement> paths)
    {
        string hash = Text(row: atlas, field: "sha256");
        if (!paths.TryGetValue(key: path, value: out JsonElement sheet)
                || Text(row: sheet, field: "role") is not "runtime"
                || !StringComparer.Ordinal.Equals(x: Text(row: sheet, field: "sha256"), y: hash))
        {
            throw new FormatException(
                    message: "vector atlas needs an indexed runtime sheet with the same sha256 " + path);
        }

        long width = Integer(row: atlas, field: "width");
        long height = Integer(row: atlas, field: "height");
        if (width is < 1 or > MaxVectorExtent || height is < 1 or > MaxVectorExtent)
        {
            throw new FormatException(message: "vector atlas needs a width and a height from 1 to 16384");
        }

        return ((int)width, (int)height);
    }

    private static void CompletedRegions(JsonElement value, int width, int height,
            Dictionary<string, (int Width, int Height)> contexts, string pointer)
    {
        if (value.ValueKind is JsonValueKind.Object)
        {
            foreach (JsonProperty child in value.EnumerateObject())
            {
                if (child.Name is "atlasRect")
                {
                    (int Width, int Height) extent = contexts.GetValueOrDefault(key: pointer,
                            defaultValue: (width, height));
                    CompletedContextRectangle(rectangle: child.Value, width: extent.Width, height: extent.Height,
                            pointer: pointer + "/atlasRect");
                }

                CompletedRegions(value: child.Value, width: width, height: height, contexts: contexts,
                        pointer: pointer + "/" + child.Name);
            }
        }
        else if (value.ValueKind is JsonValueKind.Array)
        {
            int index = 0;
            foreach (JsonElement child in value.EnumerateArray())
            {
                CompletedRegions(value: child, width: width, height: height, contexts: contexts,
                        pointer: pointer + "/" + index.ToString(provider: CultureInfo.InvariantCulture));
                index++;
            }
        }
    }

    private static int[] CompletedRectangle(JsonElement rectangle, int width, int height)
    {
        if (rectangle.ValueKind is not JsonValueKind.Array || rectangle.GetArrayLength() != 4
                || rectangle.EnumerateArray().Any(predicate: value => value.ValueKind is not JsonValueKind.Number)
                || !rectangle[0].TryGetInt32(value: out int x) || !rectangle[1].TryGetInt32(value: out int y)
                || !rectangle[2].TryGetInt32(value: out int w) || !rectangle[3].TryGetInt32(value: out int h)
                || x < 0 || y < 0 || w <= 0 || h <= 0 || (long)x + w > width || (long)y + h > height)
        {
            throw new FormatException(message: "actual bounded integer atlas region required");
        }

        return [x, y, w, h];
    }

    private static int[] CompletedContextRectangle(JsonElement rectangle, int width, int height, string pointer)
    {
        try
        {
            return CompletedRectangle(rectangle: rectangle, width: width, height: height);
        }
        catch (FormatException error)
        {
            throw new FormatException(message: "contextual " + pointer + " " + error.Message, innerException: error);
        }
    }

    private static Dictionary<string, (int Width, int Height)> CompletedRegionSources(string path,
            JsonElement value, Dictionary<string, JsonElement> files, Dictionary<string, JsonElement> documents)
    {
        var contexts = new Dictionary<string, (int Width, int Height)>(comparer: StringComparer.Ordinal);
        if (path is not "src/godot-game/content/packs/ui-identity.json")
        {
            return contexts;
        }

        JsonElement common = CompletedSourceDocument(path: "content/packs/common.json", files: files,
                documents: documents);
        (int width, int height) = CompletedSourceExtent(value: common, files: files);
        JsonElement[] frames = Rows(root: Required(row: value, field: "theme"), field: "frames");
        JsonElement[] items = Rows(root: value, field: "items");
        if (frames.Length != 4 || items.Length != 24)
        {
            throw new FormatException(message: "contextual identity requires all4theme and24canonical item regions");
        }

        for (int index = 0; index < frames.Length; index++)
        {
            CompletedThemeRegion(value: frames[index], common: common, index: index, width: width, height: height);
            contexts.Add(key: "/theme/frames/" + index.ToString(provider: CultureInfo.InvariantCulture),
                    value: (width, height));
        }

        for (int index = 0; index < items.Length; index++)
        {
            (int itemWidth, int itemHeight) = CompletedItemRegion(value: items[index], index: index,
                    files: files, documents: documents);
            contexts.Add(key: "/items/" + index.ToString(provider: CultureInfo.InvariantCulture),
                    value: (itemWidth, itemHeight));
        }

        JsonElement local = Required(row: value, field: "regions");
        foreach (JsonProperty region in local.EnumerateObject())
        {
            CompletedContextRectangle(rectangle: region.Value, width: 256, height: 64,
                    pointer: "/regions/" + region.Name);
        }

        return contexts;
    }

    private static JsonElement CompletedSourceDocument(string path, Dictionary<string, JsonElement> files,
            Dictionary<string, JsonElement> documents)
    {
        JsonElement reference = files.Values.SingleOrDefault(predicate: row => StringComparer.Ordinal.Equals(
                x: Text(row: row, field: "path"), y: "src/godot-game/" + path));
        if (reference.ValueKind is not JsonValueKind.Object || Text(row: reference, field: "role") is not "runtime"
                || !documents.TryGetValue(key: Text(row: reference, field: "id"), value: out JsonElement result))
        {
            throw new FormatException(message: "contextual authenticated source definition unavailable " + path);
        }

        return result;
    }

    private static (int Width, int Height) CompletedSourceExtent(JsonElement value,
            Dictionary<string, JsonElement> files)
    {
        JsonElement atlas = Required(row: value, field: "atlas");
        string path = CompletedBoundPath(path: Text(row: atlas, field: "path"));
        JsonElement reference = files.Values.SingleOrDefault(predicate: row => StringComparer.Ordinal.Equals(
                x: Text(row: row, field: "path"), y: path));
        if (reference.ValueKind is not JsonValueKind.Object || Text(row: reference, field: "role") is not "runtime"
                || !StringComparer.Ordinal.Equals(x: Text(row: reference, field: "sha256"),
                        y: Text(row: atlas, field: "sha256")))
        {
            throw new FormatException(message: "contextual actual decoded source atlas unavailable " + path);
        }

        (int width, int height) = CompletedPngSize(path: ResourcePath(path: path));
        CompletedAtlas(value: atlas, width: width, height: height);
        return (width, height);
    }

    private static void CompletedThemeRegion(JsonElement value, JsonElement common, int index, int width, int height)
    {
        string id = index switch
        {
            0 => "common.s0.7837",
            1 => "common.s0.7900",
            2 => "common.s0.6925",
            3 => "common.s0.8151",
            _ => throw new FormatException(message: "unknown contextual theme index"),
        };
        string state = index switch { 0 => "normal", 1 => "hover", 2 => "pressed", _ => "disabled" };
        JsonElement source = Rows(root: common, field: "resources").SingleOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: Text(row: row, field: "id"), y: id));
        if (source.ValueKind is not JsonValueKind.Object || !StringComparer.Ordinal.Equals(
                x: Text(row: value, field: "id"), y: id) || !StringComparer.Ordinal.Equals(
                        x: Text(row: value, field: "state"), y: state)
                || !StringComparer.Ordinal.Equals(x: Text(row: value, field: "member"),
                        y: Text(row: source, field: "member"))
                || !StringComparer.Ordinal.Equals(x: Text(row: value, field: "pngSha256"),
                        y: Text(row: source, field: "pngSha256"))
                || !StringComparer.Ordinal.Equals(x: Text(row: value, field: "rgbaSha256"),
                        y: Text(row: Required(row: source, field: "image"), field: "rgbaSha256")))
        {
            throw new FormatException(message: "contextual /theme/frames/"
                    + index.ToString(provider: CultureInfo.InvariantCulture)
                    + " source identity/member/PNG/RGBA mismatch");
        }

        CompletedSameRegion(value: value, source: source, width: width, height: height,
                pointer: "/theme/frames/" + index.ToString(provider: CultureInfo.InvariantCulture));
    }

    private static (int Width, int Height) CompletedItemRegion(JsonElement value, int index,
            Dictionary<string, JsonElement> files, Dictionary<string, JsonElement> documents)
    {
        string id = "IT-" + (index + 1).ToString(format: "D2", provider: CultureInfo.InvariantCulture);
        string pack = index < 10 ? "content/packs/items-01-10.json" : "content/packs/items-11-24.json";
        JsonElement document = CompletedSourceDocument(path: pack, files: files, documents: documents);
        JsonElement item = Rows(root: document, field: "items").SingleOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: Text(row: row, field: "id"), y: id));
        string key = item.ValueKind is JsonValueKind.Object ? Text(row: item, field: "canonicalIcon") : "invalid";
        JsonElement part = Rows(root: document, field: "parts").SingleOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: Text(row: row, field: "key"), y: key));
        JsonElement atlas = Required(row: document, field: "atlas");
        if (part.ValueKind is not JsonValueKind.Object || !StringComparer.Ordinal.Equals(
                x: Text(row: value, field: "id"), y: id) || !StringComparer.Ordinal.Equals(
                        x: Text(row: value, field: "icon"), y: key)
                || !StringComparer.Ordinal.Equals(x: CompletedBoundPath(path: Text(row: value, field: "texture")),
                        y: CompletedBoundPath(path: Text(row: atlas, field: "path")))
                || !StringComparer.Ordinal.Equals(x: Text(row: value, field: "rgbaSha256"),
                        y: Text(row: Required(row: part, field: "image"), field: "rgbaSha256")))
        {
            throw new FormatException(message: "contextual /items/"
                    + index.ToString(provider: CultureInfo.InvariantCulture)
                    + " canonical item identity/icon/texture/RGBA mismatch");
        }

        (int width, int height) = CompletedSourceExtent(value: document, files: files);
        CompletedSameRegion(value: value, source: part, width: width, height: height,
                pointer: "/items/" + index.ToString(provider: CultureInfo.InvariantCulture));
        return (width, height);
    }

    private static void CompletedSameRegion(JsonElement value, JsonElement source, int width, int height,
            string pointer)
    {
        int[] rectangle = CompletedContextRectangle(rectangle: Required(row: value, field: "atlasRect"),
                width: width, height: height, pointer: pointer + "/atlasRect");
        int[] expected = CompletedContextRectangle(rectangle: Required(row: source, field: "atlasRect"),
                width: width, height: height, pointer: pointer + "/source/atlasRect");
        if (!rectangle.SequenceEqual(second: expected))
        {
            throw new FormatException(message: "contextual " + pointer + " exact source atlas region mismatch");
        }
    }
}

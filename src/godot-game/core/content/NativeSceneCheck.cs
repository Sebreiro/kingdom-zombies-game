using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using static KingdomZombies.Core.Content.PackFields;
using static KingdomZombies.Core.Content.PackLinkCheck;
using static KingdomZombies.Core.Content.PngCheck;
using static KingdomZombies.Core.ContentPack;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Checks the native Godot scenes and resources of the pack: their sections, external and sub-resource
/// references, fonts, rectangles, nodes, connections and theme items, and the reference graph.
/// </summary>
internal static class NativeSceneCheck
{
    internal static void CompletedNativeFiles(Dictionary<string, JsonElement> files,
            Dictionary<string, byte[]> native, List<string> errors)
    {
        foreach ((string id, byte[] bytes) in native)
        {
            JsonElement file = files[id];
            string path = Text(row: file, field: "path");
            try
            {
                Dictionary<string, string> sections = CompletedNativeSections(path: path, bytes: bytes);
                CompletedNativeReferences(path: path, sections: sections, files: files);
            }
            catch (Exception error) when (error is FormatException or JsonException or DecoderFallbackException)
            {
                files.Remove(key: id);
                errors.Add(item: Diagnostic(id: id, path: path, field: "native", value: id, reason: error.Message));
            }
        }
    }

    private static Dictionary<string, string> CompletedNativeSections(string path, byte[] bytes)
    {
        string text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false,
                throwOnInvalidBytes: true).GetString(bytes: bytes);
        string[] lines = text.Split(separator: '\n');
        bool theme = path is "src/godot-game/assets/ui/InspectionTheme.tres";
        if (!Regex.IsMatch(input: lines[0], pattern: theme
                ? "^\\[gd_resource type=\"Theme\" .+format=3\\]$" : "^\\[gd_scene .+format=3\\]$",
                options: RegexOptions.CultureInvariant | RegexOptions.NonBacktracking))
        {
            throw new FormatException(message: "native exact current Theme/scene format3 header required");
        }

        var sections = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        var aliases = new HashSet<string>(comparer: StringComparer.OrdinalIgnoreCase);
        string key = "header";
        var block = new StringBuilder();
        foreach (string line in lines)
        {
            if (line.StartsWith(value: '[') && block.Length > 0)
            {
                sections.Add(key: key, value: block.ToString());
                block.Clear();
            }

            if (line.StartsWith(value: '['))
            {
                key = CompletedNativeSectionKey(line: line, sections: sections, theme: theme);
                if (!aliases.Add(item: key) || sections.Count >= 1024)
                {
                    throw new FormatException(message: "native duplicate/case-alias section or1024section bound");
                }
            }

            block.Append(value: line).Append(value: '\n');
        }

        if (block.Length > 0)
        {
            sections.Add(key: key, value: block.ToString());
        }

        return sections;
    }

    private static string CompletedNativeSectionKey(string line, Dictionary<string, string> sections, bool theme)
    {
        if (line.StartsWith(value: "[gd_", comparisonType: StringComparison.Ordinal))
        {
            return "header";
        }

        if (line.StartsWith(value: "[ext_resource ", comparisonType: StringComparison.Ordinal)
                || line.StartsWith(value: "[sub_resource ", comparisonType: StringComparison.Ordinal))
        {
            string kind = line.StartsWith(value: "[ext_", comparisonType: StringComparison.Ordinal) ? "ext:" : "sub:";
            return kind + CompletedNativeAttribute(line: line, name: "id", required: true);
        }

        if (!theme && line.StartsWith(value: "[node ", comparisonType: StringComparison.Ordinal))
        {
            string name = CompletedNativeAttribute(line: line, name: "name", required: true);
            string parent = CompletedNativeAttribute(line: line, name: "parent", required: false);
            if (name.Contains(value: '/') || parent.Contains(value: "..", comparisonType: StringComparison.Ordinal)
                    || parent.Length > 0 && !sections.ContainsKey(key: "node:" + parent))
            {
                throw new FormatException(message: "native node parent/path unavailable or unsafe");
            }

            return "node:" + (parent.Length == 0 ? "." : parent is "." ? name : parent + "/" + name);
        }

        if (!theme && line.StartsWith(value: "[connection ", comparisonType: StringComparison.Ordinal))
        {
            return "connection:" + sections.Count.ToString(provider: CultureInfo.InvariantCulture);
        }

        if (theme && line is "[resource]")
        {
            return "resource";
        }

        throw new FormatException(message: "unsupported current native section");
    }

    private static string CompletedNativeAttribute(string line, string name, bool required)
    {
        MatchCollection matches = Regex.Matches(input: line, pattern: "(?:^| )" + Regex.Escape(str: name)
                + "=\"(?<value>[^\"]*)\"", options: RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
        if (matches.Count == 0 && !required)
        {
            return "";
        }

        if (matches.Count != 1 || matches[0].Groups["value"].Value.Length is 0 or > 240
                || matches[0].Groups["value"].Value.Any(predicate: character => char.IsControl(c: character)))
        {
            throw new FormatException(message: "native unique bounded attribute required " + name);
        }

        return matches[0].Groups["value"].Value;
    }

    private static void CompletedNativeReferences(string path, Dictionary<string, string> sections,
            Dictionary<string, JsonElement> files)
    {
        var graph = new Dictionary<string, HashSet<string>>(comparer: StringComparer.Ordinal);
        foreach ((string key, string block) in sections)
        {
            var targets = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (Match match in Regex.Matches(input: block,
                    pattern: "(?<kind>Ext|Sub)Resource\\(\"(?<id>[^\"]+)\"\\)",
                    options: RegexOptions.CultureInvariant | RegexOptions.NonBacktracking))
            {
                string target = (match.Groups["kind"].Value is "Ext" ? "ext:" : "sub:") + match.Groups["id"].Value;
                if (!sections.ContainsKey(key: target))
                {
                    throw new FormatException(message: "native resource reference unavailable " + target);
                }

                targets.Add(item: target);
            }

            graph.Add(key: key, value: targets);
            if (key.StartsWith(value: "ext:", comparisonType: StringComparison.Ordinal))
            {
                CompletedNativeExternal(path: path, block: block, files: files);
            }
            else if (key.StartsWith(value: "sub:", comparisonType: StringComparison.Ordinal))
            {
                CompletedNativeResource(key: key, block: block, sections: sections, files: files);
            }
            else if (key.StartsWith(value: "connection:", comparisonType: StringComparison.Ordinal))
            {
                CompletedNativeConnection(block: block, sections: sections);
            }
            else if (key.StartsWith(value: "node:", comparisonType: StringComparison.Ordinal))
            {
                CompletedNativeNode(block: block, sections: sections);
            }
            else if (key is "resource")
            {
                CompletedNativeTheme(block: block, sections: sections);
            }
        }

        CompletedNativeGraph(graph: graph);
    }

    private static void CompletedNativeExternal(string path, string block, Dictionary<string, JsonElement> files)
    {
        string header = block.Split(separator: '\n')[0];
        string resource = CompletedNativeAttribute(line: header, name: "path", required: true);
        string expected = path switch
        {
            "src/godot-game/assets/ui/InspectionTheme.tres" => "res://assets/common/donor-kit.png",
            "src/godot-game/inspection/ItemsWeaponsPreview.tscn" => "res://assets/equipment/items-01-10.png",
            "src/godot-game/inspection/ItemsWearablesPreview.tscn" => "res://assets/equipment/items-11-24.png",
            _ when CompletedRigScene(path: path) => "res://" + path["src/godot-game/".Length..^".tscn".Length]
                    + ".svg",
            _ => throw new FormatException(message: "unknown native source contract"),
        };
        if (!StringComparer.Ordinal.Equals(x: resource, y: expected)
                || CompletedNativeAttribute(line: header, name: "type", required: true) is not "Texture2D")
        {
            throw new FormatException(message: "native exact source texture/type mismatch " + resource);
        }

        CompletedNativeFile(path: resource, files: files);
    }

    /// <summary>
    /// A generated character rig scene (tools/character-rig): one skeleton with skinned layers, clips and an
    /// animation tree over the vector sheet of the same name.
    /// </summary>
    private static bool CompletedRigScene(string path)
    {
        return Regex.IsMatch(input: path, pattern: "^src/godot-game/assets/characters/rig/ch0[1-8]\\.tscn$",
                options: RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    }

    private static JsonElement CompletedNativeFile(string path, Dictionary<string, JsonElement> files)
    {
        string source = CompletedBoundPath(path: path);
        JsonElement file = files.Values.SingleOrDefault(predicate: row => StringComparer.Ordinal.Equals(
                x: Text(row: row, field: "path"), y: source));
        if (file.ValueKind is not JsonValueKind.Object || Text(row: file, field: "role") is not "runtime")
        {
            throw new FormatException(message: "native authenticated runtime dependency unavailable " + source);
        }

        return file;
    }

    private static void CompletedNativeResource(string key, string block, Dictionary<string, string> sections,
            Dictionary<string, JsonElement> files)
    {
        string type = CompletedNativeAttribute(line: block.Split(separator: '\n')[0], name: "type", required: true);
        CompletedNativeUseTypes(type: type, block: block, sections: sections);
        if (type is "FontFile")
        {
            CompletedNativeFont(key: key, block: block, files: files);
        }
        else if (type is "AtlasTexture" or "StyleBoxTexture")
        {
            string field = type is "AtlasTexture" ? "atlas" : "texture";
            string rectangle = type is "AtlasTexture" ? "region" : "region_rect";
            string reference = CompletedNativeProperty(block: block, name: field);
            Match match = Regex.Match(input: reference, pattern: "^ExtResource\\(\"(?<id>[^\"]+)\"\\)$",
                    options: RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
            if (!match.Success || !sections.TryGetValue(key: "ext:" + match.Groups["id"].Value,
                    value: out string? external))
            {
                throw new FormatException(message: "native texture reference type/identity mismatch");
            }

            string path = CompletedNativeAttribute(line: external.Split(separator: '\n')[0],
                    name: "path", required: true);
            (int width, int height) = CompletedPngSize(path: ResourcePath(path: CompletedBoundPath(path: path)));
            CompletedNativeRectangle(text: CompletedNativeProperty(block: block, name: rectangle),
                    width: width, height: height);
        }
        else if (type is not "FontVariation" and not "StyleBoxFlat" and not "Animation" and not "AnimationLibrary"
                && !CompletedAnimationNode(type: type))
        {
            throw new FormatException(message: "unsupported current native resource type " + type);
        }
    }

    private static bool CompletedAnimationNode(string type)
    {
        return type is "AnimationNodeBlendTree" or "AnimationNodeAnimation" or "AnimationNodeBlendSpace1D"
                or "AnimationNodeBlend2" or "AnimationNodeAdd2" or "AnimationNodeTransition"
                or "AnimationNodeTimeSeek";
    }

    private static void CompletedNativeUseTypes(string type, string block, Dictionary<string, string> sections)
    {
        foreach (Match match in Regex.Matches(input: block, pattern: "SubResource\\(\"(?<id>[^\"]+)\"\\)",
                options: RegexOptions.CultureInvariant | RegexOptions.NonBacktracking))
        {
            if (!sections.TryGetValue(key: "sub:" + match.Groups["id"].Value, value: out string? target))
            {
                throw new FormatException(message: "native typed resource target unavailable");
            }

            string actual = CompletedNativeAttribute(line: target.Split(separator: '\n')[0],
                    name: "type", required: true);
            bool valid = type switch
            {
                "FontFile" or "FontVariation" => actual is "FontFile",
                "AnimationLibrary" => actual is "Animation",
                "Animation" => actual is "AtlasTexture",
                "AnimationNodeBlendTree" => CompletedAnimationNode(type: actual)
                        && actual is not "AnimationNodeBlendTree",
                "AnimationNodeBlendSpace1D" => actual is "AnimationNodeAnimation",
                "AtlasTexture" or "StyleBoxTexture" or "StyleBoxFlat" => false,
                _ => false,
            };
            if (!valid)
            {
                throw new FormatException(message: "native resource reference type mismatch " + type + " -> " + actual);
            }
        }
    }

    private static string CompletedNativeProperty(string block, string name)
    {
        string[] lines = [.. block.Split(separator: '\n').Where(predicate: line => line.StartsWith(
                value: name + " = ", comparisonType: StringComparison.Ordinal))];
        if (lines.Length != 1)
        {
            throw new FormatException(message: "native exact property required " + name);
        }

        return lines[0][(name.Length + 3)..];
    }

    private static void CompletedNativeRectangle(string text, int width, int height)
    {
        Match match = Regex.Match(input: text,
                pattern: "^Rect2\\((?<x>[0-9]+), (?<y>[0-9]+), (?<width>[0-9]+), (?<height>[0-9]+)\\)$",
                options: RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
        if (!match.Success || !int.TryParse(s: match.Groups["x"].Value, provider: CultureInfo.InvariantCulture,
                result: out int x) || !int.TryParse(s: match.Groups["y"].Value, provider: CultureInfo.InvariantCulture,
                        result: out int y) || !int.TryParse(s: match.Groups["width"].Value,
                                provider: CultureInfo.InvariantCulture, result: out int w)
                || !int.TryParse(s: match.Groups["height"].Value,
                        provider: CultureInfo.InvariantCulture, result: out int h)
                || w <= 0 || h <= 0 || (long)x + w > width || (long)y + h > height)
        {
            throw new FormatException(message: "native bounded integer source texture region required");
        }
    }

    private static void CompletedNativeFont(string key, string block, Dictionary<string, JsonElement> files)
    {
        string expected = key switch
        {
            "sub:Fallback" => "res://assets/ui/Fallback.ttf",
            "sub:Body" => "res://assets/ui/LiberationSans.ttf",
            "sub:Pixel" => "res://assets/ui/PerfectDOSVGA437.ttf",
            _ => throw new FormatException(message: "native unsupported embedded-font role"),
        };
        string path = JsonSerializer.Deserialize<string>(json: CompletedNativeProperty(block: block,
                name: "metadata/source_path")) ?? "invalid";
        if (!StringComparer.Ordinal.Equals(x: path, y: expected))
        {
            throw new FormatException(message: "native embedded-font source role mismatch");
        }

        JsonElement file = CompletedNativeFile(path: path, files: files);
        string packed = CompletedNativeProperty(block: block, name: "data");
        const string Prefix = "PackedByteArray(\"";
        if (!packed.StartsWith(value: Prefix, comparisonType: StringComparison.Ordinal)
                || !packed.EndsWith(value: "\")", comparisonType: StringComparison.Ordinal))
        {
            throw new FormatException(message: "native embedded font byte encoding invalid");
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(s: packed[Prefix.Length..^2]);
        }
        catch (FormatException error)
        {
            throw new FormatException(message: "native embedded font base64 invalid", innerException: error);
        }

        if (bytes.Length != Integer(row: file, field: "bytes") || !StringComparer.Ordinal.Equals(
                x: Digest(bytes: bytes), y: Text(row: file, field: "sha256")))
        {
            throw new FormatException(message: "native actual embedded/source font bytes mismatch");
        }
    }

    private static void CompletedNativeConnection(string block, Dictionary<string, string> sections)
    {
        string header = block.Split(separator: '\n')[0];
        string from = CompletedNativeAttribute(line: header, name: "from", required: true);
        string target = CompletedNativeAttribute(line: header, name: "to", required: true);
        if (!sections.TryGetValue(key: "node:" + from, value: out string? sender)
                || CompletedNativeAttribute(line: sender.Split(separator: '\n')[0],
                        name: "type", required: true) is not "Button"
                || !sections.TryGetValue(key: "node:" + target, value: out string? receiver)
                || CompletedNativeAttribute(line: header, name: "signal", required: true) is not "pressed"
                || CompletedNativeAttribute(line: header, name: "method", required: true) is not "play"
                || CompletedNativeAttribute(line: receiver.Split(separator: '\n')[0],
                        name: "type", required: true) is not "AnimationPlayer")
        {
            throw new FormatException(message: "native connection source/target/signal/method contract invalid");
        }
    }

    private static void CompletedNativeNode(string block, Dictionary<string, string> sections)
    {
        string type = CompletedNativeAttribute(line: block.Split(separator: '\n')[0], name: "type", required: true);
        if (type is not "AnimationPlayer" and not "Button" and not "Control" and not "HBoxContainer"
                and not "Label" and not "Node2D" and not "ScrollContainer" and not "Sprite2D"
                and not "VBoxContainer" and not "Skeleton2D" and not "Bone2D" and not "Polygon2D"
                and not "AnimationTree")
        {
            throw new FormatException(message: "unsupported current native node type " + type);
        }

        foreach (Match match in Regex.Matches(input: block, pattern: "SubResource\\(\"(?<id>[^\"]+)\"\\)",
                options: RegexOptions.CultureInvariant | RegexOptions.NonBacktracking))
        {
            string resource = sections["sub:" + match.Groups["id"].Value];
            string actual = CompletedNativeAttribute(line: resource.Split(separator: '\n')[0],
                    name: "type", required: true);
            if (!(type is "AnimationPlayer" && actual is "AnimationLibrary")
                    && !(type is "Sprite2D" && actual is "AtlasTexture")
                    && !(type is "AnimationTree" && actual is "AnimationNodeBlendTree"))
            {
                throw new FormatException(message: "native node resource type mismatch " + type + " -> " + actual);
            }
        }
    }

    private static void CompletedNativeTheme(string block, Dictionary<string, string> sections)
    {
        foreach (string line in block.Split(separator: '\n'))
        {
            foreach (Match match in Regex.Matches(input: line, pattern: "SubResource\\(\"(?<id>[^\"]+)\"\\)",
                    options: RegexOptions.CultureInvariant | RegexOptions.NonBacktracking))
            {
                string target = sections["sub:" + match.Groups["id"].Value];
                string type = CompletedNativeAttribute(line: target.Split(separator: '\n')[0],
                        name: "type", required: true);
                bool font = line.StartsWith(value: "default_font =", comparisonType: StringComparison.Ordinal)
                        || line.Contains(value: "/fonts/", comparisonType: StringComparison.Ordinal);
                bool style = line.Contains(value: "/styles/", comparisonType: StringComparison.Ordinal);
                if (!(font && type is "FontFile" or "FontVariation")
                        && !(style && type is "StyleBoxFlat" or "StyleBoxTexture"))
                {
                    throw new FormatException(message: "native Theme property/resource type mismatch");
                }
            }
        }
    }

    private static void CompletedNativeGraph(Dictionary<string, HashSet<string>> graph)
    {
        var counts = graph.ToDictionary(keySelector: pair => pair.Key, elementSelector: pair => pair.Value.Count,
                comparer: StringComparer.Ordinal);
        var parents = graph.Keys.ToDictionary(keySelector: key => key, elementSelector: _ => new List<string>(),
                comparer: StringComparer.Ordinal);
        foreach ((string parent, HashSet<string> children) in graph)
        {
            foreach (string child in children)
            {
                parents[child].Add(item: parent);
            }
        }

        var ready = new Queue<string>(collection: counts.Where(predicate: pair => pair.Value == 0)
                .Select(selector: pair => pair.Key));
        int processed = 0;
        while (ready.TryDequeue(result: out string? node))
        {
            processed++;
            foreach (string parent in parents[node])
            {
                counts[parent]--;
                if (counts[parent] == 0)
                {
                    ready.Enqueue(item: parent);
                }
            }
        }

        if (processed != graph.Count)
        {
            throw new FormatException(message: "native resource dependency cycle");
        }
    }
}

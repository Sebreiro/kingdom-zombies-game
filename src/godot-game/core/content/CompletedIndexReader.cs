using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using static KingdomZombies.Core.Content.FontCheck;
using static KingdomZombies.Core.Content.NativeSceneCheck;
using static KingdomZombies.Core.Content.PackFields;
using static KingdomZombies.Core.Content.PackLinkCheck;
using static KingdomZombies.Core.Content.PackRowCheck;
using static KingdomZombies.Core.Content.PngCheck;
using static KingdomZombies.Core.Content.WaveCheck;
using static KingdomZombies.Core.ContentPack;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Reads the completed-shards-v1 model of the pack index: each file reference, runtime document and runtime
/// media file, then the native scene, link and output row checks. A bad file becomes a diagnostic and hides no
/// other.
/// </summary>
internal static class CompletedIndexReader
{
    internal static void ReadCompleted(JsonElement root, Func<string, byte[]?> read,
            Dictionary<string, JsonElement> entries, Dictionary<string, string> expected, List<string> errors)
    {
        var files = new Dictionary<string, JsonElement>(comparer: StringComparer.Ordinal);
        var documents = new Dictionary<string, JsonElement>(comparer: StringComparer.Ordinal);
        var pixels = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        var native = new Dictionary<string, byte[]>(comparer: StringComparer.Ordinal);
        JsonElement[] rows = Rows(root: root, field: "files");
        string[] duplicates = [.. rows.GroupBy(keySelector: row => Identify(row: row, field: "id"),
                comparer: StringComparer.Ordinal).Where(predicate: group => group.Count() > 1)
                .Select(selector: group => group.Key)];
        string[] duplicatePaths = [.. rows.GroupBy(keySelector: row => Identify(row: row, field: "path"),
                comparer: StringComparer.OrdinalIgnoreCase).Where(predicate: group => group.Count() > 1)
                .SelectMany(selector: group => group.Select(selector: row => Identify(row: row, field: "id")))];
        foreach (JsonElement row in rows)
        {
            string id = Identify(row: row, field: "id"), path = Identify(row: row, field: "path");
            try
            {
                Stable(id: id);
                if (duplicates.Contains(value: id, comparer: StringComparer.Ordinal)
                        || duplicatePaths.Contains(value: id, comparer: StringComparer.Ordinal))
                {
                    throw new FormatException(message: "duplicate completed file identity");
                }

                CompletedReference(row: row);
                if (Text(row: row, field: "role") is "runtime")
                {
                    string key = ResourcePath(path: path);
                    byte[]? value = read(arg: key);
                    CheckBytes(row: row, bytes: value);
                    if (key.EndsWith(value: ".json", comparisonType: StringComparison.Ordinal))
                    {
                        using JsonDocument parsed = Parse(bytes: value, path: key);
                        CompletedDocument(path: key, value: parsed.RootElement, reference: row);
                        documents.Add(key: id, value: parsed.RootElement.Clone());
                    }
                    else
                    {
                        pixels.Add(key: path, value: CompletedMedia(path: key, bytes: value ?? []));
                        if (key.EndsWith(value: ".tres", comparisonType: StringComparison.Ordinal)
                                || key.EndsWith(value: ".tscn", comparisonType: StringComparison.Ordinal))
                        {
                            native.Add(key: id, value: value ?? []);
                        }
                    }
                }

                files.Add(key: id, value: row.Clone());
            }
            catch (Exception error) when (error is FormatException or JsonException or DecoderFallbackException)
            {
                errors.Add(item: Diagnostic(id: id, path: path, field: "files", value: row.GetRawText(),
                        reason: error.Message));
            }
        }

        CompletedNativeFiles(files: files, native: native, errors: errors);
        CompletedLinks(files: files, documents: documents, pixels: pixels, errors: errors);
        CompletedRows(root: root, files: files, documents: documents, entries: entries, expected: expected,
                errors: errors);
    }

    internal static void CompletedVersion(JsonElement row)
    {
        if (Integer(row: row, field: "version") is <= 0 or > int.MaxValue)
        {
            throw new FormatException(message: "positive bounded content version required");
        }
    }

    /// <summary>
    /// Requires the header of the engine's binary resource format. The generated sounds are such files, and a file
    /// of another kind under that name must not reach the engine's loader.
    /// </summary>
    internal static void CompletedBinary(ReadOnlySpan<byte> bytes)
    {
        if (!bytes.StartsWith(value: "RSRC"u8))
        {
            throw new FormatException(message: "actual native binary resource required");
        }
    }

    /// <summary>
    /// Requires a vector sheet that draws only from itself: no script, embedded image, link, import, foreign content,
    /// document type, character reference, escape or reference to anything but its own definitions.
    /// </summary>
    internal static void CompletedVector(byte[] bytes)
    {
        string text = bytes.Length > MaxDocumentBytes ? "" : new UTF8Encoding(
                encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes: bytes);
        string[] refused = ["<script", "<image", "href", "foreignObject", "@import", "<!", "&#", "\\"];
        if (!text.StartsWith(value: "<svg ", comparisonType: StringComparison.Ordinal)
                || refused.Any(predicate: part => text.Contains(value: part,
                        comparisonType: StringComparison.OrdinalIgnoreCase))
                || ReachesOutside(text: text))
        {
            throw new FormatException(message: "actual bounded self-contained vector sheet required");
        }
    }

    private static void CompletedReference(JsonElement row)
    {
        CompletedVersion(row: row);
        string path = Text(row: row, field: "path"), digest = Text(row: row, field: "sha256");
        string role = Text(row: row, field: "role");
        long size = Integer(row: row, field: "bytes");
        string identity = "file." + Digest(bytes: Encoding.UTF8.GetBytes(s: path))[..20];
        if (!StringComparer.Ordinal.Equals(x: Text(row: row, field: "id"), y: identity)
                || digest.Length != 64 || digest.Any(predicate: value => !(value is >= '0' and <= '9'
                        or >= 'a' and <= 'f')) || size <= 0 || size > 33_554_432
                || role is not "runtime" and not "authoring" and not "source-support"
                || path.Contains(value: ':') || path.Contains(value: '\\') || path.StartsWith(value: '/')
                || path.Split(separator: '/').Any(predicate: part => part is "" or "." or ".."))
        {
            throw new FormatException(message: "exact bounded completed source reference required");
        }

        if (role is "authoring" && !path.StartsWith(value: "production/phase4/",
                comparisonType: StringComparison.Ordinal))
        {
            throw new FormatException(message: "authoring reference requires production/phase4/");
        }

        if ((path.StartsWith(value: "src/godot-game/content/", comparisonType: StringComparison.Ordinal)
                || path.StartsWith(value: "src/godot-game/assets/", comparisonType: StringComparison.Ordinal)
                || path is "src/godot-game/inspection/ItemsWeaponsPreview.tscn"
                        or "src/godot-game/inspection/ItemsWearablesPreview.tscn") && role is not "runtime")
        {
            throw new FormatException(message: "packaged resource must retain exact runtime role");
        }
    }

    private static void CompletedDocument(string path, JsonElement value, JsonElement reference)
    {
        if (path is ExpectedPath)
        {
            return;
        }

        if (!StringComparer.Ordinal.Equals(x: Text(row: value, field: "id"),
                y: CompletedDocumentIdentity(path: path)))
        {
            throw new FormatException(message: "exact named completed document identity required");
        }

        if (value.TryGetProperty(propertyName: "schemaVersion", value: out _))
        {
            if (Integer(row: value, field: "schemaVersion") != 1)
            {
                throw new FormatException(message: "supported completed document schemaVersion1 required");
            }
        }
        else if (!CompletedSchemaOptional(path: path))
        {
            throw new FormatException(message: "missing completed document schemaVersion");
        }

        if (value.TryGetProperty(propertyName: "version", value: out _))
        {
            CompletedVersion(row: value);
            if (Integer(row: value, field: "version") != Integer(row: reference, field: "version"))
            {
                throw new FormatException(message: "document and publication content versions disagree");
            }
        }
        else if (!CompletedPublicationVersion(path: path))
        {
            throw new FormatException(message: "explicit document content version required");
        }

        CompletedKnownStructure(path: path, value: value);
    }

    private static bool CompletedSchemaOptional(string path)
    {
        return path switch
        {
            "content/config/buildings.json" => true,
            "content/config/combat.json" => true,
            "content/config/food-wildlife.json" => true,
            "content/config/inventory.json" => true,
            "content/config/items.json" => true,
            "content/config/jobs.json" => true,
            "content/config/local-preferences.json" => true,
            "content/config/map-sites.json" => true,
            "content/config/portals-assaults.json" => true,
            "content/config/presentation.json" => true,
            "content/config/run.json" => true,
            "content/config/session-save.json" => true,
            "content/config/structures.json" => true,
            "content/config/survivors.json" => true,
            "content/config/time.json" => true,
            "content/config/towers.json" => true,
            "content/config/zombie-loot.json" => true,
            "content/config/zombie-progression.json" => true,
            "content/config/zombies.json" => true,
            "content/schema/fields-buildings.json" => true,
            "content/schema/fields-economy.json" => true,
            "content/schema/fields-session.json" => true,
            "content/schema/fields-world.json" => true,
            "content/schema/fields-zombies.json" => true,
            "content/ui/legacy-stash-targets.json" => true,
            _ => false,
        };
    }

    private static bool CompletedPublicationVersion(string path)
    {
        return path is "content/packs/ui-settings.json" or "content/ui/settings-errors.json"
                or "content/schema/fields-foundation.json" or "content/schema/fields-items-combat.json"
                or "content/ui/session-save-outcomes.json" or "content/fixtures/audio-states.json"
                or "content/ui/camp-panels.json" or "content/ui/map-spectator-warnings.json";
    }

    private static void CompletedKnownStructure(string path, JsonElement value)
    {
        string field = path switch
        {
            "content/schema/fields-foundation.json" or "content/schema/fields-items-combat.json" => "files",
            "content/fixtures/audio-states.json" => "states",
            "content/ui/settings-errors.json" or "content/ui/session-save-outcomes.json"
                    or "content/ui/camp-panels.json" or "content/ui/map-spectator-warnings.json"
                    or "content/ui/legacy-stash-targets.json" => "samples",
            _ => "",
        };
        if (field.Length > 0 && Rows(root: value, field: field).Length == 0)
        {
            throw new FormatException(message: "known document requires nonempty " + field);
        }

        if (path.StartsWith(value: "content/ui/", comparisonType: StringComparison.Ordinal)
                && field is "samples" && Required(row: value, field: "sampleDataOnly").ValueKind
                        is not JsonValueKind.True)
        {
            throw new FormatException(message: "known UI format requires sampleDataOnly");
        }
    }

    private static string CompletedMedia(string path, byte[] bytes)
    {
        if (path is "assets/ui/kingdom-zombies.ico")
        {
            CompletedIcon(bytes: bytes);
        }
        else if (path.EndsWith(value: ".png", comparisonType: StringComparison.Ordinal))
        {
            (int width, int height) = CompletedPngSize(path: path);
            return CompletedPng(bytes: bytes, width: width, height: height);
        }
        else if (path.EndsWith(value: ".wav", comparisonType: StringComparison.Ordinal))
        {
            CompletedWave(bytes: bytes);
        }
        else if (path.EndsWith(value: ".tres", comparisonType: StringComparison.Ordinal)
                || path.EndsWith(value: ".tscn", comparisonType: StringComparison.Ordinal))
        {
            int bound = path is "assets/ui/InspectionTheme.tres" ? 2097152 : MaxDocumentBytes;
            if (bytes.Length > bound || !new UTF8Encoding(encoderShouldEmitUTF8Identifier: false,
                    throwOnInvalidBytes: true).GetString(bytes: bytes).StartsWith(value: "[gd_",
                            comparisonType: StringComparison.Ordinal))
            {
                throw new FormatException(message: "actual bounded native resource definition required");
            }
        }
        else if (path.EndsWith(value: ".ttf", comparisonType: StringComparison.Ordinal))
        {
            CompletedFont(bytes: bytes);
        }
        else if (path.EndsWith(value: ".svg", comparisonType: StringComparison.Ordinal))
        {
            CompletedVector(bytes: bytes);
        }
        else if (path.EndsWith(value: ".res", comparisonType: StringComparison.Ordinal))
        {
            CompletedBinary(bytes: bytes);
        }
        else
        {
            throw new FormatException(message: "unsupported named runtime media contract");
        }

        return "";
    }

    private static bool ReachesOutside(string text)
    {
        const string Reference = "url(";
        int at = text.IndexOf(value: Reference, comparisonType: StringComparison.OrdinalIgnoreCase);
        while (at >= 0)
        {
            int target = at + Reference.Length;
            if (target >= text.Length || text[target] != '#')
            {
                return true;
            }

            at = text.IndexOf(value: Reference, startIndex: target, comparisonType: StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    private static string CompletedDocumentIdentity(string path)
    {
        return path.StartsWith(value: "content/config/", comparisonType: StringComparison.Ordinal)
                || path.StartsWith(value: "content/schema/", comparisonType: StringComparison.Ordinal)
                || path.StartsWith(value: "content/text/", comparisonType: StringComparison.Ordinal)
                ? CompletedDataIdentity(path: path) : CompletedProductionIdentity(path: path);
    }

    private static string CompletedDataIdentity(string path)
    {
        return path switch
        {
            "content/config/buildings.json" => "buildings",
            "content/config/combat.json" => "DT-05",
            "content/config/food-wildlife.json" => "DT-08",
            "content/config/inventory.json" => "DT-06",
            "content/config/items.json" => "DT-04",
            "content/config/jobs.json" => "DT-07",
            "content/config/local-preferences.json" => "DT-25",
            "content/config/map-sites.json" => "DT-09",
            "content/config/portals-assaults.json" => "DT-15",
            "content/config/presentation.json" => "DT-17",
            "content/config/run.json" => "DT-01",
            "content/config/session-save.json" => "DT-16",
            "content/config/structures.json" => "DT-10",
            "content/config/survivors.json" => "DT-03",
            "content/config/time.json" => "DT-02",
            "content/config/towers.json" => "DT-11",
            "content/config/zombie-loot.json" => "DT-13",
            "content/config/zombie-progression.json" => "DT-14",
            "content/config/zombies.json" => "DT-12",
            "content/schema/fields-buildings.json" => "fields-buildings",
            "content/schema/fields-economy.json" => "fields-economy",
            "content/schema/fields-foundation.json" => "fields-foundation",
            "content/schema/fields-items-combat.json" => "fields-items-combat",
            "content/schema/fields-session.json" => "fields-session",
            "content/schema/fields-world.json" => "fields-world",
            "content/schema/fields-zombies.json" => "fields-zombies",
            "content/text/en.json" => "TXT-01",
            "content/text/expanded.json" => "TXT-02",
            _ => throw new FormatException(message: "unknown exact completed source contract"),
        };
    }

    private static string CompletedProductionIdentity(string path)
    {
        return path switch
        {
            "content/animation/bow.json" => "bow",
            "content/animation/fits-a.json" => "fits-a",
            "content/animation/fits-b.json" => "fits-b",
            "content/animation/fits-c.json" => "fits-c",
            "content/animation/locomotion-melee.json" => "locomotion-melee",
            "content/animation/work-special.json" => "work-special",
            "content/audio/events.json" => "sound-events",
            "content/audio/generated.json" => "generated-audio",
            "content/compatibility/appearance-layout.json" => "DT-24",
            "content/fixtures/audio-states.json" => "audio-states",
            "content/fixtures/crowds.json" => "crowds",
            "content/fixtures/world-states.json" => "world-states",
            "content/packs/audio-actions.json" => "audio-actions",
            "content/packs/audio-interface-ambience.json" => "audio-interface-ambience",
            "content/packs/bodies-a.json" => "bodies-a",
            "content/packs/bodies-b.json" => "bodies-b",
            "content/packs/bodies-c.json" => "bodies-c",
            "content/packs/camp-access.json" => "camp-access",
            "content/packs/camp-buildings.json" => "camp-buildings",
            "content/packs/common.json" => "common",
            "content/packs/compatibility.json" => "compatibility",
            "content/packs/corpses-wildlife.json" => "corpses-wildlife",
            "content/packs/defenses.json" => "defenses",
            "content/packs/delivery.json" => "delivery",
            "content/packs/effects-portals.json" => "effects-portals",
            "content/packs/guards.json" => "guards",
            "content/packs/items-01-10.json" => "items-01-10",
            "content/packs/items-11-24.json" => "items-11-24",
            "content/packs/items-25-30.json" => "items-25-30",
            "content/packs/main-buildings.json" => "main-buildings",
            "content/packs/player-identities.json" => "player-identities",
            "content/packs/scale-pilot.json" => "scale-pilot",
            "content/packs/text-data.json" => "text-data",
            "content/packs/tracer.json" => "tracer",
            "content/packs/ui-camp.json" => "ui-camp",
            "content/packs/ui-identity.json" => "ui-identity",
            "content/packs/ui-inventory.json" => "ui-inventory",
            "content/packs/ui-kit.json" => "ui-kit",
            "content/packs/ui-legacy-stash.json" => "ui-legacy-stash",
            "content/packs/ui-map-warnings.json" => "ui-map-warnings",
            "content/packs/ui-session.json" => "ui-session",
            "content/packs/ui-settings.json" => "ui-settings",
            "content/packs/world.json" => "world",
            "content/ui/camp-panels.json" => "camp-panels",
            "content/ui/inventory.json" => "inventory-layouts",
            "content/ui/legacy-stash-targets.json" => "legacy-stash-target-layouts",
            "content/ui/map-spectator-warnings.json" => "map-spectator-warnings",
            "content/ui/session-save-outcomes.json" => "session-save-outcomes",
            "content/ui/settings-errors.json" => "settings-errors",
            "content/world/defense-assemblies.json" => "defense-assemblies",
            "content/world/ground.json" => "world-ground",
            "content/world/main-assemblies.json" => "main-assemblies",
            "content/world/map.json" => "world-map",
            "content/world/portal-assemblies.json" => "portal-assemblies",
            _ => throw new FormatException(message: "unknown exact completed source contract"),
        };
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using KingdomZombies.Core;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Inspection.Character;

/// <summary>Reads, validates and merges the definitions the character preview fits and animates.</summary>
internal static class CharacterJson
{
    internal static string Text(JsonElement value, string name)
    {
        return value.GetProperty(propertyName: name).GetString()
                ?? throw new InvalidDataException(message: "CHARACTER_TEXT " + name);
    }

    internal static JsonElement FindPose(JsonElement body, string id)
    {
        return body.GetProperty(propertyName: "poses").EnumerateArray().First(predicate: value =>
                StringComparer.Ordinal.Equals(x: Text(value: value, name: "id"), y: id));
    }

    internal static void ValidateValue(JsonElement value)
    {
        if (value.ValueKind is JsonValueKind.Object)
        {
            var keys = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in value.EnumerateObject())
            {
                if (!keys.Add(item: property.Name))
                {
                    throw new InvalidDataException(message: "CHARACTER_DUPLICATE_KEY");
                }

                ValidateValue(value: property.Value);
            }
        }
        else if (value.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement element in value.EnumerateArray())
            {
                ValidateValue(value: element);
            }
        }
        else if (value.ValueKind is JsonValueKind.Number && !double.IsFinite(d: value.GetDouble()))
        {
            throw new InvalidDataException(message: "CHARACTER_NONFINITE");
        }
    }

    internal static void ValidateFitting(JsonElement root)
    {
        foreach (JsonElement body in root.GetProperty(propertyName: "bodies").EnumerateArray())
        {
            JsonElement bodyWidth = body.GetProperty(propertyName: "width");
            if (bodyWidth.ValueKind is not JsonValueKind.Number || !bodyWidth.TryGetInt32(value: out int count)
                    || count is < 2 or > 16)
            {
                throw new InvalidDataException(message: "CHARACTER_FIT_WIDTH body");
            }

            if (body.TryGetProperty(propertyName: "componentWidths", value: out JsonElement widths))
            {
                foreach (JsonProperty width in widths.EnumerateObject())
                {
                    if (width.Value.ValueKind is not JsonValueKind.Number
                            || !width.Value.TryGetInt32(value: out int value) || value is < 1 or > 16)
                    {
                        throw new InvalidDataException(message: "CHARACTER_FIT_WIDTH " + width.Name);
                    }
                }
            }

            foreach (JsonElement pose in body.GetProperty(propertyName: "poses").EnumerateArray())
            {
                if (pose.TryGetProperty(propertyName: "unlinkedRotation", value: out JsonElement rotation))
                {
                    double angle = rotation.GetDouble();
                    double turns = angle / (Math.PI / 2);
                    if (!double.IsFinite(d: angle) || Math.Abs(value: turns) > 2
                            || Math.Abs(value: turns - Math.Round(a: turns)) > 0.000001)
                    {
                        throw new InvalidDataException(message: "CHARACTER_FIT_ROTATION "
                                + Text(value: body, name: "id") + " " + Text(value: pose, name: "id"));
                    }
                }
            }
        }
    }

    internal static JsonElement ReadProfile(Func<string, byte[]?> read, string profile)
    {
        JsonElement fits = CharacterPreview.ReadDefinition(
                bytes: read(arg: "content/animation/fits-" + profile + ".json")
                        ?? throw new InvalidDataException(message: "CHARACTER_FITS_MISSING " + profile),
                expectedId: "fits-" + profile);
        JsonElement bodies = CharacterPreview.ReadDefinition(
                bytes: read(arg: "content/packs/bodies-" + profile + ".json")
                        ?? throw new InvalidDataException(message: "CHARACTER_BODIES_MISSING " + profile),
                expectedId: "bodies-" + profile);
        string atlas = "res://assets/characters/bodies-" + profile + ".png";
        if (!StringComparer.Ordinal.Equals(x: Text(value: bodies.GetProperty(propertyName: "atlas"),
                name: "path"), y: atlas))
        {
            throw new InvalidDataException(message: "CHARACTER_PROFILE_ATLAS " + profile);
        }

        string[] expected = profile is "a" ? ["CH-01", "CH-02", "CH-03"]
                : profile is "b" ? ["CH-04", "CH-05", "CH-08"] : ["CH-06", "CH-07"];
        string[] actual = [.. bodies.GetProperty(propertyName: "bodies").EnumerateArray()
                .Select(selector: value => Text(value: value, name: "id"))];
        string[] fitted = [.. fits.GetProperty(propertyName: "bodies").EnumerateArray()
                .Select(selector: value => Text(value: value, name: "id"))];
        if (!actual.SequenceEqual(second: expected, comparer: StringComparer.Ordinal)
                || !fitted.SequenceEqual(second: expected, comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "CHARACTER_PROFILE_BODIES " + profile);
        }

        return JsonSerializer.SerializeToElement(value: new { fits, bodies, atlas });
    }

    internal static JsonElement MergeFits(JsonElement[] profiles)
    {
        JsonElement first = profiles[0].GetProperty(propertyName: "fits");
        return JsonSerializer.SerializeToElement(value: new
        {
            bodies = profiles.SelectMany(selector: value => value.GetProperty(propertyName: "fits")
                    .GetProperty(propertyName: "bodies").EnumerateArray()).OrderBy(
                            keySelector: value => Text(value: value, name: "id"), comparer: StringComparer.Ordinal),
            slots = first.GetProperty(propertyName: "slots"),
            items = first.GetProperty(propertyName: "items"),
        });
    }

    internal static JsonElement MergeBodies(JsonElement[] profiles)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            parts = profiles.SelectMany(selector: value => value.GetProperty(propertyName: "bodies")
                    .GetProperty(propertyName: "parts").EnumerateArray()),
            atlases = profiles.SelectMany(selector: profile => profile.GetProperty(propertyName: "bodies")
                    .GetProperty(propertyName: "bodies").EnumerateArray().Select(selector: body =>
                            new KeyValuePair<string, string>(key: Text(value: body, name: "id"),
                                    value: Text(value: profile, name: "atlas"))))
                    .ToDictionary(keySelector: value => value.Key, elementSelector: value => value.Value,
                            comparer: StringComparer.Ordinal),
        });
    }

    internal static CharacterPresentation ReadPresentation(Func<string, byte[]?> read)
    {
        byte[] animation = read(arg: "content/animation/locomotion-melee.json")
                ?? throw new InvalidDataException(message: "ANIMATION_MISSING content/animation/locomotion-melee.json");
        JsonElement definition = CharacterPreview.ReadDefinition(bytes: animation, expectedId: "locomotion-melee");
        string[] expected = ["content/config/items.json", "content/config/combat.json", "content/animation/fits-a.json",
            "content/packs/bodies-a.json", "assets/characters/bodies-a.png", "content/animation/fits-b.json",
            "content/packs/bodies-b.json", "assets/characters/bodies-b.png", "content/animation/fits-c.json",
            "content/packs/bodies-c.json", "assets/characters/bodies-c.png"];
        if (!definition.GetProperty(propertyName: "bindings").EnumerateArray().Select(selector: binding =>
                ContentPack.ResourcePath(path: Text(value: binding, name: "path"))).SequenceEqual(second: expected,
                        comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "ANIMATION_BINDING_SET");
        }

        foreach (JsonElement binding in definition.GetProperty(propertyName: "bindings").EnumerateArray())
        {
            string path = ContentPack.ResourcePath(path: Text(value: binding, name: "path"));
            byte[] value = read(arg: path) ?? throw new InvalidDataException(message: "ANIMATION_BINDING " + path);
            if (value.Length is 0 or > 16777216 || !StringComparer.Ordinal.Equals(
                    x: Convert.ToHexStringLower(inArray: SHA256.HashData(source: value)),
                    y: Text(value: binding, name: "sha256")))
            {
                throw new InvalidDataException(message: "ANIMATION_BINDING_HASH " + path);
            }
        }

        byte[] bow = read(arg: "content/animation/bow.json")
                ?? throw new InvalidDataException(message: "BOW_MISSING content/animation/bow.json");
        JsonElement bowDefinition = CharacterPreview.ReadDefinition(bytes: bow, expectedId: "bow");
        string[] bowPaths = ["content/config/items.json", "content/config/combat.json", "assets/common/donor-kit.png"];
        if (!bowDefinition.GetProperty(propertyName: "bindings").EnumerateArray().Select(selector: binding =>
                ContentPack.ResourcePath(path: Text(value: binding, name: "path"))).SequenceEqual(
                        second: bowPaths, comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "BOW_BINDING_SET");
        }

        foreach (JsonElement binding in bowDefinition.GetProperty(propertyName: "bindings").EnumerateArray())
        {
            string path = ContentPack.ResourcePath(path: Text(value: binding, name: "path"));
            byte[] value = read(arg: path) ?? throw new InvalidDataException(message: "BOW_BINDING " + path);
            if (value.Length is 0 or > 16777216 || !StringComparer.Ordinal.Equals(
                    x: Convert.ToHexStringLower(inArray: SHA256.HashData(source: value)),
                    y: Text(value: binding, name: "sha256")))
            {
                throw new InvalidDataException(message: "BOW_BINDING_HASH " + path);
            }
        }

        return new CharacterPresentation(animation: animation, items: read(arg: "content/config/items.json")
                ?? throw new InvalidDataException(message: "ANIMATION_ITEMS_MISSING"),
                combat: read(arg: "content/config/combat.json")
                        ?? throw new InvalidDataException(message: "ANIMATION_COMBAT_MISSING"), bow: bow);
    }

    internal static JsonElement ReadWork(Func<string, byte[]?> read)
    {
        JsonElement work = CharacterPreview.ReadDefinition(bytes: read(arg: "content/animation/work-special.json")
                ?? throw new InvalidDataException(message: "WORK_MISSING"), expectedId: "work-special");
        JsonElement atlas = work.GetProperty(propertyName: "atlas");
        string path = ContentPack.ResourcePath(path: Text(value: atlas, name: "path"));
        if (path is not "assets/characters/work-special.png")
        {
            throw new InvalidDataException(message: "WORK_ATLAS_PATH");
        }

        byte[] pixels = read(arg: path) ?? throw new InvalidDataException(message: "WORK_ATLAS_MISSING");
        if (pixels.Length is 0 or > 16777216 || !StringComparer.Ordinal.Equals(
                x: Convert.ToHexStringLower(inArray: SHA256.HashData(source: pixels)),
                y: Text(value: atlas, name: "sha256")))
        {
            throw new InvalidDataException(message: "WORK_ATLAS_HASH");
        }

        if (Text(value: work, name: "clock") is not "explicit-elapsed-only"
                || atlas.GetProperty(propertyName: "width").GetInt32() != 128
                || atlas.GetProperty(propertyName: "height").GetInt32() != 64
                || work.GetProperty(propertyName: "burst").GetProperty(propertyName: "damage").GetInt32() != 0
                || work.GetProperty(propertyName: "burst").GetProperty(propertyName: "slowdown").GetInt32() != 0
                || work.GetProperty(propertyName: "burst").GetProperty(propertyName: "blocksMovement").GetBoolean()
                || !work.GetProperty(propertyName: "burst").GetProperty(propertyName: "corpseIndependent").GetBoolean())
        {
            throw new InvalidDataException(message: "WORK_CONTRACT");
        }

        ValidateWork(work: work);
        return work;
    }

    internal static void ValidateWork(JsonElement work)
    {
        string[] names = ["Sit", "Stand", "Gather", "Put away", "Build", "Hammer", "Repair", "Chop", "Pickup",
            "Carry", "Deliver", "Stash", "Equip", "Eat", "Spit", "Burst"];
        if (!work.GetProperty(propertyName: "actions").EnumerateArray().Select(selector: clip =>
                Text(value: clip, name: "id")).SequenceEqual(second: names, comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "WORK_ACTIONS");
        }

        foreach (JsonElement clip in work.GetProperty(propertyName: "actions").EnumerateArray())
        {
            ValidateWorkClip(clip: clip);
        }

        var keys = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement part in work.GetProperty(propertyName: "components").EnumerateArray())
        {
            JsonElement rect = part.GetProperty(propertyName: "atlasRect");
            if (!keys.Add(item: Text(value: part, name: "key")) || rect.GetArrayLength() != 4
                    || rect[0].GetInt32() < 0 || rect[1].GetInt32() < 0 || rect[2].GetInt32() is < 1 or > 32
                    || rect[3].GetInt32() is < 1 or > 32 || rect[0].GetInt32() + rect[2].GetInt32() > 128
                    || rect[1].GetInt32() + rect[3].GetInt32() > 64)
            {
                throw new InvalidDataException(message: "WORK_COMPONENT");
            }
        }

        JsonElement spit = work.GetProperty(propertyName: "spit");
        string[] expected = ["hammer", "spit.0", "spit.1", "spit.2", "spit.3", "splash.0", "splash.1", "splash.2",
            "splash.3", "stain.0", "stain.1", "stain.2", "stain.3", "axe.0", "axe.1", "axe.2", "axe.3"];
        if (!keys.SetEquals(other: expected) || spit.GetProperty(propertyName: "speedUnitsPerSecond").GetDouble() != 8
                || spit.GetProperty(propertyName: "intervalSeconds").GetDouble() != 3
                || spit.GetProperty(propertyName: "lifetimeSeconds").GetDouble() != 3
                || !spit.GetProperty(propertyName: "stopAtFirstEligibleHit").GetBoolean()
                || spit.GetProperty(propertyName: "areaDamage").GetBoolean()
                || spit.GetProperty(propertyName: "lingeringEffect").GetBoolean())
        {
            throw new InvalidDataException(message: "WORK_SPIT");
        }
    }

    internal static void ValidateWorkClip(JsonElement clip)
    {
        JsonElement samples = clip.GetProperty(propertyName: "samples");
        string body = Text(value: clip, name: "id") is "Spit" ? "CH-06"
                : Text(value: clip, name: "id") is "Burst" ? "CH-08" : "CH-01";
        if (!StringComparer.Ordinal.Equals(x: Text(value: clip, name: "body"), y: body)
                || samples.GetArrayLength() is < 1 or > 8 || samples.EnumerateArray().Any(predicate: sample =>
                        sample.GetProperty(propertyName: "duration").GetDouble() is < 0.05 or > 6
                                || Math.Abs(value: sample.GetProperty(propertyName: "angle").GetDouble()) > Math.PI
                                || Text(value: sample, name: "pose") is not ("idle" or "sit" or "gather" or "carry"
                                        or "recover" or "windup" or "strike" or "eat" or "aim" or "hit"
                                        or "collapse-a" or "collapse-b" or "corpse"))
                || Math.Abs(value: samples.EnumerateArray().Sum(selector: sample => sample.GetProperty(
                        propertyName: "duration").GetDouble()) - clip.GetProperty(propertyName: "duration")
                                .GetDouble()) > 0.000000001)
        {
            throw new InvalidDataException(message: "WORK_TIMING");
        }

        JsonElement effect = clip.GetProperty(propertyName: "event");
        if (effect.ValueKind is JsonValueKind.Object && (effect.GetProperty(propertyName: "time").GetDouble() < 0
                || effect.GetProperty(propertyName: "time").GetDouble() > clip.GetProperty(
                        propertyName: "duration").GetDouble() || Text(value: effect, name: "sound")
                                is not ("AU-08" or "AU-12" or "AU-13" or "AU-18" or "AU-19" or "AU-29" or "AU-30")))
        {
            throw new InvalidDataException(message: "WORK_EVENT");
        }
    }
}

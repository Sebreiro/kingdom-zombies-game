using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace KingdomZombies.Inspection.Building;

/// <summary>Validates the main-building and defense definition documents.</summary>
internal sealed class BuildingChecks
{
    internal BuildingChecks(JsonElement art, JsonElement assemblies, JsonElement access, string identity)
    {
        _art = art;
        _assemblies = assemblies;
        _access = access;
        _identity = identity;
    }

    internal void ValidateDefinitions()
    {
        if (_identity.Length is 0 or > 80 || _art.GetProperty(propertyName: "id").GetString() is not "main-buildings"
                || _assemblies.GetProperty(propertyName: "id").GetString() is not "main-assemblies"
                || _access.GetProperty(propertyName: "id").GetString() is not "camp-access"
                || BuildingJson.Text(value: _art.GetProperty(propertyName: "atlas"), name: "path")
                        is not "res://assets/buildings/main-tiers.png")
        {
            throw new InvalidDataException(message: "BUILDING_RESOURCE_BINDING");
        }

        JsonElement tiers = _assemblies.GetProperty(propertyName: "tierDefinitions");
        JsonElement layouts = _access.GetProperty(propertyName: "layouts");
        if (tiers.GetArrayLength() != 3 || layouts.GetArrayLength() != 3
                || _assemblies.GetProperty(propertyName: "samples").GetArrayLength() != 12)
        {
            throw new InvalidDataException(message: "BUILDING_DEFINITION_COUNT");
        }

        for (int index = 0; index < 3; index++)
        {
            int capacity = BuildingPreview.FunctionalCapacity(completedTier: index + 1, requestedTier: index + 1,
                    progress: 0);
            if (tiers[index].GetProperty(propertyName: "tier").GetInt32() != index + 1
                    || layouts[index].GetProperty(propertyName: "seats").GetArrayLength() != capacity
                    || tiers[index].GetProperty(propertyName: "attachments").GetArrayLength()
                            != BuildingPreview.FunctionalGuards(completedTier: index + 1, requestedTier: index + 1,
                                    progress: 0))
            {
                throw new InvalidDataException(message: "BUILDING_FUNCTIONAL_LAYOUT");
            }
        }
    }

    internal void ValidateDefenseDefinitions()
    {
        BuildingJson.ValidateValue(value: _art);
        BuildingJson.ValidateValue(value: _assemblies);
        BuildingJson.ValidateValue(value: _access);
        BuildingJson.RequireDefense(valid: _identity.Length is > 0 and <= 80 && _identity.IsNormalized(
                normalizationForm: NormalizationForm.FormC), diagnostic: "IDENTITY");
        foreach ((JsonElement value, string id) in new[] { (_art, "defenses"), (_assemblies, "defense-assemblies"),
                (_access, "guards") })
        {
            BuildingJson.RequireDefense(valid: StringComparer.Ordinal.Equals(x: BuildingJson.Text(value: value,
                    name: "id"), y: id)
                    && value.GetProperty(propertyName: "schemaVersion").GetInt32() == 1
                    && value.GetProperty(propertyName: "version").GetInt32() == 1, diagnostic: "DEFINITION_ID");
        }

        BuildingJson.RequireDefense(valid: _art.GetProperty(propertyName: "logicalPixelsPerWorldPixel").GetInt32() == 1,
                diagnostic: "DENSITY");
        ValidateDefenseParts(pack: _art, width: 1024, height: 512, count: 46);
        ValidateDefenseParts(pack: _access, width: 256, height: 64, count: 11);
        ValidateDefenseGuard();
        ValidateDefenseTiers();
        ValidateDefenseSamples();
        ValidateDefenseBindings();
    }

    internal static void ValidateDefenseMedia(Func<string, byte[]?> read, JsonElement atlas, string expected,
            int width, int height)
    {
        BuildingJson.RequireDefense(valid: StringComparer.Ordinal.Equals(x: BuildingJson.Text(value: atlas,
                name: "path"),
                y: "res://" + expected), diagnostic: "MEDIA_PATH");
        byte[] data = read(arg: expected) ?? throw new InvalidDataException(message: "DEFENSE_MEDIA_MISSING "
                + expected);
        BuildingJson.RequireDefense(valid: data.Length is >= 33 and <= 8388608
                && data.AsSpan(start: 0, length: 8).SequenceEqual(other: new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
                && BinaryPrimitives.ReadInt32BigEndian(source: data.AsSpan(start: 16, length: 4)) == width
                && BinaryPrimitives.ReadInt32BigEndian(source: data.AsSpan(start: 20, length: 4)) == height,
                diagnostic: "MEDIA_DIMENSIONS");
        BuildingJson.RequireDefense(valid: StringComparer.Ordinal.Equals(
                x: Convert.ToHexStringLower(inArray: SHA256.HashData(source: data)),
                y: BuildingJson.Text(value: atlas, name: "sha256")), diagnostic: "MEDIA_HASH");
    }

    private readonly JsonElement _art;
    private readonly JsonElement _assemblies;
    private readonly JsonElement _access;
    private readonly string _identity;

    private static void ValidateDefenseParts(JsonElement pack, int width, int height, int count)
    {
        JsonElement size = pack.GetProperty(propertyName: "atlas").GetProperty(propertyName: "size");
        BuildingJson.RequireDefense(valid: size.GetArrayLength() == 2 && size[0].GetInt32() == width
                && size[1].GetInt32() == height, diagnostic: "ATLAS_SIZE");
        JsonElement parts = pack.GetProperty(propertyName: "parts");
        BuildingJson.RequireDefense(valid: parts.GetArrayLength() == count, diagnostic: "PART_COUNT");
        var keys = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement part in parts.EnumerateArray())
        {
            string key = BuildingJson.Text(value: part, name: "key");
            BuildingJson.RequireDefense(valid: key.Length is > 0 and < 80 && key.IsNormalized(
                    normalizationForm: NormalizationForm.FormC) && keys.Add(item: key), diagnostic: "PART_ID");
            JsonElement rect = part.GetProperty(propertyName: "atlasRect");
            BuildingJson.RequireDefense(valid: rect.GetArrayLength() == 4, diagnostic: "PART_RECT");
            int x = rect[0].GetInt32();
            int y = rect[1].GetInt32();
            int w = rect[2].GetInt32();
            int h = rect[3].GetInt32();
            BuildingJson.RequireDefense(valid: w is > 0 and <= 160 && h is > 0 and <= 88 && x >= 0 && y >= 0
                    && x <= width - w && y <= height - h, diagnostic: "PART_BOUNDS");
        }
    }

    private void ValidateDefenseGuard()
    {
        JsonElement timing = _access.GetProperty(propertyName: "timing");
        foreach ((string key, double expected) in new[] { ("start", 0d), ("stop", 0.625), ("sampleRate", 8d),
                ("interval", 1.4), ("release", 0.25), ("arrowLifetime", 0.375), ("arrowSpeed", 72d) })
        {
            BuildingJson.RequireDefense(valid: timing.GetProperty(propertyName: key).GetDouble() == expected,
                    diagnostic: "GUARD_TIMING");
        }

        JsonElement frames = _access.GetProperty(propertyName: "frames");
        BuildingJson.RequireDefense(valid: frames.GetArrayLength() == 5, diagnostic: "GUARD_FRAMES");
        for (int index = 0; index < 5; index++)
        {
            JsonElement frame = frames[index];
            string suffix = index.ToString(provider: CultureInfo.InvariantCulture);
            BuildingJson.RequireDefense(valid: frame.GetProperty(propertyName: "time").GetDouble() == index * 0.125
                    && StringComparer.Ordinal.Equals(x: BuildingJson.Text(value: frame, name: "body"),
                            y: "torso-" + suffix)
                    && StringComparer.Ordinal.Equals(x: BuildingJson.Text(value: frame, name: "arms"),
                            y: "arms-" + suffix),
                    diagnostic: "GUARD_FRAME_BINDING");
            int anchor = index == 0 ? 11 : index == 4 ? 9 : 10;
            BuildingJson.DefensePair(pair: frame.GetProperty(propertyName: "anchor"), first: anchor, second: 21,
                    diagnostic: "GUARD_ANCHOR");
            BuildingJson.DefensePair(pair: frame.GetProperty(propertyName: "shoulder"), first: anchor, second: 10,
                    diagnostic: "GUARD_SHOULDER");
            _ = BuildingJson.DefensePart(pack: _access, key: BuildingJson.Text(value: frame, name: "body"));
            _ = BuildingJson.DefensePart(pack: _access, key: BuildingJson.Text(value: frame, name: "arms"));
        }

        _ = BuildingJson.DefensePart(pack: _access, key: "arrow");
        ValidateDefenseOwnership();
    }

    private void ValidateDefenseOwnership()
    {
        JsonElement ownership = _access.GetProperty(propertyName: "ownership");
        foreach (string name in new[] { "inventory", "corpse", "loot", "bowDurability" })
        {
            BuildingJson.RequireDefense(valid: !ownership.GetProperty(propertyName: name).GetBoolean(),
                    diagnostic: "GUARD_OWNERSHIP");
        }

        BuildingJson.RequireDefense(valid: ownership.GetProperty(propertyName: "populationUse").GetInt32() == 0
                && BuildingJson.Text(value: ownership, name: "ammo") is "unlimited-intrinsic"
                && ownership.GetProperty(propertyName: "targets").GetArrayLength() == 1
                && ownership.GetProperty(propertyName: "targets")[0].GetString() is "zombie",
                diagnostic: "GUARD_OWNERSHIP");
        JsonElement aim = _access.GetProperty(propertyName: "aim");
        BuildingJson.RequireDefense(valid: aim.GetProperty(propertyName: "minimum").GetDouble() == -1.3
                && aim.GetProperty(propertyName: "maximum").GetDouble() == 1.3
                && aim.GetProperty(propertyName: "bodyRotation").GetDouble() == 0
                && aim.GetProperty(propertyName: "sourceBowInArmLayer").GetBoolean()
                && !aim.GetProperty(propertyName: "extraBow").GetBoolean(), diagnostic: "GUARD_AIM");
        BuildingJson.DefensePair(pair: aim.GetProperty(propertyName: "releaseOffset"), first: 12, second: 0,
                diagnostic: "GUARD_RELEASE");
    }

    private void ValidateDefenseTiers()
    {
        JsonElement tiers = _assemblies.GetProperty(propertyName: "tierDefinitions");
        JsonElement artTiers = _art.GetProperty(propertyName: "tiers");
        BuildingJson.RequireDefense(valid: tiers.GetArrayLength() == 6 && artTiers.GetArrayLength() == 6,
                diagnostic: "TIER_COUNT");
        int[] widths = [32, 32, 48, 44, 72, 96];
        int[] heights = [35, 43, 48, 48, 64, 80];
        for (int index = 0; index < 6; index++)
        {
            JsonElement row = tiers[index];
            JsonElement art = artTiers[index];
            string kind = index < 3 ? "wall" : "tower";
            int tier = index % 3 + 1;
            string key = kind + "-" + tier.ToString(provider: CultureInfo.InvariantCulture);
            BuildingJson.RequireDefense(valid: StringComparer.Ordinal.Equals(x: BuildingJson.Text(value: row,
                    name: "id"), y: key)
                    && StringComparer.Ordinal.Equals(x: BuildingJson.Text(value: row, name: "kind"), y: kind)
                    && row.GetProperty(propertyName: "tier").GetInt32() == tier
                    && art.GetProperty(propertyName: "tier").GetInt32() == tier
                    && StringComparer.Ordinal.Equals(x: BuildingJson.Text(value: art, name: "material"),
                            y: tier == 1 ? "wood" : tier == 2 ? "reinforced-wood" : "metal-reinforced"),
                    diagnostic: "TIER_ID");
            BuildingJson.DefensePair(pair: art.GetProperty(propertyName: "footprint"), first: widths[index],
                    second: heights[index], diagnostic: "FOOTPRINT");
            foreach (string state in new[] { "intact", "damage-light", "damage-heavy", "destroyed" })
            {
                JsonElement part = BuildingJson.DefensePart(pack: _art, key: BuildingJson.Text(value: art.GetProperty(
                        propertyName: "states"), name: state));
                BuildingJson.DefenseRectSize(part: part, width: widths[index], height: heights[index]);
            }

            ValidateDefenseTierGeometry(row: row, index: index, width: widths[index], height: heights[index]);
            ValidateDefenseSockets(row: row, index: index, width: widths[index], height: heights[index]);
        }
    }

    private void ValidateDefenseTierGeometry(JsonElement row, int index, int width, int height)
    {
        int[] health = [250, 900, 2200, 300, 800, 1600];
        int[] price = [20, 60, 140, 40, 90, 180];
        int[] work = [20, 35, 50, 30, 45, 60];
        int[] rebuild = [20, 80, 220, 40, 130, 310];
        BuildingJson.RequireDefense(valid: row.GetProperty(propertyName: "health").GetInt32() == health[index]
                && row.GetProperty(propertyName: "price").GetInt32() == price[index]
                && row.GetProperty(propertyName: "workSeconds").GetInt32() == work[index]
                && row.GetProperty(propertyName: "rebuildPrice").GetInt32() == rebuild[index],
                diagnostic: "BASELINE");
        JsonElement rect = row.GetProperty(propertyName: "collision").GetProperty(propertyName: "rect");
        BuildingJson.RequireDefense(valid: rect.GetArrayLength() == 4 && rect[0].GetInt32() == width / 2 - 4
                && rect[1].GetInt32() == 8 && rect[2].GetInt32() == 8 && rect[3].GetInt32() == height - 8,
                diagnostic: "COLLISION");
        BuildingJson.RequireDefense(valid: StringComparer.Ordinal.Equals(x: BuildingJson.Text(value: row.GetProperty(
                propertyName: "collision"), name: "factionBlocker"), y: index < 3 ? "zombies-only" : "none"),
                diagnostic: "FACTION_BLOCKER");
        BuildingJson.DefensePair(pair: row.GetProperty(propertyName: "workAnchor"), first: width / 2,
                second: height - 2,
                diagnostic: "WORK_ANCHOR");
        string key = BuildingJson.Text(value: row, name: "id");
        BuildingJson.DefenseRectSize(part: BuildingJson.DefensePart(pack: _art, key: key + "-frame"), width: width,
                height: height);
        BuildingJson.DefenseRectSize(part: BuildingJson.DefensePart(pack: _art, key: key + "-frame-damaged"),
                width: width, height: height);
        _ = BuildingJson.DefensePart(pack: _art, key: BuildingJson.Text(value: row, name: "sitePart"));
    }

    private void ValidateDefenseSamples()
    {
        string[] ids = ["unbuilt", "available", "tree-blocked", "portal-blocked", "main-tier-blocked",
            "unaffordable", "new-frame", "damaged-unfinished", "intact", "damage-light", "damage-heavy",
            "upgrade-paid", "upgrade-complete", "repair-paid", "repair-complete", "unsafe-waiting",
            "no-worker-waiting", "destroyed", "rebuild-paid", "rebuild-complete", "restore-destroyed",
            "restore-upgrade"];
        JsonElement samples = _assemblies.GetProperty(propertyName: "samples");
        BuildingJson.RequireDefense(valid: samples.GetArrayLength() == ids.Length, diagnostic: "SAMPLE_COUNT");
        for (int index = 0; index < ids.Length; index++)
        {
            JsonElement sample = samples[index];
            string id = BuildingJson.Text(value: sample, name: "id");
            BuildingJson.RequireDefense(valid: StringComparer.Ordinal.Equals(x: id, y: ids[index])
                    && BuildingJson.Text(value: sample,
                            name: "label").Length is > 0 and < 100, diagnostic: "SAMPLE_ID");
            double progress = sample.GetProperty(propertyName: "progress").GetDouble();
            double hp = sample.GetProperty(propertyName: "hpRatio").GetDouble();
            BuildingJson.RequireDefense(valid: double.IsFinite(d: progress) && progress is >= 0 and <= 1
                    && double.IsFinite(d: hp) && hp is >= 0 and <= 1, diagnostic: "SAMPLE_NUMBER");
            BuildingJson.RequireDefense(valid: sample.GetProperty(propertyName: "site").GetBoolean() == (index is < 6)
                    && sample.GetProperty(propertyName: "newConstruction").GetBoolean() == (index is 6 or 7 or 18)
                    && sample.GetProperty(propertyName: "defeated").GetBoolean() == (index is 17 or 20)
                    && sample.GetProperty(propertyName: "quiet").GetBoolean() == (index is 20 or 21)
                    && sample.GetProperty(propertyName: "waiting").GetBoolean() == (index is 15 or 16),
                    diagnostic: "SAMPLE_STATE");
            BuildingJson.RequireDefense(valid: BuildingJson.Text(value: sample, name: "visual") is "intact"
                    or "damage-light" or "damage-heavy" or "destroyed"
                    && BuildingJson.Text(value: sample, name: "work") is "none" or "build"
                            or "repair" or "upgrade" or "rebuild", diagnostic: "SAMPLE_KIND");
        }
    }

    private void ValidateDefenseBindings()
    {
        BuildingJson.RequireDefense(valid: _assemblies.GetProperty(propertyName: "sampleDataOnly").GetBoolean()
                && BuildingJson.Text(value: _assemblies, name: "artPack") is "res://content/packs/defenses.json"
                && BuildingJson.Text(value: _assemblies, name: "guardPack") is "res://content/packs/guards.json",
                diagnostic: "PACK_REFERENCE");
        JsonElement bindings = _assemblies.GetProperty(propertyName: "resourceBindings");
        foreach ((string key, JsonElement pack) in new[] { ("defenses", _art), ("guards", _access) })
        {
            JsonElement atlas = pack.GetProperty(propertyName: "atlas");
            JsonElement bound = bindings.GetProperty(propertyName: key);
            BuildingJson.RequireDefense(valid: StringComparer.Ordinal.Equals(x: BuildingJson.Text(value: atlas,
                    name: "path"),
                    y: BuildingJson.Text(value: bound, name: "path")) && StringComparer.Ordinal.Equals(
                            x: BuildingJson.Text(value: atlas, name: "sha256"),
                            y: BuildingJson.Text(value: bound, name: "sha256")),
                    diagnostic: "RESOURCE_BINDING");
        }

        JsonElement restore = _assemblies.GetProperty(propertyName: "restoration");
        BuildingJson.RequireDefense(valid: !restore.GetProperty(propertyName: "replayAttack").GetBoolean()
                && !restore.GetProperty(propertyName: "replayDestruction").GetBoolean()
                && restore.GetProperty(propertyName: "previousCompletedTierPermanent").GetBoolean()
                && restore.GetProperty(propertyName: "newGuardsOnlyAtProgressOne").GetBoolean(),
                diagnostic: "RESTORATION");
    }

    private static void ValidateDefenseSockets(JsonElement row, int index, int width, int height)
    {
        JsonElement sockets = row.GetProperty(propertyName: "sockets");
        int tier = index % 3 + 1;
        BuildingJson.RequireDefense(valid: sockets.GetArrayLength() == (index < 3 ? 0 : tier),
                diagnostic: "GUARD_COUNT");
        var positions = new HashSet<string>(comparer: StringComparer.Ordinal);
        int slot = 0;
        foreach (JsonElement socket in sockets.EnumerateArray())
        {
            BuildingJson.RequireDefense(valid: StringComparer.Ordinal.Equals(x: BuildingJson.Text(value: socket,
                    name: "id"),
                    y: "guard-" + slot.ToString(provider: CultureInfo.InvariantCulture))
                    && socket.GetProperty(propertyName: "phase").GetDouble()
                            == slot * 0.45 && socket.GetProperty(propertyName: "facing").GetInt32()
                                    == (slot % 2 == 0 ? 1 : -1), diagnostic: "SOCKET_ID");
            JsonElement position = socket.GetProperty(propertyName: "position");
            BuildingJson.RequireDefense(valid: position.GetArrayLength() == 2 && position[0].GetInt32() is >= 10
                    && position[0].GetInt32() <= width - 10 && position[1].GetInt32() >= 0
                    && position[1].GetInt32() < height / 2 && positions.Add(item: position[0].GetInt32().ToString(
                            provider: CultureInfo.InvariantCulture) + ":" + position[1].GetInt32().ToString(
                                    provider: CultureInfo.InvariantCulture)),
                    diagnostic: "SOCKET_POSITION");
            BuildingJson.DefensePair(pair: socket.GetProperty(propertyName: "projectileOrigin"), first: 12, second: -11,
                    diagnostic: "PROJECTILE_ORIGIN");
            slot++;
        }

        BuildingJson.RequireDefense(valid: row.GetProperty(propertyName: "range").GetInt32()
                == (index < 3 ? 0 : 16 + tier * 4)
                && row.GetProperty(propertyName: "arrowDamage").GetInt32() == (index < 3 ? 0 : 8 + tier * 6),
                diagnostic: "ATTACK_PROFILE");
    }
}

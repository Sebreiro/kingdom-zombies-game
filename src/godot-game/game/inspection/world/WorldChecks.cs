using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace KingdomZombies.Inspection.World;

/// <summary>Checks the authored world, effect and portal documents of the world preview against their rules.</summary>
internal sealed class WorldChecks
{
    internal const string PortalShader = "shader_type canvas_item;\nuniform float preview_time = 0.0;\n"
            + "uniform vec4 tint : source_color = vec4(0.27,0.17,0.35,1.0);\n"
            + "void fragment(){ vec2 p=(UV-vec2(0.5))*vec2(2.0,1.4); float d=length(p); "
            + "float bands=step(0.52,fract(d*5.0-preview_time*0.35)); float a=step(d,0.75)*step(0.18,d); "
            + "COLOR=vec4(tint.rgb*(0.65+0.35*bands),a*tint.a); }\n";

    internal WorldChecks(JsonElement definition, JsonElement world, JsonElement map, JsonElement effects,
            JsonElement common, JsonElement audioEvents)
    {
        _definition = definition;
        _world = world;
        _map = map;
        _effects = effects;
        _common = common;
        _audioEvents = audioEvents;
    }

    internal static void ValidateBindings(JsonElement definition, Func<string, byte[]?> read)
    {
        JsonElement rows = definition.GetProperty(propertyName: "sourceBindings");
        string[] actual = [.. rows.EnumerateArray().Select(selector: row => WorldJson.Text(row: row, name: "file"))];
        WorldJson.Require(valid: rows.GetArrayLength() == 9
                && actual.Order(comparer: StringComparer.Ordinal).SequenceEqual(
                        second: _bindingFiles.Order(comparer: StringComparer.Ordinal),
                        comparer: StringComparer.Ordinal),
                code: "WORLD_BINDING_SET");
        foreach (JsonElement row in rows.EnumerateArray())
        {
            string file = WorldJson.Text(row: row, name: "file");
            byte[] source = read(arg: file) ?? throw new InvalidDataException(message: "WORLD_BINDING_MISSING " + file);
            string actualHash = Convert.ToHexStringLower(inArray: SHA256.HashData(source: source));
            WorldJson.Require(valid: source.Length is > 0 and <= 16777216
                    && WorldJson.Same(left: actualHash, right: WorldJson.Text(row: row, name: "sha256")),
                    code: "WORLD_BINDING_HASH " + file);
        }
    }

    internal void Validate(Func<string, byte[]?> read)
    {
        ValidateMedia(read: read, pack: _world, expected: "assets/world/environment.png", size: 2048, height: 1024);
        ValidateMedia(read: read, pack: _effects, expected: "assets/effects/effects.png", size: 2048, height: 2048);
        ValidateWorld();
        ValidateEffects();
        ValidatePortals();
        ValidateSourceParts();
    }

    private readonly JsonElement _definition;
    private readonly JsonElement _world;
    private readonly JsonElement _map;
    private readonly JsonElement _effects;
    private readonly JsonElement _common;
    private readonly JsonElement _audioEvents;

    private static readonly string[] _bindingFiles = ["content/packs/common.json", "content/packs/world.json",
        "content/world/map.json", "content/packs/effects-portals.json", "assets/world/environment.png",
        "assets/effects/effects.png", "content/audio/events.json", "content/packs/audio-actions.json",
        "content/packs/audio-interface-ambience.json"];

    private static void ValidateMedia(Func<string, byte[]?> read, JsonElement pack, string expected, int size,
            int height)
    {
        JsonElement atlas = pack.GetProperty(propertyName: "atlas");
        WorldJson.Require(
                valid: WorldJson.Same(left: WorldJson.Text(row: atlas, name: "path"), right: "res://" + expected),
                code: "WORLD_MEDIA_PATH");
        byte[] source = read(arg: expected) ?? throw new InvalidDataException(message: "WORLD_MEDIA_MISSING");
        WorldJson.Require(valid: source.Length is > 32 and <= 16777216
                && source.AsSpan(start: 0, length: 8).SequenceEqual(
                        other: new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
                && BinaryPrimitives.ReadInt32BigEndian(source: source.AsSpan(start: 16, length: 4)) == size
                && BinaryPrimitives.ReadInt32BigEndian(source: source.AsSpan(start: 20, length: 4)) == height
                && WorldJson.Same(left: Convert.ToHexStringLower(inArray: SHA256.HashData(source: source)),
                        right: WorldJson.Text(row: atlas, name: "sha256")), code: "WORLD_MEDIA_HASH_OR_SIZE");
        WorldJson.Require(valid: atlas.GetProperty(propertyName: "size")[0].GetInt32() == size
                && atlas.GetProperty(propertyName: "size")[1].GetInt32() == height, code: "WORLD_ATLAS_SIZE");
        JsonElement rows = pack.GetProperty(propertyName: "parts");
        Unique(rows: rows, key: "key", maximum: 256);
        foreach (JsonElement row in rows.EnumerateArray())
        {
            JsonElement r = row.GetProperty(propertyName: "atlasRect");
            WorldJson.Require(valid: r.GetArrayLength() == 4, code: "WORLD_PART_RECT");
            int x = r[0].GetInt32(), y = r[1].GetInt32(), w = r[2].GetInt32(), h = r[3].GetInt32();
            WorldJson.Require(valid: x >= 0 && y >= 0 && w is > 0 and <= 896 && h is > 0 and <= 256
                    && x <= size - w && y <= height - h
                    && row.GetProperty(propertyName: "size")[0].GetInt32() == w
                    && row.GetProperty(propertyName: "size")[1].GetInt32() == h, code: "WORLD_PART_BOUNDS");
        }
    }

    private void ValidateWorld()
    {
        WorldJson.Require(valid: WorldJson.Number(row: _map, name: "pixelsPerUnit") == 8
                && _map.GetProperty(propertyName: "edges")[0].GetInt32() == -320
                && _map.GetProperty(propertyName: "edges")[1].GetInt32() == 320, code: "WORLD_BASELINE");
        string[] groups = ["portals", "walls", "towers", "clearings", "wildlifeZones"];
        double[][] positions = [[100, 190, 280], [25, 75, 155, 245], [21, 71, 151, 241], [50, 125, 215],
            [45, 130, 230]];
        for (int group = 0; group < groups.Length; group++)
        {
            JsonElement rows = _map.GetProperty(propertyName: groups[group]);
            Unique(rows: rows, key: "id", maximum: 16);
            WorldJson.Require(valid: rows.GetArrayLength() == positions[group].Length * 2, code: "WORLD_SITE_COUNT");
            for (int index = 0; index < rows.GetArrayLength(); index++)
            {
                WorldJson.Require(
                        valid: WorldJson.Number(row: rows[index],
                                name: WorldJson.Same(left: groups[group], right: "wildlifeZones") ? "center" : "x")
                                == positions[group][index % positions[group].Length]
                                        * (index < positions[group].Length ? -1 : 1),
                        code: "WORLD_SITE_POSITION");
            }
        }

        JsonElement terrain = _map.GetProperty(propertyName: "terrain");
        WorldJson.Require(valid: terrain.GetArrayLength() == 1
                && WorldJson.Number(row: terrain[0], name: "from") == -320
                && WorldJson.Number(row: terrain[0], name: "to") == 320
                && WorldJson.Number(row: terrain[0], name: "height") == 0,
                code: "WORLD_CONTINUOUS_GROUND");
        Pair(row: terrain[0].GetProperty(propertyName: "navigation")[0], x: -320, y: 0, code: "WORLD_NAVIGATION");
        Pair(row: terrain[0].GetProperty(propertyName: "navigation")[1], x: 320, y: 0, code: "WORLD_NAVIGATION");
        ValidateWorldStates();
        ValidateSamples();
        ValidateNodes();
    }

    private void ValidateWorldStates()
    {
        JsonElement plants = _map.GetProperty(propertyName: "plants");
        Unique(rows: plants, key: "id", maximum: 6);
        WorldJson.Require(valid: plants.GetArrayLength() == 6, code: "WORLD_PLANTS");
        foreach (JsonElement plant in plants.EnumerateArray())
        {
            WorldJson.Require(valid: !plant.GetProperty(propertyName: "clearingRemoves").GetBoolean()
                    && WorldJson.Number(row: plant, name: "capacity") > 0, code: "WORLD_PLANT_STOCK");
            WorldJson.Part(pack: _world, key: WorldJson.Text(row: plant, name: "base"));
            foreach (JsonElement key in plant.GetProperty(propertyName: "stockLayers").EnumerateArray())
            {
                WorldJson.Part(pack: _world, key: key.GetString() ?? string.Empty);
            }
        }

        double[] foodPositions = [-10, -50, -16, 10, 50, 16];
        for (int index = 0; index < 6; index++)
        {
            WorldJson.Require(valid: WorldJson.Number(row: plants[index], name: "x") == foodPositions[index],
                    code: "WORLD_FOOD_POSITION");
        }

        foreach (JsonElement clearing in _map.GetProperty(propertyName: "clearings").EnumerateArray())
        {
            WorldJson.Require(valid: clearing.GetProperty(propertyName: "foodIndependent").GetBoolean()
                    && !clearing.GetProperty(propertyName: "blocksWalking").GetBoolean(),
                    code: "WORLD_FOOD_INDEPENDENCE");
        }

        JsonElement states = _map.GetProperty(propertyName: "stockStates");
        WorldJson.Require(valid: states.GetArrayLength() == 4, code: "WORLD_STOCK_STATES");
        double[] fractions = [1, 0.5, 0, 1];
        for (int index = 0; index < 4; index++)
        {
            WorldJson.Require(valid: WorldJson.Number(row: states[index], name: "fraction") == fractions[index],
                    code: "WORLD_STOCK_STATES");
        }

        JsonElement reveal = _map.GetProperty(propertyName: "reveal");
        WorldJson.Require(valid: reveal.GetProperty(propertyName: "shared").GetBoolean()
                && reveal.GetProperty(propertyName: "preserveExplored").GetBoolean()
                && !reveal.GetProperty(propertyName: "liveEnemies").GetBoolean(), code: "WORLD_REVEAL");
    }

    private void ValidateNodes()
    {
        JsonElement rows = _map.GetProperty(propertyName: "native").GetProperty(propertyName: "nodes");
        Unique(rows: rows, key: "id", maximum: 512);
        WorldJson.Require(valid: rows.GetArrayLength() == 287, code: "WORLD_NODE_COUNT");
        foreach (JsonElement node in rows.EnumerateArray())
        {
            WorldJson.Require(valid: WorldJson.Same(left: WorldJson.Text(row: node, name: "type"), right: "Sprite2D")
                    && WorldJson.Same(left: WorldJson.Text(row: node, name: "parent"), right: "."),
                    code: "WORLD_NODE_TYPE");
            WorldJson.Part(pack: _world, key: WorldJson.Text(row: node, name: "part"));
            JsonElement p = node.GetProperty(propertyName: "position");
            WorldJson.Require(valid: p.GetArrayLength() == 2 && Math.Abs(value: p[0].GetDouble()) <= 6000
                    && Math.Abs(value: p[1].GetDouble()) <= 500, code: "WORLD_NODE_POSITION");
            WorldJson.Require(valid: WorldJson.Number(row: node, name: "z") is >= -100 and <= 20
                    && Math.Abs(value: WorldJson.Number(row: node, name: "rotation")) <= Math.PI / 2,
                    code: "WORLD_NODE_TRANSFORM");
            ValidateColor(row: node.GetProperty(propertyName: "color"));
        }
    }

    private void ValidateEffects()
    {
        JsonElement effects = _effects.GetProperty(propertyName: "effects");
        Unique(rows: effects, key: "id", maximum: 64);
        WorldJson.Require(valid: effects.GetArrayLength() == 51, code: "WORLD_EFFECT_COUNT");
        foreach (JsonElement effect in effects.EnumerateArray())
        {
            WorldJson.Part(pack: _effects, key: WorldJson.Text(row: effect, name: "part"));
            WorldJson.Require(valid: WorldJson.Number(row: effect, name: "duration") > 0
                    && (WorldJson.Same(left: WorldJson.Text(row: effect, name: "id"), right: "bloater.stain")
                            ? WorldJson.Number(row: effect, name: "duration") == 20
                            : WorldJson.Number(row: effect, name: "duration") <= 10)
                    && WorldJson.Number(row: effect, name: "amount") is > 0 and <= 12
                    && WorldJson.Number(row: effect, name: "radiusPixels") is > 0 and <= 24
                    && WorldJson.Number(row: effect, name: "speedPixelsPerSecond") is >= 0 and <= 200
                    && WorldJson.Number(row: effect, name: "gravityPixelsPerSecondSquared") is >= 0 and <= 100
                    && WorldJson.Number(row: effect, name: "emissionSeconds") > 0
                    && WorldJson.Number(row: effect, name: "emissionSeconds")
                            <= WorldJson.Number(row: effect, name: "duration"),
                    code: "WORLD_EFFECT_TIMING");
            WorldJson.Require(valid: effect.GetProperty(propertyName: "amount").TryGetInt32(value: out int amount)
                    && amount is > 0 and <= 12, code: "WORLD_EFFECT_AMOUNT");
            foreach (string field in new[] { "loot", "damage", "collision", "status" })
            {
                WorldJson.Require(valid: !effect.GetProperty(propertyName: field).GetBoolean(),
                        code: "WORLD_EFFECT_MECHANIC");
            }

            string kind = WorldJson.Text(row: effect, name: "kind");
            WorldJson.Require(valid: kind is "projectile" or "particles" or "stain" or "marker" or "warning",
                    code: "WORLD_EFFECT_KIND");
            ValidateColor(row: effect.GetProperty(propertyName: "color"));
            if (effect.GetProperty(propertyName: "sound").ValueKind != JsonValueKind.Null)
            {
                WorldJson.Require(valid: WorldJson.Text(row: effect, name: "sound").StartsWith(
                        value: WorldJson.Text(row: effect, name: "soundObligation") + ":",
                        comparisonType: StringComparison.Ordinal),
                        code: "WORLD_SOUND_REFERENCE");
            }
            ValidateAudioRoute(effect: effect);
        }

        WorldJson.Require(
                valid: WorldJson.Same(left: WorldJson.Text(row: _effects, name: "portalShader"), right: PortalShader),
                code: "WORLD_SHADER_SOURCE");
        JsonElement limits = _effects.GetProperty(propertyName: "limits");
        WorldJson.Require(valid: WorldJson.Number(row: limits, name: "total") == 24
                && WorldJson.Number(row: limits, name: "perEffect") == 4
                && WorldJson.Number(row: limits, name: "bloodParticles") == 0
                && !limits.GetProperty(propertyName: "dismemberment").GetBoolean()
                && limits.GetProperty(propertyName: "cosmeticStainOnly").GetBoolean(), code: "WORLD_EFFECT_LIMITS");
        ValidateClips();
    }

    private void ValidateAudioRoute(JsonElement effect)
    {
        if (effect.TryGetProperty(propertyName: "audioRoute", value: out JsonElement route))
        {
            ValidateCanonicalSound(value: route);
            WorldJson.Require(valid: WorldJson.Same(left: WorldJson.Text(row: effect, name: "soundObligation"),
                    right: WorldJson.Text(row: route, name: "category")), code: "WORLD_SOUND_CATEGORY");
        }

        if (effect.TryGetProperty(propertyName: "soundByBody", value: out JsonElement bodies))
        {
            WorldJson.Require(valid: bodies.ValueKind is JsonValueKind.Object
                    && bodies.EnumerateObject().Count() == 8, code: "WORLD_SOUND_ACTOR");
            for (int index = 1; index <= 8; index++)
            {
                string id = "CH-" + index.ToString(format: "D2", provider: CultureInfo.InvariantCulture);
                JsonElement actor = bodies.GetProperty(propertyName: id);
                ValidateCanonicalSound(value: actor);
                WorldJson.Require(valid: WorldJson.Same(left: WorldJson.Text(row: actor, name: "category"),
                        right: index == 1 ? "AU-10" : "AU-09"), code: "WORLD_SOUND_ACTOR");
            }
        }
    }

    private void ValidateCanonicalSound(JsonElement value)
    {
        JsonElement definition = WorldJson.Find(rows: _audioEvents.GetProperty(propertyName: "events"),
                key: "id", value: WorldJson.Text(row: value, name: "event"));
        JsonElement route = WorldJson.Find(rows: definition.GetProperty(propertyName: "routes"),
                key: "id", value: WorldJson.Text(row: value, name: "route"));
        WorldJson.Require(
                valid: WorldJson.Same(left: WorldJson.Text(row: value, name: "category"),
                        right: WorldJson.Text(row: definition, name: "category"))
                        && WorldJson.Same(left: WorldJson.Text(row: value, name: "bus"),
                                right: WorldJson.Text(row: route, name: "bus"))
                        && WorldJson.Same(left: WorldJson.Text(row: value, name: "bus"),
                                right: WorldJson.Text(row: definition, name: "bus")),
                code: "WORLD_SOUND_CATEGORY_BUS");
        WorldJson.Require(valid: value.GetProperty(propertyName: "variants").EnumerateArray().Select(
                selector: row => row.GetString()).SequenceEqual(second: route.GetProperty(
                        propertyName: "variants").EnumerateArray().Select(selector: row => row.GetString()),
                        comparer: StringComparer.Ordinal), code: "WORLD_SOUND_VARIANTS");
    }

    private void ValidateSamples()
    {
        JsonElement samples = _definition.GetProperty(propertyName: "samples");
        Unique(rows: samples, key: "id", maximum: 32);
        WorldJson.Require(valid: samples.GetArrayLength() == 24, code: "WORLD_SAMPLE_COUNT");
        foreach (JsonElement sample in samples.EnumerateArray())
        {
            string state = WorldJson.Text(row: sample, name: "portalState");
            WorldJson.Require(valid: state is "closed" or "idle" or "warning" or "spawning" or "damaged" or "destroying"
                    or "ruins", code: "WORLD_PORTAL_STATE");
            WorldJson.Find(rows: _map.GetProperty(propertyName: "stockStates"), key: "id",
                    value: WorldJson.Text(row: sample, name: "stock"));
            WorldJson.Find(rows: _map.GetProperty(propertyName: "clearingStates"), key: "id",
                    value: WorldJson.Text(row: sample, name: "clearing"));
            WorldJson.Find(rows: _map.GetProperty(propertyName: "rallySamples"), key: "id",
                    value: WorldJson.Text(row: sample, name: "rally"));
            WorldJson.Find(
                    rows: _map.GetProperty(propertyName: "reveal").GetProperty(propertyName: "samples"), key: "id",
                    value: WorldJson.Text(row: sample, name: "reveal"));
            foreach (JsonElement loop in sample.GetProperty(propertyName: "loops").EnumerateArray())
            {
                WorldJson.Find(rows: _effects.GetProperty(propertyName: "effects"), key: "id",
                        value: loop.GetString() ?? string.Empty);
            }
        }
    }

    private void ValidateClips()
    {
        JsonElement clips = _effects.GetProperty(propertyName: "portalClips");
        Unique(rows: clips, key: "id", maximum: 6);
        WorldJson.Require(valid: clips.GetArrayLength() == 6, code: "WORLD_PORTAL_CLIPS");
        foreach (JsonElement clip in clips.EnumerateArray())
        {
            JsonElement original = WorldJson.Find(rows: _common.GetProperty(propertyName: "clips"), key: "id",
                    value: WorldJson.Text(row: clip, name: "id"));
            WorldJson.Require(valid: WorldJson.Same(left: JsonSerializer.Serialize(value: clip),
                    right: JsonSerializer.Serialize(value: original))
                    && !clip.GetProperty(propertyName: "callbacksExecutable").GetBoolean()
                    && clip.GetProperty(propertyName: "events").GetArrayLength() == 0,
                    code: "WORLD_CLIP_SOURCE");
            foreach (JsonElement layer in clip.GetProperty(propertyName: "layers").EnumerateArray())
            {
                double previous = -1;
                foreach (JsonElement key in layer.GetProperty(propertyName: "keys").EnumerateArray())
                {
                    double time = WorldJson.Number(row: key, name: "time");
                    WorldJson.Require(
                            valid: time >= previous && time <= WorldJson.Number(row: clip, name: "stop") + 0.000001,
                            code: "WORLD_CLIP_TIME");
                    previous = time;
                    if (key.TryGetProperty(propertyName: "sprite", value: out JsonElement sprite)
                            && sprite.ValueKind == JsonValueKind.String)
                    {
                        WorldJson.Part(pack: _effects, key: sprite.GetString() ?? string.Empty);
                    }
                }
            }
        }
    }

    private void ValidatePortals()
    {
        JsonElement rows = _definition.GetProperty(propertyName: "portals");
        Unique(rows: rows, key: "id", maximum: 6);
        WorldJson.Require(valid: rows.GetArrayLength() == 6, code: "WORLD_PORTALS");
        foreach (JsonElement row in rows.EnumerateArray())
        {
            JsonElement source = WorldJson.Find(rows: _map.GetProperty(propertyName: "portals"), key: "id",
                    value: WorldJson.Text(row: row, name: "id"));
            WorldJson.Require(valid: WorldJson.Number(row: row, name: "x") == WorldJson.Number(row: source, name: "x")
                    && WorldJson.Same(left: WorldJson.Text(row: row, name: "side"),
                            right: WorldJson.Text(row: source, name: "side"))
                    && WorldJson.Number(row: row, name: "sourceIndex")
                            == WorldJson.Number(row: source, name: "sourceIndex")
                    && WorldJson.Same(left: WorldJson.Text(row: row, name: "front"), right: "common.s0.8291")
                    && WorldJson.Same(left: WorldJson.Text(row: row, name: "back"), right: "common.s0.7865"),
                    code: "WORLD_PORTAL_IDENTITY");
            WorldJson.Require(valid: row.GetProperty(propertyName: "ruinPassable").GetBoolean()
                    && row.GetProperty(propertyName: "ruinPermanent").GetBoolean()
                    && !row.GetProperty(propertyName: "ruinActive").GetBoolean()
                    && !row.GetProperty(propertyName: "ruinRegrows").GetBoolean(), code: "WORLD_RUIN_STATE");
            JsonElement blocker = row.GetProperty(propertyName: "blocker");
            WorldJson.Require(valid: blocker.GetProperty(propertyName: "extendsAllJumpHeights").GetBoolean(),
                    code: "WORLD_PORTAL_JUMP");
            JsonElement rect = blocker.GetProperty(propertyName: "rect");
            WorldJson.Require(valid: rect.GetArrayLength() == 4 && rect[0].GetDouble() == -1
                    && rect[1].GetDouble() == -64 && rect[2].GetDouble() == 2 && rect[3].GetDouble() == 70,
                    code: "WORLD_PORTAL_GEOMETRY");
            foreach (JsonElement debris in row.GetProperty(propertyName: "debris").EnumerateArray())
            {
                WorldJson.Part(pack: _effects, key: debris.GetString() ?? string.Empty);
            }
        }

        WorldJson.Require(valid: _definition.GetProperty(propertyName: "restoration").GetProperty(
                propertyName: "silent").GetBoolean() && !_definition.GetProperty(propertyName: "restoration")
                        .GetProperty(propertyName: "replayPastEvents").GetBoolean(), code: "WORLD_RESTORATION");
        Unique(rows: _definition.GetProperty(propertyName: "samples"), key: "id", maximum: 32);
    }

    private void ValidateSourceParts()
    {
        foreach (JsonElement part in _effects.GetProperty(propertyName: "parts").EnumerateArray())
        {
            JsonElement source = WorldJson.Find(rows: _common.GetProperty(propertyName: "resources"), key: "id",
                    value: WorldJson.Text(row: part, name: "key"));
            string hashField = source.TryGetProperty(propertyName: "pngSha256", value: out _) ? "pngSha256" : "sha256";
            WorldJson.Require(valid: WorldJson.Same(left: WorldJson.Text(row: part, name: "sourceMember"),
                    right: WorldJson.Text(row: source, name: "member"))
                    && WorldJson.Same(left: WorldJson.Text(row: part, name: "sourceSha256"),
                            right: WorldJson.Text(row: source, name: hashField))
                    && WorldJson.Same(left: JsonSerializer.Serialize(value: part.GetProperty(propertyName: "source")),
                            right: JsonSerializer.Serialize(value: source.GetProperty(propertyName: "source"))),
                    code: "WORLD_PART_SOURCE");
            if (part.GetProperty(propertyName: "registration").ValueKind != JsonValueKind.Null)
            {
                JsonElement registration = part.GetProperty(propertyName: "registration");
                WorldJson.Require(valid: WorldJson.Same(left: JsonSerializer.Serialize(value: registration),
                        right: JsonSerializer.Serialize(value: source.GetProperty(propertyName: "registration"))),
                        code: "WORLD_PART_REGISTRATION");
            }
        }

        JsonElement events = _effects.GetProperty(propertyName: "soundEvents");
        Unique(rows: events, key: "id", maximum: 64);
        foreach (JsonElement effect in _effects.GetProperty(propertyName: "effects").EnumerateArray())
        {
            if (effect.GetProperty(propertyName: "sound").ValueKind == JsonValueKind.String)
            {
                JsonElement binding = WorldJson.Find(rows: events, key: "id",
                        value: WorldJson.Text(row: effect, name: "sound"));
                string obligation = WorldJson.Text(row: binding, name: "obligation");
                WorldJson.Require(valid: obligation.Length == 5 && obligation.StartsWith(value: "AU-",
                        comparisonType: StringComparison.Ordinal)
                        && int.TryParse(s: obligation.AsSpan(start: 3), provider: CultureInfo.InvariantCulture,
                                result: out int number) && number is >= 1 and <= 30, code: "WORLD_SOUND_OBLIGATION");
            }
        }
    }

    private static void Unique(JsonElement rows, string key, int maximum)
    {
        WorldJson.Require(valid: rows.GetArrayLength() is > 0 && rows.GetArrayLength() <= maximum,
                code: "WORLD_ARRAY_COUNT");
        var keys = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in rows.EnumerateArray())
        {
            string value = WorldJson.Text(row: row, name: key);
            WorldJson.Require(valid: value.Length is > 0 and <= 100 && keys.Add(item: value),
                    code: "WORLD_DUPLICATE_ID");
        }
    }

    private static void Pair(JsonElement row, double x, double y, string code)
    {
        WorldJson.Require(valid: row.GetArrayLength() == 2 && row[0].GetDouble() == x && row[1].GetDouble() == y,
                code: code);
    }

    private static void ValidateColor(JsonElement row)
    {
        WorldJson.Require(valid: row.GetArrayLength() == 4 && row.EnumerateArray().All(predicate: item =>
                item.GetDouble() is >= 0 and <= 1), code: "WORLD_COLOR");
    }
}

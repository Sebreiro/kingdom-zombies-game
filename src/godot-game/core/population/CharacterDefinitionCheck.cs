using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Population;

/// <summary>
/// Parses and checks the authored animation, item, combat and bow definitions of a <see cref="CharacterPresentation"/>
/// (document size, depth, keys and values, the registered bodies, clips, poses, angles and timing, the accepted
/// attacks and the bow binding) and answers the presentation's read-only questions about them.
/// </summary>
internal sealed class CharacterDefinitionCheck
{
    /// <summary>Loads the required bounded bow definition without changing legacy melee consumers.</summary>
    internal CharacterDefinitionCheck(byte[] animation, byte[] items, byte[] combat, byte[] bow)
            : this(animation: animation, items: items, combat: combat)
    {
        _bow = Parse(bytes: bow, id: "bow");
        JsonElement itemData = Parse(bytes: items, id: "DT-04");
        _maximumArrows = itemData.GetProperty(propertyName: "definitions").EnumerateArray().Single(
                predicate: value => Text(row: value, name: "id") is "IT-02")
                .GetProperty(propertyName: "maxStack").GetInt32();
        ValidateBow();
    }

    /// <summary>Validates and detaches bounded animation, item and accepted combat configuration bytes.</summary>
    internal CharacterDefinitionCheck(byte[] animation, byte[] items, byte[] combat)
    {
        _definition = Parse(bytes: animation, id: "locomotion-melee");
        JsonElement itemData = Parse(bytes: items, id: "DT-04");
        JsonElement combatData = Parse(bytes: combat, id: "DT-05");
        ValidateTracks();
        ValidateTiming();
        foreach (JsonElement attack in combatData.GetProperty(propertyName: "attacks").EnumerateArray())
        {
            string key = attack.GetProperty(propertyName: "itemRef").GetString() ?? "Empty";
            if (key is "Empty" && Text(row: attack, name: "attackId") is not "survivor.fists")
            {
                continue;
            }

            double interval = attack.GetProperty(propertyName: "intervalSeconds").GetDouble();
            if (interval < (double)RunDefinitions.MinimumAttackIntervalSeconds
                    || interval > RunDefinitions.MaximumDurationSeconds || !double.IsFinite(d: interval)
                    || !_intervals.TryAdd(key: key, value: interval))
            {
                throw new InvalidDataException(message: "ANIMATION_INTERVAL " + key);
            }

            foreach (string sound in new[] { "releaseSound", "impactSound" })
            {
                string value = Text(row: attack, name: sound);
                if (value is not ("AU-03" or "AU-04" or "AU-06" or "AU-07" or "AU-08"))
                {
                    throw new InvalidDataException(message: "ANIMATION_SOUND " + key);
                }
            }

            _attacks.Add(key: key, value: attack);
        }

        string[] required = ["IT-03", "IT-04", "IT-05", "IT-06"];
        foreach (string id in required)
        {
            if (!_intervals.ContainsKey(key: id) || !itemData.GetProperty(propertyName: "definitions")
                    .EnumerateArray().Any(predicate: item => StringComparer.Ordinal.Equals(
                            x: Text(row: item, name: "id"), y: id)))
            {
                throw new InvalidDataException(message: "ANIMATION_ITEM " + id);
            }
        }

        if (!_intervals.ContainsKey(key: "Empty") || Text(row: combatData.GetProperty(propertyName: "handRules"),
                name: "dualInterval") is not "maximum-of-both")
        {
            throw new InvalidDataException(message: "ANIMATION_HAND_RULE");
        }
    }

    /// <summary>The checked locomotion and melee animation definition.</summary>
    internal JsonElement Animation => _definition;

    /// <summary>The accepted attack interval in seconds per hand item key.</summary>
    internal IReadOnlyDictionary<string, double> Intervals => _intervals;

    /// <summary>The accepted attack definition per hand item key.</summary>
    internal IReadOnlyDictionary<string, JsonElement> Attacks => _attacks;

    /// <summary>The checked bow definition; undefined when the presentation has none.</summary>
    internal JsonElement Bow => _bow;

    /// <summary>The largest arrow stack a hand may show.</summary>
    internal int MaximumArrows => _maximumArrows;

    internal double ContactFraction => Timing(name: "contactFraction");

    internal double Timing(string name)
    {
        return _definition.GetProperty(propertyName: "timing").GetProperty(propertyName: name).GetDouble();
    }

    internal double Length(string clip)
    {
        return _definition.GetProperty(propertyName: "clips").GetProperty(propertyName: clip).EnumerateArray()
                .Sum(selector: value => value.GetProperty(propertyName: "duration").GetDouble());
    }

    /// <summary>Selects a sample with the boundary tolerance of Remaining, so a step lands on the next one.</summary>
    internal JsonElement Sample(string clip, double time)
    {
        JsonElement samples = _definition.GetProperty(propertyName: "clips").GetProperty(propertyName: clip);
        foreach (JsonElement sample in samples.EnumerateArray())
        {
            double duration = sample.GetProperty(propertyName: "duration").GetDouble();
            if (time < duration - 0.00000001)
            {
                return sample;
            }

            time -= duration;
        }

        return samples[samples.GetArrayLength() - 1];
    }

    internal static string Text(JsonElement row, string name)
    {
        return row.GetProperty(propertyName: name).GetString()
                ?? throw new InvalidDataException(message: "ANIMATION_TEXT " + name);
    }

    internal double Remaining(string clip, double time)
    {
        foreach (JsonElement sample in _definition.GetProperty(propertyName: "clips")
                .GetProperty(propertyName: clip).EnumerateArray())
        {
            double duration = sample.GetProperty(propertyName: "duration").GetDouble();
            if (time < duration - 0.00000001)
            {
                return duration - time;
            }

            time -= duration;
        }

        return 0.0000001;
    }

    private readonly JsonElement _definition;
    private readonly Dictionary<string, double> _intervals = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, JsonElement> _attacks = new(comparer: StringComparer.Ordinal);
    private JsonElement _bow;
    private readonly int _maximumArrows;

    private static JsonElement Parse(byte[] bytes, string id)
    {
        if (bytes.Length is 0 or > 1048576 || bytes[0] == 239)
        {
            throw new InvalidDataException(message: "ANIMATION_DOCUMENT_SIZE");
        }

        string text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes: bytes);
        using var document = JsonDocument.Parse(json: text, options: new JsonDocumentOptions { MaxDepth = 24 });
        int count = 0;
        ValidateValue(value: document.RootElement, count: ref count);
        JsonElement root = document.RootElement;
        if (Text(row: root, name: "id") is not { } actual || !StringComparer.Ordinal.Equals(x: actual, y: id)
                || root.GetProperty(propertyName: "version").GetInt32() != 1)
        {
            throw new InvalidDataException(message: "ANIMATION_DOCUMENT_ID");
        }

        return root.Clone();
    }

    private static void ValidateValue(JsonElement value, ref int count)
    {
        if (++count > 100000)
        {
            throw new InvalidDataException(message: "ANIMATION_DOCUMENT_COUNT");
        }

        if (value.ValueKind is JsonValueKind.Object)
        {
            var keys = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in value.EnumerateObject())
            {
                if (!keys.Add(item: property.Name) || property.Name is "__proto__" or "constructor" or "prototype")
                {
                    throw new InvalidDataException(message: "ANIMATION_DUPLICATE_KEY");
                }

                ValidateValue(value: property.Value, count: ref count);
            }
        }
        else if (value.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement item in value.EnumerateArray())
            {
                ValidateValue(value: item, count: ref count);
            }
        }
        else if (value.ValueKind is JsonValueKind.Number && !double.IsFinite(d: value.GetDouble())
                || value.ValueKind is JsonValueKind.String && value.GetString() is { } text
                        && (text.Length > 4096 || !text.IsNormalized()))
        {
            throw new InvalidDataException(message: "ANIMATION_VALUE");
        }
    }

    private void ValidateTracks()
    {
        string[] bodies = ["CH-01", "CH-02", "CH-03", "CH-04", "CH-05", "CH-06", "CH-07", "CH-08"];
        if (!_definition.GetProperty(propertyName: "bodies").EnumerateArray().Select(selector: value =>
                value.GetString()).SequenceEqual(second: bodies, comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "ANIMATION_BODIES");
        }

        string[] clips = ["idle", "walk", "faster", "jump", "melee"];
        if (_definition.GetProperty(propertyName: "schemaVersion").GetInt32() != 1
                || !_definition.GetProperty(propertyName: "clips").EnumerateObject().Select(
                        selector: value => value.Name).SequenceEqual(second: clips, comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "ANIMATION_CLIPS");
        }

        foreach (string clip in clips)
        {
            JsonElement samples = _definition.GetProperty(propertyName: "clips").GetProperty(propertyName: clip);
            if (samples.GetArrayLength() is < 1 or > 16)
            {
                throw new InvalidDataException(message: "ANIMATION_SAMPLES");
            }

            foreach (JsonElement sample in samples.EnumerateArray())
            {
                double duration = sample.GetProperty(propertyName: "duration").GetDouble();
                JsonElement offset = sample.GetProperty(propertyName: "offset");
                if (duration is <= 0 or > 5 || Text(row: sample, name: "pose") is not ("idle" or "walk-near"
                        or "walk-far" or "run" or "windup" or "strike" or "recover")
                        || Text(row: sample, name: "stage").Length is 0 or > 32
                        || offset.GetArrayLength() != 2 || offset.EnumerateArray().Any(predicate: number =>
                                number.GetInt32() is < -8 or > 8))
                {
                    throw new InvalidDataException(message: "ANIMATION_SAMPLE");
                }

                if (clip is "melee")
                {
                    ValidateAngles(sample: sample);
                }
            }
        }
    }

    private static void ValidateAngles(JsonElement sample)
    {
        string[] profiles = ["fists", "knife", "club", "machete", "bat"];
        JsonElement angles = sample.GetProperty(propertyName: "angles");
        if (!angles.EnumerateObject().Select(selector: value => value.Name).SequenceEqual(second: profiles,
                comparer: StringComparer.Ordinal) || angles.EnumerateObject().Any(predicate: value =>
                        Math.Abs(value: value.Value.GetDouble()) > Math.PI))
        {
            throw new InvalidDataException(message: "ANIMATION_ANGLES");
        }
    }

    private void ValidateTiming()
    {
        foreach (string key in new[] { "contactFraction", "flinchSeconds", "weightShiftSeconds", "contactSeconds" })
        {
            if (Timing(name: key) is <= 0 or > 0.5)
            {
                throw new InvalidDataException(message: "ANIMATION_TIMING " + key);
            }
        }

        JsonElement timing = _definition.GetProperty(propertyName: "timing");
        if (Text(row: timing, name: "clock") is not "explicit-elapsed-only"
                || timing.GetProperty(propertyName: "gameplayEvents").GetInt32() != 0
                || Math.Abs(value: Length(clip: "melee") - 1) > 0.00000001
                || Math.Abs(value: _definition.GetProperty(propertyName: "clips").GetProperty(
                        propertyName: "melee")[0].GetProperty(propertyName: "duration").GetDouble()
                        - ContactFraction) > 0.00000001)
        {
            throw new InvalidDataException(message: "ANIMATION_TIMING_BINDING");
        }
    }

    private void ValidateBow()
    {
        double prepare = _bow.GetProperty(propertyName: "prepareFraction").GetDouble();
        double release = _bow.GetProperty(propertyName: "releaseFraction").GetDouble();
        if (_bow.GetProperty(propertyName: "schemaVersion").GetInt32() != 1
                || prepare is <= 0 or > 0.25 || release <= prepare || release >= 0.8
                || Text(row: _bow, name: "releaseSound") is not "AU-06"
                || Text(row: _bow, name: "impactSound") is not "AU-07"
                || Text(row: _bow, name: "fallback") is not "usable-melee-then-fists"
                || _bow.GetProperty(propertyName: "recoverable").GetBoolean()
                || !_attacks.TryGetValue(key: "IT-07", value: out JsonElement attack) || _intervals["IT-07"] <= 0
                || _maximumArrows is < 1 or > 1000000
                || Text(row: _bow, name: "clock") is not "explicit-elapsed-only"
                || Text(row: _bow, name: "structuralAmmunition") is not "explicit-intrinsic-zero-inventory"
                || _bow.GetProperty(propertyName: "aimRangeRadians").GetArrayLength() != 2
                || _bow.GetProperty(propertyName: "aimRangeRadians")[0].GetDouble() != -Math.PI / 2
                || _bow.GetProperty(propertyName: "aimRangeRadians")[1].GetDouble() != Math.PI / 2
                || !StringComparer.Ordinal.Equals(x: Text(row: attack, name: "releaseSound"),
                        y: Text(row: _bow, name: "releaseSound"))
                || !StringComparer.Ordinal.Equals(x: Text(row: attack, name: "impactSound"),
                        y: Text(row: _bow, name: "impactSound")))
        {
            throw new InvalidDataException(message: "BOW_DEFINITION");
        }
    }
}

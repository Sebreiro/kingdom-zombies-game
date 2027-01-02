using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Camp;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Holds one mistake for each configuration file, written out by hand, with the sentence that a host reads. The sweep
/// in <see cref="ConfigurationErrorTests"/> proves that each refusal says something. These rows prove that it says the
/// right thing.
/// </summary>
[Trait("Tier", "1")]
public sealed class ConfigurationExampleTests
{
    /// <summary>One mistake for each file gives its field, value, reason and numbers, and the right sentence.</summary>
    [Fact]
    public void Example_EachFile_ReadsLikeTheContract()
    {
        FoundationCampCopy copy = CampClockTests.Copy();
        foreach ((string field, string? raw, DefinitionFault expected, string sentence) in _examples)
        {
            DefinitionFault fault = DefinitionFault.Of(error: ConfigurationErrorTests.Refusal(edits: (expected.File,
                    field, raw))).ShouldNotBeNull(customMessage: expected.File);
            fault.ShouldBe(expected: expected);
            Sentence(copy: copy, fault: fault).ShouldBe(expected: sentence, customMessage: expected.File);
        }

        _examples.Select(selector: row => row.fault.File).Order(comparer: StringComparer.Ordinal).ShouldBe(
                expected: RunDocuments.Paths.Select(selector: path => Path.GetFileName(path: path)).Order(
                        comparer: StringComparer.Ordinal));
        _examples.Select(selector: row => row.fault.Reason).Distinct().Order().ShouldBe(expected:
        [
            DefinitionReason.WholeRange, DefinitionReason.Range, DefinitionReason.Step, DefinitionReason.Empty,
            DefinitionReason.Number, DefinitionReason.Relation, DefinitionReason.Unknown, DefinitionReason.Fixed,
            DefinitionReason.Entries, DefinitionReason.Twice,
        ]);
    }

    /// <summary>A computer that only joins reads the session file alone, and gets the same parts.</summary>
    [Fact]
    public void SessionFile_ReadAlone_HasTheSameParts()
    {
        string shipped = Encoding.UTF8.GetString(bytes: SurvivorsLoadTests.Resource(path: RunDocuments.SessionPath,
                limit: RunDocuments.MaximumDocumentBytes));
        foreach ((string text, DefinitionFault expected) in new[]
        {
            (ConfigurationMutation.With(json: shipped, path: "session.joinTimeoutSeconds", raw: "2"), Limits(
                    fault: new(file: "session-save.json", field: "session.joinTimeoutSeconds", value: "2",
                            reason: DefinitionReason.WholeRange), minimum: 5, maximum: 120)),
            ("", new(file: "session-save.json", field: "", value: null, reason: DefinitionReason.EmptyFile)),
        })
        {
            DefinitionFault.Of(error: Should.Throw<InvalidDataException>(actual: () => SessionSettings.Parse(
                    json: Encoding.UTF8.GetBytes(s: text)))).ShouldBe(expected: expected);
        }
    }

    /// <summary>Each reason has exactly one text, and each text belongs to a reason.</summary>
    [Fact]
    public void Reason_EachValue_HasAText()
    {
        using var english = JsonDocument.Parse(json: File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/en.json")));
        var texts = Rows(value: english.RootElement).Where(predicate: row => row.id.StartsWith(
                value: "config.reason.", comparisonType: StringComparison.Ordinal)).ToDictionary(
                        keySelector: row => row.id, elementSelector: row => row.text, comparer: StringComparer.Ordinal);
        texts.Keys.Order(comparer: StringComparer.Ordinal).ShouldBe(expected: Enum.GetValues<DefinitionReason>()
                .Select(selector: Key).Order(comparer: StringComparer.Ordinal));
        texts.Values.Any(predicate: string.IsNullOrWhiteSpace).ShouldBeFalse();
    }

    /// <summary>
    /// N-02: no text of a fault has a folder, for an error of a file, of a field and between two files. The message of
    /// the error keeps the path inside the game files.
    /// </summary>
    [Fact]
    public void Fault_NeverHoldsAFolder()
    {
        foreach (Exception? error in new[]
        {
            Record.Exception(testCode: () => RunDocuments.Read(read: (_, _) => null)),
            ConfigurationErrorTests.Refusal(edits: ("time.json", "nightSeconds", "0")),
            ConfigurationErrorTests.Refusal(edits: ("jobs.json", "recruitment.populationCap", "50")),
        })
        {
            DefinitionFault fault = DefinitionFault.Of(error: error).ShouldNotBeNull();
            string.Join(separator: ' ', values: [fault.File, fault.Field, fault.Value, fault.Other, fault.ToString()])
                    .IndexOfAny(anyOf: ['/', '\\']).ShouldBe(expected: -1);
            error.ShouldNotBeNull().Message.ShouldStartWith(
                    expected: "RUN_DEFINITION_INVALID content/config/" + fault.File + ": ");
        }
    }

    /// <summary>The place and the wrong value, the whole fault and the sentence. Null removes the field.</summary>
    private static readonly ImmutableArray<(string field, string? raw, DefinitionFault fault, string text)> _examples =
    [
        ("stash.pageGrid.0", "0", Limits(fault: new(file: "inventory.json", field: "stash.pageGrid.0", value: "0",
                reason: DefinitionReason.WholeRange), minimum: 1, maximum: 64),
                "Must be a whole number from 1 to 64."),
        ("sprintSpeedUnitsPerSecond", "2.5", Other(fault: new(file: "survivors.json",
                field: "sprintSpeedUnitsPerSecond", value: "2.5", reason: DefinitionReason.Relation),
                other: "walkSpeedUnitsPerSecond"), "Does not fit the value of walkSpeedUnitsPerSecond."),
        ("definitions.2.maxStack", "\"one\"", new(file: "items.json", field: "definitions.2.maxStack", value: "one",
                reason: DefinitionReason.Number), "Must be a number."),
        ("initialStash.2.stackQuantity", "5", Other(fault: new(file: "run.json",
                field: "initialStash.2.stackQuantity", value: "5", reason: DefinitionReason.Relation),
                other: "items.json: IT-07.maxStack"), "Does not fit the value of items.json: IT-07.maxStack."),
        ("attacks.3.damage", "-26", Limits(fault: new(file: "combat.json", field: "attacks.3.damage", value: "-26",
                reason: DefinitionReason.Range), minimum: 0, maximum: 10000), "Must be a number from 0 to 10000."),
        ("food.2.itemRef", "\"IT-99\"", new(file: "food-wildlife.json", field: "food.2.itemRef", value: "IT-99",
                reason: DefinitionReason.Unknown), "This name is not known."),
        ("nightSeconds", "1900", Limits(fault: new(file: "time.json", field: "nightSeconds", value: "1900",
                reason: DefinitionReason.Range), minimum: 0.001m, maximum: 1800),
                "Must be a number from 0.001 to 1800."),
        ("equipment.meleePreference.4", "\"IT-05\"", new(file: "jobs.json", field: "equipment.meleePreference.4",
                value: "IT-05", reason: DefinitionReason.Twice), "This name is used twice."),
        ("clearings.0.trees.1.width", "1.0005", Step(fault: new(file: "map-sites.json",
                field: "clearings.0.trees.1.width", value: "1.0005", reason: DefinitionReason.Step), step: 0.001m),
                "Must be a multiple of 0.001."),
        ("tiers.1.price", null, new(file: "structures.json", field: "tiers.1.price", value: null,
                reason: DefinitionReason.Empty), "A value is needed."),
        ("profiles.2.archers", "2.5", Limits(fault: new(file: "towers.json", field: "profiles.2.archers",
                value: "2.5", reason: DefinitionReason.WholeRange), minimum: 1, maximum: 10),
                "Must be a whole number from 1 to 10."),
        ("foraging.maximumUnits", "3", Other(fault: new(file: "buildings.json", field: "foraging.maximumUnits",
                value: "3", reason: DefinitionReason.Relation), other: "foraging.minimumUnits"),
                "Does not fit the value of foraging.minimumUnits."),
        ("archetypes.6.health", "0", Limits(fault: new(file: "zombies.json", field: "archetypes.6.health", value: "0",
                reason: DefinitionReason.Range), minimum: 0.001m, maximum: 1000000),
                "Must be a number from 0.001 to 1000000."),
        ("qualities.2.weaponWeights", "[25,20,20,15,10,20]", new(file: "zombie-loot.json",
                field: "qualities.2.weaponWeights", value: "[25,20,20,15,10,20]", reason: DefinitionReason.Entries),
                "The entries of this list do not fit."),
        ("stages.3.regularPerPortal", "4000", Limits(fault: new(file: "zombie-progression.json",
                field: "stages.3.regularPerPortal", value: "4000", reason: DefinitionReason.WholeRange), minimum: 1,
                maximum: 1000), "Must be a whole number from 1 to 1000."),
        ("rally.shortage", "\"other-ready-warriors\"", Other(fault: new(file: "portals-assaults.json",
                field: "rally.shortage", value: "other-ready-warriors", reason: DefinitionReason.Fixed),
                other: "fill-with-other-warriors-who-can-fight"), "Must be fill-with-other-warriors-who-can-fight."),
        ("session.joinTimeoutSeconds", "2", Limits(fault: new(file: "session-save.json",
                field: "session.joinTimeoutSeconds", value: "2", reason: DefinitionReason.WholeRange), minimum: 5,
                maximum: 120), "Must be a whole number from 5 to 120."),
    ];

    private static DefinitionFault Limits(DefinitionFault fault, decimal minimum, decimal maximum)
    {
        return fault with { Minimum = minimum, Maximum = maximum };
    }

    private static DefinitionFault Step(DefinitionFault fault, decimal step)
    {
        return fault with { Step = step };
    }

    private static DefinitionFault Other(DefinitionFault fault, string other)
    {
        return fault with { Other = other };
    }

    /// <summary>Gets the key of the text: the name in small letters with a hyphen before each further word.</summary>
    private static string Key(DefinitionReason reason)
    {
        return "config.reason." + string.Concat(values: reason.ToString().Select(selector: (letter, index) =>
                (index > 0 && char.IsUpper(c: letter) ? "-" : "") + char.ToLowerInvariant(c: letter)));
    }

    private static string Sentence(FoundationCampCopy copy, DefinitionFault fault)
    {
        ImmutableArray<CampCopyArgument> arguments = fault.Reason switch
        {
            DefinitionReason.WholeRange or DefinitionReason.Range => [Text(name: "minimum", value: fault.Minimum),
                Text(name: "maximum", value: fault.Maximum)],
            DefinitionReason.Step => [Text(name: "step", value: fault.Step)],
            DefinitionReason.Relation => [Text(name: "field", value: fault.Other)],
            DefinitionReason.Fixed => [Text(name: "expected", value: fault.Other)],
            _ => [],
        };
        return copy.Format(id: Key(reason: fault.Reason), arguments: [.. arguments]);
    }

    private static CampCopyArgument Text(string name, IConvertible? value)
    {
        return CampCopyArgument.Label(name: name, value: value.ShouldNotBeNull().ToString(
                provider: CultureInfo.InvariantCulture));
    }

    private static IEnumerable<(string id, string text)> Rows(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.Object when value.TryGetProperty(propertyName: "id", value: out JsonElement id)
                    && value.TryGetProperty(propertyName: "text", value: out JsonElement text)
                            => [(id.GetString() ?? "", text.GetString() ?? "")],
            JsonValueKind.Object => value.EnumerateObject().SelectMany(selector: member => Rows(value: member.Value)),
            JsonValueKind.Array => value.EnumerateArray().SelectMany(selector: Rows),
            _ => [],
        };
    }
}

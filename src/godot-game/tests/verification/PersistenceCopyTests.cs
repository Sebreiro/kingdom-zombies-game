using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the packaged texts of Phase 9: saves, run settings, loading, joining and notices. The expected English stands
/// here as the UI contract has it, and every text is made by the reader of the game.
/// </summary>
[Trait("Tier", "1")]
public sealed class PersistenceCopyTests
{
    /// <summary>Each key of the phase renders its approved text, in the English and in the long catalog.</summary>
    [Fact]
    public void Catalog_EveryKeyOfThePhase_RendersTheApprovedText()
    {
        FoundationCampCopy english = Copy(file: "en.json", catalogId: "TXT-01");
        FoundationCampCopy expanded = Copy(file: "expanded.json", catalogId: "TXT-02");
        (string Id, string Expected, CampCopyArgument[] Arguments)[] contract = Contract();
        contract.Length.ShouldBe(expected: 34);
        New(rows: Rows(file: "en.json")).Select(selector: Id).Order(comparer: StringComparer.Ordinal).ShouldBe(
                expected: contract.Select(selector: row => row.Id).Order(comparer: StringComparer.Ordinal));
        foreach ((string id, string expected, CampCopyArgument[] arguments) in contract)
        {
            Shown(copy: english, id: id, arguments: arguments).ShouldBe(expected: expected, customMessage: id);
            Shown(copy: expanded, id: id, arguments: arguments).ShouldBe(expected: Long(text: expected),
                    customMessage: id);
        }
    }

    private static FoundationCampCopy Copy(string file, string catalogId)
    {
        return FoundationCampCopy.Parse(catalog: Bytes(file: file), catalogId: catalogId);
    }

    private static byte[] Bytes(string file)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text", path3: file));
    }

    private static JsonElement[] Rows(string file)
    {
        using var document = JsonDocument.Parse(utf8Json: Bytes(file: file));
        return [.. document.RootElement.GetProperty(propertyName: "rows").EnumerateArray()
                .Select(selector: row => row.Clone())];
    }

    /// <summary>The rows whose source is the UI contract of this phase.</summary>
    private static IEnumerable<JsonElement> New(JsonElement[] rows)
    {
        return rows.Where(predicate: row => row.GetProperty(propertyName: "sources").EnumerateArray().Any(
                predicate: source => (source.GetProperty(propertyName: "file").GetString() ?? "").EndsWith(
                        value: "/09-UI-SPEC.md", comparisonType: StringComparison.Ordinal)));
    }

    private static string Id(JsonElement row)
    {
        return row.GetProperty(propertyName: "id").GetString() ?? "";
    }

    private static string Shown(FoundationCampCopy copy, string id, CampCopyArgument[] arguments)
    {
        return arguments.Length is 0 ? copy.Text(id: id) : copy.Format(id: id, arguments: arguments);
    }

    /// <summary>The long catalog says each text twice, with a label between.</summary>
    private static string Long(string text)
    {
        return text + " — Extended inspection label: " + text;
    }

    private static CampCopyArgument Whole(string name, long value)
    {
        return CampCopyArgument.Integer(name: name, value: value);
    }

    private static CampCopyArgument Label(string name, string value)
    {
        return CampCopyArgument.Label(name: name, value: value);
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Contract()
    {
        return [.. Saves()];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Saves()
    {
        return
        [
            ("save.label.autosave", "Autosave · Day 4", [Whole(name: "day", value: 4)]),
            ("save.label.manual", "Manual save · Day 4", [Whole(name: "day", value: 4)]),
            ("save.label.manual-night", "Manual save · Day 4 night", [Whole(name: "day", value: 4)]),
            ("save.label.exit", "Exit save · Day 4", [Whole(name: "day", value: 4)]),
            ("save.label.exit-night", "Exit save · Day 4 night", [Whole(name: "day", value: 4)]),
            ("save.label.unknown", "Damaged save", []),
            ("save.outcome.progress", "In progress", []),
            ("save.outcome.victory", "Victory", []),
            ("save.outcome.unknown", "Result unknown", []),
            ("save.action", "Save game", []),
            ("save.busy", "Saving in progress. Try again in a moment.", []),
            ("save.done", "Saved", []),
            ("save.auto-done", "Autosaved", []),
            ("save.failed", "Not saved: The disk is full.", [Label(name: "reason", value: "The disk is full.")]),
            ("save.auto-failed", "Autosave failed: The disk is full.",
                [Label(name: "reason", value: "The disk is full.")]),
            ("save.failed-short", "Not saved", []),
            ("save.auto-failed-short", "Autosave failed", []),
            ("save.dismiss", "Dismiss", []),
            ("save.reason.space", "The disk is full.", []),
            ("save.reason.access", "The save folder cannot be written.", []),
            ("save.reason.write", "The file could not be written.", []),
            ("save.reason.read", "The file cannot be opened.", []),
            ("save.reason.cut", "The file is incomplete.", []),
            ("save.reason.empty", "The file is empty.", []),
            ("save.reason.changed", "The content of the file is wrong.", []),
            ("save.reason.unknown-content", "It needs content that this game does not have.", []),
            ("save.reason.gone", "The file no longer exists.", []),
            ("save.reason.delete", "The file is in use or protected.", []),
            ("exit.saving.title", "Saving the run…", []),
            ("exit.saving.note", "The game goes on until the save is done.", []),
            ("exit.failed.title", "The run was not saved", []),
            ("exit.failed.last", "Last good save: Autosave · Day 4", [Label(name: "save", value: "Autosave · Day 4")]),
            ("exit.failed.none", "This run has no save.", []),
            ("exit.leave-unsaved", "Leave without saving", []),
        ];
    }
}

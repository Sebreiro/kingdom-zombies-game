using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that a wrong field of a saved run never breaks the program.</summary>
[Trait("Tier", "1")]
public sealed class SavedRunFieldTests
{
    /// <summary>
    /// Every kind of field of the run gets each wrong value. The save is then refused with the one kind of exception,
    /// or it gives a run that goes on for a second. A run that opens and then fails in this second is a fault, also
    /// with the exception of a refusal: the game would stand still. Most of the stash is left out, because it only
    /// repeats fields.
    /// </summary>
    [Fact]
    public void SavedRun_EveryBrokenField_IsRefusedOrOpens()
    {
        FoundationSession fight = SavedRunTests.Fight();
        string[] all = [.. Kinds(run: JsonNode.Parse(utf8Json: fight.CaptureRunSnapshot())).Keys];
        long[] kept = [.. fight.Inventory.Items.Where(predicate: item => item.Location is StashCell).Select(
                selector: item => item.Id).Take(count: 3)];
        fight.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.RemoveAll(
                match: item => item.Location is StashCell && !kept.Contains(value: item.Id)))).ShouldBeTrue();
        JsonNode run = JsonNode.Parse(utf8Json: fight.CaptureRunSnapshot()).ShouldNotBeNull();
        Dictionary<string, (JsonNode parent, string? name, int index)> kinds = Kinds(run: run);
        kinds.Keys.ShouldBe(expected: all, ignoreOrder: true);
        kinds.Count.ShouldBeGreaterThan(expected: 200);
        (string name, string text)[] cases = [.. kinds.SelectMany(selector: kind => _broken.Select(selector: value =>
                (kind.Key + " " + value, Broken(run: run, field: kind.Value, value: value))))];
        string[] results = [.. cases.AsParallel().Select(selector: row => Outcome(documents: fight.Documents,
                name: row.name, text: row.text))];
        results.Where(predicate: result => result is not ("refused" or "opened")).ShouldBeEmpty();
        results.Count(predicate: result => result is "refused").ShouldBeGreaterThan(expected: kinds.Count);
        results.Count(predicate: result => result is "opened").ShouldBeGreaterThan(expected: 0);
    }

    private static readonly string[] _broken = ["null", "-1", "9223372036854775807", "\"\"", "[]"];

    private static Dictionary<string, (JsonNode parent, string? name, int index)> Kinds(JsonNode? run)
    {
        var kinds = new Dictionary<string, (JsonNode parent, string? name, int index)>(
                comparer: StringComparer.Ordinal);
        Collect(node: run, path: "$", kinds: kinds);
        return kinds;
    }

    /// <summary>
    /// Finds the first field of each kind. The path of a kind has no numbers of list places, so all rows of one list
    /// are one kind.
    /// </summary>
    private static void Collect(JsonNode? node, string path,
            Dictionary<string, (JsonNode parent, string? name, int index)> kinds)
    {
        if (node is JsonObject members)
        {
            foreach ((string name, JsonNode? child) in members)
            {
                _ = kinds.TryAdd(key: path + "." + name, value: (members, name, 0));
                Collect(node: child, path: path + "." + name, kinds: kinds);
            }
        }
        else if (node is JsonArray rows)
        {
            for (int index = 0; index < rows.Count; index++)
            {
                _ = kinds.TryAdd(key: path + "[]", value: (rows, null, index));
                Collect(node: rows[index: index], path: path + "[]", kinds: kinds);
            }
        }
    }

    /// <summary>Gives the text of the run with the wrong value, and puts the right one back.</summary>
    private static string Broken(JsonNode run, (JsonNode parent, string? name, int index) field, string value)
    {
        JsonNode? right = field.name is { } name ? field.parent[propertyName: name] : field.parent[index: field.index];
        Set(field: field, value: JsonNode.Parse(json: value));
        string text = run.ToJsonString();
        Set(field: field, value: right);
        return text;
    }

    private static void Set((JsonNode parent, string? name, int index) field, JsonNode? value)
    {
        if (field.name is { } name)
        {
            field.parent[propertyName: name] = value;
        }
        else
        {
            field.parent[index: field.index] = value;
        }
    }

    /// <summary>
    /// Reads and opens the run. The reader of a save makes the exceptions of <see cref="SavedRun.IsRefusal"/> to the
    /// one kind, so they count as refused here. The files are the same in each case, so they are read only once.
    /// </summary>
    private static string Outcome(RunDocuments documents, string name, string text)
    {
        RunSnapshotDocument run;
        try
        {
            using var json = JsonDocument.Parse(utf8Json: Encoding.UTF8.GetBytes(s: text));
            run = RunSnapshotCodec.Parse(root: json.RootElement);
        }
        catch (Exception error) when (error is InvalidDataException || SavedRun.IsRefusal(error: error))
        {
            return "refused";
        }

        FoundationSession opened;
        try
        {
            opened = RunResume.Open(saved: new SavedRun(documents: documents,
                    settings: RunSettings.From(documents: documents), run: run), sessionId: "combat",
                    playerId: "host", actorId: "actor", label: "Host");
        }
        catch (InvalidDataException)
        {
            return "refused";
        }
        catch (Exception error)
        {
            return name + ": open: " + error;
        }

        try
        {
            opened.Step(elapsedMilliseconds: 1000);
            return "opened";
        }
        catch (Exception error)
        {
            return name + ": step: " + error;
        }
    }
}

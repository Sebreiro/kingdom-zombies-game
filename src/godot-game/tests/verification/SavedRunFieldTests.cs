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
        (FoundationSession fight, JsonNode run) = Fight();
        Dictionary<string, (JsonNode parent, string? name, int index)> kinds = Kinds(run: run);
        kinds.Count.ShouldBeGreaterThan(expected: 200);
        (string name, string text)[] cases = [.. kinds.SelectMany(selector: kind => _broken.Select(selector: value =>
                (kind.Key + " " + value, Broken(run: run, field: kind.Value, value: value))))];
        string[] results = [.. cases.AsParallel().Select(selector: row => Outcome(documents: fight.Documents,
                name: row.name, text: row.text))];
        results.Where(predicate: result => result is not ("refused" or "opened")).ShouldBeEmpty();
        results.Count(predicate: result => result is "refused").ShouldBeGreaterThan(expected: kinds.Count);
        results.Count(predicate: result => result is "opened").ShouldBeGreaterThan(expected: 0);
    }

    /// <summary>
    /// A load judges the rows that it has read and does not write them to bytes and read them again. A part with no
    /// value could be another one after the writing. A number without an end could not be written at all, and the test
    /// above has it as a broken field. Here each kind of field is a null or left out, and both ways then give the same
    /// refusal or the same run.
    /// </summary>
    [Fact]
    public void Restore_EveryNullOrMissingField_IsLikeTheWayOverBytes()
    {
        (FoundationSession fight, JsonNode run) = Fight();
        Dictionary<string, (JsonNode parent, string? name, int index)> kinds = Kinds(run: run);
        (string name, string text)[] cases =
        [
            .. kinds.Select(selector: kind => (kind.Key + " null",
                    Broken(run: run, field: kind.Value, value: "null"))),
            .. kinds.Where(predicate: kind => kind.Value.name is not null).Select(selector: kind =>
                    (kind.Key + " missing", Without(run: run, field: kind.Value))),
        ];
        (string name, (string direct, string bytes) both)[] results = [.. cases.AsParallel().Select(selector: row =>
                (row.name, Ways(definitions: fight.Definitions, text: row.text)))];
        string[] different = [.. results.Where(predicate: row => !StringComparer.Ordinal.Equals(x: row.both.direct,
                y: row.both.bytes)).Select(selector: row => row.name + ": " + row.both)];
        different.ShouldBeEmpty(customMessage: string.Join(separator: '\n', values: different));
        results.Count(predicate: row => row.both.direct is Refused).ShouldBeGreaterThan(expected: 0);
        results.Count(predicate: row => row.both.direct is not ("" or Refused)).ShouldBeGreaterThan(expected: 0);
    }

    private const string Refused = "refused";
    private static readonly string[] _broken = ["null", "-1", "9223372036854775807", "1e999", "\"\"", "[]"];

    /// <summary>Gives a run with every kind of field and only three things of the stash, and its rows.</summary>
    private static (FoundationSession fight, JsonNode run) Fight()
    {
        FoundationSession fight = SavedRunTests.Fight();
        string[] all = [.. Kinds(run: JsonNode.Parse(utf8Json: fight.CaptureRunSnapshot())).Keys];
        long[] kept = [.. fight.Inventory.Items.Where(predicate: item => item.Location is StashCell).Select(
                selector: item => item.Id).Take(count: 3)];
        fight.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.RemoveAll(
                match: item => item.Location is StashCell && !kept.Contains(value: item.Id)))).ShouldBeTrue();
        JsonNode run = JsonNode.Parse(utf8Json: fight.CaptureRunSnapshot()).ShouldNotBeNull();
        Kinds(run: run).Keys.ShouldBe(expected: all, ignoreOrder: true);
        return (fight, run);
    }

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

    /// <summary>Gives the text of the run without the field, and puts the field back.</summary>
    private static string Without(JsonNode run, (JsonNode parent, string? name, int index) field)
    {
        JsonObject parent = field.parent.AsObject();
        string name = field.name.ShouldNotBeNull();
        JsonNode? right = parent[propertyName: name];
        _ = parent.Remove(propertyName: name);
        string text = run.ToJsonString();
        parent[propertyName: name] = right;
        return text;
    }

    /// <summary>
    /// Gives what the rows of the text lead to, read once, and written to bytes and read again. A refused text has the
    /// same empty result in both ways.
    /// </summary>
    private static (string direct, string bytes) Ways(RunDefinitions definitions, string text)
    {
        RunSnapshotDocument rows;
        try
        {
            using var json = JsonDocument.Parse(utf8Json: Encoding.UTF8.GetBytes(s: text));
            rows = RunSnapshotCodec.Parse(root: json.RootElement);
        }
        catch (Exception error) when (error is InvalidDataException || SavedRun.IsRefusal(error: error))
        {
            return ("", "");
        }

        return (Result(restore: () => RunSnapshotCodec.Restore(document: rows, definitions: definitions)),
                Result(restore: () => RunSnapshotCodec.Decode(data: RunSnapshotCodec.Encode(document: rows),
                        definitions: definitions).publication));
    }

    /// <summary>Gives the rows of the restored run, or the word refused. Any other exception is a fault.</summary>
    private static string Result(Func<RunPublication> restore)
    {
        try
        {
            return Encoding.UTF8.GetString(bytes: RunSnapshotCodec.Encode(document: RunSnapshotCodec.Capture(
                    root: restore(), intents: [], foodReceipts: [], attackReceipts: [], respawnReceipts: [],
                    itemReceipts: [], campReceipts: [], links: [])));
        }
        catch (Exception error) when (error is InvalidDataException || SavedRun.IsRefusal(error: error))
        {
            return Refused;
        }
        catch (Exception error)
        {
            return error.ToString();
        }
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

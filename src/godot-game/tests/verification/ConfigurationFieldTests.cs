using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Sound;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a host who edits a field of a configuration file gets an effect or an error, and that each field is
/// documented. A new field that nothing reads fails here.
/// </summary>
[Trait("Tier", "1")]
public sealed class ConfigurationFieldTests
{
    /// <summary>Gets the name of each file whose fields are checked.</summary>
    public static TheoryData<string> Files =>
            [.. RunDocuments.RulePaths.Concat(second: _clientFiles).Select(selector: path => path[Folder.Length..])];

    /// <summary>Gets the name of each file that a run holds.</summary>
    public static TheoryData<string> RunFiles =>
            [.. RunDocuments.RulePaths.Select(selector: path => path[Folder.Length..])];

    /// <summary>
    /// Each field is read. Another value of the same kind in its place is refused or gives another result,
    /// or a text or a screen of the game has it. The rows of a list count as one field, but a text and a
    /// number in the same place are two. The fields without an effect are named in one list, which holds no others.
    /// </summary>
    [Theory]
    [MemberData(memberName: nameof(Files))]
    public void Fields_EachHasAnEffect(string file)
    {
        string json = Shipped(file: file);
        var values = new Dictionary<string, JsonNode?>(comparer: StringComparer.Ordinal);
        Collect(node: Node(json: json), path: "", values: values);
        string[] unread = [.. values.Where(predicate: pair => pair.Key is not "" and not "/id" and not "/version")
                .GroupBy(keySelector: pair => Place(path: pair.Key), comparer: StringComparer.Ordinal)
                .SelectMany(selector: Kinds).ToArray().AsParallel()
                .Where(predicate: rows => !rows.Any(predicate: row =>
                        HasEffect(file: file, json: json, path: row.Key, value: row.Value)))
                .Select(selector: rows => rows.First().Key).Order(comparer: StringComparer.Ordinal)];
        unread.ShouldBe(expected: _withoutEffect.Where(predicate: pair => StringComparer.Ordinal.Equals(x: pair.file,
                y: file)).Select(selector: pair => pair.path), customMessage: string.Join(separator: '\n',
                        values: unread));
    }

    /// <summary>
    /// Each field, each row and the whole file have exactly one entry with a purpose, a unit, the shipped value, the
    /// allowed values and the relationships. No entry stands there without its field.
    /// </summary>
    [Theory]
    [MemberData(memberName: nameof(Files))]
    public void Fields_EachIsDocumented(string file)
    {
        var values = new Dictionary<string, JsonNode?>(comparer: StringComparer.Ordinal);
        Collect(node: Node(json: Shipped(file: file)), path: "", values: values);
        ILookup<string, JsonNode> entries = Entries(file: file).ToLookup(keySelector: entry =>
                Text(entry: entry, name: "path"), comparer: StringComparer.Ordinal);
        string[] wrong =
        [
            .. entries.Where(predicate: group => !values.ContainsKey(key: group.Key)).Select(selector: group =>
                    "no field: " + group.Key),
            .. values.Where(predicate: pair => entries[key: pair.Key].Count() != 1).Select(selector: pair =>
                    "not one entry: " + pair.Key),
            .. values.SelectMany(selector: pair => entries[key: pair.Key].Where(predicate: entry =>
                    !IsComplete(entry: entry, value: pair.Value)).Select(selector: _ => "wrong entry: " + pair.Key)),
        ];
        wrong.ShouldBeEmpty(customMessage: string.Join(separator: '\n', values: wrong));
    }

    /// <summary>
    /// The documented range of each number of a run file is the one that the game accepts, also for fractions. Where
    /// another field refuses a limit, this field stands in the relationships. A range with a text about other values is
    /// inside the measured one.
    /// </summary>
    [Theory]
    [MemberData(memberName: nameof(RunFiles))]
    public void Fields_NumberRange_IsTheRangeOfTheGame(string file)
    {
        string json = Shipped(file: file);
        var values = new Dictionary<string, JsonNode?>(comparer: StringComparer.Ordinal);
        Collect(node: Node(json: json), path: "", values: values);
        var entries = Entries(file: file).ToDictionary(keySelector: entry => Text(entry: entry, name: "path"),
                comparer: StringComparer.Ordinal);
        string[] numbers = [.. values.Where(predicate: pair => pair.Value?.GetValueKind() is JsonValueKind.Number)
                .Select(selector: pair => pair.Key)];
        string[] wrong = [.. numbers.AsParallel().AsOrdered()
                .Select(selector: path => WrongRange(entry: entries[key: path], path: path,
                        range: ConfigurationRange.Measure(file: file, json: json, path: path)))
                .Where(predicate: line => line.Length > 0)];
        wrong.ShouldBeEmpty(customMessage: string.Join(separator: '\n', values: wrong));
    }

    /// <summary>
    /// A host who sets the limit to 2 gets a run for two players. The run keeps it after a save and a load, although
    /// the file of the game says 4.
    /// </summary>
    [Fact]
    public void ParticipantLimit_Two_RefusesTheThirdPlayer()
    {
        RunDefinitions.Default.PlayerLimit.ShouldBe(expected: 4);
        string two = ConfigurationMutation.With(json: Shipped(file: "session-save.json"),
                path: "session.participantLimit", raw: "2");
        var session = FoundationSession.CreateFromResources(sessionId: "combat", playerId: "host",
                actorId: "host.actor", secret: "field", read: Replaced(file: "session-save.json", json: two));
        for (int load = 0; load < 2; load++)
        {
            Joins(session: session, player: "guest-one", load: load).ShouldBeTrue();
            session.Roster.IsFull.ShouldBeTrue();
            session.Roster.HasPlace.ShouldBeFalse();
            Joins(session: session, player: "guest-two", load: load).ShouldBeFalse();
            session = RunResume.Open(saved: SavedRun.FromBody(json: SavedRunTests.Body(session: session)),
                    sessionId: "combat", playerId: "host", actorId: "host.opened", label: "host");
            session.Snapshot.Participants.Length.ShouldBe(expected: 1);
        }
    }

    /// <summary>Loads the shipped files with another text for one of them, with the reader of the game.</summary>
    internal static void Load(string file, string json)
    {
        if (IsClient(file: file))
        {
            _ = Client(json: json);
            return;
        }

        _ = RunDocuments.Read(read: Replaced(file: file, json: json));
    }

    internal static string Shipped(string file)
    {
        if (IsClient(file: file))
        {
            return File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root, path2: Source + "game/" + Folder
                    + file));
        }

        return Encoding.UTF8.GetString(bytes: SurvivorsLoadTests.Resource(path: Folder + file,
                limit: RunDocuments.MaximumDocumentBytes));
    }

    /// <summary>Gets the entries of one file from all pages with documentation.</summary>
    internal static IEnumerable<JsonNode> Entries(string file)
    {
        return _documentation.Value.Where(predicate: page => Text(entry: page, name: "path").EndsWith(
                value: "/" + Folder + file, comparisonType: StringComparison.Ordinal)).SelectMany(selector: page =>
                        page["fields"].ShouldNotBeNull().AsArray().Select(selector: row => row.ShouldNotBeNull()));
    }

    /// <summary>Gets the path with a star for each row.</summary>
    internal static string Place(string path)
    {
        return string.Join(separator: '/', values: path.Split(separator: '/').Select(selector: step =>
                step.Length > 0 && step.All(predicate: char.IsAsciiDigit) ? "*" : step));
    }

    /// <summary>
    /// Gets the file and the last name of a relationship like <c>content/config/run.json/initialStash/*/stacks</c>.
    /// </summary>
    internal static string Named(string dependency)
    {
        string[] steps = dependency.Split(separator: '/');
        return steps.First(predicate: step => step.EndsWith(value: ".json", comparisonType: StringComparison.Ordinal))
                + " " + steps.Last(predicate: step => step is not "*" && !step.All(predicate: char.IsAsciiDigit));
    }

    private const string Folder = "content/config/";
    private const string Source = "src/godot-game/";

    /// <summary>The files of one computer. No run and no save holds them, and the game has its own readers.</summary>
    private static readonly ImmutableArray<string> _clientFiles = [ControlDefaults.Path, PresentationSettings.Path];

    /// <summary>The fields that only a screen reads, with its source and the name of the member.</summary>
    private static readonly ImmutableDictionary<string, (string source, string member)> _screens =
            ImmutableDictionary.CreateRange(items: new Dictionary<string, (string source, string member)>(
                    comparer: StringComparer.Ordinal)
            {
                ["items.json/definitions/*/descriptionKey"] = ("game/inspection/inventory/InventoryScenes.cs",
                    "descriptionKey"),
                ["zombies.json/bloater/lifetimeSeconds"] = ("game/foundation/campaign/EffectLedger.cs",
                    "lifetimeSeconds"),
                ["zombies.json/bloater/radiusUnits"] = ("game/foundation/campaign/EffectLedger.cs", "radiusUnits"),
            });
    private static readonly Lazy<ImmutableArray<string>> _loaded = new(valueFactory: () =>
            ConfigurationMutation.Show(definitions: RunDefinitions.Default));
    private static readonly Lazy<ImmutableArray<JsonNode>> _documentation = new(valueFactory: () =>
            [.. Directory.EnumerateFiles(path: Path.Combine(path1: ProofProtocol.Root,
                    path2: "src/godot-game/game/content/schema"), searchPattern: "fields-*.json").SelectMany(
                            selector: path => Node(json: File.ReadAllText(path: path))["files"].ShouldNotBeNull()
                                    .AsArray().Select(selector: row => row.ShouldNotBeNull()))]);

    /// <summary>
    /// The fields that the game only checks. The words for missing equipment are its own words on the screens, and the
    /// loot file decides what a zombie gets. The description of both fields says so to the host.
    /// </summary>
    private static readonly (string file, string path)[] _withoutEffect =
            [("jobs.json", "/assignment/missingEquipment"), ("zombies.json", "/common/equipmentItemRefs")];

    /// <summary>The words of each text of the game, by the file and the field that they come from.</summary>
    private static readonly Lazy<ILookup<string, string>> _texts = new(valueFactory: () => Node(json: File.ReadAllText(
            path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game/content/text/en.json")))["rows"]
            .ShouldNotBeNull().AsArray().Select(selector: row => row.ShouldNotBeNull()).SelectMany(selector: row =>
                    row["sources"].ShouldNotBeNull().AsArray().Select(selector: source => source.ShouldNotBeNull())
                            .Select(selector: source => (from: Text(entry: source, name: "file")[Source.Length..]
                                    + Text(entry: source, name: "path"), text: Text(entry: row, name: "text"))))
            .ToLookup(keySelector: pair => pair.from, elementSelector: pair => pair.text,
                    comparer: StringComparer.Ordinal));

    /// <summary>Gets a line with the measured range when the documented one differs, or an empty text.</summary>
    private static string WrongRange(JsonNode entry, string path, ConfigurationRange range)
    {
        JsonNode allowed = entry["allowed"].ShouldNotBeNull();
        decimal minimum = allowed["minimum"].ShouldNotBeNull().GetValue<decimal>();
        decimal maximum = allowed["maximum"].ShouldNotBeNull().GetValue<decimal>();
        bool free = allowed["follows"] is not null;
        bool right = (free ? minimum >= (range.Minimum ?? minimum) : minimum == (range.Minimum ?? minimum))
                && (free ? maximum <= (range.Maximum ?? maximum) : maximum == (range.Maximum ?? maximum));
        string[] named = [.. entry["dependencies"].ShouldNotBeNull().AsArray().Select(selector: row => row
                .ShouldNotBeNull().GetValue<string>()).Where(predicate: text => text.Contains(value: ".json/",
                        comparisonType: StringComparison.Ordinal)).Select(selector: Named)];
        bool complete = range.Others.All(predicate: others => others.Any(predicate: other => named.Contains(
                value: other, comparer: StringComparer.Ordinal)));
        bool whole = allowed["integer"].ShouldNotBeNull().GetValue<bool>();
        return right && complete && whole == (range.Whole ?? whole) ? "" : path + " " + range.Text;
    }

    /// <summary>Lets a player join with a new connection for each load.</summary>
    private static bool Joins(FoundationSession session, string player, int load)
    {
        string binding = FormattableString.Invariant(formattable: $"{player}.{load}");
        return session.AddParticipant(bindingId: binding, playerId: player, actorId: binding + ".actor",
                label: player);
    }

    /// <summary>Splits the rows of one field by their kind of value. A row without a value needs another row.</summary>
    private static IEnumerable<IGrouping<JsonValueKind?, KeyValuePair<string, JsonNode?>>> Kinds(
            IGrouping<string, KeyValuePair<string, JsonNode?>> rows)
    {
        bool empty = rows.All(predicate: row => row.Value is null);
        return rows.Where(predicate: row => empty || row.Value is not null).GroupBy(keySelector: row =>
                row.Value?.GetValueKind());
    }

    /// <summary>
    /// Says whether another value of the same kind at this place is refused or gives another result, or whether a text
    /// of the game comes from it. An object in its place would prove only that the reader checks the kind.
    /// </summary>
    private static bool HasEffect(string file, string json, string path, JsonNode? value)
    {
        string field = path[1..].Replace(oldChar: '/', newChar: '.');
        return Others(file: file, path: path, value: value?.DeepClone()).Any(predicate: raw =>
                ChangesTheRun(file: file, json: ConfigurationMutation.With(json: json, path: field, raw: raw)))
                || IsShown(place: file + Place(path: path)) || IsText(from: Folder + file + path, value: value);
    }

    /// <summary>Says whether a text of the game comes from this place and has the same words.</summary>
    private static bool IsText(string from, JsonNode? value)
    {
        return value is JsonValue
                && _texts.Value[key: from].Contains(value: value.ToString(), comparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// Says whether a screen reads the field. Such a reader needs the engine, so the test only looks for the name of
    /// the member in its source.
    /// </summary>
    private static bool IsShown(string place)
    {
        return _screens.TryGetValue(key: place, value: out (string source, string member) reader)
                && File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root, path2: Source + reader.source))
                        .Contains(value: "\"" + reader.member + "\"", comparisonType: StringComparison.Ordinal);
    }

    private static bool ChangesTheRun(string file, string json)
    {
        try
        {
            if (IsClient(file: file))
            {
                return !Client(json: json).SequenceEqual(second: Client(json: Shipped(file: file)),
                        comparer: StringComparer.Ordinal);
            }

            return !ConfigurationMutation.Show(definitions: RunDocuments.Read(read: Replaced(file: file, json: json))
                    .Definitions).SequenceEqual(second: _loaded.Value, comparer: StringComparer.Ordinal);
        }
        catch (InvalidDataException)
        {
            return true;
        }
    }

    private static bool IsClient(string file)
    {
        return _clientFiles.Contains(value: Folder + file, comparer: StringComparer.Ordinal);
    }

    /// <summary>Gets every value that the readers of the game take from a file of one computer.</summary>
    private static ImmutableArray<string> Client(string json)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(s: json);
        if (Node(json: json)["camera"] is not null)
        {
            var view = PresentationSettings.Read(presentation: bytes);
            return [Line(value: view.HorizontalUnits), Line(value: view.SmoothingSeconds),
                Line(value: view.SoundLimit), Line(value: view.EffectLimit),
                .. ConfigurationMutation.Lines(value: FightNumbersReader.Read(presentation: bytes))];
        }

        var volumes = SoundVolumes.ReadDefaults(preferences: bytes);
        ControlBindings buttons = ControlDefaults.Read(preferences: bytes);
        return [.. Enum.GetValues<SoundBus>().Select(selector: bus => Line(value: volumes.Percent(bus: bus))),
            .. ControlBindings.Actions.SelectMany(selector: action => new[]
            {
                Line(value: buttons.Of(action: action).Primary), Line(value: buttons.Of(action: action).Secondary),
            }), .. ConfigurationMutation.Lines(value: PictureSwitches.ReadDefaults(preferences: bytes))];
    }

    private static string Line(IFormattable? value)
    {
        return value?.ToString(format: null, formatProvider: CultureInfo.InvariantCulture) ?? "none";
    }

    /// <summary>
    /// Gets other values of the same kind, written as JSON. A number gets the other end of its documented range. Only a
    /// field with one allowed value has no other end and gets the next whole step behind it, which the game must
    /// refuse. For every other number a refusal would prove only that the reader checks the range.
    /// </summary>
    private static string[] Others(string file, string path, JsonNode? value)
    {
        string first = Other(file: file, path: path, value: value);
        if (value is not JsonValue plain || !plain.TryGetValue(value: out decimal number)
                || Allowed(file: file, path: path) is not { } allowed
                || allowed["minimum"]?.GetValue<decimal>() != allowed["maximum"]?.GetValue<decimal>())
        {
            return [first];
        }

        return [first, (number + 1).ToString(provider: CultureInfo.InvariantCulture)];
    }

    private static JsonNode? Allowed(string file, string path)
    {
        return Entries(file: file).FirstOrDefault(predicate: entry => StringComparer.Ordinal.Equals(x: Text(
                entry: entry, name: "path"), y: path))?["allowed"];
    }

    /// <summary>
    /// Gets another value of the same kind, written as JSON: a number at the other end of its documented range, the
    /// other flag, another name, or a list with one row less.
    /// </summary>
    private static string Other(string file, string path, JsonNode? value)
    {
        if (value is JsonArray { Count: > 0 } rows)
        {
            rows.RemoveAt(index: rows.Count - 1);
            return rows.ToJsonString();
        }

        if (value is null)
        {
            return "\"another-name\"";
        }

        if (value is not JsonValue plain)
        {
            return "null";
        }

        if (plain.TryGetValue(value: out bool flag))
        {
            return flag ? "false" : "true";
        }

        if (!plain.TryGetValue(value: out decimal number))
        {
            return "\"another-name\"";
        }

        JsonNode? allowed = Allowed(file: file, path: path);
        decimal maximum = allowed?["maximum"]?.GetValue<decimal>() ?? number + 1;
        return (maximum != number ? maximum : allowed?["minimum"]?.GetValue<decimal>() ?? number - 1).ToString(
                provider: CultureInfo.InvariantCulture);
    }

    /// <summary>Gives the shipped files with another text for one of them.</summary>
    private static Func<string, int, byte[]?> Replaced(string file, string json)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(s: json);
        return (path, limit) => StringComparer.Ordinal.Equals(x: path, y: Folder + file) ? bytes
                : SurvivorsLoadTests.Resource(path: path, limit: limit);
    }

    private static JsonNode Node(string json)
    {
        return JsonNode.Parse(json: json).ShouldNotBeNull();
    }

    private static string Text(JsonNode entry, string name)
    {
        return entry[name] is JsonValue value && value.TryGetValue(value: out string? text) ? text : "";
    }

    private static bool IsComplete(JsonNode entry, JsonNode? value)
    {
        return Text(entry: entry, name: "meaning").Length > 10 && Text(entry: entry, name: "unit").Length > 0
                && entry["allowed"] is JsonObject && entry["dependencies"] is JsonArray { Count: > 0 }
                && entry.AsObject().ContainsKey(propertyName: "default")
                && JsonNode.DeepEquals(node1: entry["default"], node2: value);
    }

    private static void Collect(JsonNode? node, string path, Dictionary<string, JsonNode?> values)
    {
        values.Add(key: path, value: node);
        IEnumerable<(string step, JsonNode? child)> children = node switch
        {
            JsonObject members => members.Select(selector: member => (member.Key, member.Value)),
            JsonArray rows => rows.Select(selector: (row, index) => (index.ToString(
                    provider: CultureInfo.InvariantCulture), row)),
            _ => [],
        };
        foreach ((string step, JsonNode? child) in children)
        {
            Collect(node: child, path: path + "/" + step, values: values);
        }
    }
}

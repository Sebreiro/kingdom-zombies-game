using System;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that each refusal of a configuration file says which file, which field, which value and why. A host can then
/// repair the file without reading a log.
/// </summary>
[Trait("Tier", "1")]
public sealed class ConfigurationErrorTests
{
    /// <summary>Gets the name of each file.</summary>
    public static TheoryData<string> Files => [.. RunDocuments.Paths.Select(selector: Name)];

    /// <summary>A night of 0 seconds is refused with its four parts, alone and at the start of a session.</summary>
    [Fact]
    public void TimeFile_NightOfZero_HasFourParts()
    {
        Func<string, int, byte[]?> read = Changed(path: Time, edit: root => root["nightSeconds"] = 0);
        var expected = new DefinitionFault(file: "time.json", field: "nightSeconds", value: "0",
                reason: DefinitionReason.Range)
        {
            Minimum = 0.001m,
            Maximum = 1800,
        };
        foreach (Action start in new Action[]
        {
            () => RunDocuments.Read(read: read),
            () => FoundationSession.CreateFromResources(sessionId: "run", playerId: "host", actorId: "host-wire",
                    secret: "run", read: read),
        })
        {
            InvalidDataException error = Should.Throw<InvalidDataException>(actual: start);
            error.Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + Time + ": nightSeconds");
            DefinitionFault.Of(error: error).ShouldBe(expected: expected);
        }
    }

    /// <summary>
    /// The gravity of an arrow is 0 or at least 0.001. The host reads that 0 is allowed, except for a number that lies
    /// just above it.
    /// </summary>
    [Theory]
    [InlineData("-1", 0)]
    [InlineData("1001", 0)]
    [InlineData("0.0001", 0.001)]
    public void Gravity_Wrong_TellsWhatIsAllowed(string value, double least)
    {
        InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => RunDocuments.Read(read: Changed(
                path: "content/config/combat.json", edit: root => root["projectiles"].ShouldNotBeNull()[0]
                        .ShouldNotBeNull()["gravityUnitsPerSecondSquared"] = JsonNode.Parse(json: value))));
        DefinitionFault fault = DefinitionFault.Of(error: error).ShouldNotBeNull();
        (fault.Value, fault.Minimum, fault.Maximum).ShouldBe(expected: (value, (decimal)least, 1000m));
    }

    /// <summary>
    /// The game can make a fault for a value of its screen. It cannot set the numbers, and a long name is cut.
    /// </summary>
    [Theory]
    [InlineData(DefinitionReason.Empty)]
    [InlineData(DefinitionReason.Number)]
    [InlineData(DefinitionReason.NameEmpty)]
    [InlineData(DefinitionReason.NameLong)]
    public void Fault_FromTheGame_HasItsParts(DefinitionReason reason)
    {
        var fault = new DefinitionFault(file: "", field: "StartNight", value: "3", reason: reason);
        (fault.File, fault.Field, fault.Value, fault.Reason).ShouldBe(expected: ("", "StartNight", "3", reason));
        (fault.Minimum, fault.Maximum, fault.Step, fault.Other).ShouldBe(expected: (null, null, null, null));
        string name = "".PadRight(totalWidth: 300, paddingChar: 'a');
        new DefinitionFault(file: "", field: "Name", value: name, reason: reason).Value
                .ShouldBe(expected: name[..64]);
        (fault with { Value = name }).Value.ShouldBe(expected: name[..64]);
        (fault with { Value = "a\r\nb\tc\u2028d" }).Value.ShouldBe(expected: "a  b c d");
        (fault with { Value = name[..63] + "\U0001F9DF" }).Value.ShouldBe(expected: name[..63]);
        (fault with { Value = null }).Value.ShouldBeNull();
        InvalidDataException error = fault.ToException();
        error.Message.ShouldBe(expected: "RUN_SETTING_INVALID StartNight: " + reason);
        DefinitionFault.Of(error: error).ShouldBeSameAs(expected: fault);
        typeof(DefinitionFault).GetConstructors().ShouldHaveSingleItem().GetParameters().Length
                .ShouldBe(expected: 4);
    }

    /// <summary>A fault is found below any number of other errors, and only there.</summary>
    [Fact]
    public void Of_FindsTheFaultAtAnyDepth()
    {
        DefinitionFault.Of(error: null).ShouldBeNull();
        DefinitionFault.Of(error: new IOException(message: "disk")).ShouldBeNull();
        DefinitionFault.Of(error: new InvalidDataException(message: "field")).ShouldBeNull();
        Exception error = Should.Throw<InvalidDataException>(actual: () => RunDocuments.Read(read: Changed(
                path: Time, edit: root => root["nightSeconds"] = 0)));
        error.GetType().ShouldBe(expected: typeof(InvalidDataException));
        DefinitionFault fault = DefinitionFault.Of(error: error).ShouldNotBeNull();
        DefinitionFault.Of(error: new InvalidOperationException(message: "save", innerException: new IOException(
                message: "read", innerException: error))).ShouldBeSameAs(expected: fault);
    }

    /// <summary>E-26: a missing, an empty and a too large file have three reasons, and each names the file.</summary>
    [Theory]
    [MemberData(memberName: nameof(Files))]
    public void Phase09_E026_MissingOrEmptyFile_NamesTheFile(string file)
    {
        (byte[]? bytes, DefinitionReason reason, decimal? maximum)[] cases =
        [
            (null, DefinitionReason.MissingFile, null),
            ([], DefinitionReason.EmptyFile, null),
            (new byte[65537], DefinitionReason.LargeFile, 65536),
        ];
        foreach ((byte[]? bytes, DefinitionReason reason, decimal? maximum) in cases)
        {
            InvalidDataException error = Refused(path: Folder + file, bytes: bytes);
            error.Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + Folder + file + ": bytes");
            DefinitionFault.Of(error: error).ShouldBe(expected: new DefinitionFault(file: file, field: "", value: null,
                    reason: reason)
            {
                Maximum = maximum,
            });
        }
    }

    /// <summary>
    /// A file that is no JSON text, that is too deep or that cannot be read has no field. A file that can be read names
    /// a wrong head and a member that stands twice.
    /// </summary>
    [Fact]
    public void File_WrongBytes_IsAFormatError()
    {
        string json = Shipped(path: Time);
        string deep = "".PadRight(totalWidth: 16, paddingChar: '[') + "".PadRight(totalWidth: 16, paddingChar: ']');
        var format = new DefinitionFault(file: "time.json", field: "", value: null, reason: DefinitionReason.Format);
        foreach (byte[] bytes in new byte[][]
        {
            [.. Encoding.UTF8.GetBytes(s: json), 0xFF],
            Encoding.UTF8.GetBytes(s: json[..^20]),
            Encoding.UTF8.GetBytes(s: json.Replace(oldValue: "\"dawn\"", newValue: deep,
                    comparisonType: StringComparison.Ordinal)),
        })
        {
            DefinitionFault.Of(error: Refused(path: Time, bytes: bytes)).ShouldBe(expected: format);
        }

        DefinitionFault.Of(error: Should.Throw<InvalidDataException>(actual: () => RunDocuments.Read(read: (path, _) =>
                StringComparer.Ordinal.Equals(x: path, y: Time) ? throw new IOException(message: "disk")
                        : Encoding.UTF8.GetBytes(s: Shipped(path: path))))).ShouldBe(expected: format);
        const string Jobs = Folder + "jobs.json";
        string twice = Shipped(path: Jobs).Replace(oldValue: "\"hauling\": {",
                newValue: "\"hauling\": { \"a\": 1, \"a\": 2,", comparisonType: StringComparison.Ordinal);
        DefinitionFault.Of(error: Refused(path: Jobs, bytes: Encoding.UTF8.GetBytes(s: twice))).ShouldBe(
                expected: new DefinitionFault(file: "jobs.json", field: "hauling.a", value: "2",
                        reason: DefinitionReason.Twice));
        foreach ((string field, string raw, string value, string other) in new[]
        {
            ("id", "\"DT-03\"", "DT-03", "DT-02"),
            ("version", "2", "2", "1"),
        })
        {
            DefinitionFault.Of(error: Refusal(edits: ("time.json", field, raw))).ShouldBe(
                    expected: new DefinitionFault(file: "time.json", field: field, value: value,
                            reason: DefinitionReason.Fixed)
                    {
                        Other = other,
                    });
        }
    }

    /// <summary>U-04: a day and a night can last 30 minutes. Every other duration stays at 10 minutes.</summary>
    [Fact]
    public void Time_ThirtyMinutes_AreAccepted()
    {
        (string, string, string?) day = ("time.json", "daylightSeconds", "1800");
        Refusal(edits: [day, ("time.json", "nightSeconds", "1800")]).ShouldBeNull();
        foreach ((string file, string field, string value, decimal maximum) in new[]
        {
            ("time.json", "daylightSeconds", "1800.001", 1800m),
            ("time.json", "nightSeconds", "1800.001", 1800m),
            ("time.json", "eveningLeadSeconds", "600.001", 600m),
            ("combat.json", "attacks.0.intervalSeconds", "600.001", 600m),
            ("zombies.json", "archetypes.0.unarmedIntervalSeconds", "600.001", 600m),
        })
        {
            (string, string, string?)[] edits = field is "daylightSeconds" ? [(file, field, value)]
                    : [day, (file, field, value)];
            DefinitionFault.Of(error: Refusal(edits: edits)).ShouldBe(expected: new DefinitionFault(file: file,
                    field: field, value: value, reason: DefinitionReason.Range)
            {
                Minimum = 0.001m,
                Maximum = maximum,
            });
        }
    }

    /// <summary>
    /// Each field of a file gets wrong values. Each refusal names the field that has the wrong value, this value, and a
    /// reason with everything that its text needs. A wrong value can make a value of another file wrong. The
    /// refusal then names this other file. In the file itself the refusal names the changed field, one inside of it or
    /// around it, or it says that another field does not fit to the changed one. The few other cases stand in a list
    /// with their reason.
    /// </summary>
    [Theory]
    [MemberData(memberName: nameof(Files))]
    public void Sweep_EveryField_NamesFileFieldValueAndReason(string file)
    {
        (_, _, ImmutableArray<string> wrong, ImmutableSortedSet<string> apart) = _sweeps[key: file].Value;
        wrong.ShouldBeEmpty(customMessage: string.Join(separator: '\n', values: wrong));
        apart.ShouldBe(expected: _apart.Where(predicate: row => StringComparer.Ordinal.Equals(x: row.file, y: file))
                .SelectMany(selector: row => row.changed.Split(separator: ' ').Select(selector: changed => changed
                        + " -> " + row.named)).Order(comparer: StringComparer.Ordinal));
    }

    /// <summary>The sweep finds refused values in each file, so it cannot pass without any work.</summary>
    [Fact]
    public void Sweep_CountsItsWork()
    {
        _sweeps.Count.ShouldBe(expected: 17);
        ITestOutputHelper output = TestContext.Current.TestOutputHelper.ShouldNotBeNull();
        foreach ((string file, Lazy<(int refused, int loaded, ImmutableArray<string>,
                ImmutableSortedSet<string>)> sweep) in _sweeps)
        {
            output.WriteLine(message: string.Create(provider: CultureInfo.InvariantCulture,
                    handler: $"{file}: {sweep.Value.refused} refused, {sweep.Value.loaded} still load"));
            sweep.Value.refused.ShouldBeGreaterThan(expected: 0, customMessage: file);
        }
    }

    /// <summary>
    /// The whole list of rules without a better reason. Each other reason would tell a host something wrong here: these
    /// texts are longer than 0 and at most 128 characters long, no field gives their limit, and they stand there once.
    /// </summary>
    [Fact]
    public void Other_StandsOnlyForTheseIds()
    {
        string name = "\"" + "".PadRight(totalWidth: 126, paddingChar: 'x') + "\"";
        (string why, string field, (string file, string field, string? raw)[] edits)[] rules =
        [
            ("A text with a control character has the right length, and no reason names a single character.",
                "wildlifeZones.0.id", [("map-sites.json", "wildlifeZones.0.id", "\"left\\u0001zone\"")]),
            ("The game puts the name of the animal behind the ID of the zone, so no field gives the limit.",
                "wildlifeZones.0.id", [("map-sites.json", "wildlifeZones.0.id", name)]),
            ("The game joins the IDs of two portals for a wave, so the limit depends on each other portal.",
                "portals.0.id", [("map-sites.json", "portals.0.id", name)]),
            ("The game puts the ID of the main building before the place, and this ID stands in no file.",
                "mainAttachments.attachments.0.id", [("structures.json", "tiers.2.socketRefs.0", name),
                    ("towers.json", "mainAttachments.attachments.0.id", name)]),
        ];
        foreach ((string why, string field, (string file, string field, string? raw)[] edits) in rules)
        {
            DefinitionFault fault = DefinitionFault.Of(error: Refusal(edits: edits)).ShouldNotBeNull(
                    customMessage: why);
            (fault.File, fault.Field, fault.Reason).ShouldBe(expected: (edits[^1].file, field, DefinitionReason.Other),
                    customMessage: why);
        }
    }

    /// <summary>
    /// Changes values of the shipped files and gives the error of the whole set, or null when it loads. Without a raw
    /// value the field is removed.
    /// </summary>
    internal static Exception? Refusal(params (string file, string field, string? raw)[] edits)
    {
        return Record.Exception(testCode: () => RunDocuments.Read(read: (path, _) => Encoding.UTF8.GetBytes(
                s: edits.Where(predicate: edit => StringComparer.Ordinal.Equals(x: edit.file, y: Name(path: path)))
                        .Aggregate(seed: Shipped(path: path), func: (json, edit) => edit.raw is null
                                ? ConfigurationMutation.Without(json: json, path: edit.field)
                                : ConfigurationMutation.With(json: json, path: edit.field, raw: edit.raw)))));
    }

    private const string Folder = "content/config/";
    private const string Time = Folder + "time.json";

    /// <summary>
    /// The fields whose wrong value is told at another place of the same file, with the reason. A row must be used, so
    /// the list cannot hide a wrong place that comes later.
    /// </summary>
    private static readonly (string why, string file, string changed, string named)[] _apart =
    [
        ("The wall still names the clearing that is gone.", "map-sites.json", "clearings clearings.0 clearings.0.id",
            "walls.1.clearing"),
        ("The wall still names the portal that is gone.", "map-sites.json", "portals portals.0.id",
            "walls.2.requiresDestroyedPortals"),
        ("The clearing still names a wall and a tower that are gone.", "map-sites.json", "towers walls",
            "clearings.0.unlocks"),
        ("The body still names a food that is gone from the pool.", "zombie-loot.json", "foodPool.0",
            "optional.1.itemRefs"),
        ("The zone still counts an animal that is gone.", "food-wildlife.json", "wildlife.prey wildlife.prey.0",
            "wildlife.batchPerZone.rabbit"),
        ("The archers at the main building copy the values of a tower, and the text names both halves of the copy.",
            "towers.json", "profiles.0.damagePerArcher profiles.0.intervalSeconds",
            "mainAttachments.attackProfileTier"),
        ("A fee must be this part of the value of a building, and the text names the fee and the value.",
            "structures.json", "repair.fraction", "tiers.0.repairFee"),
    ];
    private static readonly ImmutableSortedDictionary<string, Lazy<(int refused, int loaded,
            ImmutableArray<string> wrong, ImmutableSortedSet<string> apart)>> _sweeps = RunDocuments.Paths
                    .ToImmutableSortedDictionary(keySelector: Name, elementSelector: path => new Lazy<(int, int,
                            ImmutableArray<string>, ImmutableSortedSet<string>)>(valueFactory: () => Sweep(
                                    path: path)), keyComparer: StringComparer.Ordinal);
    private static readonly JsonSerializerOptions _plain = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static string Shipped(string path)
    {
        return Encoding.UTF8.GetString(bytes: SurvivorsLoadTests.Resource(path: path,
                limit: RunDocuments.MaximumDocumentBytes));
    }

    private static string Name(string path)
    {
        return path[Folder.Length..];
    }

    /// <summary>Loads the file with each wrong value. Each load stands alone, so they run beside each other.</summary>
    private static (int refused, int loaded, ImmutableArray<string> wrong, ImmutableSortedSet<string> apart) Sweep(
            string path)
    {
        string json = Shipped(path: path);
        (bool refused, string? wrong, string? apart)[] results = [.. ConfigurationMutation.Fields(json: json)
                .SelectMany(selector: field => Values(value: ConfigurationMutation.At(json: json, path: field)).Select(
                        selector: raw => (field, raw))).ToArray().AsParallel().AsOrdered().Select(selector: row =>
                                Judged(path: path, json: json, field: row.field, raw: row.raw))];
        int refused = results.Count(predicate: result => result.refused);
        return (refused, results.Length - refused, [.. results.Select(selector: result => result.wrong)
                .OfType<string>()], results.Select(selector: result => result.apart).OfType<string>()
                        .ToImmutableSortedSet(comparer: StringComparer.Ordinal));
    }

    /// <summary>
    /// Loads the file with one wrong value. A refusal can have a defect, or it can name another place than the field.
    /// </summary>
    private static (bool refused, string? wrong, string? apart) Judged(string path, string json, string field,
            string? raw)
    {
        string changed = raw is null ? ConfigurationMutation.Without(json: json, path: field)
                : ConfigurationMutation.With(json: json, path: field, raw: raw);
        if (Refusal(path: path, json: changed) is not { } error)
        {
            return (false, null, null);
        }

        if (Defect(path: path, json: changed, error: error) is { } defect)
        {
            return (true, field + " = " + (raw ?? "nothing") + ": " + defect, null);
        }

        return (true, null, Elsewhere(path: path, field: field, error: error) is { } named ? field + " -> " + named
                : null);
    }

    /// <summary>Gets the wrong values for a field, written as JSON. Null stands for a missing field.</summary>
    private static ImmutableArray<string?> Values(JsonNode? value)
    {
        ImmutableArray<string?> always = ["{}", null, "null"];
        return value switch
        {
            JsonArray { Count: > 0 } rows => [.. always, "[]", new JsonArray(items: [.. rows.Prepend(
                    element: rows[index: 0]).Select(selector: row => row?.DeepClone())]).ToJsonString()],
            JsonArray => [.. always, "[]"],
            JsonValue plain when plain.TryGetValue(value: out bool flag) => [.. always, flag ? "false" : "true"],
            JsonValue plain when plain.TryGetValue(value: out decimal number) => [.. always, "-1000001", "1000000001",
                (number + 0.0001m).ToString(provider: CultureInfo.InvariantCulture)],
            JsonValue => [.. always, "\"\"", "\"no-such-name\"", "\"" + "".PadRight(totalWidth: 129,
                    paddingChar: 'x') + "\""],
            _ => always,
        };
    }

    private static Exception? Refusal(string path, string json)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(s: json);
        return Record.Exception(testCode: () => RunDocuments.Read(read: (name, limit) =>
                StringComparer.Ordinal.Equals(x: name, y: path) ? bytes
                        : SurvivorsLoadTests.Resource(path: name, limit: limit)));
    }

    private static InvalidDataException Refused(string path, byte[]? bytes)
    {
        return Should.Throw<InvalidDataException>(actual: () => RunDocuments.Read(read: (name, limit) =>
                StringComparer.Ordinal.Equals(x: name, y: path) ? bytes
                        : SurvivorsLoadTests.Resource(path: name, limit: limit)));
    }

    /// <summary>
    /// Says what is wrong with a refusal, or gives null when it names the right thing. No part has a slash, except the
    /// right value of a few fields that is itself a name with a slash, like <c>content/config/time.json</c>. A host
    /// must see the whole text to repair such a field, so only the exact value of the shipped file is allowed.
    /// </summary>
    private static string? Defect(string path, string json, Exception error)
    {
        if (error is not InvalidDataException || DefinitionFault.Of(error: error) is not { } fault)
        {
            return "no fault in " + error;
        }

        string named = RunDocuments.Paths.First(predicate: other => error.Message.StartsWith(
                value: "RUN_DEFINITION_INVALID " + other + ": ", comparisonType: StringComparison.Ordinal));
        string shipped = Shipped(path: named);
        bool own = StringComparer.Ordinal.Equals(x: named, y: path);
        json = own ? json : shipped;
        bool stands = ConfigurationMutation.Has(json: json, path: fault.Field, value: out JsonNode? value);
        string? shown = stands ? Shown(value: value) : null;
        int dot = fault.Field.LastIndexOf(value: '.');
        bool parent = ConfigurationMutation.Has(json: json, path: dot < 0 ? "" : fault.Field[..dot], value: out _);
        bool parts = fault.Reason switch
        {
            DefinitionReason.WholeRange or DefinitionReason.Range => fault.Minimum < fault.Maximum,
            DefinitionReason.Step => fault.Step is not null,
            DefinitionReason.Relation or DefinitionReason.Fixed => fault.Other is { Length: > 0 },
            _ => true,
        };

        bool whole = fault.Reason is DefinitionReason.Fixed && ConfigurationMutation.Has(json: shipped,
                path: fault.Field, value: out JsonNode? right) && StringComparer.Ordinal.Equals(x: Shown(value: right),
                        y: fault.Other);
        string told = fault.File + fault.Field + (whole ? "" : fault.Other);
        bool correct = StringComparer.Ordinal.Equals(x: fault.File, y: Name(path: named))
                && (own || fault.Reason is DefinitionReason.Unknown || fault.Other is { } other
                        && other.StartsWith(value: Name(path: path) + ": ", comparisonType: StringComparison.Ordinal))
                && StringComparer.Ordinal.Equals(x: fault.Value, y: shown) && parent && parts
                && fault.Reason is not DefinitionReason.Other && told.IndexOfAny(anyOf: ['/', '\\']) < 0
                && !told.Contains(value: "res:", comparisonType: StringComparison.Ordinal);
        return correct ? null : fault + " for " + error.Message;
    }

    /// <summary>
    /// Gives the field that a refusal names when nobody changed it, or null when it names the right one. Right is the
    /// changed field, a field inside of it, or the one that holds it. Another field of the same file is right only
    /// when the reason names the changed one as the other half of a rule for both.
    /// </summary>
    private static string? Elsewhere(string path, string field, Exception error)
    {
        DefinitionFault fault = DefinitionFault.Of(error: error).ShouldNotBeNull();
        bool right = !StringComparer.Ordinal.Equals(x: fault.File, y: Name(path: path))
                || Related(one: fault.Field, other: field)
                || (fault.Other is { } other && Related(one: other, other: field));
        return right ? null : fault.Field;
    }

    /// <summary>Says whether two fields are the same, or one of them is inside of the other.</summary>
    private static bool Related(string one, string other)
    {
        return StringComparer.Ordinal.Equals(x: one, y: other)
                || one.StartsWith(value: other + ".", comparisonType: StringComparison.Ordinal)
                || other.StartsWith(value: one + ".", comparisonType: StringComparison.Ordinal);
    }

    private static string Shown(JsonNode? value)
    {
        string text = value is JsonValue plain && plain.TryGetValue(value: out string? words)
                ? words.Length == 0 ? "\"\"" : words : value?.ToJsonString(options: _plain) ?? "null";
        return text.Length > 64 ? text[..64] : text;
    }

    /// <summary>Gives the shipped files with an edit of one of them.</summary>
    private static Func<string, int, byte[]?> Changed(string path, Action<JsonNode> edit)
    {
        JsonNode root = JsonNode.Parse(utf8Json: SurvivorsLoadTests.Resource(path: path,
                limit: RunDocuments.MaximumDocumentBytes)).ShouldNotBeNull();
        edit(obj: root);
        byte[] bytes = Encoding.UTF8.GetBytes(s: root.ToJsonString());
        return (name, limit) => StringComparer.Ordinal.Equals(x: name, y: path) ? bytes
                : SurvivorsLoadTests.Resource(path: name, limit: limit);
    }
}

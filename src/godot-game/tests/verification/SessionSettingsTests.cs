using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the values and the limits of the session file, which a save keeps with the other files.</summary>
[Trait("Tier", "1")]
public sealed class SessionSettingsTests
{
    /// <summary>The shipped file has the values that the specification names.</summary>
    [Fact]
    public void SessionSettings_ShippedFile_HasTheDocumentedValues()
    {
        var settings = SessionSettings.Parse(json: Shipped());
        settings.ShouldBe(expected: new SessionSettings
        {
            ParticipantLimit = 4,
            ConnectionLossSeconds = 10,
            JoinTimeoutSeconds = 30,
            AutosavesPerRun = 3,
            SavesAtDawn = true,
            Host = new HostSettings
            {
                StartNight = Range(minimum: 1, maximum: 30, step: 1),
                DayMinutes = Range(minimum: 1, maximum: 30, step: 0.5m),
                NightMinutes = Range(minimum: 2, maximum: 30, step: 0.5m),
                StageDays = Range(minimum: 1, maximum: 30, step: 1),
                NightWaves = Range(minimum: 10, maximum: 200, step: 10),
                RetaliationWaves = Range(minimum: 10, maximum: 200, step: 10),
            },
        });
        RunDefinitions.Default.Session.ShouldBe(expected: settings);
        RunDocuments.Read(read: SurvivorsLoadTests.Resource).Session.ShouldBe(expected: settings);
    }

    /// <summary>
    /// Each field accepts both ends of its range. One step outside, without the field and as a text it is refused, and
    /// the message names the file and the field.
    /// </summary>
    [Theory]
    [InlineData("session.participantLimit", 1, 4, 1)]
    [InlineData("session.connectionLossSeconds", 3, 60, 1)]
    [InlineData("session.joinTimeoutSeconds", 5, 120, 1)]
    [InlineData("saves.autosavesPerRun", 1, 100, 1)]
    [InlineData("hostSettings.startNight", 1, 1000, 1)]
    [InlineData("hostSettings.stageDays", 1, 1000, 1)]
    [InlineData("hostSettings.dayMinutes", 0.5, 30, 0.001)]
    [InlineData("hostSettings.nightMinutes", 0.5, 30, 0.001)]
    [InlineData("hostSettings.nightWavePercent", 1, 1000, 1)]
    [InlineData("hostSettings.retaliationWavePercent", 1, 1000, 1)]
    public void SessionSettings_OutsideARange_IsRefused(string field, double minimum, double maximum, double step)
    {
        (decimal low, decimal high, decimal unit) = ((decimal)minimum, (decimal)maximum, (decimal)step);
        bool row = field.StartsWith(value: "hostSettings.", comparisonType: StringComparison.Ordinal);
        if (row)
        {
            Accepts(edit: root => Node(root: root, path: field + ".minimum", value: low));
            Accepts(edit: root => Node(root: root, path: field + ".maximum", value: high));
            Accepts(edit: root => Node(root: root, path: field + ".step", value: low));
            Accepts(edit: root => Node(root: root, path: field + ".step", value: high));
            Refuses(field: field + ".minimum", edit: root =>
            {
                Node(root: root, path: field + ".minimum", value: 20);
                Node(root: root, path: field + ".maximum", value: 19);
            });
            Refuses(field: field + ".step", edit: root => Node(root: root, path: field + ".step", value: 0));
        }
        else
        {
            Accepts(edit: root => Node(root: root, path: field, value: low));
            Accepts(edit: root => Node(root: root, path: field, value: high));
        }

        foreach (string name in row ? new[] { ".minimum", ".maximum", ".step" } : [""])
        {
            string path = field + name;
            foreach (JsonNode? value in new JsonNode?[] { low - unit, high + unit, "10", null, true })
            {
                Refuses(field: path, edit: root => Node(root: root, path: path, value: value));
            }

            Refuses(field: path, edit: root => Parent(root: root, path: path).Remove(
                    propertyName: path[(path.LastIndexOf(value: '.') + 1)..]).ShouldBeTrue());
        }
    }

    /// <summary>The only moment of an autosave is the dawn, named once or not at all.</summary>
    [Fact]
    public void SessionSettings_AutosaveTriggers_AreTheDawnOrNothing()
    {
        Accepts(edit: root => Node(root: root, path: Triggers, value: new JsonArray())).SavesAtDawn.ShouldBeFalse();
        Accepts(edit: root => Node(root: root, path: Triggers, value: new JsonArray(items: ["dawn"])))
                .SavesAtDawn.ShouldBeTrue();
        foreach (string wrong in new[] { "[\"dawn\",\"dawn\"]", "[\"dusk\"]", "[1]", "[null]", "\"dawn\"", "null" })
        {
            Refuses(field: Triggers, edit: root => Node(root: root, path: Triggers,
                    value: JsonNode.Parse(json: wrong)));
        }

        Refuses(field: Triggers, edit: root => Parent(root: root, path: Triggers).Remove(
                propertyName: "autosaveTriggers").ShouldBeTrue());
    }

    /// <summary>The file has the ID DT-16 and version 1, and each of its three sections is an object.</summary>
    [Fact]
    public void SessionSettings_WrongFrame_IsRefused()
    {
        Refuses(field: "header", edit: root => root["id"] = "DT-15");
        Refuses(field: "version", edit: root => root["version"] = 1.5m);
        Refuses(field: "version", edit: root => root["version"] = 2);
        foreach (string section in new[] { "session", "saves", "hostSettings" })
        {
            Refuses(field: section, edit: root => root.Remove(propertyName: section).ShouldBeTrue());
            Refuses(field: section, edit: root => root[section] = new JsonArray());
        }

        foreach ((byte[]? json, DefinitionReason reason) in new (byte[]?, DefinitionReason)[]
        {
            (null, DefinitionReason.MissingFile), ([], DefinitionReason.EmptyFile),
        })
        {
            InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => SessionSettings.Parse(
                    json: json));
            error.Message.ShouldBe(expected: Prefix + "bytes");
            DefinitionFault.Of(error: error).ShouldNotBeNull().Reason.ShouldBe(expected: reason);
        }
    }

    private const string Triggers = "saves.autosaveTriggers";
    private const string Prefix = "RUN_DEFINITION_INVALID content/config/session-save.json: ";

    private static byte[] Shipped()
    {
        return SurvivorsLoadTests.Resource(path: RunDocuments.SessionPath, limit: RunDocuments.MaximumDocumentBytes);
    }

    private static HostRange Range(decimal minimum, decimal maximum, decimal step)
    {
        return new HostRange { Minimum = minimum, Maximum = maximum, Step = step };
    }

    private static SessionSettings Accepts(Action<JsonObject> edit)
    {
        return SessionSettings.Parse(json: Edited(edit: edit));
    }

    private static void Refuses(string field, Action<JsonObject> edit)
    {
        byte[] bytes = Edited(edit: edit);
        Should.Throw<InvalidDataException>(actual: () => SessionSettings.Parse(json: bytes))
                .Message.ShouldStartWith(expected: Prefix + field);
    }

    private static byte[] Edited(Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: Shipped()).ShouldNotBeNull().AsObject();
        edit(obj: root);
        return Encoding.UTF8.GetBytes(s: root.ToJsonString());
    }

    private static JsonObject Parent(JsonObject root, string path)
    {
        return path.Split(separator: '.')[..^1].Aggregate(seed: root, func: (parent, name) =>
                parent[name].ShouldNotBeNull().AsObject());
    }

    private static void Node(JsonObject root, string path, JsonNode? value)
    {
        Parent(root: root, path: path)[path[(path.LastIndexOf(value: '.') + 1)..]] = value;
    }
}

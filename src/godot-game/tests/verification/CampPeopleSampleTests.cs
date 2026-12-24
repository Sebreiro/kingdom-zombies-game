using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the People samples of the inspection hub: the rows that the hub makes for each one go through the People
/// model of the game and show the camp that the sample describes, and a sample that no run can have is refused.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampPeopleSampleTests
{
    /// <summary>
    /// Each sample shows its people on its places, a recruit button that is on only with a free place and 12 money,
    /// and a plus that is on only for a job with a free place, a payable price and somebody unemployed. The jobs with
    /// a plus are every job, the cheap ones, the ones outside a building, or none.
    /// </summary>
    [Theory]
    [InlineData("people.normal", 9, 16, true, "outside")]
    [InlineData("people.start", 6, 6, false, "none")]
    [InlineData("people.cash", 7, 8, false, "cheap")]
    [InlineData("people.crowd", 40, 40, false, "outside")]
    [InlineData("people.controlled", 8, 8, false, "none")]
    [InlineData("people.pending", 9, 16, true, "outside")]
    [InlineData("people.refused", 9, 18, true, "every")]
    [InlineData("people.destroyed", 9, 8, false, "outside")]
    [InlineData("people.alarm", 14, 18, true, "outside")]
    public void PeopleSample_EveryState_ShowsItsCampInTheGame(string id, int people, int places, bool recruit,
            string open)
    {
        using var wire = JsonDocument.Parse(json: Wire(document: Document(), id: id));
        CampRosterView view = View(wire: wire.RootElement);
        view.Header.Population.ShouldBe(expected: Fixture.Line(id: "camp.people.population",
                arguments: [("population", people), ("places", places)]));
        view.Header.RecruitEnabled.ShouldBe(expected: recruit);
        view.Board.Rows.Where(predicate: row => row.PlusEnabled).Select(selector: row => row.Id).ShouldBe(
                expected: Open(jobs: open), ignoreOrder: true);
    }

    /// <summary>The document has no other People sample, so the test above sees every one.</summary>
    [Fact]
    public void PeopleSamples_Document_HoldsNineStates()
    {
        JsonNode root = JsonNode.Parse(utf8Json: Document()).ShouldNotBeNull();
        root["samples"].ShouldNotBeNull().AsArray().OfType<JsonNode>().Where(predicate: sample =>
                Reader.Same(left: (string?)sample["surface"], right: "people")).Select(selector: sample =>
                        (string?)sample["state"]).ShouldBe(expected: ["normal", "start", "cash", "crowd",
                            "controlled", "pending", "refused", "destroyed", "alarm"], ignoreOrder: true);
    }

    /// <summary>
    /// A sample that no run can have stops the hub with the code, the sample and the reason: a player without a
    /// survivor, a sleeper by day, a name that does not match its number, a worker at a building nobody built and a
    /// selected row that does not exist.
    /// </summary>
    [Theory]
    [InlineData("player", "player")]
    [InlineData("sleeper", "time survivor-02")]
    [InlineData("name", "name survivor-02")]
    [InlineData("target", "target survivor-02")]
    [InlineData("row", "row nobody")]
    public void PeopleSample_ImpossibleCamp_IsRefused(string fault, string detail)
    {
        JsonNode root = JsonNode.Parse(utf8Json: Document()).ShouldNotBeNull();
        JsonNode start = root["samples"].ShouldNotBeNull().AsArray().OfType<JsonNode>().Single(predicate: sample =>
                Reader.Same(left: (string?)sample["id"], right: "people.start"));
        JsonNode second = start["people"].ShouldNotBeNull()[index: 1].ShouldNotBeNull();
        switch (fault)
        {
            case "player":
                start["player"] = "survivor-02";
                break;
            case "sleeper":
                second["activity"] = "Sheltering";
                break;
            case "name":
                second["ordinal"] = 12;
                break;
            case "target":
                second["activity"] = "Building";
                second["target"] = "right.sawmill.1";
                break;
            case "row":
                start["row"] = "nobody";
                break;
        }

        TargetInvocationException error = Should.Throw<TargetInvocationException>(actual: () => Wire(
                document: JsonSerializer.SerializeToUtf8Bytes(value: root), id: "people.start"));
        error.InnerException.ShouldBeOfType<InvalidDataException>().Message.ShouldBe(
                expected: "CAMP_PEOPLE_SAMPLE people.start " + detail);
    }

    private static string[] Open(string jobs)
    {
        string[] outside = ["gatherer", "hunter", "melee-warrior", "warrior-archer", "worker"];
        return jobs switch
        {
            "none" => [],
            "cheap" => ["gatherer", "worker"],
            "outside" => outside,
            "every" => [.. outside, "lumberjack", "workshop-master"],
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(jobs), actualValue: jobs, message: null),
        };
    }

    private static byte[] Document()
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/ui/camp-panels.json"));
    }

    /// <summary>Gets the rows of one sample from the compiled hub, which is a part of the game program.</summary>
    private static string Wire(byte[] document, string id)
    {
        var assembly = Assembly.Load(rawAssembly: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/.godot/mono/temp/bin/Debug/KingdomZombies.dll")));
        MethodInfo method = assembly.GetType(name: "KingdomZombies.Inspection.Camp.CampJobWire", throwOnError: true)
                .ShouldNotBeNull().GetMethod(name: "Wire", bindingAttr: BindingFlags.NonPublic | BindingFlags.Static)
                .ShouldNotBeNull();
        return method.Invoke(obj: null, parameters: [document, id]).ShouldBeOfType<string>();
    }

    /// <summary>Builds the People view of the game from the rows, as the camp window does for the acting player.
    /// </summary>
    private static CampRosterView View(JsonElement wire)
    {
        long epoch = wire.GetProperty(propertyName: "Epoch").GetInt64();
        JsonElement camp = wire.GetProperty(propertyName: "Camp");
        var scope = new FoundationRunView(revision: 1, epoch: epoch, token: 0,
                header: camp.GetProperty(propertyName: "Header"),
                rows: [.. camp.GetProperty(propertyName: "Rows").EnumerateArray()]);
        var status = new FoundationRunView(revision: 1, epoch: epoch, token: 0,
                header: wire.GetProperty(propertyName: "Status"), rows: []);
        var readback = new FoundationRunReadback(roster: Fixture.Base.Roster,
                world: wire.GetProperty(propertyName: "World"),
                views: ImmutableDictionary<string, FoundationRunView>.Empty.Add(key: Model.CampScope, value: scope)
                        .Add(key: "status", value: status), feedback: null);
        return new Roster().Build(copy: Fixture.English, readback: readback, epoch: epoch,
                survivor: Reader.Text(row: wire, name: "Survivor"), result: null, inFlight: null, now: 0);
    }
}

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Opens real solo hosts for the tests of the People tab and builds the view of their readback. It holds no test.
/// <see cref="CampPeopleFixture"/> makes the camps that no host runs.
/// </summary>
internal static class CampPeopleHost
{
    /// <summary>Builds the view of the real host's present readback.</summary>
    internal static CampRosterView Live(Roster roster, FoundationCoordinator solo, long epoch,
            CampWindowOutcome? result = null, long now = 0)
    {
        return roster.Build(copy: Fixture.English, readback: solo.ReadRunRender().ShouldNotBeNull(), epoch: epoch,
                survivor: Fixture.Owner, result: result, inFlight: null, now: now);
    }

    /// <summary>
    /// Opens a real solo host on the packaged content: its camp has the records of the main building, the barracks,
    /// the sawmill and the workshop. The owner carries the money and one survivor is a gatherer.
    /// </summary>
    internal static (FoundationRunReadback real, long epoch) Packaged(int money, string gatherer)
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, read: SurvivorsLoadTests.Resource);
        solo.Update(elapsedMilliseconds: 0);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: solo);
        CampRecruitTests.AtCamp(session: session);
        CampRecruitTests.Assign(session: session, role: "gatherer", ids: gatherer);
        _ = CampRecruitTests.Fund(session: session, amount: money);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        return (solo.ReadRunRender().ShouldNotBeNull(), solo.LocalRunControl.ShouldNotBeNull().generation);
    }

    /// <summary>
    /// Makes the People, Sites and Works rows of a real world again with the fixture, from the ids, the kinds and the
    /// few values that the fixture takes. The plants are the real ones.
    /// </summary>
    internal static JsonElement Copied(JsonElement world)
    {
        ImmutableArray<JsonElement> Rows(string name)
        {
            return Reader.Collection(world: world, name: name);
        }

        var kinds = Rows(name: "Sites").ToDictionary(keySelector: row => Reader.Text(row: row, name: "Id"),
                elementSelector: row => Reader.Text(row: row, name: "Kind"), comparer: StringComparer.Ordinal);
        IEnumerable<JsonElement> people = Rows(name: "People").Select(selector: row => Fixture.Person(
                id: Reader.Text(row: row, name: "Id"), ordinal: row.GetProperty(propertyName: "Ordinal").GetInt64(),
                role: Reader.Text(row: row, name: "Role"), activity: Reader.Text(row: row, name: "Activity"),
                target: row.GetProperty(propertyName: "TargetId").GetString(),
                slot: Number(row: row, name: "ControllerSlot"),
                atMainBuilding: row.GetProperty(propertyName: "AtMainBuilding").GetBoolean()));
        IEnumerable<JsonElement> sites = Rows(name: "Sites").Select(selector: row => Fixture.Site(
                id: Reader.Text(row: row, name: "Id"), kind: Reader.Text(row: row, name: "Kind"),
                side: Reader.Text(row: row, name: "Side"), x: row.GetProperty(propertyName: "X").GetInt64(),
                standing: Reader.Text(row: row, name: "State") is "Completed"));
        IEnumerable<JsonElement> works = Rows(name: "Works").Select(selector: row => Fixture.Works(
                id: Reader.Text(row: row, name: "Id"), kind: kinds[Reader.Text(row: row, name: "Id")],
                places: Number(row: row, name: "Places") ?? 0, stashWood: Number(row: row, name: "StashWood") ?? 0));
        return Fixture.World(people: people, sites: sites, works: works, plants: Rows(name: "Plants"));
    }

    /// <summary>
    /// Opens a real solo host whose camp has 8 places and 7 people: the main building is on level 2 and one survivor
    /// without a job has come. The owner carries the money.
    /// </summary>
    internal static (FoundationCoordinator solo, FoundationSession session, long epoch) Roomy(int money)
    {
        (FoundationCoordinator solo, FoundationSession session, long epoch) = CampTabTests.OpenSolo();
        CampRecruitTests.MainTier(session: session, tier: 2);
        CampRecruitTests.Grow(session: session, count: 1, role: "unassigned");
        _ = CampRecruitTests.Fund(session: session, amount: money);
        solo.Update(elapsedMilliseconds: 0);
        return (solo, session, epoch);
    }

    private static int? Number(JsonElement row, string name)
    {
        JsonElement value = row.GetProperty(propertyName: name);
        return value.ValueKind is JsonValueKind.Null ? null : value.GetInt32();
    }
}

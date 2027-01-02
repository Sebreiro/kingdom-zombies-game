using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that one dawn is one autosave, that nothing of a dawn happens again after a load, and that the world goes on
/// while a save is written. The session has the definitions of the game, and the worker of the saves works by hand.
/// </summary>
[Trait("Tier", "1")]
public sealed class DawnOnceTests
{
    /// <summary>
    /// E-40: zombies stand near their portals at the end of a night, and one step goes over the dawn. The autosave of
    /// this step has the new day, full plants, the new wildlife, no wave and every zombie on its way home. The loaded
    /// run goes on without a second dawn, and its zombies are gone after a few seconds.
    /// </summary>
    [Fact]
    public void Phase09_E040_DawnSave_HoldsTheDayAndRepeatsNothing()
    {
        FoundationSession night = CampaignClockTests.Before(session: CampaignRootTests.Authored(),
                boundary: Dusk, day: 2, night: true);
        night.Step(elapsedMilliseconds: 2000);
        ZombieRetreatTests.SetClock(session: night, at: Dawn - 1000);
        CampOrderTests.Seed(session: night, edit: root => CampSeamTests.Rows(root: root, section: "Resources",
                name: "Plants")[0].ShouldNotBeNull()["Stock"] = 0);
        CampResourcesState before = Root(session: night).Camp.Resources;
        before.Plants[0].Stock.ShouldBe(expected: 0);
        Awake(session: night).ShouldNotBeEmpty();
        using var bench = new SaveServiceBench(session: night);
        bench.Step();
        night.Step(elapsedMilliseconds: Dawn + 100 - night.LocalWorld.elapsedMilliseconds);
        bench.Step();
        bench.Settle();
        SaveEntry saved = bench.Service.Report.Last.ShouldNotBeNull();
        (saved.Kind, saved.Header?.Day, saved.Header?.Night).ShouldBe(expected: (SaveKind.Dawn, 3, false));

        FoundationSession loaded = Open(bench: bench, entry: saved);
        RunPublication dawn = Root(session: loaded);
        (dawn.Camp.Clock.Day, dawn.ElapsedMilliseconds).ShouldBe(expected: (3, Dawn + 100));
        dawn.Camp.Clock.Processed.ToArray().ShouldBe(expected: CampClockTests.DawnIds(day: 3));
        dawn.Camp.Resources.Plants[0].Stock.ShouldBe(expected: 8);
        dawn.Camp.Resources.Animals.Count(predicate: row => row.Day == 3).ShouldBeGreaterThan(expected: 0);
        dawn.Campaign.Waves.ShouldBeEmpty();
        Awake(session: loaded).Select(selector: row => row.Mode).Distinct().ShouldBe(expected:
                [ZombieMode.Retreat]);

        bench.Service.Step(session: loaded, run: bench.Run);
        loaded.Step(elapsedMilliseconds: 100);
        bench.Service.Step(session: loaded, run: bench.Run);
        RunPublication next = Root(session: loaded);
        next.ElapsedMilliseconds.ShouldBe(expected: Dawn + 200);
        Animals(root: next).ShouldBe(expected: Animals(root: dawn));
        next.Camp.Resources.WildlifeDraw.ShouldBe(expected: dawn.Camp.Resources.WildlifeDraw);
        next.Camp.Resources.Plants.ShouldBe(expected: dawn.Camp.Resources.Plants);
        next.Campaign.LastDawnDay.ShouldBe(expected: 3);
        next.Camp.Events.Count(predicate: row => row.Kind == CampEventKind.Dawn).ShouldBe(
                expected: dawn.Camp.Events.Count(predicate: row => row.Kind == CampEventKind.Dawn));
        for (int step = 0; step < 100; step++)
        {
            loaded.Step(elapsedMilliseconds: 100);
            bench.Service.Step(session: loaded, run: bench.Run);
        }

        Awake(session: loaded).ShouldBeEmpty();
        bench.Work.ShouldBeEmpty();
        bench.Names().ShouldBe(expected: ["00000001-dawn.kzsave"]);
    }

    /// <summary>
    /// E-41: two loads of one autosave and the same 20 steps are the same world. Only the session and the players that
    /// entered it differ.
    /// </summary>
    [Fact]
    public void Phase09_E041_SameDawnSaveTwice_GivesTheSameDay()
    {
        using SaveServiceBench bench = AfterDawn();
        SaveEntry entry = bench.Service.Report.Last.ShouldNotBeNull();
        string Play(string name)
        {
            FoundationSession loaded = Open(bench: bench, entry: entry, name: name);
            string start = World(session: loaded);
            for (int step = 0; step < 20; step++)
            {
                loaded.Step(elapsedMilliseconds: 500);
            }

            StringComparer.Ordinal.Equals(x: World(session: loaded), y: start).ShouldBeFalse();
            loaded.LocalWorld.elapsedMilliseconds.ShouldBe(expected: SaveServiceBench.DayLength + 10_100);
            return World(session: loaded);
        }

        Play(name: "second").ShouldBe(expected: Play(name: "first"));
    }

    /// <summary>
    /// The other half of E-03: a dawn comes while a manual save is written. Its autosave starts right after that save
    /// and has the moment of the dawn, although the run went on for 4 s.
    /// </summary>
    [Fact]
    public void DawnDuringASave_IsWrittenRightAfter()
    {
        using var bench = new SaveServiceBench(session: SaveServiceBench.ShortDays());
        bench.Session.Step(elapsedMilliseconds: SaveServiceBench.DayLength - 100);
        bench.Step();
        bench.Save().ShouldBe(expected: SaveAnswer.Started);
        bench.Session.Step(elapsedMilliseconds: 200);
        bench.Step();
        bench.Session.Step(elapsedMilliseconds: 4000);
        bench.Step();
        bench.Names().ShouldBeEmpty();
        bench.Settle();
        bench.Names().ShouldBe(expected: ["00000001-manual.kzsave"]);
        bench.Service.Report.Kind.ShouldBe(expected: SaveKind.Dawn);
        bench.Settle();
        bench.Names().ShouldBe(expected: ["00000001-manual.kzsave", "00000002-dawn.kzsave"]);
        Open(bench: bench, entry: bench.Service.Report.Last.ShouldNotBeNull()).LocalWorld.elapsedMilliseconds
                .ShouldBe(expected: SaveServiceBench.DayLength + 100);
    }

    /// <summary>
    /// E-45: a manual save waits in the worker and the host has its menu open, while a guest fights. In 2 s the clocks
    /// of both go on by 2 s, and the blow of the guest hurts its target.
    /// </summary>
    [Fact]
    public void Phase09_E045_MenuOpenAndGuestFights_BothClocksGoOn()
    {
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource);
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession host = room.Host.Session.ShouldNotBeNull();
        using var bench = new SaveServiceBench(session: host);
        RunMenuModel menu = RunMenuModelTests.Menu();
        menu.Show(saves: true, seen: 0);
        bench.Save().ShouldBe(expected: SaveAnswer.Started);
        string fighter = host.Population.FindLivingControl(bindingId: guest.BindingId).ShouldNotBeNull().SurvivorId;
        decimal place = SurvivorsMeleeTests.Survivor(session: host, id: fighter).PositionSubunitsExact;
        CampSafetyTests.Threat(session: host, id: "target", x: place + 700);
        room.Exchange(sender: 2, guest: guest);
        (long hostTime, long guestTime) = (Time(player: room.Host), Time(player: guest));
        guestTime.ShouldBe(expected: hostTime);
        (long sequence, _) = guest.SubmitRunAction(kind: "attack", request: JsonSerializer.SerializeToElement(
                value: new { AimX = place + 700, AimY = 1000 })).ShouldNotBeNull();
        for (int frame = 0; frame < 20; frame++)
        {
            room.Exchange(sender: 2, guest: guest, elapsed: 100);
            bench.Step();
            (menu.Open, bench.Service.Saving).ShouldBe(expected: (true, true));
        }

        (Time(player: room.Host), Time(player: guest)).ShouldBe(expected: (hostTime + 2000, guestTime + 2000));
        guest.RunActionFeedback.ShouldBe(expected: (sequence, "attack", "Accepted", false));
        SurvivorsMeleeTests.Survivor(session: host, id: "target").Health.ShouldBeLessThan(expected: 100);
        bench.Settle();
        Open(bench: bench, entry: bench.Service.Report.Last.ShouldNotBeNull()).LocalWorld.elapsedMilliseconds
                .ShouldBe(expected: hostTime);
    }

    /// <summary>Five dawns and two manual saves leave the last three autosaves and both manual saves.</summary>
    [Fact]
    public void FiveDawns_WithTwoManualSaves_LeaveThreeAutosaves()
    {
        using var bench = new SaveServiceBench(session: SaveServiceBench.ShortDays());
        bench.Step();
        for (int dawn = 1; dawn <= 5; dawn++)
        {
            if (dawn is 1 or 3)
            {
                bench.Save().ShouldBe(expected: SaveAnswer.Started);
                bench.Settle();
            }

            bench.Session.Step(elapsedMilliseconds: SaveServiceBench.DayLength);
            bench.Step();
            bench.Settle();
            bench.Work.ShouldBeEmpty();
        }

        bench.Names().ShouldBe(expected: ["00000001-manual.kzsave", "00000004-manual.kzsave",
            "00000005-dawn.kzsave", "00000006-dawn.kzsave", "00000007-dawn.kzsave"]);
        bench.Store.List().Runs.Single().Saves.Where(predicate: row => row.Kind is SaveKind.Dawn)
                .Select(selector: row => row.Header?.Day).Order().ShouldBe(expected: [4, 5, 6]);
    }

    /// <summary>N-01: a guest is in the run at the dawn, and the autosave does not have its address.</summary>
    [Fact]
    public void DawnSave_WithAGuest_HasNoAddress()
    {
        const string GuestAddress = "192.168.0.77";
        using var bench = new SaveServiceBench(session: SaveServiceBench.ShortDays());
        bench.Session.AddParticipant(bindingId: "guest", playerId: "guest-player", actorId: "guest-actor",
                label: "Guest").ShouldBeTrue();
        bench.Run = bench.Run with { Hosted = true };
        bench.Step();
        bench.Session.Step(elapsedMilliseconds: SaveServiceBench.DayLength);
        bench.Step();
        bench.Settle();
        (JsonObject header, byte[] packed) = SaveFileTests.Parts(file: File.ReadAllBytes(path: Path.Combine(
                path1: bench.Folder, path2: SaveStoreTests.RunId, path3: bench.Names().Single())));
        JsonNode body = JsonNode.Parse(utf8Json: SaveFileTests.Unpacked(packed: packed)).ShouldNotBeNull();
        body.ToJsonString().ShouldContain(expected: "guest-player");
        SaveFileTests.Address(node: header).ShouldBeNull();
        SaveFileTests.Address(node: body).ShouldBeNull();
        body["run"].ShouldNotBeNull()["Participants"].ShouldNotBeNull()[1].ShouldNotBeNull()["Label"] = GuestAddress;
        SaveFileTests.Address(node: body).ShouldBe(expected: GuestAddress);
    }

    /// <summary>The dusk of day 2 and the dawn after it.</summary>
    private const long Dusk = 1_500_000;
    private const long Dawn = 1_800_000;

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    private static string[] Animals(RunPublication root)
    {
        return [.. root.Camp.Resources.Animals.Select(selector: row => row.Id)];
    }

    private static ZombieRecord[] Awake(FoundationSession session)
    {
        return [.. Root(session: session).Campaign.Zombies.Where(predicate: row => SurvivorsMeleeTests.Survivor(
                session: session, id: row.Id).Health > 0)];
    }

    private static FoundationSession Open(SaveServiceBench bench, SaveEntry entry, string name = "again")
    {
        return RunResume.Open(saved: bench.Store.Read(entry: entry), sessionId: name, playerId: "player",
                actorId: name + ".actor", label: name);
    }

    /// <summary>Gives a run with the autosave of its first dawn.</summary>
    private static SaveServiceBench AfterDawn()
    {
        var bench = new SaveServiceBench(session: SaveServiceBench.ShortDays());
        bench.Step();
        bench.Session.Step(elapsedMilliseconds: SaveServiceBench.DayLength + 100);
        bench.Step();
        bench.Settle();
        return bench;
    }

    /// <summary>Gives the whole run as text, without the session and the players.</summary>
    private static string World(FoundationSession session)
    {
        JsonNode run = JsonNode.Parse(utf8Json: SavedRunTests.Body(session: session)).ShouldNotBeNull()["run"]
                .ShouldNotBeNull();
        run["SessionId"] = "";
        run["Participants"] = new JsonArray();
        foreach (JsonNode? lease in run["Population"].ShouldNotBeNull()["Leases"].ShouldNotBeNull().AsArray())
        {
            lease.ShouldNotBeNull()["SessionId"] = "";
        }

        return run.ToJsonString();
    }

    private static long Time(FoundationCoordinator player)
    {
        return player.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull().GetProperty(propertyName: "Elapsed")
                .GetInt64();
    }
}

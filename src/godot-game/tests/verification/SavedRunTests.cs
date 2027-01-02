using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that a run goes through the bytes of a save and goes on as if nothing had happened.</summary>
[Trait("Tier", "1")]
public sealed class SavedRunTests
{
    /// <summary>
    /// An ordinary run from the shipped files is saved after five seconds. The opened run has equal bytes, and both are
    /// still equal after ten more seconds.
    /// </summary>
    [Fact]
    public void SavedRun_SoloRun_OpensAndGoesOn()
    {
        FoundationSession session = Started();
        FoundationSession opened = Again(session: session);
        opened.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
        CampCoherenceTests.LockStep(first: session, second: opened, steps: [5000, 5000]);
    }

    /// <summary>The content that is read back gives the same bytes again.</summary>
    [Fact]
    public void SavedRun_BodyTwice_IsEqual()
    {
        byte[] body = Body(session: Started());
        SavedRun.FromBody(json: body).ToBody().ShouldBe(expected: body);
    }

    /// <summary>
    /// A run that is opened with other IDs names the old session, player and actor nowhere. Only the list of known
    /// players has the old host, with the survivor that it had.
    /// </summary>
    [Fact]
    public void SavedRun_OpenedWithNewIds_HasNoOldId()
    {
        FoundationSession opened = RunResume.Open(saved: SavedRun.FromBody(json: Body(session: Started())),
                sessionId: "second-session", playerId: "second-player", actorId: "second-actor", label: "Second");
        opened.Persistence.Links.Capture().ShouldHaveSingleItem().PlayerId.ShouldBe(expected: "first-player");
        opened.Persistence.Links = SessionLinks.Empty;
        string capture = Encoding.UTF8.GetString(bytes: opened.CaptureRunSnapshot());
        capture.ShouldNotContain(expected: "first-", customMessage: "an old ID is left");
        capture.ShouldContain(expected: "second-session");
        opened.Snapshot.Participants[0].Label.ShouldBe(expected: "Second");
        opened.Actor.PlayerId.ShouldBe(expected: "second-player");
        opened.Actor.ActorId.ShouldBe(expected: "second-actor");
    }

    /// <summary>
    /// A run is saved in the middle of a night fight: arrows fly, a wave waits, the host is wounded, a body lies there
    /// and a paid work is not done. The opened run gets the same attack, meal, item and camp order as the one that went
    /// on. Both are equal at the end of the fight, at each dusk and dawn, and two days later.
    /// </summary>
    [Fact]
    public void SavedRun_TwoDaysLater_EqualsTheRunThatWentOn()
    {
        FoundationSession run = Fight();
        FoundationSession opened = Again(session: run);
        Equal(first: run, second: opened);
        foreach (FoundationSession session in new[] { run, opened })
        {
            for (int step = 0; step < 80; step++)
            {
                if (step % 4 == 0 && step < 16)
                {
                    Command(session: session, index: step / 4, sequence: 10 + step);
                }

                session.Step(elapsedMilliseconds: 250);
            }
        }

        Equal(first: run, second: opened);
        long end = CampCoherenceTests.Elapsed(session: run) + 1_800_000;
        Later(first: run, second: opened, end: end);
        CampCoherenceTests.Elapsed(session: run).ShouldBe(expected: end);
        run.Ended.ShouldBeFalse();
    }

    /// <summary>
    /// A run of ten game minutes over a dusk is saved and opened 60 times. It equals the run that never stopped.
    /// </summary>
    [Fact]
    public void SavedRun_OpenedEveryTenSeconds_EqualsOneRun()
    {
        FoundationSession run = Siege(at: RegularWaveTests.Dusk - 300_000);
        FoundationSession opened = Siege(at: RegularWaveTests.Dusk - 300_000);
        for (int round = 1; round <= 60; round++)
        {
            opened = Again(session: opened);
            for (int step = 0; step < 2; step++)
            {
                run.Step(elapsedMilliseconds: 5000);
                opened.Step(elapsedMilliseconds: 5000);
            }

            if (round % 6 == 0)
            {
                Equal(first: run, second: opened);
            }
        }

        CampCoherenceTests.Root(session: run).Campaign.Zombies.ShouldNotBeEmpty();
    }

    /// <summary>
    /// A run is saved right after the step that crosses the dawn, or right before it. The dawn happens once in both
    /// runs: the plants, the animals and the day are equal now, one second later and after the next dawn.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Dawn_SavedInTheDawnStep_HappensOnce(bool after)
    {
        FoundationSession run = Siege(at: 890_000);
        run.Step(elapsedMilliseconds: 9900);
        CampCoherenceTests.Root(session: run).Camp.Clock.Day.ShouldBe(expected: 1);
        if (after)
        {
            run.Step(elapsedMilliseconds: 200);
        }

        FoundationSession opened = Again(session: run);
        Equal(first: run, second: opened);
        CampCoherenceTests.LockStep(first: run, second: opened, steps: after ? [1000] : [200, 1000]);
        RunPublication dawn = CampCoherenceTests.Root(session: opened);
        (dawn.Camp.Clock.Day, dawn.Campaign.LastDawnDay).ShouldBe(expected: (2, 2));
        dawn.Camp.Clock.Processed.ShouldBeUnique(comparer: StringComparer.Ordinal);
        Later(first: run, second: opened, end: 1_810_000);
        CampCoherenceTests.Root(session: opened).Camp.Clock.Day.ShouldBe(expected: 3);
    }

    /// <summary>A run in its first second is valid, opens and goes on.</summary>
    [Fact]
    public void Phase09_E001_FirstSecondOfDayOne_Opens()
    {
        FoundationSession run = Fresh();
        Equal(first: run, second: Again(session: run));
        run.Step(elapsedMilliseconds: 1);
        FoundationSession opened = Again(session: run);
        Equal(first: run, second: opened);
        CampCoherenceTests.Root(session: opened).Camp.Clock.Day.ShouldBe(expected: 1);
        CampCoherenceTests.LockStep(first: run, second: opened, steps: [999, 1000, 60_000]);
    }

    /// <summary>A run with no item at all, no body and no guest opens and goes on.</summary>
    [Fact]
    public void Phase09_E014_EmptyRun_Opens()
    {
        FoundationSession run = Fresh();
        run.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: [])).ShouldBeTrue();
        FoundationSession opened = Again(session: run);
        opened.Inventory.Items.ShouldBeEmpty();
        CampCoherenceTests.Root(session: opened).Loot.Deaths.ShouldBeEmpty();
        opened.Snapshot.Participants.ShouldHaveSingleItem();
        Equal(first: run, second: opened);
        CampCoherenceTests.LockStep(first: run, second: opened, steps: [1000, 60_000, 60_000]);
    }

    /// <summary>
    /// Names in Cyrillic, in Japanese and with a separate accent are letter by letter the same in the bytes of a save.
    /// </summary>
    [Fact]
    public void Phase09_E015_ForeignNames_StayEqual()
    {
        string[] names = ["\u0418\u0432\u0430\u043D", "\u6620\u753B\u592A\u90CE", "Jose\u0301"];
        foreach (string name in names)
        {
            FoundationSession run = RunResume.Open(saved: SavedRun.FromBody(json: Body(session: Fresh())),
                    sessionId: "combat", playerId: "host", actorId: "actor", label: name);
            string[] guests = [.. names.Select(selector: (_, index) => "guest-" + index)];
            foreach ((string guest, string label) in guests.Zip(second: names))
            {
                run.AddParticipant(bindingId: guest, playerId: guest + "-player", actorId: guest + "-actor",
                        label: label).ShouldBeTrue();
            }

            var saved = SavedRun.FromBody(json: Body(session: run));
            saved.Run.Participants.Select(selector: row => row.Label).ShouldBe(expected: [name, .. names]);
            FoundationSession opened = Again(session: run);
            opened.Snapshot.Participants.ShouldHaveSingleItem().Label.ShouldBe(expected: name);
        }
    }

    /// <summary>
    /// A run with a held key and an open stash is opened, saved at once and opened again. The second run has the state
    /// of the first one.
    /// </summary>
    [Fact]
    public void Phase09_E016_OpenSaveOpen_IsTheSame()
    {
        FoundationSession run = Fight();
        RunResumeTests.Walk(session: run, sequence: 50).ShouldBeTrue();
        run.Step(elapsedMilliseconds: 1000);
        FoundationSession first = Again(session: run);
        byte[] body = Body(session: first);
        FoundationSession second = Again(session: first);
        Equal(first: first, second: second);
        Body(session: second).ShouldBe(expected: body);
        CampCoherenceTests.LockStep(first: first, second: second, steps: [1000, 1000]);
    }

    /// <summary>
    /// A worker moves an item to and fro while the test saves the run 200 times. Each save has each item once, and
    /// nothing is lost or doubled.
    /// </summary>
    [Fact]
    public async Task Phase09_E017_DuringTransfers_EachItemOnce()
    {
        FoundationSession run = SurvivorsInventoryTests.Start();
        InventoryItem item = SurvivorsInventoryTests.Seed(session: run, definitionId: "IT-01");
        long[] ids = [.. run.Inventory.Items.Select(selector: row => row.Id).Order()];
        long total = run.Inventory.Items.Sum(selector: row => (long)row.Quantity);
        bool stop = false;
        var started = new TaskCompletionSource(creationOptions: TaskCreationOptions.RunContinuationsAsynchronously);
        Task<int> moves = Task.Run(function: () =>
        {
            int count = 0;
            started.SetResult();
            for (; !Volatile.Read(location: ref stop); count++)
            {
                InventoryItem now = SurvivorsInventoryTests.Find(session: run, id: item.Id);
                SurvivorsInventoryTests.Move(session: run, source: now, target: SurvivorsInventoryTests.Cell(
                        session: run, item: now, page: ((StashCell)now.Location).Page, x: count % 2 == 0 ? 9 : 8,
                        y: 9)).ShouldBeTrue();
                Thread.SpinWait(iterations: 20_000);
            }

            return count;
        });
        await started.Task;
        var places = new HashSet<InventoryLocation>();
        try
        {
            for (int round = 0; round < 200; round++)
            {
                SnapshotItemData[] items = RunPin.Take(session: run).ShouldNotBeNull().Build(
                        settings: RunSettings.From(documents: run.Documents)).Run.Inventory.Items;
                items.Select(selector: row => row.Id).ShouldBe(expected: ids);
                items.Sum(selector: row => (long)row.Quantity).ShouldBe(expected: total);
                _ = places.Add(item: SurvivorsInventoryTests.Find(session: run, id: item.Id).Location);
            }
        }
        finally
        {
            Volatile.Write(location: ref stop, value: true);
        }

        (await moves).ShouldBeGreaterThan(expected: 10);
        places.Count.ShouldBeGreaterThan(expected: 1);
    }

    /// <summary>Saves the present moment of a session as the bytes of a save.</summary>
    internal static byte[] Body(FoundationSession session)
    {
        return RunPin.Take(session: session).ShouldNotBeNull()
                .Build(settings: RunSettings.From(documents: session.Documents)).ToBody();
    }

    /// <summary>Saves a session and opens it again with its own session, player, actor and name.</summary>
    internal static FoundationSession Again(FoundationSession session)
    {
        return RunResume.Open(saved: SavedRun.FromBody(json: Body(session: session)),
                sessionId: session.Snapshot.SessionId, playerId: session.Actor.PlayerId,
                actorId: session.Actor.ActorId, label: session.Snapshot.Participants[0].Label);
    }

    /// <summary>
    /// Plays a defended camp into the night until arrows fly and a second wave waits. A tower is paid and not built,
    /// one warrior is dead, and the host is wounded. Ten more warriors keep the camp alive for the next days.
    /// </summary>
    internal static FoundationSession Fight()
    {
        FoundationSession run = Siege(at: RegularWaveTests.Dusk - 2000);
        CampRecruitTests.Grow(session: run, count: 10, role: "melee-warrior");
        foreach (string id in RallyOrderTests.Ids(first: 9, count: 10))
        {
            _ = SurvivorsMeleeTests.Equip(session: run, id: "IT-04", slot: "left-hand", owner: id);
        }

        decimal home = SurvivorsMeleeTests.Survivor(session: run).PositionSubunitsExact;
        CampReservesTests.Place(session: run, survivorId: SurvivorsMeleeTests.Owner, x: CampRolesTests.SiteX(
                session: run, id: "right.tower.1"));
        _ = CampRecruitTests.Fund(session: run, amount: 60);
        CampOrderTests.Build(session: run, sequence: 1, site: "right.tower.1", price: 40).status.ShouldBe(
                expected: CampActionStatus.Accepted);
        CampReservesTests.Place(session: run, survivorId: SurvivorsMeleeTests.Owner, x: home);
        CampRecruitTests.AtCamp(session: run);
        _ = CampSaleTests.Carry(session: run, definitionId: "IT-08", quantity: 3, x: 1);
        CampDefeatTests.Slay(session: run, victims: "survivor-07");
        run.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 40, stamina: 80).ShouldBeTrue();
        while (CampCoherenceTests.Root(session: run).Combat.Arrows.IsEmpty)
        {
            CampCoherenceTests.Elapsed(session: run).ShouldBeLessThan(expected: RegularWaveTests.Dusk + 60_000);
            run.Step(elapsedMilliseconds: 500);
        }

        run.DispatchRunAction(identity: ("combat", "local", "host"), key: (SurvivorsMeleeTests.Owner, 1, 2),
                kind: "fixture-portal-attack", request: JsonSerializer.SerializeToElement(value: new
                {
                    Target = "left.portal.1",
                    Damage = 1,
                })).status.ShouldBe(expected: "Accepted");
        RunPublication root = CampCoherenceTests.Root(session: run);
        root.Campaign.Waves.ShouldContain(elementPredicate: wave => wave.StartedAt == null);
        root.Combat.Arrows.ShouldNotBeEmpty();
        root.Loot.Deaths.ShouldNotBeEmpty();
        root.Camp.Sites.Structures.ShouldContain(elementPredicate: row => row.Order != null);
        return run;
    }

    private static readonly string[] _answers = ["Accepted", "Consumed", "Applied", "Accepted"];

    /// <summary>Starts an ordinary run from the shipped files and steps it for five seconds.</summary>
    private static FoundationSession Started()
    {
        FoundationSession session = Fresh(name: "first-");
        session.Step(elapsedMilliseconds: 5000);
        return session;
    }

    /// <summary>Starts an ordinary run from the shipped files.</summary>
    private static FoundationSession Fresh(string name = "")
    {
        return FoundationSession.CreateFromResources(sessionId: name + "session", playerId: name + "player",
                actorId: name + "actor", secret: "saved-run", read: SurvivorsLoadTests.Resource);
    }

    /// <summary>Starts a defended camp at this time.</summary>
    private static FoundationSession Siege(long at)
    {
        FoundationSession run = CampCombatFixture.CreateCamp(mode: "camp-siege", sessionId: "combat",
                playerId: "host", actorId: "actor", definitions: RunDocuments.Embedded.Definitions);
        ZombieRetreatTests.SetClock(session: run, at: at);
        return run;
    }

    /// <summary>Sends the attack, the meal, the item or the camp order of the host.</summary>
    private static void Command(FoundationSession session, int index, long sequence)
    {
        ItemActionController host = SurvivorsMeleeTests.Control();
        long shirt = session.Inventory.Equipped(survivorId: SurvivorsMeleeTests.Owner, slot: "torso-clothing")
                .ShouldNotBeNull().Id;
        ItemPath Carried(string id)
        {
            return session.Inventory.PathTo(itemId: session.Inventory.Items.First(predicate: row => row.Location
                    is ContainerCell cell && cell.ContainerId == shirt && StringComparer.Ordinal.Equals(
                            x: row.DefinitionId, y: id)).Id).ShouldNotBeNull();
        }

        string status = index switch
        {
            0 => session.Attack(controller: host, sequence: sequence).Status.ToString(),
            1 => session.ConsumeFood(controller: host, sequence: sequence, request: new FoodRequest(
                    expected: Carried(id: "IT-08"))).Status.ToString(),
            2 => session.ItemActions.Submit(controller: host, sequence: sequence, request: new DropItemRequest(
                    expected: Carried(id: "IT-08"))).Status.ToString(),
            _ => CampRolesTests.Change(session: session, survivor: "survivor-06", role: "worker", price: 8,
                    sequence: sequence).Item1.ToString(),
        };
        status.ShouldBe(expected: _answers[index]);
    }

    private static void Equal(FoundationSession first, FoundationSession second)
    {
        byte[] left = first.CaptureRunSnapshot();
        byte[] right = second.CaptureRunSnapshot();
        string? difference = left.AsSpan().SequenceEqual(other: right) ? null
                : CampCoherenceTests.Difference(left: left, right: right);
        difference.ShouldBeNull();
    }

    /// <summary>
    /// Steps both runs to this time and compares them at each dusk and dawn and at the end. A step has at most 10 s,
    /// because a camp that thinks only once in a minute falls at night.
    /// </summary>
    private static void Later(FoundationSession first, FoundationSession second, long end)
    {
        long at = CampCoherenceTests.Elapsed(session: first);
        while (at < end)
        {
            long day = at / 900_000 * 900_000;
            foreach (long step in CampCoherenceTests.Schedule(from: at - day, to: Math.Min(val1: end - day,
                    val2: 900_000)))
            {
                for (long left = step; left > 0; left -= 10_000)
                {
                    first.Step(elapsedMilliseconds: Math.Min(val1: left, val2: 10_000));
                    second.Step(elapsedMilliseconds: Math.Min(val1: left, val2: 10_000));
                }

                at += step;
                if (at == day + 600_000 || at == day + 900_000 || at == end)
                {
                    Equal(first: first, second: second);
                }
            }
        }
    }

}

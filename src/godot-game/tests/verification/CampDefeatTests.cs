using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the defeat: its two causes and nothing else end the run, once, and after it the last root stays as it is. The
/// main building stands at 0. Unless a test says otherwise the survivors stand 30 u to the right of it.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampDefeatTests
{
    /// <summary>
    /// A hostile arrow destroys the main building in a step. The same publication holds the defeat, its time, day and
    /// cause. After it a step keeps the root, and everybody can still read the world.
    /// </summary>
    [Fact]
    public void DefeatTracer_ArrowDestroysTheMain_StopsTheRun()
    {
        FoundationSession session = Away();
        Batter(session: session, health: 1);
        CampOrderTests.Shoot(session: session, from: -20_000, at: 0);
        Root(session: session).Campaign.Ended.ShouldBeFalse();
        session.Step(elapsedMilliseconds: 1000);
        RunPublication lost = Root(session: session);
        lost.Campaign.Outcome.ShouldBe(expected: Lost(at: 1000, main: true, people: false));
        lost.Campaign.Ended.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        Root(session: session).ShouldBeSameAs(expected: lost);
        session.ReadRunPublic().ShouldNotBeNull().roster.Revision.ShouldBe(expected: lost.Snapshot.Revision);
        PortalDefenseTests.Restored(session: session);
    }

    /// <summary>
    /// E115: one living recruit and a main building with any health are enough. Without anybody left the run ends, and
    /// money, players who watch, free places, animals, corpses and the archers of a tower do not help.
    /// </summary>
    [Fact]
    public void Phase08_E115_LastSurvivorOrMainHealth_DecidesTheDefeat()
    {
        FoundationSession session = Away();
        _ = SurvivorsDeathTests.Join(session: session);
        _ = CampRecruitTests.Fund(session: session, amount: 100);
        _ = SurvivorsInventoryTests.Seed(session: session, definitionId: "IT-01", quantity: 100);
        CampRepairTests.Completed(session: session, id: "left.tower.1", tier: 1);
        session.Step(elapsedMilliseconds: 1000);
        Slay(session: session, victims: [.. People(session: session).Where(predicate: id =>
                id is not "survivor-04")]);
        Batter(session: session, health: 0.001m);
        People(session: session).ShouldBe(expected: ["survivor-04"]);
        session.Step(elapsedMilliseconds: 1000);
        RunPublication alive = Root(session: session);
        alive.Campaign.Outcome.ShouldBe(expected: CampaignOutcome.Open);
        Slay(session: session, victims: "survivor-04");
        RunPublication lost = Root(session: session);
        lost.Campaign.Outcome.ShouldBe(expected: Lost(at: 2000, main: false, people: true));
        lost.Inventory.Items.Where(predicate: item => item.DefinitionId is "IT-01").Sum(selector: item =>
                item.Quantity).ShouldBeGreaterThanOrEqualTo(expected: 200);
        lost.Snapshot.Participants.Count(predicate: participant => participant.Ready).ShouldBe(expected: 2);
        lost.Population.Survivors.Count(predicate: row => !row.Hostile).ShouldBeLessThan(
                expected: lost.Definitions.Camp.Opening.PopulationCap);
        lost.Camp.Resources.Animals.ShouldNotBeEmpty();
        lost.World.Anchors.ShouldContain(elementPredicate: anchor => anchor.Kind == WorldAccess.Corpse);
        CampGuardTests.Mounts(session: session).ShouldNotBeEmpty();
        FoundationSession ruin = Away();
        Batter(session: ruin, health: 0);
        People(session: ruin).Length.ShouldBeGreaterThan(expected: 1);
        Root(session: ruin).Campaign.Outcome.ShouldBe(expected: Lost(at: 0, main: true, people: false));
    }

    /// <summary>
    /// E116: the last survivor with a player dies while a recruit lives. The run goes on, and after the usual wait the
    /// player gets the recruit.
    /// </summary>
    [Fact]
    public void Phase08_E116_LastPlayerDies_RecruitLives_NoDefeat()
    {
        FoundationSession session = Away();
        Slay(session: session, victims: [.. People(session: session).Where(predicate: id => id is not (
                SurvivorsMeleeTests.Owner or "survivor-05"))]);
        Slay(session: session, victims: SurvivorsMeleeTests.Owner);
        session.Population.Leases.ShouldBeEmpty();
        Root(session: session).Campaign.Outcome.ShouldBe(expected: CampaignOutcome.Open);
        session.Step(elapsedMilliseconds: (long)session.Definitions.RespawnDelay);
        Respawn(session: session, binding: "local").ShouldBe(expected: SuccessionStatus.Assigned);
        session.Population.FindLivingControl(bindingId: "local").ShouldNotBeNull().SurvivorId.ShouldBe(
                expected: "survivor-05");
        long before = Root(session: session).ElapsedMilliseconds;
        session.Step(elapsedMilliseconds: 1000);
        (Root(session: session).ElapsedMilliseconds, Root(session: session).Campaign.Outcome).ShouldBe(
                expected: (before + 1000, CampaignOutcome.Open));
    }

    /// <summary>
    /// E117: the blow of a zombie kills the only survivor, or strikes the main building down. Either one ends the run
    /// when the blow lands and is the only cause in the record.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Phase08_E117_EachCause_IsEnough(bool main)
    {
        FoundationSession session = Away();
        if (main)
        {
            Batter(session: session, health: 1);
            Zombie(session: session, at: 1350);
        }
        else
        {
            Slay(session: session, victims: [.. People(session: session).Where(predicate: id =>
                    id is not SurvivorsMeleeTests.Owner)]);
            Wound(session: session, id: SurvivorsMeleeTests.Owner);
            Zombie(session: session, at: 30_900);
        }

        session.Step(elapsedMilliseconds: 0);
        Root(session: session).Campaign.Outcome.ShouldBe(expected: CampaignOutcome.Open);
        session.Step(elapsedMilliseconds: 100);
        Root(session: session).Campaign.Outcome.ShouldBe(expected: CampaignOutcome.Open);
        session.Step(elapsedMilliseconds: 700);
        Root(session: session).Campaign.Outcome.ShouldBe(expected: Lost(at: 800, main: main, people: !main));
        PortalDefenseTests.Restored(session: session);
    }

    /// <summary>
    /// E118: an arrow and the landing blow of a zombie bring both causes in one step. The arrow comes first inside the
    /// step: once it hits the main building, once the last survivor. The one record holds both causes each time.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Phase08_E118_BothCauses_ShareOneRecord(bool mainFirst)
    {
        FoundationSession session = Away();
        Slay(session: session, victims: [.. People(session: session).Where(predicate: id =>
                id is not SurvivorsMeleeTests.Owner)]);
        Wound(session: session, id: SurvivorsMeleeTests.Owner);
        Batter(session: session, health: 1);
        Zombie(session: session, at: mainFirst ? 30_900 : 1350);
        CampGuardTests.Hostile(session: session, id: "archer", contactX: mainFirst ? -20_000 : 45_000, bow: true);
        session.Step(elapsedMilliseconds: 0);
        session.Step(elapsedMilliseconds: 1);
        SurvivorsMeleeTests.Survivor(session: session, id: "zombie-000001").LandsAt.ShouldBe(expected: 701);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new CombatAim(x: mainFirst ? 0 : 30_000,
                y: mainFirst ? 0 : 1000)).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 0);
        Root(session: session).Campaign.Outcome.ShouldBe(expected: CampaignOutcome.Open);
        session.Step(elapsedMilliseconds: 1000);
        RunPublication lost = Root(session: session);
        lost.Campaign.Outcome.ShouldBe(expected: Lost(at: 1001, main: true, people: true));
        lost.Combat.Impacts.ShouldHaveSingleItem().TargetId.ShouldBe(expected: mainFirst ? RunCampSites.MainId
                : SurvivorsMeleeTests.Owner);
        PortalDefenseTests.Restored(session: session);
    }

    /// <summary>
    /// E119: a hit that takes more than the rest of the main building, or exactly the rest, ends at 0 and in a defeat.
    /// With 0.001 left the run goes on.
    /// </summary>
    [Fact]
    public void Phase08_E119_ExactlyZero_IsTheBorder()
    {
        FoundationSession healthy = Away();
        decimal damage = Shot(session: healthy) - CampOrderTests.Defense(session: healthy, id: RunCampSites.MainId)
                .ShouldNotBeNull().Health;
        damage.ShouldBeGreaterThan(expected: 1);
        foreach ((decimal rest, decimal left) in new[] { (damage - 1, 0m), (damage, 0m), (damage + 0.001m, 0.001m) })
        {
            FoundationSession session = Away();
            Batter(session: session, health: rest);
            _ = Shot(session: session);
            CampOrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull().Health.ShouldBe(
                    expected: left);
            Root(session: session).Campaign.Outcome.ShouldBe(expected: left > 0 ? CampaignOutcome.Open
                    : Lost(at: 1000, main: true, people: false));
        }
    }

    /// <summary>
    /// E120: after the defeat more steps keep the root. A later moment in which everybody is dead as well, settled by
    /// hand or published, keeps the time, the day and the one cause.
    /// </summary>
    [Fact]
    public void Phase08_E120_Defeat_IsWrittenOnce()
    {
        FoundationSession session = Away();
        _ = SurvivorsDeathTests.Join(session: session);
        session.Step(elapsedMilliseconds: 500);
        Batter(session: session, health: 0);
        RunPublication lost = Root(session: session);
        CampaignOutcome record = lost.Campaign.Outcome;
        record.ShouldBe(expected: Lost(at: 500, main: true, people: false));
        foreach (long step in new[] { 0L, 16L, 900_000L })
        {
            session.Step(elapsedMilliseconds: step);
            Root(session: session).ShouldBeSameAs(expected: lost);
        }

        CampBundle bundle = RunCampPolicy.Of(root: lost);
        var empty = new CampBundle(camp: bundle.Camp, population: Dead(population: lost.Population),
                inventory: bundle.Inventory, world: bundle.World, combat: bundle.Combat);
        foreach (CampBundle candidate in new[] { bundle, empty })
        {
            CampaignFrame again = RunCampaign.Settle(moment: CampaignRootTests.Moment(root: lost, duration: 900_000,
                    candidate: candidate));
            again.Campaign.Outcome.ShouldBeSameAs(expected: record);
        }

        session.Revisions.TryPublish(participants: lost.Snapshot.Participants, population: empty.Population)
                .ShouldBeTrue();
        Root(session: session).ShouldNotBeSameAs(expected: lost);
        Root(session: session).Campaign.Outcome.ShouldBeSameAs(expected: record);
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        Root(session: session).Campaign.Outcome.ShouldBeSameAs(expected: record);
    }

    /// <summary>
    /// E121: each entry works or answers something else in a running run. After the defeat it gives the refusal of its
    /// own type, and the root, the receipts and the whole saved run stay the same.
    /// </summary>
    [Theory]
    [InlineData("attack", "AccessLost")]
    [InlineData("attack-guest", "AccessLost")]
    [InlineData("attack-free", "AccessLost")]
    [InlineData("food", "AccessLost")]
    [InlineData("camp", "AccessLost")]
    [InlineData("rally", "AccessLost")]
    [InlineData("recall", "AccessLost")]
    [InlineData("motion", "False")]
    [InlineData("view", "None")]
    [InlineData("draw", "AccessLost")]
    [InlineData("bag", "False")]
    [InlineData("stop-bow", "Same")]
    [InlineData("stop-bag", "Same")]
    [InlineData("reach", "Same")]
    [InlineData("edit", "False")]
    [InlineData("respawn", "Defeated")]
    [InlineData("wire-respawn", "Defeated")]
    [InlineData("hostile", "False")]
    [InlineData("vitals", "False")]
    [InlineData("world", "False")]
    [InlineData("join", "False")]
    [InlineData("wire-move", "AccessLost")]
    [InlineData("wire-attack", "AccessLost")]
    [InlineData("wire-draw", "AccessLost")]
    [InlineData("wire-bag", "AccessLost")]
    [InlineData("wire-food", "AccessLost")]
    [InlineData("wire-select", "AccessLost")]
    [InlineData("wire-drop", "AccessLost")]
    [InlineData("wire-camp-recruit", "AccessLost")]
    [InlineData("wire-camp-build", "AccessLost")]
    [InlineData("wire-camp-assault", "AccessLost")]
    [InlineData("wire-camp-recall", "AccessLost")]
    public void Phase08_E121_AfterDefeat_NothingChanges(string entry, string refusal)
    {
        FoundationSession living = Room(bag: entry is "stop-bag");
        CampOrderTests.Same(left: Act(session: living, entry: entry), right: refusal).ShouldBeFalse();
        FoundationSession session = Room(bag: entry is "stop-bag");
        Batter(session: session, health: 0);
        RunPublication lost = Root(session: session);
        lost.Campaign.Ended.ShouldBeTrue();
        byte[] saved = session.CaptureRunSnapshot();
        foreach (int _ in Enumerable.Range(start: 0, count: 2))
        {
            Act(session: session, entry: entry).ShouldBe(expected: refusal);
            Root(session: session).ShouldBeSameAs(expected: lost);
            session.CaptureRunSnapshot().ShouldBe(expected: saved);
        }

        session.ReadRunPublic().ShouldNotBeNull().roster.Revision.ShouldBe(expected: lost.Snapshot.Revision);
    }

    /// <summary>
    /// A run that was saved with a destroyed main building and without a result still loads. Loading decides nothing,
    /// and the next step records the defeat with its own time.
    /// </summary>
    [Fact]
    public void SavedRun_WithARuin_IsLostAtTheNextMoment()
    {
        FoundationSession session = Away();
        session.Step(elapsedMilliseconds: 500);
        Batter(session: session, health: 0);
        CampOrderTests.Seed(session: session, edit: root => CampaignRootTests.Section(root: root)["Outcome"] =
                JsonSerializer.SerializeToNode(value: CampaignOutcome.Open));
        Root(session: session).Campaign.Outcome.ShouldBe(expected: CampaignOutcome.Open);
        session.Step(elapsedMilliseconds: 100);
        Root(session: session).Campaign.Outcome.ShouldBe(expected: Lost(at: 600, main: true, people: false));
    }

    /// <summary>A player who still holds a direction after the defeat moves nobody.</summary>
    [Fact]
    public void AfterDefeat_HeldMovement_MovesNobody()
    {
        FoundationSession session = Away();
        session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: 1, input: new LocomotionInput(
                left: true, right: false, sprint: true, jump: false)).accepted.ShouldBeTrue();
        Batter(session: session, health: 0);
        RunPublication lost = Root(session: session);
        _ = session.TryAccept(command: new FoundationMovementCommand(sessionId: "combat", playerId: "host",
                actorId: "actor", direction: 1, bindingId: "local", sequence: 2), trustedBinding: "local",
                trustedPlayer: "host", trustedActor: "actor");
        session.Step(elapsedMilliseconds: 1000);
        Root(session: session).ShouldBeSameAs(expected: lost);
    }

    /// <summary>
    /// The step that crosses the dawn and loses the main building finishes its clock work: the day, the processed
    /// events, the animals and the plants are those of the same step with a main building that holds.
    /// </summary>
    [Fact]
    public void DefeatStep_AcrossDawn_FinishesItsClockWork()
    {
        List<string> states = [];
        foreach (decimal health in new[] { 1m, 500m })
        {
            FoundationSession session = Away();
            session.Step(elapsedMilliseconds: 899_500);
            Batter(session: session, health: health);
            CampOrderTests.Shoot(session: session, from: -20_000, at: 0);
            session.Step(elapsedMilliseconds: 1000);
            RunPublication root = Root(session: session);
            root.Campaign.Outcome.ShouldBe(expected: health > 1 ? CampaignOutcome.Open
                    : Lost(at: 900_500, main: true, people: false, day: 2));
            root.Camp.Clock.Day.ShouldBe(expected: 2);
            root.Camp.Clock.Processed.ShouldNotBeEmpty();
            root.Camp.Resources.Animals.ShouldContain(elementPredicate: animal => animal.Day == 2);
            JsonObject saved = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
            states.Add(item: CampSeamTests.Section(root: saved, name: "Clock").ToJsonString()
                    + CampSeamTests.Section(root: saved, name: "Resources").ToJsonString());
        }

        states[0].ShouldBe(expected: states[1]);
    }

    /// <summary>
    /// After the defeat a guest who is still loading gets ready, both guests leave, the record stays, and the host can
    /// close the session.
    /// </summary>
    [Fact]
    public void AfterDefeat_GuestLeavesAndHostCloses()
    {
        FoundationSession session = Away();
        _ = SurvivorsDeathTests.Join(session: session);
        session.AddParticipant(bindingId: "late", playerId: "late-player", actorId: "late-actor", label: "late")
                .ShouldBeTrue();
        Batter(session: session, health: 0);
        CampaignOutcome record = Root(session: session).Campaign.Outcome;
        session.MarkReady(bindingId: "late").ShouldBeTrue();
        foreach (string binding in new[] { "guest", "late" })
        {
            session.ReadRunViews(identity: ("combat", binding, binding + "-player")).ShouldNotBeNull();
            session.RemoveParticipant(bindingId: binding).ShouldBeTrue();
            session.ReadRunViews(identity: ("combat", binding, binding + "-player")).ShouldBeNull();
        }

        Root(session: session).Campaign.Outcome.ShouldBeSameAs(expected: record);
        session.ReadRunPublic().ShouldNotBeNull().roster.Participants.ShouldHaveSingleItem().BindingId.ShouldBe(
                expected: "local");
        session.Close();
        session.ReadRunPublic().ShouldBeNull();
        Should.Throw<InvalidOperationException>(actual: () => session.Step(elapsedMilliseconds: 1));
    }

    /// <summary>
    /// A dead player waits, because every living survivor belongs to a player. A guest leaves after the main building
    /// fell: the freed survivor stays without a player and nobody waits any more. In a running game the same survivor
    /// goes to the waiting player. The building falls in a command and in a step, by an arrow. The defeat itself
    /// already ends the waiting.
    /// </summary>
    [Fact]
    public void AfterDefeat_WaitingRespawn_GetsNobody()
    {
        foreach (string end in new[] { "command", "step", "none" })
        {
            bool lost = end is not "none";
            FoundationSession session = Away();
            _ = SurvivorsDeathTests.Join(session: session);
            _ = SurvivorsDeathTests.Join(session: session, binding: "third");
            string freed = session.Population.FindLivingControl(bindingId: "guest").ShouldNotBeNull().SurvivorId;
            Slay(session: session, victims: [.. People(session: session).Where(predicate: id =>
                    id is not SurvivorsMeleeTests.Owner && !StringComparer.Ordinal.Equals(x: id, y: freed))]);
            session.Step(elapsedMilliseconds: (long)session.Definitions.RespawnDelay);
            Respawn(session: session, binding: "third").ShouldBe(expected: SuccessionStatus.Waiting);
            Root(session: session).Succession.Waiting.ShouldHaveSingleItem().BindingId.ShouldBe(expected: "third");
            if (lost)
            {
                Batter(session: session, health: end is "step" ? 1 : 0);
                if (end is "step")
                {
                    CampOrderTests.Shoot(session: session, from: -20_000, at: 0);
                    Root(session: session).Succession.Waiting.ShouldHaveSingleItem();
                    session.Step(elapsedMilliseconds: 1000);
                }

                Root(session: session).Campaign.Ended.ShouldBeTrue();
                Root(session: session).Succession.Waiting.ShouldBeEmpty();
            }

            session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
            Root(session: session).Succession.Waiting.ShouldBeEmpty();
            (session.Population.FindLivingControl(bindingId: "third")?.SurvivorId).ShouldBe(
                    expected: lost ? null : freed);
            session.Population.Leases.Any(predicate: lease => StringComparer.Ordinal.Equals(x: lease.SurvivorId,
                    y: freed)).ShouldBe(expected: !lost);
            People(session: session).ShouldContain(expected: freed, comparer: StringComparer.Ordinal);
        }
    }

    /// <summary>
    /// The host goes on sending after the defeat: a guest who joined before gets the world without the main building,
    /// and its time stands still.
    /// </summary>
    [Fact]
    public void AfterDefeat_GuestStillReceivesTheLastState()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession host = room.Host.Session.ShouldNotBeNull();
        Batter(session: host, health: 0);
        RunPublication lost = Root(session: host);
        for (int pulse = 0; pulse < 5; pulse++)
        {
            room.Exchange(sender: 2, guest: guest, elapsed: 250);
        }

        Root(session: host).ShouldBeSameAs(expected: lost);
        JsonElement world = guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull();
        world.GetRawText().ShouldBe(expected: host.ReadRunPublic().ShouldNotBeNull().world.GetRawText());
    }

    /// <summary>
    /// After the defeat the public state no longer changes. The new views of the host keep a guest connected on his
    /// defeat screen, also one who is dead and watches. An old state or an old view is no sign of life, and a silent
    /// host is lost after ten seconds.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AfterDefeat_GuestStaysConnectedUntilTheHostIsSilent(bool watching)
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession host = room.Host.Session.ShouldNotBeNull();
        if (watching)
        {
            Slay(session: host, victims: [guest.LocalRunControl.ShouldNotBeNull().survivorId]);
            room.Exchange(sender: 2, guest: guest, elapsed: 250);
            host.Population.FindLivingControl(bindingId: guest.BindingId).ShouldBeNull();
        }

        Batter(session: host, health: 0);
        for (int pulse = 0; pulse < 80; pulse++)
        {
            room.Exchange(sender: 2, guest: guest, elapsed: 250);
            guest.Update(elapsedMilliseconds: 250);
        }

        guest.End.Reason.ShouldBe(expected: SessionReason.None);
        guest.Ready.ShouldBeTrue();
        host.Snapshot.Participants.Length.ShouldBe(expected: 2);
        room.Time += 9_999;
        guest.Update(elapsedMilliseconds: 0);
        guest.End.Reason.ShouldBe(expected: SessionReason.None);
        foreach ((_, byte[] old, _) in room.History)
        {
            room.ReceivePart(sender: 2, guest: guest, data: old);
        }

        guest.End.Reason.ShouldBe(expected: SessionReason.None);
        room.Time++;
        guest.Update(elapsedMilliseconds: 0);
        guest.End.Reason.ShouldBe(expected: SessionReason.HostLost);
    }

    /// <summary>
    /// In a running run only the state of the world is a sign of life. A host that sends nothing but views is lost
    /// after ten seconds, so a guest never keeps a frozen picture without a message.
    /// </summary>
    [Fact]
    public void RunningRun_HostSendsOnlyViews_IsLostAfterTenSeconds()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationCoordinator guest = room.Join(sender: 2);
        long revision = guest.Snapshot.ShouldNotBeNull().Revision;
        long refused = guest.RejectedPackets;
        long last = room.Time;
        int views = 0;
        while (room.Time - last < 9_900)
        {
            views += OnlyViews(room: room, guest: guest);
            guest.End.Reason.ShouldBe(expected: SessionReason.None);
        }

        views.ShouldBeGreaterThan(expected: 10);
        guest.Snapshot.ShouldNotBeNull().Revision.ShouldBe(expected: revision);
        guest.RejectedPackets.ShouldBe(expected: refused);
        _ = OnlyViews(room: room, guest: guest);
        guest.End.Reason.ShouldBe(expected: SessionReason.HostLost);
    }

    /// <summary>Gives the record of a defeat without an earlier victory.</summary>
    internal static CampaignOutcome Lost(long at, bool main, bool people, int day = 1)
    {
        return CampaignOutcome.Open with
        {
            DefeatAt = at,
            DefeatDay = day,
            MainDestroyed = main,
            NoSurvivors = people,
        };
    }

    /// <summary>Publishes this exact health of the main building. With 0 it is destroyed.</summary>
    internal static void Batter(FoundationSession session, decimal health)
    {
        session.TryReplaceRunWorld(candidate: WithMain(world: Root(session: session).World, health: health))
                .ShouldBeTrue();
    }

    /// <summary>
    /// Starts a run at the main building with three players. The host has a bow, food and money and is hurt. The guest
    /// holds a drawn bow or an open bag. The third player is dead, and the wait for a respawn is over.
    /// </summary>
    internal static FoundationSession Room(bool bag)
    {
        FoundationSession session = CampaignRootTests.Authored();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        _ = SurvivorsDeathTests.Join(session: session, binding: "third");
        foreach (string owner in new[] { SurvivorsMeleeTests.Owner, "survivor-02" })
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: owner);
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: owner,
                    quantity: 9);
        }

        _ = CampRecruitTests.Fund(session: session, amount: 100);
        _ = CampSaleTests.Carry(session: session, definitionId: "IT-08", quantity: 1, x: 1);
        Slay(session: session, victims: "survivor-03");
        session.Step(elapsedMilliseconds: (long)session.Definitions.RespawnDelay);
        session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 50, stamina: 100).ShouldBeTrue();
        if (bag)
        {
            session.Postures.Bag(controller: guest, open: true).ShouldBeTrue();
        }
        else
        {
            session.Postures.Draw(controller: guest, sequence: 1, drawn: true, aim: _aim).ShouldBe(
                    expected: CombatStatus.Accepted);
        }

        return session;
    }

    /// <summary>Uses one entry of the session and writes its answer.</summary>
    internal static string Act(FoundationSession session, string entry)
    {
        const string Free = "survivor-05";
        ItemActionController host = SurvivorsMeleeTests.Control();
        RunPublication root = Root(session: session);
        return entry switch
        {
            "attack" => session.Attack(controller: host, sequence: 1, aim: _aim).Status.ToString(),
            "attack-guest" => session.Attack(controller: new ItemActionController(sessionId: "combat",
                    bindingId: "guest", generation: session.Population.FindLease(bindingId: "guest").ShouldNotBeNull()
                            .Generation), sequence: 2, aim: _aim).Status.ToString(),
            "attack-free" => session.AttackUncontrolled(survivorId: Free, sequence: 1).Status.ToString(),
            "food" => session.ConsumeFood(controller: host, sequence: 1, request: new FoodRequest(
                    expected: session.Inventory.PathTo(itemId: Food(root: root).Id).ShouldNotBeNull())).Status
                    .ToString(),
            "camp" => CampRecruitTests.Recruit(session: session, sequence: 1).Item1.ToString(),
            "rally" => RallyOrderTests.Send(session: session, sequence: 1).status.ToString(),
            "recall" => RallyOrderTests.Recall(session: session, sequence: 1, rally: "left.rally",
                    order: "assault.left.1").status.ToString(),
            "motion" => session.TryAcceptMotion(controller: host, sequence: 1, input: new LocomotionInput(left: false,
                    right: true, sprint: false, jump: true)).accepted.ToString(),
            "view" => session.ReadBow(controller: host, aim: _aim) is null ? "None" : "Some",
            "draw" => session.Postures.Draw(controller: host, sequence: 1, drawn: true, aim: _aim).ToString(),
            "bag" => session.Postures.Bag(controller: host, open: true).ToString(),
            "edit" => session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(
                    items: inventory.Items.Remove(item: Food(root: root)), nextItemId: inventory.NextItemId))
                    .ToString(),
            "respawn" => Respawn(session: session, binding: "third").ToString(),
            "wire-respawn" => session.DispatchRunRespawns(session: "combat", requests: [("third", "third-player",
                    session.ReadSuccession(bindingId: "third").ShouldNotBeNull().DeathGeneration.GetValueOrDefault(),
                    1)]).Single().status,
            "hostile" => session.TryAddHostile(id: "new", position: 0, facing: 1, health: 1).ToString(),
            "vitals" => session.TryUpdateVitals(survivorId: Free, health: 1, stamina: 1).ToString(),
            "world" => session.TryReplaceRunWorld(candidate: root.World).ToString(),
            "join" => session.AddParticipant(bindingId: "new", playerId: "new-player", actorId: "new-actor",
                    label: "new").ToString(),
            _ => entry.StartsWith(value: "wire-", comparisonType: StringComparison.Ordinal)
                    ? Wire(session: session, kind: entry["wire-".Length..]) : Quiet(session: session, entry: entry),
        };
    }

    /// <summary>Gives the world with this health of the main building.</summary>
    internal static RunWorld WithMain(RunWorld world, decimal health)
    {
        WorldDefense main = RunCampSites.DefenseOf(world: world, id: RunCampSites.MainId).ShouldNotBeNull();
        return world.WithDefenses(defenses: world.Defenses.Replace(oldValue: main, newValue: main with
        {
            Health = health,
            Living = health > 0,
        }));
    }

    /// <summary>Gives a population in which no survivor lives any more. Hostile bodies stay as they are.</summary>
    internal static RunPopulation Dead(RunPopulation population)
    {
        return population.Survivors.Where(predicate: row => row.EligibleForControl).Aggregate(seed: population,
                func: (rows, row) => rows.Replace(previous: row, current: row with { Health = 0 }));
    }

    /// <summary>
    /// Lets a hostile stand-in kill each of these survivors by a real strike, far behind the portals and one after the
    /// other.
    /// </summary>
    internal static void Slay(FoundationSession session, params string[] victims)
    {
        foreach (string victim in victims)
        {
            Wound(session: session, id: victim);
            string enemy = "enemy-" + victim;
            decimal place = -150_000 - (Root(session: session).Population.Survivors.Length * 3000);
            CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: victim,
                    x: place));
            SurvivorsMeleeTests.Enemy(session: session, id: enemy, x: place + 500);
            session.AttackUncontrolled(survivorId: enemy, sequence: 1).Hits.ShouldHaveSingleItem().Lethal
                    .ShouldBeTrue();
        }
    }

    /// <summary>Gets the living survivors in the order of the run.</summary>
    internal static string[] People(FoundationSession session)
    {
        return [.. session.Population.Survivors.Where(predicate: row => row.EligibleForControl).Select(
                selector: row => row.Id)];
    }

    /// <summary>Starts an authored run whose survivors stand 30 u to the right of the main building.</summary>
    internal static FoundationSession Away(ImmutableArray<string> destroyed = default)
    {
        return CampOrderTests.Authored(contactX: 30_000, destroyedPortals: destroyed.IsDefault ? null : destroyed);
    }

    internal static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    private static readonly CombatAim _aim = new(x: 20_000, y: 1600);

    private static void Wound(FoundationSession session, string id)
    {
        session.TryUpdateVitals(survivorId: id, health: 1, stamina: 100).ShouldBeTrue();
    }

    /// <summary>Adds a brute at a world place.</summary>
    private static void Zombie(FoundationSession session, long at)
    {
        _ = ZombieArchetypeTests.Zombie(session: session, archetype: "brute", x: CampOrderTests.Relative(
                session: session, x: at));
    }

    /// <summary>
    /// Lets one hostile arrow hit the main building in a step of 1,000 ms, and gives the health from before it.
    /// </summary>
    private static decimal Shot(FoundationSession session)
    {
        decimal before = CampOrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull().Health;
        CampOrderTests.Shoot(session: session, from: -20_000, at: 0);
        session.Step(elapsedMilliseconds: 1000);
        return before;
    }

    private static SuccessionStatus Respawn(FoundationSession session, string binding)
    {
        long death = session.ReadSuccession(bindingId: binding).ShouldNotBeNull().DeathGeneration
                .GetValueOrDefault();
        return session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: binding,
                deathGeneration: death, sequence: 1)]).Single().Status;
    }

    /// <summary>Uses an entry that gives no answer, and says whether the root is still the same.</summary>
    private static string Quiet(FoundationSession session, string entry)
    {
        RunPublication before = Root(session: session);
        if (entry is "reach")
        {
            session.Postures.Reach(survivorId: "survivor-05");
        }
        else
        {
            session.StopHeldMovement(bindingId: "guest");
        }

        return ReferenceEquals(objA: before, objB: Root(session: session)) ? "Same" : "Changed";
    }

    /// <summary>Sends one action of the host as it comes from a player.</summary>
    private static string Wire(FoundationSession session, string kind)
    {
        RunPublication root = Root(session: session);
        InventoryItem food = Food(root: root);
        var item = new
        {
            food.Id,
            Stamp = "?",
        };
        object request = kind switch
        {
            "move" => new { Direction = 1, Sprint = false, Jump = true },
            "attack" => new { AimX = _aim.X, AimY = _aim.Y },
            "draw" => new { Drawn = true, AimX = _aim.X, AimY = _aim.Y },
            "bag" => new { Open = true },
            "food" => new { Item = item, QuickSlot = (int?)null },
            "select" => new { TargetKind = "Stash", TargetId = RunWorld.StashId },
            "drop" => new { Item = item, TargetId = (string?)null },
            "camp-recruit" => new { Price = 12 },
            "camp-build" => new { Site = "left.wall.1", Price = 20 },
            "camp-assault" => new { Rally = "left.rally", Price = 25, Target = "left.portal.1" },
            _ => new { Rally = "left.rally", Order = "assault.left.1" },
        };
        return session.DispatchRunAction(identity: ("combat", "local", "host"), key: (SurvivorsMeleeTests.Owner, 1, 1),
                kind: kind, request: JsonSerializer.SerializeToElement(value: request)).status;
    }

    /// <summary>Gets the berry that the host carries.</summary>
    private static InventoryItem Food(RunPublication root)
    {
        return root.Inventory.CarriedBy(survivorId: SurvivorsMeleeTests.Owner).Last(predicate: item =>
                item.DefinitionId is "IT-08");
    }

    /// <summary>Lets the host step for 100 ms and gives the guest only its views. Returns their number.</summary>
    private static int OnlyViews(SurvivorsPublicationTests.Room room, FoundationCoordinator guest)
    {
        room.Receive(sender: 2, elapsed: 100);
        byte[][] views = [.. room.HostPort.WireSent.Where(predicate: packet => packet.Peer == 2 && FoundationProtocol
                .Decode(bytes: packet.Payload).Kind is "view-part").Select(selector: packet => packet.Payload)];
        room.HostPort.WireSent.Clear();
        foreach (byte[] view in views)
        {
            room.ReceivePart(sender: 2, guest: guest, data: view);
        }

        guest.Update(elapsedMilliseconds: 100);
        return views.Length;
    }
}

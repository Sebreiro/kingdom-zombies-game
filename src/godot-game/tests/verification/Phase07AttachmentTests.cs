using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves the completed tier-3 main building's two attached tier-1 archers: their posts, their shared health, their
/// absence below tier 3 and after destruction, and that they are never survivors or action targets.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07AttachmentTests
{
    /// <summary>The two attachment posts sit exactly 11 000 subunits either side of the main building.</summary>
    [Fact]
    public void AttachmentGeometry_MainPosts_ConvertExactly()
    {
        FoundationSession session = Phase07OrderTests.Plain();
        Building(session: session, tier: 3);
        FoundationSession.RunPublication root = Phase07GuardTests.Root(session: session);
        ImmutableArray<RunCampGuards.Mount> mounts = Phase07GuardTests.Mounts(session: session);
        mounts.Select(selector: mount => (mount.SlotId, mount.StructureId, mount.PostX, mount.BodyX)).ShouldBe(
                expected: [(Left, RunCampSites.MainId, MainX - 11_000m, 0m), (Right, RunCampSites.MainId,
                        MainX + 11_000m, 0m)]);
        foreach (RunCampGuards.Mount mount in mounts)
        {
            mount.Profile.ShouldBe(expected: root.Definitions.Camp.Guards.Profile(
                    tier: root.Definitions.Camp.Guards.MainAttachments.ProfileTier));
            RunCampGuards.Release(mount: mount, world: root.World, targetX: mount.PostX - 1).ShouldBe(
                    expected: (mount.PostX - 1500, 6625m));
            RunCampGuards.Release(mount: mount, world: root.World, targetX: mount.PostX + 1).ShouldBe(
                    expected: (mount.PostX + 1500, 6625m));
        }
    }

    /// <summary>E146: tier 3 fields exactly two tier-1 attachments; tier 2 and a pending upgrade field none.</summary>
    [Fact]
    public void Phase07_E146_MainTierThreeFieldsTwoAttachments()
    {
        FoundationSession session = Phase07OrderTests.Plain();
        Building(session: session, tier: 3);
        session.Step(elapsedMilliseconds: 1000);
        Phase07GuardTests.Slots(session: session).Select(selector: slot => slot.Id).ShouldBe(
                expected: [Left, Right]);
        Phase07GuardTests.Mounts(session: session).Select(selector: mount => (mount.Profile.RangeSubunits,
                mount.Profile.Damage, mount.Profile.IntervalMilliseconds)).Distinct().ShouldHaveSingleItem()
                .ShouldBe(expected: (20_000L, 14m, 1400m));
        FoundationSession pending = Upgrading(done: 146.999m);
        pending.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.Structure(session: pending, id: RunCampSites.MainId).Order.ShouldNotBeNull().WorkDone
                .ShouldBe(expected: 149.999m);
        Phase07GuardTests.Slots(session: pending).ShouldBeEmpty();
        Phase07GuardTests.Arrows(session: pending).ShouldBeEmpty();
        FoundationSession completed = Upgrading(done: 147);
        completed.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.Structure(session: completed, id: RunCampSites.MainId).CompletedTier.ShouldBe(
                expected: 3);
        Phase07GuardTests.Slots(session: completed).Select(selector: slot => slot.Id).ShouldBe(
                expected: [Left, Right]);
        completed.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Guards").EnumerateArray()
                .Select(selector: row => row.GetProperty(propertyName: "Id").GetString()).ShouldBe(
                        expected: [Left, Right]);
        foreach ((decimal contact, string? left, string? right) in new (decimal, string?, string?)[]
                {
                    (MainX - 31_000, "hostile-a", null), (MainX - 31_001, null, null),
                    (MainX + 31_000, null, "hostile-a"), (MainX + 31_001, null, null),
                })
        {
            FoundationSession lone = Phase07OrderTests.Plain(contactX: 200_000);
            Building(session: lone, tier: 3);
            Phase07GuardTests.Hostile(session: lone, id: "hostile-a", contactX: contact);
            lone.Step(elapsedMilliseconds: 1000);
            Phase07GuardTests.Slots(session: lone).Select(selector: slot => slot.TargetId).ShouldBe(
                    expected: [left, right]);
            Phase07GuardTests.Arrows(session: lone).Select(selector: arrow => arrow.SourceId).ShouldBe(
                    expected: [.. new[] { left is null ? null : Left, right is null ? null : Right }
                            .OfType<string>()]);
        }
    }

    /// <summary>E147: attachments have no Defense of their own and fire while the shared main health lasts.</summary>
    [Fact]
    public void Phase07_E147_AttachmentsShareMainHealth()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: 200_000);
        Building(session: session, tier: 3);
        Phase07GuardTests.Hostile(session: session, id: "archer", contactX: MainX - 25_000, bow: true);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new RunCombat.Aim(x: (double)(MainX
                - 11_000), y: 0)).Status.ShouldBe(expected: RunCombat.Status.Accepted);
        decimal maximum = Health(session: session);
        session.Step(elapsedMilliseconds: 1000);
        Phase07GuardTests.Root(session: session).World.Defenses.Select(selector: defense => defense.Id)
                .ShouldBe(expected: [RunCampSites.MainId]);
        RunProjectiles.Impact impact = Phase07GuardTests.Impacts(session: session).ShouldHaveSingleItem();
        (impact.Kind, impact.TargetId).ShouldBe(expected: (RunProjectiles.Kind.Defense, RunCampSites.MainId));
        Health(session: session).ShouldBe(expected: maximum - impact.Damage);
        impact.Damage.ShouldBeGreaterThan(expected: 0);
        FoundationSession frail = Flanked(health: 1, tower: false);
        Phase07GuardTests.Slots(session: frail).Select(selector: slot => (slot.Id, slot.TargetId)).ShouldBe(
                expected: [(Left, "l"), (Right, "r")]);
        Phase07GuardTests.Shots(session: frail, slotId: Left).Length.ShouldBe(expected: 1);
        Phase07GuardTests.Shots(session: frail, slotId: Right).Length.ShouldBe(expected: 1);
        FoundationSession alone = Flanked(health: 3200, tower: false);
        FoundationSession beside = Flanked(health: 3200, tower: true);
        Phase07GuardTests.Shots(session: beside, slotId: "right.tower.1.guard-0").Length.ShouldBe(expected: 1);
        for (int step = 0; step < 3; step++)
        {
            foreach (string slot in new[] { Left, Right })
            {
                Phase07GuardTests.Shots(session: beside, slotId: slot).ShouldBe(
                        expected: Phase07GuardTests.Shots(session: alone, slotId: slot));
                Phase07GuardTests.Slots(session: beside).Single(predicate: row => Same(left: row.Id, right: slot))
                        .ShouldBe(expected: Phase07GuardTests.Slots(session: alone).Single(predicate: row =>
                                Same(left: row.Id, right: slot)));
            }

            alone.Step(elapsedMilliseconds: 1000);
            beside.Step(elapsedMilliseconds: 1000);
        }
    }

    /// <summary>E148: no main or a lower tier grants nothing; attachments are no action or survivor target.</summary>
    [Fact]
    public void Phase07_E148_EmptyMainGrantsNoAttachments()
    {
        FoundationSession plain = Phase07OrderTests.Plain();
        plain.Step(elapsedMilliseconds: 1000);
        Phase07GuardTests.Slots(session: plain).ShouldBeEmpty();
        FoundationSession authored = Phase07OrderTests.Authored(contactX: RunPopulation.StartingPosition);
        authored.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.Structure(session: authored, id: RunCampSites.MainId).CompletedTier.ShouldBe(expected: 1);
        Phase07GuardTests.Slots(session: authored).ShouldBeEmpty();
        Phase07GuardTests.Mounts(session: authored).ShouldBeEmpty();
        FoundationSession idle = Phase07RecruitTests.Start();
        _ = Phase07RecruitTests.Fund(session: idle, amount: 50);
        Building(session: idle, tier: 3);
        for (int step = 0; step < 2; step++)
        {
            idle.Step(elapsedMilliseconds: 1000);
            Phase07GuardTests.Slots(session: idle).Select(selector: slot => (slot.Id, slot.TargetId)).ShouldBe(
                    expected: [(Left, (string?)null), (Right, null)]);
            Phase07GuardTests.Arrows(session: idle).ShouldBeEmpty();
        }

        FoundationSession.RunPublication root = Phase07GuardTests.Root(session: idle);
        RunCampActions.Eligibilities(root: root, actor: Phase06MeleeTests.Survivor(session: idle)).Where(
                predicate: row => row.TargetId is Left or Right).ShouldBeEmpty();
        Phase07OrderTests.Build(session: idle, sequence: 1, site: Left, price: 40).ShouldBe(
                expected: (RunCamp.Status.NotEligible, false));
        Phase07GuardTests.Root(session: idle).ShouldBeSameAs(expected: root);
        Phase07RoleChangeTests.Role(session: idle, sequence: 2, survivor: Left, role: "gatherer", price: 8)
                .ShouldBe(expected: (RunCamp.Status.SurvivorGone, false));
        Phase07GuardTests.Root(session: idle).ShouldBeSameAs(expected: root);
        Phase07PaymentTests.Carried(session: idle).ShouldBe(expected: 50);
        RunCamp.ActionKinds.Length.ShouldBe(expected: 8);
        RunCamp.ActionKinds.Any(predicate: kind => kind.Contains(value: "guard", comparisonType:
                StringComparison.Ordinal)).ShouldBeFalse();
        root.Population.Survivors.Any(predicate: survivor => survivor.Id is Left or Right).ShouldBeFalse();
        RunCampPeople.Rows(root: root).Any(predicate: row => row.SurvivorId is Left or Right).ShouldBeFalse();
        FoundationSession grown = Upgrading(done: 147);
        string census = Census(session: grown);
        grown.Step(elapsedMilliseconds: 1000);
        Phase07GuardTests.Slots(session: grown).Length.ShouldBe(expected: 2);
        Census(session: grown).ShouldBe(expected: census);
    }

    /// <summary>E149: main destruction removes both attachments first; completion and order stay exact.</summary>
    [Fact]
    public void Phase07_E149_MainDestructionStopsAttachmentsFirst()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: 200_000);
        Building(session: session, tier: 3, health: 1);
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07GuardTests.SeedSlot(root: root, readyAt: 0, id: Left, structureId: RunCampSites.MainId);
            Phase07GuardTests.SeedSlot(root: root, readyAt: 0, id: Right, structureId: RunCampSites.MainId);
        });
        Phase07GuardTests.Hostile(session: session, id: "archer", contactX: MainX - 20_000, bow: true);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new RunCombat.Aim(x: (double)MainX,
                y: 0)).Status.ShouldBe(expected: RunCombat.Status.Accepted);
        session.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull().Living
                .ShouldBeFalse();
        Phase07OrderTests.Structure(session: session, id: RunCampSites.MainId).CompletedTier.ShouldBe(expected: 0);
        Phase07GuardTests.Slots(session: session).ShouldBeEmpty();
        Phase07GuardTests.Root(session: session).Combat.LastArrowId.ShouldBe(expected: 1);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Phase07GuardTests.Slots(session: session).ShouldBeEmpty();
            Phase07GuardTests.Root(session: session).Combat.LastArrowId.ShouldBe(expected: 1);
        }

        FoundationSession completed = Upgrading(done: 147);
        completed.Step(elapsedMilliseconds: 1000);
        Phase07GuardTests.Arrows(session: completed).ShouldHaveSingleItem().SourceId.ShouldBe(expected: Left);
        FoundationSession both = Flanked(health: 3200, tower: false);
        Phase07GuardTests.Arrows(session: both).OrderBy(keySelector: arrow => arrow.Id).Select(selector: arrow =>
                (arrow.Id, arrow.SourceId)).ShouldBe(expected: [(1L, Left), (2L, Right)]);
        Tied(attack: false).ShouldBe(expected: ("a-left", "a-right"));
        Tied(attack: true).ShouldBe(expected: ("z-attacker", "z-attacker"));
    }

    /// <summary>E150: posts, release origins, the inclusive range, damage and ReadyAt stay exact.</summary>
    [Fact]
    public void Phase07_E150_AttachmentPostsAndValuesStayExact()
    {
        foreach ((decimal[] hostiles, decimal leftX, decimal rightX) in new (decimal[], decimal, decimal)[]
                {
                    ([MainX - 5000], MainX - 9500, MainX + 9500),
                    ([MainX - 20_000, MainX + 20_000], MainX - 12_500, MainX + 12_500),
                })
        {
            FoundationSession session = Phase07OrderTests.Plain(contactX: 200_000);
            Building(session: session, tier: 3);
            for (int index = 0; index < hostiles.Length; index++)
            {
                Phase07GuardTests.Hostile(session: session, id: "hostile-" + Phase07GuardTests.Digit(value: index),
                        contactX: hostiles[index]);
            }

            session.Step(elapsedMilliseconds: 777);
            Phase07GuardTests.Arrows(session: session).OrderBy(keySelector: arrow => arrow.Id).Select(
                    selector: arrow => (arrow.SourceId, arrow.Position, arrow.LaunchedAt, arrow.Damage)).ShouldBe(
                            expected: [(Left, (leftX, 6625m), 777m, 14m), (Right, (rightX, 6625m), 777m, 14m)]);
            Phase07GuardTests.Slots(session: session).All(predicate: slot => slot.ReadyAt == 2177).ShouldBeTrue();
            session.Step(elapsedMilliseconds: 1000);
            Phase07GuardTests.Impacts(session: session).Select(selector: impact => impact.Hit.ShouldNotBeNull()
                    .Damage).ShouldBe(expected: [14m, 14m]);
        }

        foreach ((decimal contact, bool fired) in new[]
                {
                    (MainX - 31_000m, true), (MainX - 31_000.001m, false), (MainX + 31_000m, true),
                    (MainX + 31_000.001m, false),
                })
        {
            FoundationSession edge = Phase07OrderTests.Plain(contactX: 200_000);
            Building(session: edge, tier: 3);
            Phase07GuardTests.Hostile(session: edge, id: "hostile-a", contactX: contact);
            edge.Step(elapsedMilliseconds: 1000);
            Phase07GuardTests.Arrows(session: edge).Length.ShouldBe(expected: fired ? 1 : 0);
        }

        FoundationSession hit = Phase07OrderTests.Plain(contactX: 200_000);
        Building(session: hit, tier: 3);
        Phase07GuardTests.Hostile(session: hit, id: "hostile-a", contactX: MainX - 20_000);
        hit.Step(elapsedMilliseconds: 1000);
        hit.Step(elapsedMilliseconds: 1000);
        Phase07GuardTests.Health(session: hit, id: "hostile-a").ShouldBe(expected: 86);
    }

    /// <summary>E151: steps, publishes, replays and restores keep exactly two slots; forged sources reject.</summary>
    [Fact]
    public void Phase07_E151_AttachmentsNeverDuplicate()
    {
        FoundationSession session = Phase07RecruitTests.Start();
        _ = Phase07RecruitTests.Fund(session: session, amount: 50);
        Building(session: session, tier: 3);
        Phase07GuardTests.Hostile(session: session, id: "hostile-a", contactX: MainX - 25_000);
        session.Step(elapsedMilliseconds: 1000);
        string[] ids = [Left, Right];
        (RunCamp.Status status, bool replayed) first = Phase07RoleChangeTests.Role(session: session, sequence: 1,
                survivor: "survivor-05", role: "gatherer", price: 8);
        Phase07RoleChangeTests.Role(session: session, sequence: 1, survivor: "survivor-05", role: "gatherer",
                price: 8).ShouldBe(expected: (first.status, true));
        session.Step(elapsedMilliseconds: 0);
        session.TryUpdateVitals(survivorId: Phase06MeleeTests.Owner, health: 100, stamina: 40).ShouldBeTrue();
        for (int step = 0; step < 3; step++)
        {
            Phase07GuardTests.Slots(session: session).Select(selector: slot => slot.Id).ShouldBe(expected: ids);
            session.Step(elapsedMilliseconds: 500);
        }

        Phase07GuardTests.Arrows(session: session).Any(predicate: arrow => Same(left: arrow.SourceId, right: Left))
                .ShouldBeTrue();
        ImmutableArray<RunCampGuards.Slot> slots = Phase07GuardTests.Slots(session: session);
        long arrows = Phase07GuardTests.Root(session: session).Combat.LastArrowId;
        Phase07OrderTests.RoundTrip(session: session);
        Phase07GuardTests.Slots(session: session).ShouldBe(expected: slots);
        Phase07GuardTests.Root(session: session).Combat.LastArrowId.ShouldBe(expected: arrows);
        byte[] baseline = session.CaptureRunSnapshot();
        foreach (string forged in new[] { "main.guard-middle", "main.guard-0", "main.guard-1" })
        {
            Phase07CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: root =>
                    LeftArrow(root: root)["SourceId"] = forged, problem: "RUN_SNAPSHOT_ARROW");
        }

        Phase07GuardTests.Accept(session: session, baseline: baseline, edit: root =>
                LeftArrow(root: root)["SourceId"] = Right);
    }

    /// <summary>
    /// E152: a lethal hit on the main raced with another attack converges on no attachments. Six threaded rounds race
    /// the second archer's attack with the host step; two deterministic rounds then run each host order (attack then
    /// step, step then attack), so both orders are proven (07-29 1D1-IN-02).
    /// </summary>
    [Fact]
    public async Task Phase07_E152_ConcurrentMainDestructionConverges()
    {
        var orders = new HashSet<bool>();
        for (int round = 0; round < 6; round++)
        {
            _ = orders.Add(item: await DestructionRound(strikeFirst: null));
        }

        orders.ShouldNotBeEmpty();
        (await DestructionRound(strikeFirst: true), await DestructionRound(strikeFirst: false)).ShouldBe(
                expected: (true, false));
    }

    internal const string Left = "main.guard-left";

    internal const string Right = "main.guard-right";

    internal const long MainX = 0;

    /// <summary>Seeds the main building at the tier with no order and its completed, living Defense.</summary>
    internal static void Building(FoundationSession session, int tier, decimal? health = null)
    {
        decimal maximum = RunCampSites.TierOf(definitions: session.Definitions, kind: RunCampSites.SiteKind.Main,
                tier: tier).MaximumHealth;
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07OrderTests.Place(root: root, id: RunCampSites.MainId, kind: RunCampSites.SiteKind.Main, x: MainX,
                    tier: tier, last: tier);
            Phase07OrderTests.Body(root: root, id: RunCampSites.MainId, x: MainX, completed: true, wall: false,
                    health: health ?? maximum, maximum: maximum);
        });
    }

    /// <summary>
    /// Runs one E152 round on a tier-3 main building at 1 health with two archers: the first archer's lethal arrow is
    /// in flight, then the second archer's attack and a 1 000 ms host step run raced on threads (null) or in a fixed
    /// host order; exactly one Defense impact lands, the main ends dead at 0 with no attachment slots, and no guard
    /// arrow launches after it. Returns whether the second attack committed before the step.
    /// </summary>
    private static async Task<bool> DestructionRound(bool? strikeFirst)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: 200_000);
        Building(session: session, tier: 3, health: 1);
        Phase07GuardTests.Hostile(session: session, id: "archer-1", contactX: MainX - 20_000, bow: true);
        Phase07GuardTests.Hostile(session: session, id: "archer-2", contactX: MainX + 20_000, bow: true);
        session.Step(elapsedMilliseconds: 10);
        Phase07GuardTests.Slots(session: session).Length.ShouldBe(expected: 2);
        session.AttackUncontrolled(survivorId: "archer-1", sequence: 1, aim: new RunCombat.Aim(x: (double)MainX,
                y: 0)).Status.ShouldBe(expected: RunCombat.Status.Accepted);
        RunCombat.Outcome outcome;
        if (strikeFirst is null)
        {
            Task<RunCombat.Outcome> strike = Task.Run(function: () => Strike(session: session),
                    cancellationToken: TestContext.Current.CancellationToken);
            var step = Task.Run(action: () => session.Step(elapsedMilliseconds: 1000),
                    cancellationToken: TestContext.Current.CancellationToken);
            await Task.WhenAll(strike, step);
            outcome = await strike;
        }
        else if (strikeFirst.Value)
        {
            outcome = Strike(session: session);
            session.Step(elapsedMilliseconds: 1000);
        }
        else
        {
            session.Step(elapsedMilliseconds: 1000);
            outcome = Strike(session: session);
        }

        outcome.Status.ShouldBe(expected: RunCombat.Status.Accepted);
        var impacts = Phase07GuardTests.Impacts(session: session).ToList();
        var launched = Phase07GuardTests.Arrows(session: session).ToList();
        bool first = launched.Single(predicate: arrow => arrow.Id == outcome.ArrowId).LaunchedAt == 10;
        for (int resolve = 0; resolve < 3; resolve++)
        {
            Phase07GuardTests.Slots(session: session).ShouldBeEmpty();
            session.Step(elapsedMilliseconds: 1000);
            impacts.AddRange(collection: Phase07GuardTests.Impacts(session: session));
            launched.AddRange(collection: Phase07GuardTests.Arrows(session: session));
        }

        impacts.Count(predicate: impact => impact.Kind == RunProjectiles.Kind.Defense).ShouldBe(expected: 1);
        launched.Where(predicate: arrow => arrow.SourceKind == RunDamage.SourceKind.Structure)
                .All(predicate: arrow => arrow.LaunchedAt <= 10).ShouldBeTrue();
        RunWorld.Defense main = Phase07OrderTests.Defense(session: session, id: RunCampSites.MainId)
                .ShouldNotBeNull();
        (main.Living, main.Health).ShouldBe(expected: (false, 0m));
        Phase07GuardTests.Slots(session: session).ShouldBeEmpty();
        return first;
    }

    private static RunCombat.Outcome Strike(FoundationSession session)
    {
        return session.AttackUncontrolled(survivorId: "archer-2", sequence: 1,
                aim: new RunCombat.Aim(x: (double)MainX, y: 0));
    }

    private static FoundationSession Upgrading(decimal done)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: MainX);
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07OrderTests.Place(root: root, id: RunCampSites.MainId, kind: RunCampSites.SiteKind.Main, x: MainX,
                    tier: 2, last: 2, order: Phase07OrderTests.OrderJson(kind: RunCampSites.OrderKind.Upgrade,
                            tier: 3, paid: 400, total: 150, done: done));
            Phase07OrderTests.Body(root: root, id: RunCampSites.MainId, x: MainX, completed: true, wall: false,
                    health: 1400, maximum: 1400);
            foreach (string worker in Phase07OrderTests.Crew)
            {
                Phase07OrderTests.Work(root: root, survivor: worker, position: Phase07OrderTests.Relative(
                        session: session, x: MainX), target: RunCampSites.MainId);
            }
        });
        Phase07GuardTests.Hostile(session: session, id: "hostile-a", contactX: MainX - 15_000);
        return session;
    }

    private static FoundationSession Flanked(decimal health, bool tower)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: 200_000);
        Building(session: session, tier: 3, health: health);
        if (tower)
        {
            Phase07GuardTests.Tower(session: session, id: "right.tower.1", x: 21_000, tier: 1);
        }

        Phase07GuardTests.Hostile(session: session, id: "l", contactX: MainX - 20_000);
        Phase07GuardTests.Hostile(session: session, id: "r", contactX: MainX + 20_000);
        session.Step(elapsedMilliseconds: 1000);
        return session;
    }

    private static (string left, string right) Tied(bool attack)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: 200_000);
        Building(session: session, tier: 3);
        Phase07GuardTests.Hostile(session: session, id: "z-attacker", contactX: MainX - 2000, bow: true);
        Phase07GuardTests.Hostile(session: session, id: "a-left", contactX: MainX - 20_000);
        Phase07GuardTests.Hostile(session: session, id: "a-right", contactX: MainX + 24_000);
        if (attack)
        {
            session.AttackUncontrolled(survivorId: "z-attacker", sequence: 1, aim: new RunCombat.Aim(
                    x: (double)MainX, y: 0)).Status.ShouldBe(expected: RunCombat.Status.Accepted);
        }

        session.Step(elapsedMilliseconds: 1000);
        ImmutableArray<RunCampGuards.Slot> slots = Phase07GuardTests.Slots(session: session);
        return (slots[0].TargetId.ShouldNotBeNull(), slots[1].TargetId.ShouldNotBeNull());
    }

    private static decimal Health(FoundationSession session)
    {
        return Phase07OrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull().Health;
    }

    private static string Census(FoundationSession session)
    {
        FoundationSession.RunPublication root = Phase07GuardTests.Root(session: session);
        return string.Join(separator: '|', values: new long[]
        {
            root.Population.Survivors.Length, RunCampPeople.Rows(root: root).Length, root.Inventory.NextItemId,
            root.Inventory.Items.Length, root.Loot.Targets.Count,
        });
    }

    private static JsonObject LeftArrow(JsonObject root)
    {
        return root["Combat"].ShouldNotBeNull()["Arrows"].ShouldNotBeNull().AsArray().Select(selector: node =>
                node.ShouldNotBeNull().AsObject()).First(predicate: node => Same(
                        left: node["SourceId"].ShouldNotBeNull().GetValue<string>(), right: Left));
    }

    private static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }
}

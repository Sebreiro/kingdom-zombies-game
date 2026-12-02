using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Foundation;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves whole-camp codec coherence: capture, restore and lock-step continuation (07-32).</summary>
[Trait("Tier", "1")]
public sealed class Phase07CoherenceTests
{
    /// <summary>
    /// Tracer: the populated 100-survivor authored camp restores into a fresh session byte-identically and the two
    /// sessions stay byte-identical after every Step of a lock-step continuation through nightfall and dawn.
    /// </summary>
    [Fact]
    public void CoherenceTracer_PopulatedCamp_RestoresInLockStep()
    {
        FoundationSession source = Populated(read: Packaged);
        Census(session: source);
        byte[] captured = source.CaptureRunSnapshot();
        FoundationSession restored = Restore(data: captured, read: Packaged);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        LockStep(first: source, second: restored, steps: Schedule(from: Elapsed(session: source), to: 901_000));
        RunCampClock.Header(camp: Root(session: restored).Camp).Day.ShouldBe(expected: 2);
    }

    /// <summary>
    /// AC-43 no-restore-effects: right after restore every survivor's Health and Stamina, plant Stock, money stack,
    /// receipt and event, animal, order, Defense and frame equals the captured value, and the first Step of the
    /// restored and uninterrupted sessions produces byte-identical captures.
    /// </summary>
    [Fact]
    public void Coherence_RestoredCamp_ChangesNothingUntilStep()
    {
        FoundationSession source = Populated(read: Packaged);
        byte[] captured = source.CaptureRunSnapshot();
        FoundationSession restored = Restore(data: captured, read: Packaged);
        Facts(session: restored).ShouldBe(expected: Facts(session: source));
        Receipts(data: restored.CaptureRunSnapshot()).ToJsonString().ShouldBe(
                expected: Receipts(data: captured).ToJsonString());
        LockStep(first: source, second: restored, steps: [1000]);
    }

    /// <summary>
    /// C-10: the 100-survivor public world encodes into more than one and at most MaximumParts parts with at most
    /// MaximumRows rows, each part within MaximumBytes and decodable, and the parts reassemble the source world.
    /// </summary>
    [Fact]
    public void Coherence_HundredSurvivorWorld_FitsPublicLimits()
    {
        FoundationSession session = Populated(read: Packaged);
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        ImmutableArray<byte[]> parts = FoundationPublicWorld.Encode(roster: roster, world: world, attempt: "visit");
        parts.Length.ShouldBeGreaterThan(expected: 1);
        parts.Length.ShouldBeLessThanOrEqualTo(expected: FoundationPublicWorld.MaximumParts);
        var assembler = new FoundationPublicWorld();
        (FoundationSnapshot roster, JsonElement world)? complete = null;
        int rows = 0;
        foreach (byte[] part in parts)
        {
            part.Length.ShouldBeLessThanOrEqualTo(expected: FoundationProtocol.MaximumBytes);
            FoundationEnvelope envelope = FoundationProtocol.Decode(bytes: part);
            rows += envelope.Game.ShouldNotBeNull().Rows.Length;
            complete = assembler.Offer(envelope: envelope);
        }

        rows.ShouldBeLessThanOrEqualTo(expected: FoundationPublicWorld.MaximumRows);
        JsonElement assembled = complete.ShouldNotBeNull().world;
        assembled.GetRawText().ShouldBe(expected: world.GetRawText());
        foreach (JsonProperty member in world.EnumerateObject())
        {
            assembled.GetProperty(propertyName: member.Name).GetRawText().ShouldBe(
                    expected: member.Value.GetRawText(), customMessage: member.Name);
        }

        int largest = parts.Max(selector: part => part.Length);
        TestContext.Current.TestOutputHelper?.WriteLine(message: FormattableString.Invariant(
                formattable: $"C10_WORLD parts={parts.Length} rows={rows} largest={largest}"));
    }

    /// <summary>
    /// A camp-breach fixture session whose stand-ins and a completed tower's guards have exchanged shots restores
    /// byte-identically and continues in lock-step for ten 1 000 ms Steps.
    /// </summary>
    [Fact]
    public void Coherence_FixtureCamp_RestoresInLockStep()
    {
        FoundationSession source = Breach();
        Phase07RepairTests.Completed(session: source, id: "right.tower.1", tier: 1);
        source.AttackUncontrolled(survivorId: RunCombatFixture.CampRanged, sequence: 1,
                aim: new RunCombat.Aim(x: 21_000, y: 0)).Status.ShouldBe(expected: RunCombat.Status.Accepted);
        for (int index = 0; index < 20 && !GuardShot(session: source); index++)
        {
            source.Step(elapsedMilliseconds: 250);
        }

        GuardShot(session: source).ShouldBeTrue();
        byte[] captured = source.CaptureRunSnapshot();
        FoundationSession restored = Breach();
        restored.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        LockStep(first: source, second: restored, steps: Enumerable.Repeat(element: 1000L, count: 10));
    }

    /// <summary>
    /// E162: captures at 599 999, 600 000, 600 001, 899 999, 900 000 and 900 001 ms, after a cargo carrier dies
    /// between Steps, at WorkDone = WorkTotal - 0.001 and at fractional repair Health each restore byte-identically and
    /// continue in lock-step with the uninterrupted session; the frame completes on the same Step in both, and the
    /// dawn Step applies refill, collection and decisions identically.
    /// </summary>
    [Fact]
    public void Phase07_E162_FractionsAroundTransitionsRestoreExactly()
    {
        FoundationSession source = Populated(read: Packaged);
        string carrier = Carrier(session: source);
        ImmutableArray<long> cargo = Root(session: source).Camp.People.ActivityOf(survivorId: carrier)
                .ShouldNotBeNull().Cargo;
        Phase07RecruitTests.Kill(session: source, victims: carrier);
        Fractions(session: source);
        List<FoundationSession> followers = [Restore(data: source.CaptureRunSnapshot(), read: Packaged)];
        Follow(source: source, followers: followers, steps: [1000]);
        Root(session: source).Camp.People.Reservations.ShouldNotContain(elementPredicate: row =>
                Same(left: row.SurvivorId, right: carrier));
        RunInventory.Item?[] kept = [.. cargo.Select(selector: id => source.Inventory.Find(itemId: id))];
        kept.ShouldAllBe(elementPredicate: item => item != null
                && item.Location.GetType() != typeof(RunInventory.StashCell));
        Root(session: source).Camp.Sites.Structures.Single(predicate: row => Same(left: row.Id,
                right: "left.wall.1")).CompletedTier.ShouldBe(expected: 1);
        foreach (long instant in Instants)
        {
            Follow(source: source, followers: followers, steps: Schedule(from: Elapsed(session: source),
                    to: instant));
            Elapsed(session: source).ShouldBe(expected: instant);
            followers.Add(item: Restore(data: source.CaptureRunSnapshot(), read: Packaged));
            followers[^1].CaptureRunSnapshot().ShouldBe(expected: source.CaptureRunSnapshot());
        }

        Follow(source: source, followers: followers, steps: Enumerable.Repeat(element: 1000L, count: 10));
        Root(session: source).Camp.Clock.Processed.ShouldContain(elementPredicate: id => Same(left: id,
                right: "dawn.2.refill-plants"));
    }

    /// <summary>The survivor hurt below the eating threshold.</summary>
    internal const string Hurt = "survivor-17";

    /// <summary>The pile the first idle hauler loads before the capture instant.</summary>
    internal const string NearPile = "near.pile";

    /// <summary>The pile the second idle hauler still walks to at the capture instant.</summary>
    internal const string FarPile = "far.pile";

    /// <summary>The survivor whose job a paid camp-role purchase changes: the recruit.</summary>
    internal const string Changed = "survivor-100";

    /// <summary>The survivor made a hunter mid-hunt.</summary>
    internal const string HunterId = "survivor-08";

    /// <summary>The 1 000 ms Steps between the last purchase and the capture instant.</summary>
    internal const int CaptureSteps = 3;

    /// <summary>The 1 000 ms Steps of gathering, hunting and hauling before the structure orders.</summary>
    internal const int WorkSteps = 15;

    /// <summary>Every tower site of the map.</summary>
    internal static ImmutableArray<string> Towers { get; } =
    [
        "left.tower.1", "left.tower.2", "left.tower.3", "left.tower.4", "right.tower.1", "right.tower.2",
        "right.tower.3", "right.tower.4",
    ];

    /// <summary>Nightfall and dawn of day 1, where lock-step Steps are at most 1 000 ms.</summary>
    internal static ImmutableArray<long> Transitions { get; } = [600_000, 900_000];

    /// <summary>The E162 capture instants around nightfall and dawn.</summary>
    internal static ImmutableArray<long> Instants { get; } = [599_999, 600_000, 600_001, 899_999, 900_000, 900_001];

    /// <summary>The idle haulers and gatherers given carried storage.</summary>
    internal static ImmutableArray<string> Dressed { get; } =
    [
        "survivor-15", "survivor-16", "survivor-17", "survivor-18", "survivor-19", "survivor-20", "survivor-21",
        "survivor-22",
    ];

    /// <summary>The portals destroyed in every coherence source session.</summary>
    internal static ImmutableArray<string> DestroyedPortals { get; } =
            ["left.portal.1", "left.portal.2", "right.portal.1", "right.portal.2"];

    /// <summary>Reads one packaged content file.</summary>
    internal static byte[]? Packaged(string path, int limit)
    {
        return Phase06LoadTests.Resource(path: path, limit: limit);
    }

    /// <summary>
    /// Starts an authored session from the definitions <see cref="RunDefinitions.Load"/> reads, with portals 1 and 2
    /// destroyed on both sides so that every outer site can be built.
    /// </summary>
    internal static FoundationSession Source(Func<string, int, byte[]?> read)
    {
        var definitions = RunDefinitions.Load(read: read);
        RunWorld world = RunWorld.Foundation;
        var configured = new RunWorld(origin: world.Origin, groundContactSubunits: world.GroundContactSubunits,
                mainBuilding: world.MainBuilding, ranges: definitions.Ranges, defenses: world.Defenses,
                blockers: world.Blockers, hostiles: world.Hostiles, anchors: world.Anchors);
        return new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor", world: configured,
                definitions: definitions, authoredCamp: true, destroyedPortals: DestroyedPortals);
    }

    /// <summary>Builds the populated camp of <see cref="Populate"/> on a <see cref="Source"/> session.</summary>
    internal static FoundationSession Populated(Func<string, int, byte[]?> read)
    {
        return Populate(session: Source(read: read));
    }

    /// <summary>
    /// Proves the camp is populated: 100 survivors with survivor-100, 26 guard slots, one order of each structure
    /// kind, a worker walking to its order, a Harvest row, a hunt, a haul with cargo and reservations, a living
    /// animal and a carcass pile, a JobChanges marker, a DecidedAt, a future FoodAvailableAt, a receipt and an event.
    /// </summary>
    internal static void Census(FoundationSession session)
    {
        FoundationSession.RunPublication root = Root(session: session);
        RunCamp camp = root.Camp;
        ImmutableArray<RunPopulation.Survivor> survivors = [.. root.Population.Ordinary()];
        survivors.Length.ShouldBe(expected: 100);
        survivors.ShouldContain(elementPredicate: row => Same(left: row.Id, right: "survivor-100"));
        camp.Guards.Slots.Length.ShouldBe(expected: 26);
        RunCampSites.OrderKind[] kinds = [.. camp.Sites.Structures.Select(selector: row => row.Order)
                .OfType<RunCampSites.Order>().Select(selector: order => order.Kind).Order()];
        kinds.ShouldBe(expected:
        [
            RunCampSites.OrderKind.Construction, RunCampSites.OrderKind.Upgrade, RunCampSites.OrderKind.Repair,
            RunCampSites.OrderKind.Rebuild,
        ]);
        ImmutableArray<RunCampPeople.Activity> activities = camp.People.Activities;
        activities.ShouldContain(elementPredicate: row => row.Kind == RunCampPeople.ActivityKind.Building
                && row.Stage == 0);
        camp.Resources.Harvests.ShouldNotBeEmpty();
        activities.ShouldContain(elementPredicate: row => row.Kind == RunCampPeople.ActivityKind.Hunting);
        activities.ShouldContain(elementPredicate: row => row.Kind == RunCampPeople.ActivityKind.Hauling
                && !row.Cargo.IsEmpty);
        camp.People.Reservations.ShouldNotBeEmpty();
        camp.Resources.Animals.ShouldNotBeEmpty();
        root.World.Anchors.ShouldContain(elementPredicate: anchor => anchor.Id.StartsWith(value: "carcass.",
                comparisonType: StringComparison.Ordinal));
        camp.People.JobChanges.ShouldNotBeEmpty();
        activities.ShouldContain(elementPredicate: row => row.DecidedAt != null);
        survivors.ShouldContain(elementPredicate: row => row.FoodAvailableAt > root.ElapsedMilliseconds);
        camp.Events.ShouldNotBeEmpty();
        session.CaptureRunSnapshot().Length.ShouldBeGreaterThan(expected: 0);
        Receipts(data: session.CaptureRunSnapshot()).Count.ShouldBeGreaterThan(expected: 0);
    }

    /// <summary>Restores the bytes into a fresh <see cref="Source"/> session, asserting success.</summary>
    internal static FoundationSession Restore(byte[] data, Func<string, int, byte[]?> read)
    {
        FoundationSession restored = Source(read: read);
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return restored;
    }

    /// <summary>
    /// Takes identical Steps in both sessions and asserts their captures are byte-identical after each one, naming
    /// the first differing JSON path.
    /// </summary>
    internal static void LockStep(FoundationSession first, FoundationSession second, IEnumerable<long> steps)
    {
        foreach (long step in steps)
        {
            first.Step(elapsedMilliseconds: step);
            second.Step(elapsedMilliseconds: step);
            byte[] left = first.CaptureRunSnapshot();
            byte[] right = second.CaptureRunSnapshot();
            string? difference = left.AsSpan().SequenceEqual(other: right) ? null
                    : Difference(left: left, right: right);
            difference.ShouldBeNull(customMessage: FormattableString.Invariant(
                    formattable: $"LOCK_STEP at {Elapsed(session: first)}"));
        }
    }

    /// <summary>
    /// Lists Steps from one instant to another (planning decision 6): at most 60 000 ms, at most 1 000 ms within
    /// 10 s of nightfall (600 000) or dawn (900 000), landing exactly on both.
    /// </summary>
    internal static IEnumerable<long> Schedule(long from, long to)
    {
        long at = from;
        while (at < to)
        {
            long next = Math.Min(val1: at + 60_000, val2: to);
            foreach (long transition in Transitions)
            {
                if (at >= transition - 10_000 && at < transition + 10_000)
                {
                    next = Math.Min(val1: next, val2: at + 1000);
                }
                else if (at < transition - 10_000 && next > transition - 10_000)
                {
                    next = transition - 10_000;
                }
            }

            yield return next - at;
            at = next;
        }
    }

    /// <summary>
    /// Expects a rejected restore in the Phase 6 <c>AssertRejected</c> shape: false, a non-empty error, the same
    /// publication instance, unchanged capture bytes and unchanged input bytes; returns the error.
    /// </summary>
    internal static string Rejects(FoundationSession session, byte[] data)
    {
        byte[] input = [.. data];
        byte[] before = session.CaptureRunSnapshot();
        FoundationSession.RunPublication root = Root(session: session);
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeFalse();
        error.ShouldNotBeNullOrEmpty();
        Root(session: session).ShouldBeSameAs(expected: root);
        session.CaptureRunSnapshot().ShouldBe(expected: before);
        data.ShouldBe(expected: input);
        return error;
    }

    /// <summary>Reads the committed publication.</summary>
    internal static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session);
    }

    /// <summary>Reads the session's elapsed milliseconds.</summary>
    internal static long Elapsed(FoundationSession session)
    {
        return Root(session: session).ElapsedMilliseconds;
    }

    /// <summary>Finds the first JSON path where two captures differ, with both values.</summary>
    internal static string Difference(byte[] left, byte[] right)
    {
        return Difference(left: JsonNode.Parse(utf8Json: left), right: JsonNode.Parse(utf8Json: right), path: "$")
                ?? "bytes differ with equal JSON";
    }

    /// <summary>
    /// Populates an authored camp: the opening dawn, 100 survivors, a tier-3 main building, eight tier-3 towers,
    /// real purchases of every order kind, a recruit, a job change and a sale, a hunt, a haul, a hurt survivor and
    /// Steps of at most 1 000 ms to a capture instant where a dispatched worker still walks.
    /// </summary>
    internal static FoundationSession Populate(FoundationSession session)
    {
        for (int index = 0; index < 9; index++)
        {
            session.Step(elapsedMilliseconds: 60_000);
        }

        Structures(session: session);
        Phase07RecruitTests.Grow(session: session, count: 8, role: "unassigned");
        Phase07RecruitTests.Grow(session: session, count: 30, role: "gatherer");
        Phase07RecruitTests.Grow(session: session, count: 27, role: "melee-warrior");
        Phase07RecruitTests.Grow(session: session, count: 26, role: "warrior-archer");
        Outfit(session: session);
        Market(session: session);
        Wildlife(session: session);
        Steps(session: session, count: WorkSteps);
        Orders(session: session);
        Piles(session: session);
        Steps(session: session, count: 5);
        session.TryUpdateVitals(survivorId: Hurt, health: 50, stamina: 100).ShouldBeTrue();
        Steps(session: session, count: CaptureSteps);
        JobChange(session: session);
        return session;
    }

    /// <summary>Seeds every clearing cleared, the tier-3 main building, eight tier-3 towers and three walls.</summary>
    private static void Structures(FoundationSession session)
    {
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            foreach (JsonNode? clearing in Phase07CampSeamTests.Rows(root: root, section: "Territory",
                    name: "Clearings"))
            {
                clearing.ShouldNotBeNull()["Cleared"] = true;
            }
        });
        Phase07RepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 3);
        foreach (string tower in Towers)
        {
            Phase07RepairTests.Completed(session: session, id: tower, tier: 3);
        }

        Phase07RepairTests.Completed(session: session, id: "left.wall.2", tier: 1);
        Phase07RepairTests.Completed(session: session, id: "right.wall.1", tier: 1, health: 150);
        Phase07RepairTests.Destroyed(session: session, id: "right.wall.2", lastTier: 1);
    }

    /// <summary>Takes the given number of 1 000 ms Steps.</summary>
    private static void Steps(FoundationSession session, int count)
    {
        for (int index = 0; index < count; index++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }
    }

    /// <summary>Dresses the two idle haulers and six gatherers in a shirt and trousers, so they can carry.</summary>
    private static void Outfit(FoundationSession session)
    {
        foreach (string id in Dressed)
        {
            _ = Phase07ReservesTests.Wear(session: session, survivorId: id, slot: "torso-clothing",
                    definitionId: "IT-11");
            _ = Phase07ReservesTests.Wear(session: session, survivorId: id, slot: "legs", definitionId: "IT-12");
        }
    }

    /// <summary>Submits a recruit and a food sale at the main building through the real camp command.</summary>
    private static void Market(FoundationSession session)
    {
        Buy(session: session, x: 0, kind: "camp-recruit", target: null, sequence: 1);
        Phase07SaleTests.Sell(session: session, sequence: 2, food: "IT-08", quantity: 1, unitPrice: 1)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
    }

    /// <summary>
    /// Submits, with carried money at each target, the four structure orders through the real camp command, each at
    /// its quoted price, and returns the player to the main building.
    /// </summary>
    private static void Orders(FoundationSession session)
    {
        Buy(session: session, x: -25_000, kind: "camp-build", target: "left.wall.1", sequence: 3);
        Buy(session: session, x: -75_000, kind: "camp-upgrade", target: "left.wall.2", sequence: 4);
        Buy(session: session, x: 25_000, kind: "camp-repair", target: "right.wall.1", sequence: 5);
        Buy(session: session, x: 75_000, kind: "camp-rebuild", target: "right.wall.2", sequence: 6);
        Phase07ReservesTests.Place(session: session, survivorId: Phase06MeleeTests.Owner,
                x: Phase07OrderTests.Relative(session: session, x: 0));
    }

    /// <summary>Places the player at the world x, funds the quoted price and submits the accepted purchase.</summary>
    private static void Buy(FoundationSession session, long x, string kind, string? target, long sequence)
    {
        Phase07ReservesTests.Place(session: session, survivorId: Phase06MeleeTests.Owner,
                x: Phase07OrderTests.Relative(session: session, x: x));
        RunCampActions.Eligibility row = Phase07RepairTests.Rows(session: session, kind: kind).Single(
                predicate: item => target is null || Phase07OrderTests.Same(left: item.TargetId, right: target));
        row.Status.ShouldBe(expected: RunCamp.Status.InsufficientMoney, customMessage: kind + " " + target);
        int price = row.Price.ShouldNotBeNull();
        Phase07RepairTests.Purse(session: session, amount: price);
        JsonElement request = kind switch
        {
            "camp-recruit" => JsonSerializer.SerializeToElement(value: new { Price = price }),
            _ => Phase07OrderTests.Request(site: target.ShouldNotBeNull(), price: price),
        };
        (RunCamp.Status, bool) result = RunCampActions.Submit(session: session, controller: Phase06MeleeTests.Control(),
                sequence: sequence, kind: kind, request: request);
        result.ShouldBe(expected: (RunCamp.Status.Accepted, false), customMessage: kind + " " + target);
    }

    /// <summary>
    /// Makes the recruit a hunter with its gear at the fire, then pays its change to gatherer and takes one Step, so
    /// the obsolete gear keeps the JobChanges marker until the deposit.
    /// </summary>
    private static void JobChange(FoundationSession session)
    {
        _ = Phase07HuntTests.Hunter(session: session, survivorId: Changed, x: Phase07SafetyTests.FireX);
        Role(session: session, survivor: Changed, role: "gatherer", price: 8, sequence: 100);
        session.Step(elapsedMilliseconds: 1000);
    }

    /// <summary>Funds and submits one paid job change at the main building.</summary>
    private static void Role(FoundationSession session, string survivor, string role, int price, long sequence)
    {
        Phase07ReservesTests.Place(session: session, survivorId: Phase06MeleeTests.Owner,
                x: Phase07OrderTests.Relative(session: session, x: 0));
        Phase07RepairTests.Purse(session: session, amount: price);
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Survivor = survivor,
            Role = role,
            Price = price,
        });
        RunCampActions.Submit(session: session, controller: Phase06MeleeTests.Control(), sequence: sequence,
                kind: "camp-role", request: request).ShouldBe(expected: (RunCamp.Status.Accepted, false));
    }

    /// <summary>Makes a hunter mid-hunt, a carcass pile and a corpse pile an idle survivor hauls.</summary>
    private static void Wildlife(FoundationSession session)
    {
        _ = Phase07HuntTests.Hunter(session: session, survivorId: HunterId, x: -35_000);
    }

    /// <summary>
    /// Adds a carcass pile, a near pile that the first idle hauler reaches and loads within the capture Steps, and a
    /// far pile that the second idle hauler still walks to with its reservations at the capture instant.
    /// </summary>
    private static void Piles(FoundationSession session)
    {
        _ = Phase07HuntTests.CarcassPile(session: session, animalId: "left.wildlife.1.d1.deer.9", x: -40_000,
                quantity: 5);
        _ = Phase07HaulTests.Pile(session: session, pileId: NearPile, x: -20_000,
                items: [(Phase07HaulTests.Boots, 1), (Phase07HaulTests.Arrow, 10)]);
        _ = Phase07HaulTests.Pile(session: session, pileId: FarPile, x: -60_000,
                items: [(Phase07HaulTests.Boots, 1), (Phase07HaulTests.Arrow, 10)]);
    }

    /// <summary>
    /// Lists the AC-43 restore-sensitive values: survivors' Health and Stamina, plant Stock, money stacks, events,
    /// animals, orders, Defenses and frames.
    /// </summary>
    private static string[] Facts(FoundationSession session)
    {
        FoundationSession.RunPublication root = Root(session: session);
        RunCamp camp = root.Camp;
        string money = root.Definitions.Camp.Jobs.MoneyItemId;
        return
        [
            .. root.Population.Survivors.Select(selector: row => Fact(value: (row.Id, row.Health, row.Stamina))),
            .. camp.Resources.Plants.Select(selector: row => Fact(value: (row.Id, row.Stock))),
            .. root.Inventory.Items.Where(predicate: item => Same(left: item.DefinitionId, right: money))
                    .Select(selector: item => Fact(value: (item.Id, item.Quantity, item.Location))),
            .. camp.Events.Select(selector: row => Fact(value: (row.Sequence, row.Kind, row.Subject, row.At))),
            .. camp.Resources.Animals.Select(selector: row => Fact(value: (row.Id, row.Health, row.X))),
            .. camp.Sites.Structures.Select(selector: row => Fact(value: (row.Id, row.CompletedTier,
                    row.Order?.WorkDone, row.Order?.Paid, string.Join(separator: ",",
                            values: row.Order?.Contributors ?? [])))),
            .. root.World.Defenses.Select(selector: row => Fact(value: (row.Id, row.Completed, row.Living,
                    row.Health, row.Maximum))),
        ];
    }

    /// <summary>Formats one fact invariantly.</summary>
    private static string Fact(object value)
    {
        return FormattableString.Invariant(formattable: $"{value}");
    }

    /// <summary>Starts the camp-breach fixture session from packaged content.</summary>
    private static FoundationSession Breach()
    {
        return FoundationSession.CreateFromResources(sessionId: "combat", playerId: "host", actorId: "actor",
                read: Packaged, fixture: "camp-breach");
    }

    /// <summary>Is true once right.tower.1's guards have launched an arrow.</summary>
    private static bool GuardShot(FoundationSession session)
    {
        return Root(session: session).Combat.Arrows.Any(predicate: arrow => arrow.SourceId.StartsWith(
                value: "right.tower.1.", comparisonType: StringComparison.Ordinal));
    }

    /// <summary>Finds the hauler carrying cargo in the populated camp.</summary>
    private static string Carrier(FoundationSession session)
    {
        return Root(session: session).Camp.People.Activities.First(predicate: row =>
                row.Kind == RunCampPeople.ActivityKind.Hauling && !row.Cargo.IsEmpty).SurvivorId;
    }

    /// <summary>
    /// Seeds left.wall.1's construction at WorkDone = WorkTotal - 0.001 worker-seconds and right.wall.1's Defense
    /// at a fractional Health under its repair order.
    /// </summary>
    private static void Fractions(FoundationSession session)
    {
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            JsonNode wall = Phase07CampSeamTests.Rows(root: root, section: "Sites", name: "Structures").Single(
                    predicate: row => Same(left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(),
                            right: "left.wall.1")).ShouldNotBeNull();
            JsonNode order = wall["Order"].ShouldNotBeNull();
            order["WorkDone"] = order["WorkTotal"].ShouldNotBeNull().GetValue<decimal>() - 0.001m;
            JsonNode defense = root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray().Single(
                    predicate: row => Same(left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(),
                            right: "right.wall.1")).ShouldNotBeNull();
            defense["Health"] = 150.5m;
        });
    }

    /// <summary>Steps the source and every follower identically; each follower stays byte-identical.</summary>
    private static void Follow(FoundationSession source, List<FoundationSession> followers, IEnumerable<long> steps)
    {
        foreach (long step in steps)
        {
            source.Step(elapsedMilliseconds: step);
            byte[] expected = source.CaptureRunSnapshot();
            foreach (FoundationSession follower in followers)
            {
                follower.Step(elapsedMilliseconds: step);
                byte[] actual = follower.CaptureRunSnapshot();
                string? difference = actual.AsSpan().SequenceEqual(other: expected) ? null
                        : Difference(left: expected, right: actual);
                difference.ShouldBeNull(customMessage: FormattableString.Invariant(
                        formattable: $"FOLLOW at {Elapsed(session: source)}"));
            }
        }
    }

    /// <summary>Compares ordinally.</summary>
    private static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    /// <summary>Reads the CampReceipts array of a capture.</summary>
    private static JsonArray Receipts(byte[] data)
    {
        return JsonNode.Parse(utf8Json: data).ShouldNotBeNull()["CampReceipts"].ShouldNotBeNull().AsArray();
    }

    /// <summary>Walks two JSON trees in document order and names the first path whose values differ.</summary>
    private static string? Difference(JsonNode? left, JsonNode? right, string path)
    {
        if (left is JsonObject leftObject && right is JsonObject rightObject)
        {
            foreach (string key in leftObject.Select(selector: pair => pair.Key)
                    .Union(second: rightObject.Select(selector: pair => pair.Key), comparer: StringComparer.Ordinal))
            {
                if (Difference(left: leftObject[key], right: rightObject[key], path: path + "." + key) is { } found)
                {
                    return found;
                }
            }

            return null;
        }

        if (left is JsonArray leftArray && right is JsonArray rightArray)
        {
            for (int index = 0; index < Math.Max(val1: leftArray.Count, val2: rightArray.Count); index++)
            {
                if (Difference(left: index < leftArray.Count ? leftArray[index] : null,
                        right: index < rightArray.Count ? rightArray[index] : null,
                        path: FormattableString.Invariant(formattable: $"{path}[{index}]")) is { } found)
                {
                    return found;
                }
            }

            return null;
        }

        string first = left?.ToJsonString() ?? "null";
        string second = right?.ToJsonString() ?? "null";
        return Same(left: first, right: second) ? null : path + ": " + Shorten(text: first) + " vs " + Shorten(
                text: second);
    }

    /// <summary>Keeps a value short enough for an assertion message.</summary>
    private static string Shorten(string text)
    {
        return text.Length <= 400 ? text : text[..400];
    }
}

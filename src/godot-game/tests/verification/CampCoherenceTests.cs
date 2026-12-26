using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves whole-camp codec coherence: capture, restore and lock-step continuation (07-32).</summary>
[Trait("Tier", "1")]
public sealed class CampCoherenceTests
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
        ImmutableArray<byte[]> parts = FoundationPublicWorld.Encode(roster: roster, world: world);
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
        CampRepairTests.Completed(session: source, id: "right.tower.1", tier: 1);
        source.AttackUncontrolled(survivorId: RunCombatFixture.CampRanged, sequence: 1,
                aim: new CombatAim(x: 21_000, y: 0)).Status.ShouldBe(expected: CombatStatus.Accepted);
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
        CampRecruitTests.Kill(session: source, victims: carrier);
        Fractions(session: source);
        List<FoundationSession> followers = [Restore(data: source.CaptureRunSnapshot(), read: Packaged)];
        Follow(source: source, followers: followers, steps: [1000]);
        Root(session: source).Camp.People.Reservations.ShouldNotContain(elementPredicate: row =>
                Same(left: row.SurvivorId, right: carrier));
        InventoryItem?[] kept = [.. cargo.Select(selector: id => source.Inventory.Find(itemId: id))];
        kept.ShouldAllBe(elementPredicate: item => item != null
                && item.Location.GetType() != typeof(StashCell));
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

    /// <summary>
    /// E157: a 100-survivor camp with stash items on three or more pages, a container inside a stashed container,
    /// 256 camp events and an order whose Contributors hold all 100 survivor IDs restores and re-captures
    /// byte-identically, and the next Step trims those Contributors to at most three; 257 events or 101 contributor
    /// entries reject atomically.
    /// </summary>
    [Fact]
    public void Phase07_E157_BoundaryCampsRestoreOrRejectWhole()
    {
        FoundationSession source = Populated(read: Packaged);
        Nested(session: source);
        byte[] boundary = Edited(data: source.CaptureRunSnapshot(), edit: root =>
        {
            FillEvents(root: root, count: RunCamp.MaximumEvents);
            Order(root: root, id: Wall)["Contributors"] = Ids(ids: SurvivorIds(root: root));
        });
        Order(root: Parse(data: boundary), id: Wall)["Contributors"].ShouldNotBeNull().AsArray().Count
                .ShouldBe(expected: 100);
        FoundationSession restored = Restore(data: boundary, read: Packaged);
        restored.CaptureRunSnapshot().ShouldBe(expected: boundary);
        StashPages(session: restored).ShouldBeGreaterThanOrEqualTo(expected: 3);
        restored.Step(elapsedMilliseconds: 1000);
        ImmutableArray<string> kept = Structure(session: restored, id: Wall).Order.ShouldNotBeNull().Contributors;
        kept.Length.ShouldBeInRange(from: 1, to: 3);
        kept.ShouldBe(expected: [.. kept.Order(comparer: StringComparer.Ordinal)]);
        FoundationSession target = Restore(data: boundary, read: Packaged);
        Rejected(session: target, data: Edited(data: boundary, edit: root => FillEvents(root: root,
                count: RunCamp.MaximumEvents + 1)), problem: "EVENTS");
        Rejected(session: target, data: Edited(data: boundary, edit: root => Order(root: root, id: Wall)
                ["Contributors"] = Ids(ids: [.. SurvivorIds(root: root), "survivor-01"])),
                problem: "ORDER_CONTRIBUTORS");
    }

    /// <summary>
    /// E158: equal-looking distinct instances (two equal berry plants, two same-zone same-day rabbits, two equal
    /// stacks in adjacent stash cells, two equal-term orders on adjacent sites, survivor-99 beside survivor-100) keep
    /// their own IDs across restore; one collection lowers exactly one plant, and the tied claim goes to the
    /// ordinally smaller survivor-100.
    /// </summary>
    [Fact]
    public void Phase07_E158_EqualLookingInstancesKeepTheirIds()
    {
        Func<string, int, byte[]?> read = Reconfigured(edits: [.. Workers(count: 1)]);
        FoundationSession source = Twins(read: read);
        byte[] captured = source.CaptureRunSnapshot();
        FoundationSession restored = Restore(data: captured, read: read);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        RunPublication root = Root(session: restored);
        root.Camp.Resources.Animals.Count(predicate: row => Same(left: row.Id, right: RabbitOne)
                || Same(left: row.Id, right: RabbitTwo)).ShouldBe(expected: 2);
        Twin(session: restored, id: Wall).ShouldBe(expected: Twin(session: restored, id: "left.tower.1"));
        root.Population.Survivors.Count(predicate: row => Same(left: row.Id, right: "survivor-99")
                || Same(left: row.Id, right: "survivor-100")).ShouldBe(expected: 2);
        LockStep(first: source, second: restored, steps: [1000]);
        Plant(session: restored, id: "left.berry.2").ShouldBe(expected: 7);
        Plant(session: restored, id: "right.berry.2").ShouldBe(expected: 8);
        CampPeopleState people = Root(session: restored).Camp.People;
        people.ActivityOf(survivorId: "survivor-100").ShouldNotBeNull().TargetId.ShouldBe(expected: "left.tower.1");
        people.ActivityOf(survivorId: "survivor-99").ShouldNotBeNull().TargetId.ShouldBe(expected: Wall);
    }

    /// <summary>
    /// E159: an unstepped plain session, an authored session before its first Step, a camp with every plant at Stock
    /// 0, an order with WorkDone 0 and no Contributors, and zero stash money each restore and re-capture
    /// byte-identically and continue in lock-step; a Step charges, collects and advances nothing.
    /// </summary>
    [Fact]
    public void Phase07_E159_EmptyAndZeroWorkCampsRestore()
    {
        FoundationSession plain = SurvivorsInventoryTests.Start();
        FoundationSession plainCopy = SurvivorsInventoryTests.Start();
        RoundTrip(source: plain, restored: plainCopy);
        byte[] before = plain.CaptureRunSnapshot();
        LockStep(first: plain, second: plainCopy, steps: [1000]);
        CampSaleTests.StashMoney(session: plain).ShouldBe(expected: CampSaleTests.StashMoney(
                session: SurvivorsInventoryTests.Start()));
        Parse(data: plain.CaptureRunSnapshot())["Inventory"].ShouldNotBeNull().ToJsonString().ShouldBe(
                expected: Parse(data: before)["Inventory"].ShouldNotBeNull().ToJsonString());
        FoundationSession authored = Source(read: Packaged);
        RunCamp camp = Root(session: authored).Camp;
        (camp.Resources.Plants.Length, camp.Resources.Animals.Length, camp.Events.Length,
                camp.People.Activities.Length, camp.People.Reservations.Length).ShouldBe(expected: (0, 0, 0, 0, 0));
        camp.Sites.Structures.ShouldAllBe(elementPredicate: row => row.Order == null);
        Receipts(data: authored.CaptureRunSnapshot()).Count.ShouldBe(expected: 0);
        RoundTrip(source: authored, restored: Source(read: Packaged));
        FoundationSession barren = Barren();
        FoundationSession barrenCopy = Restore(data: barren.CaptureRunSnapshot(), read: Packaged);
        barrenCopy.CaptureRunSnapshot().ShouldBe(expected: barren.CaptureRunSnapshot());
        string[] items = Items(session: barren);
        LockStep(first: barren, second: barrenCopy, steps: [1000]);
        Items(session: barren).ShouldBe(expected: items);
        Root(session: barren).Camp.Resources.Plants.ShouldAllBe(elementPredicate: row => row.Stock == 0);
        SiteOrder order = Structure(session: barren, id: Wall).Order.ShouldNotBeNull();
        (order.WorkDone, order.Contributors.Length).ShouldBe(expected: (0m, 0));
        CampSaleTests.StashMoney(session: barren).ShouldBe(expected: 0);
    }

    /// <summary>
    /// E160: invalid UTF-8, an overlong encoding and an unpaired surrogate escape in a camp ID reject atomically; case,
    /// combining-mark, full-width-digit and supplementary-plane variants never match a real ID, in a snapshot (reject)
    /// or in a camp action (non-Accepted, publication unchanged); a Unicode Survivor label formats verbatim (D-22).
    /// </summary>
    [Fact]
    public void Phase07_E160_EncodedIdsAndLabelsStayOrdinal()
    {
        FoundationSession source = Populated(read: Packaged);
        byte[] captured = source.CaptureRunSnapshot();
        FoundationSession target = Restore(data: captured, read: Packaged);
        string text = Encoding.UTF8.GetString(bytes: captured);
        string anchor = "\"Id\":\"" + Wall + "\"";
        int camp = text.IndexOf(value: "\"Camp\":{", comparisonType: StringComparison.Ordinal);
        camp.ShouldBeGreaterThan(expected: 0);
        foreach (byte[] bad in new[] { [0xC3], [0xC0, 0xAF], Encoding.UTF8.GetBytes(s: "\\uD800") })
        {
            int at = Encoding.UTF8.GetByteCount(s: text[..(text.IndexOf(value: anchor, startIndex: camp,
                    comparisonType: StringComparison.Ordinal) + anchor.Length - 1)]);
            string error = Rejects(session: target, data: [.. captured[..at], .. bad, .. captured[at..]]);
            error.ShouldStartWith(expected: "RUN_SNAPSHOT_DOCUMENT", customMessage: error);
            error.ShouldContain(expected: "Path: $.Camp.", customMessage: error);
        }

        foreach (string site in Spellings(real: Wall))
        {
            Rejects(session: target, data: Edited(data: captured, edit: root => StructureRow(root: root, id: Wall)
                    ["Id"] = site), label: site).ShouldBe(expected: "RUN_SNAPSHOT_CAMP_STRUCTURE_SITE",
                            customMessage: site);
        }

        List<string> statuses = [.. Actions(session: target)];
        TestContext.Current.TestOutputHelper?.WriteLine(message: "E160_STATUSES " + string.Join(separator: "; ",
                values: statuses));
        Label(session: target);
    }

    /// <summary>
    /// E161: reversing each camp array and CampReceipts either rejects atomically or restores to the canonical capture
    /// and continues in lock-step with the unreversed restore; equidistant haul targets resolve by ordinal ID order
    /// across survivor-99 and survivor-100.
    /// </summary>
    [Fact]
    public void Phase07_E161_ReorderedRecordsNeverChangeOutcomes()
    {
        FoundationSession source = Populated(read: Packaged);
        byte[] captured = source.CaptureRunSnapshot();
        FoundationSession target = Restore(data: captured, read: Packaged);
        List<string> table = [];
        foreach (string[] path in ArrayPaths(node: Parse(data: captured), prefix: []))
        {
            byte[] reversed = Edited(data: captured, edit: root => Reverse(root: root, path: path));
            FoundationSession candidate = Source(read: Packaged);
            if (!candidate.TryRestoreRunSnapshot(data: reversed, error: out string? error))
            {
                table.Add(item: string.Join(separator: ".", value: path) + " rejects " + error);
                _ = Rejects(session: target, data: reversed);
                continue;
            }

            bool canonical = candidate.CaptureRunSnapshot().AsSpan().SequenceEqual(other: captured);
            table.Add(item: string.Join(separator: ".", value: path) + (canonical ? " canonical" : " KEPT_ORDER"));
            if (canonical)
            {
                LockStep(first: Restore(data: captured, read: Packaged), second: candidate, steps: [1000]);
            }
        }

        TestContext.Current.TestOutputHelper?.WriteLine(message: "E161_ORDERING " + string.Join(separator: " | ",
                values: table));
        table.Where(predicate: row => row.EndsWith(value: " KEPT_ORDER", comparisonType: StringComparison.Ordinal))
                .ShouldBeEmpty();
        table.Count.ShouldBeGreaterThan(expected: 10);
        HaulTie();
    }

    /// <summary>
    /// E163: restoring the same bytes twice replays nothing; a re-submitted accepted purchase returns its recorded
    /// status with replayed true and no second charge; duplicates, unknown definitions, non-finite and overflowing
    /// numbers each reject atomically with a RUN_SNAPSHOT diagnostic.
    /// </summary>
    [Fact]
    public void Phase07_E163_RepeatedAndMalformedRestoresNeverReplay()
    {
        FoundationSession source = Populated(read: Packaged);
        byte[] captured = source.CaptureRunSnapshot();
        FoundationSession twice = Restore(data: captured, read: Packaged);
        twice.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        twice.CaptureRunSnapshot().ShouldBe(expected: captured);
        LockStep(first: source, second: twice, steps: [1000]);
        long money = CampPaymentTests.Carried(session: twice);
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Survivor = Changed,
            From = "unassigned",
            Role = "gatherer",
            Price = 8,
        });
        RunCampActions.Submit(session: twice, controller: SurvivorsMeleeTests.Control(), sequence: 100,
                kind: "camp-role", request: request).ShouldBe(expected: (CampActionStatus.Accepted, true));
        CampPaymentTests.Carried(session: twice).ShouldBe(expected: money);
        FoundationSession target = Restore(data: captured, read: Packaged);
        foreach ((Action<JsonObject> edit, int index) in Malformed.Select(selector: (edit, index) => (edit, index)))
        {
            string label = "malformed " + index.ToString(provider: CultureInfo.InvariantCulture);
            Rejects(session: target, data: Edited(data: captured, edit: edit), label: label).ShouldStartWith(
                    expected: "RUN_SNAPSHOT", caseSensitivity: Case.Sensitive);
        }

        foreach ((string token, string replacement) in Tokens)
        {
            Rejects(session: target, data: Encoding.UTF8.GetBytes(s: Encoding.UTF8.GetString(bytes: Edited(
                    data: captured, edit: root => CampSafetyTests.Survivor(root: root, id: "survivor-20")
                            ["Stamina"] = 12.3456m))
                    .Replace(oldValue: token, newValue: replacement, comparisonType: StringComparison.Ordinal)))
                    .ShouldStartWith(expected: "RUN_SNAPSHOT", caseSensitivity: Case.Sensitive);
        }
    }

    /// <summary>
    /// AC-44: a capture restored under definitions loaded from changed bytes keeps every accepted term: the orders
    /// re-capture byte-identically, a wall above the lowered maximum keeps its health, the paid repair closes at its
    /// stored maximum at the new rate without a charge, construction completes at the captured work total with the
    /// current tier maximum, and new purchases pay current prices while an old price is a StaleQuote.
    /// </summary>
    [Fact]
    public void Coherence_ChangedConfiguration_KeepsAcceptedTerms()
    {
        byte[] captured = Accepted().CaptureRunSnapshot();
        FoundationSession restored = Restore(data: captured, read: Reconfigured(edits: [.. Repriced]));
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        restored.Step(elapsedMilliseconds: 1000);
        WorldDefense kept = CampOrderTests.Defense(session: restored, id: "right.wall.2").ShouldNotBeNull();
        (kept.Health, kept.Maximum).ShouldBe(expected: (250m, (decimal?)250m));
        long money = CampPaymentTests.Carried(session: restored);
        RepairAtNewRate(session: restored);
        CampPaymentTests.Carried(session: restored).ShouldBe(expected: money);
        WorldDefense wall = CampOrderTests.Defense(session: restored, id: Wall).ShouldNotBeNull();
        (wall.Completed, wall.Health, wall.Maximum).ShouldBe(expected: (true, 200m, (decimal?)200m));
        Structure(session: restored, id: Wall).CompletedTier.ShouldBe(expected: 1);
        CurrentPrices(session: restored);
    }

    /// <summary>
    /// AC-44 reconciliation: a lower worker cap, hauling threshold, berry dawn stock, gather time and living-animal
    /// cap each restore without rejection and take effect from the next Step or dawn.
    /// </summary>
    [Fact]
    public void Coherence_ChangedLimits_ReconcileOnNextStep()
    {
        FoundationSession capped = Restore(data: Populated(read: Packaged).CaptureRunSnapshot(),
                read: Reconfigured(edits: [.. Workers(count: 2)]));
        capped.Step(elapsedMilliseconds: 1000);
        Structure(session: capped, id: Wall).Order.ShouldNotBeNull().Contributors.ShouldBe(
                expected: ["survivor-05", "survivor-06"]);
        CampActivity? third = Root(session: capped).Camp.People.ActivityOf(survivorId: "survivor-07");
        (third?.Kind == CampActivityKind.Building && Same(left: third.TargetId, right: Wall))
                .ShouldBeFalse();
        HaulerReturns();
        FoundationSession berries = Restore(data: Opened().CaptureRunSnapshot(), read: Reconfigured(
                edits: [.. Berry(stock: 5)]));
        Plant(session: berries, id: "left.berry.1").ShouldBe(expected: 8);
        Follow(source: berries, followers: [], steps: Schedule(from: Elapsed(session: berries), to: 900_001));
        Plant(session: berries, id: "left.berry.1").ShouldBe(expected: 5);
        Plant(session: berries, id: "left.fruit.1").ShouldBe(expected: 6);
        FoundationSession faster = Restore(data: Harvesting(work: 2500).CaptureRunSnapshot(), read: Reconfigured(
                edits: [(FoodPath, "\"secondsPerItem\": 3,", "\"secondsPerItem\": 2,")]));
        faster.Step(elapsedMilliseconds: 1000);
        Plant(session: faster, id: "left.berry.1").ShouldBe(expected: 7);
        Root(session: faster).Camp.Resources.Harvests.Single().WorkMilliseconds.ShouldBe(expected: 1000m);
        FoundationSession wild = Restore(data: Opened().CaptureRunSnapshot(), read: Reconfigured(
                edits: [.. CampWildlifeTests.Cap(cap: 12).Select(selector: edit => (edit.path, edit.oldValue,
                        edit.newValue))]));
        Follow(source: wild, followers: [], steps: Schedule(from: Elapsed(session: wild), to: 900_001));
        Root(session: wild).Camp.Resources.Animals.Length.ShouldBe(expected: 18);
        Root(session: wild).Camp.Resources.Animals.ShouldAllBe(elementPredicate: row => row.Day == 1);
    }

    /// <summary>
    /// The configuration-independent restore ceilings equal the loader ranges: maximumWorkers 100, berry dawnStock
    /// 10 000 and secondsPerItem 600 load while one more rejects; a Stock of 10 000 and gather progress below
    /// 600 000 ms restore while one more rejects; 101 contributor entries reject with ORDER_CONTRIBUTORS before any
    /// distinctness work, while 100 copies reject only as duplicates.
    /// </summary>
    [Fact]
    public void Coherence_RestoreCeilings_MatchLoaderRanges()
    {
        Loads(edits: Workers(count: 100), accepted: true);
        Loads(edits: Workers(count: 101), accepted: false);
        Loads(edits: Berry(stock: 10_000), accepted: true);
        Loads(edits: Berry(stock: 10_001), accepted: false);
        Loads(edits: [(FoodPath, "\"secondsPerItem\": 3,", "\"secondsPerItem\": 600,")], accepted: true);
        Loads(edits: [(FoodPath, "\"secondsPerItem\": 3,", "\"secondsPerItem\": 600.001,")], accepted: false);
        byte[] opened = Harvesting(work: 1000).CaptureRunSnapshot();
        FoundationSession target = Restore(data: opened, read: Packaged);
        _ = Restore(data: Edited(data: opened, edit: root => Stock(root: root, value: 10_000)), read: Packaged);
        Rejected(session: target, data: Edited(data: opened, edit: root => Stock(root: root, value: 10_001)),
                problem: "PLANT_STOCK");
        _ = Restore(data: Edited(data: opened, edit: root => Work(root: root, value: 599_999)), read: Packaged);
        Rejected(session: target, data: Edited(data: opened, edit: root => Work(root: root, value: 600_000)),
                problem: "PLANT_HARVEST");
        byte[] ordered = Barren().CaptureRunSnapshot();
        FoundationSession orders = Restore(data: ordered, read: Packaged);
        Rejected(session: orders, data: Edited(data: ordered, edit: root => Order(root: root, id: Wall)
                ["Contributors"] = Ids(ids: Enumerable.Repeat(element: "survivor-02", count: 100))), problem: "ORDER");
        Rejected(session: orders, data: Edited(data: ordered, edit: root => Order(root: root, id: Wall)
                ["Contributors"] = Ids(ids: Enumerable.Repeat(element: "survivor-02", count: 101))),
                problem: "ORDER_CONTRIBUTORS");
    }

    /// <summary>
    /// Layout and interval changes reject whole (recorded for Phase 9): a renamed DT-09 wildlife zone rejects with
    /// WILDLIFE_ZONE and a moved plant site with PLANT_SET, a moved zone center restores whole or rejects whole, and a
    /// lowered DT-11 interval rejects a captured guard ReadyAt beyond its bound with GUARD_SLOT_SOURCE (rule c).
    /// </summary>
    [Fact]
    public void Coherence_LayoutOrIntervalChange_RejectsWhole()
    {
        byte[] opened = Opened().CaptureRunSnapshot();
        string zone = Relocated(data: opened, edits: [(MapPath, "\"id\": \"left.wildlife.1\"",
                "\"id\": \"left.wildlife.9\"")]).ShouldNotBeNull();
        zone.Split(separator: ' ')[0].ShouldBe(expected: "RUN_SNAPSHOT_CAMP_WILDLIFE_ZONE");
        string plant = Relocated(data: opened, edits: [(MapPath, "\"x\": -10,\n      \"dawnStock\": 8,",
                "\"x\": -12,\n      \"dawnStock\": 8,")]).ShouldNotBeNull();
        plant.Split(separator: ' ')[0].ShouldBe(expected: "RUN_SNAPSHOT_CAMP_PLANT_SET");
        string center = Relocated(data: opened, edits: [(MapPath, "\"center\": -45,", "\"center\": -30,")])
                ?? "restores whole";
        FoundationSession source = Breach();
        CampRepairTests.Completed(session: source, id: "right.tower.1", tier: 1);
        for (int index = 0; index < 20 && !GuardShot(session: source); index++)
        {
            source.Step(elapsedMilliseconds: 250);
        }

        Root(session: source).Camp.Guards.Slots.ShouldContain(elementPredicate: slot =>
                slot.ReadyAt > Elapsed(session: source) + 500);
        var lowered = FoundationSession.CreateFromResources(sessionId: "combat", playerId: "host",
                actorId: "actor", secret: "combat", read: Reconfigured(edits: [.. Intervals]), fixture: "camp-breach");
        Rejects(session: lowered, data: source.CaptureRunSnapshot()).Split(separator: ' ')[0].ShouldBe(
                expected: "RUN_SNAPSHOT_CAMP_GUARD_SLOT_SOURCE");
        TestContext.Current.TestOutputHelper?.WriteLine(message: "COHERENCE zone=" + zone + "; plant=" + plant
                + "; center=" + center);
    }

    /// <summary>The first left wall site.</summary>
    internal const string Wall = "left.wall.1";

    /// <summary>The first of two same-zone, same-day rabbits.</summary>
    internal const string RabbitOne = "left.wildlife.2.d1.rabbit.1";

    /// <summary>The second of two same-zone, same-day rabbits.</summary>
    internal const string RabbitTwo = "left.wildlife.2.d1.rabbit.2";

    /// <summary>The E158 gatherer.</summary>
    internal const string Gatherer = "survivor-98";

    /// <summary>The packaged DT-07 jobs file.</summary>
    internal const string JobsPath = "content/config/jobs.json";

    /// <summary>The packaged DT-06 structures file.</summary>
    internal const string StructuresPath = "content/config/structures.json";

    /// <summary>The packaged DT-08 food and wildlife file.</summary>
    internal const string FoodPath = "content/config/food-wildlife.json";

    /// <summary>The packaged DT-09 map sites file.</summary>
    internal const string MapPath = "content/config/map-sites.json";

    /// <summary>The packaged DT-04 inventory file.</summary>
    internal const string InventoryPath = "content/config/inventory.json";

    /// <summary>The packaged DT-11 towers file.</summary>
    internal const string TowersPath = "content/config/towers.json";

    /// <summary>The survivor hurt below the eating threshold.</summary>
    internal const string Hurt = "survivor-17";

    /// <summary>The pile the first idle hauler loads before the capture instant.</summary>
    internal const string NearPile = "near.pile";

    /// <summary>The pile the second idle hauler still walks to at the capture instant.</summary>
    internal const string FarPile = "far.pile";

    /// <summary>The unemployed survivor whose job a paid camp-role purchase changes.</summary>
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

    /// <summary>E163 edits that each break one restore rule: duplicates, unknown definitions and overflows.</summary>
    internal static ImmutableArray<Action<JsonObject>> Malformed { get; } =
    [
        root => Duplicate(rows: CampSeamTests.Rows(root: root, section: "Sites", name: "Structures")),
        root => Duplicate(rows: CampSeamTests.Rows(root: root, section: "Resources", name: "Plants")),
        root => Duplicate(rows: CampSeamTests.Rows(root: root, section: "Resources", name: "Animals")),
        root => Duplicate(rows: CampSeamTests.Rows(root: root, section: "People", name: "Reservations")),
        root => Duplicate(rows: root["CampReceipts"].ShouldNotBeNull().AsArray()),
        root => CampSafetyTests.Survivor(root: root, id: "survivor-20")["Role"] = "baker",
        root => CampSeamTests.Rows(root: root, section: "Resources", name: "Plants")[0]
                .ShouldNotBeNull()["Food"] = "IT-99",
        root => StructureRow(root: root, id: "left.wall.4")["Id"] = "left.wall.9",
        root => Order(root: root, id: Wall)["Paid"] = 2_147_483_648L,
        root => Order(root: root, id: Wall)["WorkDone"] = JsonNode.Parse(json: "1e30"),
        root => root["Inventory"].ShouldNotBeNull()["Items"].ShouldNotBeNull().AsArray()[0].ShouldNotBeNull()
                ["Quantity"] = 2_147_483_648L,
    ];

    /// <summary>E163 non-finite tokens that replace a valid survivor Stamina in the capture text.</summary>
    internal static ImmutableArray<(string Token, string Replacement)> Tokens { get; } =
    [
        ("12.3456", "NaN"), ("12.3456", "Infinity"), ("12.3456", "-Infinity"), ("12.3456", "\"NaN\""),
    ];

    /// <summary>
    /// The AC-44 price and rate changes: wall-1 maximum health 250 to 200, worker-seconds 20 to 40 and price 20 to 25;
    /// repair 10 to 20 health per worker-second; recruit price 12 to 13; gatherer job price 8 to 9.
    /// </summary>
    internal static ImmutableArray<(string Path, string Old, string New)> Repriced { get; } =
    [
        (StructuresPath, WallTier(maximum: 250, price: 20, seconds: 20, fee: 10),
                WallTier(maximum: 200, price: 25, seconds: 40, fee: 13)),
        (StructuresPath, Valuation(rebuild: 80, seconds: 35, valuation: 80, fee: 40),
                Valuation(rebuild: 85, seconds: 35, valuation: 85, fee: 43)),
        (StructuresPath, Valuation(rebuild: 220, seconds: 50, valuation: 220, fee: 110),
                Valuation(rebuild: 225, seconds: 50, valuation: 225, fee: 113)),
        (StructuresPath, "\"healthPerWorkerSecond\": 10,", "\"healthPerWorkerSecond\": 20,"),
        (JobsPath, "\"recruitment\": {\n    \"price\": 12,", "\"recruitment\": {\n    \"price\": 13,"),
        (JobsPath, "\"roleId\": \"gatherer\",\n      \"price\": 8,", "\"roleId\": \"gatherer\",\n      \"price\": 9,"),
    ];

    /// <summary>The DT-09 x of each berry plant, in map units.</summary>
    internal static ImmutableArray<string> BerryPlants { get; } = ["-10", "-50", "10", "50"];

    /// <summary>Every DT-11 guard interval lowered from 1.4 s to 0.5 s.</summary>
    internal static ImmutableArray<(string Path, string Old, string New)> Intervals { get; } =
    [
        (TowersPath, "\"damagePerArcher\": 14,\n      \"intervalSeconds\": 1.4",
                "\"damagePerArcher\": 14,\n      \"intervalSeconds\": 0.5"),
        (TowersPath, "\"damagePerArcher\": 20,\n      \"intervalSeconds\": 1.4",
                "\"damagePerArcher\": 20,\n      \"intervalSeconds\": 0.5"),
        (TowersPath, "\"damagePerArcher\": 26,\n      \"intervalSeconds\": 1.4",
                "\"damagePerArcher\": 26,\n      \"intervalSeconds\": 0.5"),
        (TowersPath, "\"damagePerArcher\": 14,\n    \"intervalSeconds\": 1.4,",
                "\"damagePerArcher\": 14,\n    \"intervalSeconds\": 0.5,"),
    ];

    /// <summary>The opening NPC survivors.</summary>
    internal static ImmutableArray<string> Opening { get; } =
    [
        "survivor-02", "survivor-03", "survivor-04", "survivor-05", "survivor-06",
    ];

    /// <summary>
    /// The workers of the populated camp, three for each of its four orders: the opening survivors, the recruit
    /// survivor-07 and six of the grown survivors.
    /// </summary>
    internal static ImmutableArray<string> Builders { get; } =
    [
        .. Opening, "survivor-07", "survivor-09", "survivor-10", "survivor-11", "survivor-12", "survivor-13",
        "survivor-14",
    ];

    /// <summary>The portals destroyed in every coherence source session.</summary>
    internal static ImmutableArray<string> DestroyedPortals { get; } =
            ["left.portal.1", "left.portal.2", "right.portal.1", "right.portal.2"];

    /// <summary>Reads one packaged content file.</summary>
    internal static byte[]? Packaged(string path, int limit)
    {
        return SurvivorsLoadTests.Resource(path: path, limit: limit);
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
        return new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor", secret: "combat",
                world: configured, definitions: definitions, authoredCamp: true, destroyedPortals: DestroyedPortals);
    }

    /// <summary>
    /// Returns a read delegate over the packaged content that applies each ordinal replacement to its path's bytes;
    /// each Old must match exactly once, so an edit can never silently do nothing.
    /// </summary>
    internal static Func<string, int, byte[]?> Reconfigured(params (string Path, string Old, string New)[] edits)
    {
        foreach ((string path, string old, _) in edits)
        {
            string text = Encoding.UTF8.GetString(bytes: SurvivorsLoadTests.Resource(path: path, limit: int.MaxValue));
            int first = text.IndexOf(value: old, comparisonType: StringComparison.Ordinal);
            int second = first < 0 ? -1 : text.IndexOf(value: old, startIndex: first + 1,
                    comparisonType: StringComparison.Ordinal);
            (first >= 0 && second < 0).ShouldBeTrue(customMessage: path + " " + old);
        }

        return (path, limit) =>
        {
            string text = Encoding.UTF8.GetString(bytes: SurvivorsLoadTests.Resource(path: path, limit: limit));
            foreach ((string target, string old, string replacement) in edits)
            {
                if (Same(left: target, right: path))
                {
                    text = text.Replace(oldValue: old, newValue: replacement, comparisonType: StringComparison.Ordinal);
                }
            }

            return Encoding.UTF8.GetBytes(s: text);
        };
    }

    /// <summary>Builds the populated camp of <see cref="Populate"/> on a <see cref="Source"/> session.</summary>
    internal static FoundationSession Populated(Func<string, int, byte[]?> read)
    {
        return Populate(session: Source(read: read));
    }

    /// <summary>
    /// Proves the camp is populated: 100 survivors with survivor-100, 26 guard slots, one order of each structure
    /// kind, a worker walking to its order, a Harvest row, a hunt, a haul with cargo and reservations, a living
    /// animal and a carcass pile, a JobChanges marker, a DecidedAt, a future FoodAvailableAt, a receipt and an event,
    /// and wood in the sawmill and a queued product on the bench of the workshop.
    /// </summary>
    internal static void Census(FoundationSession session)
    {
        RunPublication root = Root(session: session);
        RunCamp camp = root.Camp;
        ImmutableArray<RunSurvivor> survivors = [.. root.Population.Ordinary()];
        survivors.Length.ShouldBe(expected: 100);
        survivors.ShouldContain(elementPredicate: row => Same(left: row.Id, right: "survivor-100"));
        camp.Guards.Slots.Length.ShouldBe(expected: 26);
        SiteOrderKind[] kinds = [.. camp.Sites.Structures.Select(selector: row => row.Order)
                .OfType<SiteOrder>().Select(selector: order => order.Kind).Order()];
        kinds.ShouldBe(expected:
        [
            SiteOrderKind.Construction, SiteOrderKind.Upgrade, SiteOrderKind.Repair,
            SiteOrderKind.Rebuild,
        ]);
        ImmutableArray<CampActivity> activities = camp.People.Activities;
        activities.ShouldContain(elementPredicate: row => row.Kind == CampActivityKind.Building
                && row.Stage == 0);
        camp.Resources.Harvests.ShouldNotBeEmpty();
        activities.ShouldContain(elementPredicate: row => row.Kind == CampActivityKind.Hunting);
        activities.ShouldContain(elementPredicate: row => row.Kind == CampActivityKind.Hauling
                && !row.Cargo.IsEmpty);
        camp.People.Reservations.ShouldNotBeEmpty();
        camp.Resources.Animals.ShouldNotBeEmpty();
        root.World.Anchors.ShouldContain(elementPredicate: anchor => anchor.Id.StartsWith(value: "carcass.",
                comparisonType: StringComparison.Ordinal));
        camp.People.JobChanges.ShouldNotBeEmpty();
        activities.ShouldContain(elementPredicate: row => row.DecidedAt != null);
        survivors.ShouldContain(elementPredicate: row => row.FoodAvailableAt > root.ElapsedMilliseconds);
        camp.Events.ShouldNotBeEmpty();
        camp.Works.Stores.Single().Wood.ShouldBe(expected: 5);
        camp.Works.Benches.Single().Queue.ShouldBe(expected: ["IT-04"]);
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
    internal static string Rejects(FoundationSession session, byte[] data, string? label = null)
    {
        byte[] input = [.. data];
        byte[] before = session.CaptureRunSnapshot();
        RunPublication root = Root(session: session);
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeFalse(customMessage: label);
        error.ShouldNotBeNullOrEmpty();
        Root(session: session).ShouldBeSameAs(expected: root);
        session.CaptureRunSnapshot().ShouldBe(expected: before);
        data.ShouldBe(expected: input);
        return error;
    }

    /// <summary>The local controller of a session, with its session ID and the local lease generation.</summary>
    internal static ItemActionController Local(FoundationSession session)
    {
        ControlLease lease = session.Population.Leases.Single(predicate: row => Same(left: row.BindingId,
                right: "local"));
        return new ItemActionController(sessionId: session.Snapshot.SessionId, bindingId: "local",
                generation: lease.Generation);
    }

    /// <summary>Stores one stack of the item on a new stash page, keeping the saved layout; returns it.</summary>
    internal static InventoryItem Store(FoundationSession session, string definitionId, int quantity)
    {
        return Paged(session: session, definitionId: definitionId, quantity: quantity, count: 1);
    }

    /// <summary>Reads the committed publication.</summary>
    internal static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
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
    /// Populates an authored camp: the opening dawn, a tier-3 main building, eight tier-3 towers, the three camp
    /// buildings, 100 survivors, real purchases of every order kind, a recruit, a job change and a sale, a hunt, a
    /// haul, a hurt survivor and Steps of at most 1 000 ms to a capture instant where a dispatched worker still walks.
    /// The real recruit comes first, while the camp has a free place: the buildings hold 40 people, and the seeded
    /// survivors go beyond that.
    /// </summary>
    internal static FoundationSession Populate(FoundationSession session)
    {
        for (int index = 0; index < 9; index++)
        {
            session.Step(elapsedMilliseconds: 60_000);
        }

        Structures(session: session);
        Market(session: session);
        CampRecruitTests.Grow(session: session, count: 9, role: "unassigned");
        CampRecruitTests.Grow(session: session, count: 30, role: "gatherer");
        CampRecruitTests.Grow(session: session, count: 27, role: "melee-warrior");
        CampRecruitTests.Grow(session: session, count: 26, role: "warrior-archer");
        CampRecruitTests.Grow(session: session, count: 1, role: "unassigned");
        Outfit(session: session);
        Hire(session: session);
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

    /// <summary>
    /// Seeds every clearing cleared, the tier-3 main building, eight tier-3 towers, three walls and the three camp
    /// buildings, with wood in the sawmill and one product in work in the workshop. Nobody has a job there, so both
    /// stay as they are.
    /// </summary>
    private static void Structures(FoundationSession session)
    {
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            foreach (JsonNode? clearing in CampSeamTests.Rows(root: root, section: "Territory",
                    name: "Clearings"))
            {
                clearing.ShouldNotBeNull()["Cleared"] = true;
            }
        });
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 3);
        foreach (string tower in Towers)
        {
            CampRepairTests.Completed(session: session, id: tower, tier: 3);
        }

        CampRepairTests.Completed(session: session, id: "left.wall.2", tier: 1);
        CampRepairTests.Completed(session: session, id: "right.wall.1", tier: 1, health: 150);
        CampRepairTests.Destroyed(session: session, id: "right.wall.2", lastTier: 1);
        CampRepairTests.Completed(session: session, id: "left.barracks.1", tier: 3);
        CampRepairTests.Completed(session: session, id: "right.sawmill.1", tier: 1);
        CampRepairTests.Completed(session: session, id: "right.workshop.1", tier: 1);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            JsonObject works = CampSeamTests.Section(root: root, name: "Works");
            works["Stores"] = JsonNode.Parse(json: """[{"Id":"right.sawmill.1","Wood":5,"WorkMilliseconds":400}]""");
            works["Benches"] = JsonNode.Parse(json: """
                    [{"SiteId":"right.workshop.1","Wood":4,"Queue":["IT-04"],"Work":250,"Products":[]}]
                    """);
        });
    }

    /// <summary>
    /// Gives <see cref="Builders"/> the worker job and a hammer each. The stash of a new run has ten hammers, so two
    /// more go in first.
    /// </summary>
    private static void Hire(FoundationSession session)
    {
        _ = Paged(session: session, definitionId: CampCrew.Hammer(definitions: session.Definitions), quantity: 1,
                count: 2);
        CampCrew.Workers(session: session, ids: [.. Builders]);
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
            Dress(session: session, survivorId: id);
        }
    }

    /// <summary>
    /// Dresses one grown survivor in a shirt and trousers. Their pockets are its only room for goods.
    /// </summary>
    private static void Dress(FoundationSession session, string survivorId)
    {
        _ = CampReservesTests.Wear(session: session, survivorId: survivorId, slot: "torso-clothing",
                definitionId: "IT-11");
        _ = CampReservesTests.Wear(session: session, survivorId: survivorId, slot: "legs", definitionId: "IT-12");
    }

    /// <summary>Submits a recruit and a food sale at the main building through the real camp command.</summary>
    private static void Market(FoundationSession session)
    {
        Buy(session: session, x: 0, kind: "camp-recruit", target: null, sequence: 1);
        CampSaleTests.Sell(session: session, sequence: 2, food: "IT-08", quantity: 1, unitPrice: 1,
                controller: Local(session: session))
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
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
        CampReservesTests.Place(session: session, survivorId: SurvivorsMeleeTests.Owner,
                x: CampOrderTests.Relative(session: session, x: 0));
    }

    /// <summary>Places the player at the world x, funds the quoted price and submits the accepted purchase.</summary>
    private static void Buy(FoundationSession session, long x, string kind, string? target, long sequence)
    {
        CampReservesTests.Place(session: session, survivorId: SurvivorsMeleeTests.Owner,
                x: CampOrderTests.Relative(session: session, x: x));
        CampActionEligibility row = CampRepairTests.Rows(session: session, kind: kind).Single(
                predicate: item => target is null || CampOrderTests.Same(left: item.TargetId, right: target));
        row.Status.ShouldBe(expected: CampActionStatus.InsufficientMoney, customMessage: kind + " " + target);
        int price = row.Price.ShouldNotBeNull();
        CampRepairTests.Purse(session: session, amount: price);
        JsonElement request = kind switch
        {
            "camp-recruit" => JsonSerializer.SerializeToElement(value: new { Price = price }),
            _ => CampOrderTests.Request(site: target.ShouldNotBeNull(), price: price),
        };
        (CampActionStatus, bool) result = RunCampActions.Submit(session: session, controller: Local(session: session),
                sequence: sequence, kind: kind, request: request);
        result.ShouldBe(expected: (CampActionStatus.Accepted, false), customMessage: kind + " " + target);
    }

    /// <summary>
    /// Makes an unemployed survivor a hunter with its gear away from the stash, then pays its change to gatherer and
    /// takes one Step. It still walks home with the bow, so it keeps the JobChanges marker until the deposit.
    /// </summary>
    private static void JobChange(FoundationSession session)
    {
        Dress(session: session, survivorId: Changed);
        _ = CampHuntTests.Hunter(session: session, survivorId: Changed, x: -20_000);
        Role(session: session, survivor: Changed, role: "gatherer", price: 8, sequence: 100);
        session.Step(elapsedMilliseconds: 1000);
    }

    /// <summary>Funds and submits one paid job change at the main building.</summary>
    private static void Role(FoundationSession session, string survivor, string role, int price, long sequence)
    {
        CampReservesTests.Place(session: session, survivorId: SurvivorsMeleeTests.Owner,
                x: CampOrderTests.Relative(session: session, x: 0));
        CampRepairTests.Purse(session: session, amount: price);
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Survivor = survivor,
            From = CampRoleChangeTests.Held(session: session, survivor: survivor),
            Role = role,
            Price = price,
        });
        RunCampActions.Submit(session: session, controller: Local(session: session), sequence: sequence,
                kind: "camp-role", request: request).ShouldBe(expected: (CampActionStatus.Accepted, false));
    }

    /// <summary>Makes a hunter mid-hunt, a carcass pile and a corpse pile an idle survivor hauls.</summary>
    private static void Wildlife(FoundationSession session)
    {
        Dress(session: session, survivorId: HunterId);
        _ = CampHuntTests.Hunter(session: session, survivorId: HunterId, x: -35_000);
    }

    /// <summary>
    /// Adds a carcass pile, a near pile that the first idle hauler reaches and loads within the capture Steps, and a
    /// far pile that the second idle hauler still walks to with its reservations at the capture instant.
    /// </summary>
    private static void Piles(FoundationSession session)
    {
        _ = CampHuntTests.CarcassPile(session: session, animalId: "left.wildlife.1.d1.deer.9", x: -40_000,
                quantity: 5);
        _ = CampHaulTests.Pile(session: session, pileId: NearPile, x: -20_000,
                items: [(CampHaulTests.Boots, 1), (CampHaulTests.Arrow, 10)]);
        _ = CampHaulTests.Pile(session: session, pileId: FarPile, x: -60_000,
                items: [(CampHaulTests.Boots, 1), (CampHaulTests.Arrow, 10)]);
    }

    /// <summary>
    /// Lists the AC-43 restore-sensitive values: survivors' Health and Stamina, plant Stock, money stacks, events,
    /// animals, orders, Defenses and frames.
    /// </summary>
    private static string[] Facts(FoundationSession session)
    {
        RunPublication root = Root(session: session);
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
                secret: "combat", read: Packaged, fixture: "camp-breach");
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
                row.Kind == CampActivityKind.Hauling && !row.Cargo.IsEmpty).SurvivorId;
    }

    /// <summary>
    /// Seeds left.wall.1's construction at WorkDone = WorkTotal - 0.001 worker-seconds and right.wall.1's Defense
    /// at a fractional Health under its repair order.
    /// </summary>
    private static void Fractions(FoundationSession session)
    {
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            JsonNode wall = CampSeamTests.Rows(root: root, section: "Sites", name: "Structures").Single(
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

    /// <summary>Stores a small backpack holding a small pouch on a new stash page, and berries on two more.</summary>
    private static void Nested(FoundationSession session)
    {
        InventoryItem bag = Paged(session: session, definitionId: "IT-23", quantity: 1, count: 1);
        ItemDefinition pouch = session.Definitions.Items["IT-22"];
        var item = new InventoryItem(id: session.Inventory.NextItemId, definitionId: pouch.Id, quantity: 1,
                condition: pouch.MaximumCondition, location: RunItemTransfer.Container(definition: pouch,
                        containerId: bag.Id, x: 0, y: 0), storageGrid: pouch.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(item: item),
                nextItemId: checked(item.Id + 1))).ShouldBeTrue();
        _ = Paged(session: session, definitionId: "IT-08", quantity: 2, count: 1);
        _ = Paged(session: session, definitionId: "IT-08", quantity: 2, count: 1);
    }

    /// <summary>Counts the distinct stash pages that hold an item directly.</summary>
    private static int StashPages(FoundationSession session)
    {
        return session.Inventory.Items.Select(selector: item => item.Location).OfType<StashCell>()
                .Select(selector: cell => cell.Page).Distinct().Count();
    }

    /// <summary>Parses a capture.</summary>
    private static JsonObject Parse(byte[] data)
    {
        return JsonNode.Parse(utf8Json: data).ShouldNotBeNull().AsObject();
    }

    /// <summary>Applies the edit to a parsed copy of the capture and returns its bytes.</summary>
    private static byte[] Edited(byte[] data, Action<JsonObject> edit)
    {
        JsonObject root = Parse(data: data);
        edit(obj: root);
        return Encoding.UTF8.GetBytes(s: root.ToJsonString());
    }

    /// <summary>Appends valid Payment events at the capture instant until the journal holds the count.</summary>
    private static void FillEvents(JsonObject root, int count)
    {
        JsonObject camp = CampSeamTests.Camp(root: root);
        JsonArray events = camp["Events"].ShouldNotBeNull().AsArray();
        long next = camp["NextEventSequence"].ShouldNotBeNull().GetValue<long>();
        long at = root["Elapsed"].ShouldNotBeNull().GetValue<long>();
        while (events.Count < count)
        {
            events.Add(item: new JsonObject
            {
                ["Sequence"] = next,
                ["Kind"] = (int)CampEventKind.Payment,
                ["At"] = at,
                ["Subject"] = SurvivorsMeleeTests.Owner,
            });
            next++;
        }

        camp["NextEventSequence"] = next;
    }

    /// <summary>Gets the order object of one structure in a parsed capture.</summary>
    private static JsonObject Order(JsonObject root, string id)
    {
        return StructureRow(root: root, id: id)["Order"].ShouldNotBeNull().AsObject();
    }

    /// <summary>Gets one structure row of a parsed capture.</summary>
    private static JsonObject StructureRow(JsonObject root, string id)
    {
        return CampSeamTests.Rows(root: root, section: "Sites", name: "Structures").Select(selector: row =>
                row.ShouldNotBeNull().AsObject()).Single(predicate: row => Same(
                        left: row["Id"].ShouldNotBeNull().GetValue<string>(), right: id));
    }

    /// <summary>Lists every ordinary survivor ID of a parsed capture in ordinal order.</summary>
    private static string[] SurvivorIds(JsonObject root)
    {
        return [.. root["Population"].ShouldNotBeNull()["Survivors"].ShouldNotBeNull().AsArray()
                .Select(selector: row => row.ShouldNotBeNull())
                .Where(predicate: row => !row["Hostile"].ShouldNotBeNull().GetValue<bool>())
                .Select(selector: row => row["Id"].ShouldNotBeNull().GetValue<string>())
                .Order(comparer: StringComparer.Ordinal)];
    }

    /// <summary>Builds a JSON string array.</summary>
    private static JsonArray Ids(IEnumerable<string> ids)
    {
        return new JsonArray(items: [.. ids.Select(selector: id => (JsonNode?)id)]);
    }

    /// <summary>Reads one committed structure.</summary>
    private static CampStructure Structure(FoundationSession session, string id)
    {
        return Root(session: session).Camp.Sites.Structures.Single(predicate: row => Same(left: row.Id, right: id));
    }

    /// <summary>Reads one committed plant's stock.</summary>
    private static int Plant(FoundationSession session, string id)
    {
        return Root(session: session).Camp.Resources.Plants.Single(predicate: row => Same(left: row.Id, right: id))
                .Stock;
    }

    /// <summary>Expects an atomic rejection whose error names the camp problem.</summary>
    private static void Rejected(FoundationSession session, byte[] data, string problem)
    {
        string error = Rejects(session: session, data: data);
        error.Split(separator: [' ', ':'])[0].ShouldBe(expected: "RUN_SNAPSHOT_CAMP_" + problem,
                customMessage: error);
    }

    /// <summary>Restores the source capture into the other session and expects the same bytes back.</summary>
    private static void RoundTrip(FoundationSession source, FoundationSession restored)
    {
        byte[] captured = source.CaptureRunSnapshot();
        restored.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
    }

    /// <summary>Lists every item with its quantity and location.</summary>
    private static string[] Items(FoundationSession session)
    {
        return [.. session.Inventory.Items.Select(selector: item => Fact(value: (item.Id, item.DefinitionId,
                item.Quantity, item.Location)))];
    }

    /// <summary>The DT-07 worker cap edits in jobs.json and structures.json.</summary>
    private static (string Path, string Old, string New)[] Workers(int count)
    {
        string text = count.ToString(provider: CultureInfo.InvariantCulture);
        return
        [
            (JobsPath, "\"maximumWorkers\": 3,", "\"maximumWorkers\": " + text + ","),
            (StructuresPath, "\"maximumWorkers\": 3,", "\"maximumWorkers\": " + text + ","),
        ];
    }

    /// <summary>
    /// Builds the E158 camp: 100 survivors, the opening ones made warriors and survivor-99 and survivor-100 the only
    /// workers, both at the fire with a hammer; equal rabbits, equal adjacent stacks, equal-term frames on
    /// left.wall.1 and left.tower.1, and a dressed gatherer two thirds through a berry on left.berry.2.
    /// </summary>
    private static FoundationSession Twins(Func<string, int, byte[]?> read)
    {
        FoundationSession session = Source(read: read);
        session.Step(elapsedMilliseconds: 1000);
        CampRecruitTests.Grow(session: session, count: 94, role: "melee-warrior");
        CampRecruitTests.Assign(session: session, role: "melee-warrior", ids: [.. Opening]);
        _ = CampReservesTests.Wear(session: session, survivorId: Gatherer, slot: "torso-clothing",
                definitionId: "IT-11");
        string order = CampOrderTests.OrderJson(kind: SiteOrderKind.Construction, tier: 1, paid: 20,
                total: 20, done: 5, accepted: 1000);
        foreach (string site in new[] { Wall, "left.tower.1" })
        {
            (SiteKind kind, long x) = CampRepairTests.Locate(session: session, id: site);
            CampRepairTests.Seat(session: session, id: site, tier: 0, last: 0, order: order,
                    body: CampRepairTests.Body(id: site, x: x, completed: false, living: true, health: 50,
                            maximum: RunCampSites.TierOf(definitions: session.Definitions, kind: kind, tier: 1)
                                    .MaximumHealth));
        }

        CampSafetyTests.Seed(session: session, edit: TwinRows);
        CampRolesTests.NoUpgrades(session: session);
        CampHuntTests.Record(session: session, survivorId: Gatherer, kind: CampActivityKind.Gathering,
                target: "left.berry.2", stage: 1);
        Adjacent(session: session);
        return session;
    }

    /// <summary>Equalizes the two rabbits, seats the tied pair at the fire and the gatherer at left.berry.2.</summary>
    private static void TwinRows(JsonObject root)
    {
        JsonArray animals = CampSeamTests.Rows(root: root, section: "Resources", name: "Animals");
        JsonNode one = animals.Single(predicate: row => Same(left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull()
                .GetValue<string>(), right: RabbitOne)).ShouldNotBeNull();
        JsonNode two = animals.Single(predicate: row => Same(left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull()
                .GetValue<string>(), right: RabbitTwo)).ShouldNotBeNull();
        foreach (string member in new[] { "X", "Facing", "Health" })
        {
            two[member] = one[member].ShouldNotBeNull().DeepClone();
        }

        foreach (string id in new[] { "survivor-99", "survivor-100" })
        {
            CampSafetyTests.Move(root: root, id: id, x: CampSafetyTests.FireX);
            CampReservesTests.DropWalk(root: root, survivorId: id);
        }

        CampCrew.Hire(root: root, ids: ["survivor-99", "survivor-100"]);

        CampSafetyTests.Survivor(root: root, id: Gatherer)["Role"] = "gatherer";
        CampSafetyTests.Move(root: root, id: Gatherer, x: -50_000);
        CampSeamTests.Rows(root: root, section: "Resources", name: "Harvests").Add(item: new JsonObject
        {
            ["SurvivorId"] = Gatherer,
            ["PlantId"] = "left.berry.2",
            ["WorkMilliseconds"] = 2000,
        });
    }

    /// <summary>Stores two equal berry stacks in adjacent cells of a new stash page.</summary>
    private static void Adjacent(FoundationSession session)
    {
        _ = Paged(session: session, definitionId: "IT-08", quantity: 3, count: 2);
    }

    /// <summary>
    /// Adds one stash page holding the given number of equal stacks in adjacent cells of its first row, keeping the
    /// saved stash layout; returns the first stack.
    /// </summary>
    private static InventoryItem Paged(FoundationSession session, string definitionId, int quantity, int count)
    {
        ItemDefinition rule = session.Definitions.Items[definitionId];
        long next = session.Inventory.NextItemId;
        int page = session.Inventory.StashPageCount;
        InventoryItem[] stacks = [.. Enumerable.Range(start: 0, count: count).Select(selector: index =>
                new InventoryItem(id: next + index, definitionId: rule.Id, quantity: quantity,
                        condition: rule.MaximumCondition, location: RunItemTransfer.Stash(definition: rule, page: page,
                                x: index * rule.Footprint.Width, y: 0), storageGrid: rule.Storage))];
        session.TryEditInventory(edit: (current, _, _) => new RunInventory(items: current.Items.AddRange(
                items: stacks), stashGrid: current.StashGrid, stashPageCount: current.StashPageCount + 1,
                nextItemId: next + count, quickReferences: current.QuickReferences,
                savedLayout: current.SavedLayout)).ShouldBeTrue();
        return stacks[0];
    }

    /// <summary>Formats one structure's order terms without its ID.</summary>
    private static string Twin(FoundationSession session, string id)
    {
        SiteOrder order = Structure(session: session, id: id).Order.ShouldNotBeNull();
        return Fact(value: (order.Kind, order.TargetTier, order.Paid, order.WorkTotal, order.WorkDone,
                order.AcceptedAt));
    }

    /// <summary>
    /// Starts an authored camp after its opening dawn with every plant at Stock 0, a left.wall.1 frame whose paid
    /// construction has WorkDone 0 and no Contributors, and no money in the stash.
    /// </summary>
    private static FoundationSession Barren()
    {
        FoundationSession session = Source(read: Packaged);
        session.Step(elapsedMilliseconds: 1000);
        string order = CampOrderTests.OrderJson(kind: SiteOrderKind.Construction, tier: 1, paid: 20,
                total: 20, done: 0, accepted: 1000);
        CampRepairTests.Seat(session: session, id: Wall, tier: 0, last: 0, order: order,
                body: CampRepairTests.Body(id: Wall, x: -25_000, completed: false, living: true, health: 50,
                        maximum: 250));
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            foreach (JsonNode? plant in CampSeamTests.Rows(root: root, section: "Resources", name: "Plants"))
            {
                plant.ShouldNotBeNull()["Stock"] = 0;
            }
        });
        string money = session.Definitions.Camp.Jobs.MoneyItemId;
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: [.. inventory.Items.Where(
                predicate: item => !(item.Location is StashCell && Same(left: item.DefinitionId,
                        right: money)))])).ShouldBeTrue();
        return session;
    }

    /// <summary>
    /// Submits one camp action as the local controller and expects a non-Accepted status with the publication
    /// instance unchanged; returns the status name.
    /// </summary>
    private static string Refused(FoundationSession session, string kind, JsonElement request, long sequence)
    {
        RunPublication before = Root(session: session);
        (CampActionStatus status, bool replayed) = RunCampActions.Submit(session: session,
                controller: SurvivorsMeleeTests.Control(), sequence: sequence, kind: kind, request: request);
        status.ShouldNotBe(expected: CampActionStatus.Accepted, customMessage: kind);
        replayed.ShouldBeFalse();
        Root(session: session).ShouldBeSameAs(expected: before);
        return status.ToString();
    }

    /// <summary>
    /// Submits the E160 spellings of a buildable left.wall.3 (in reach, funded) and of the stash food IT-08 (at the
    /// main building) after checking the real ID is Accepted; every spelling is refused. Returns the statuses.
    /// </summary>
    private static List<string> Actions(FoundationSession session)
    {
        const string Site = "left.wall.3";
        CampReservesTests.Place(session: session, survivorId: SurvivorsMeleeTests.Owner,
                x: CampOrderTests.Relative(session: session, x: -155_000));
        CampRepairTests.Purse(session: session, amount: 20);
        CampRepairTests.Rows(session: session, kind: "camp-build").Single(predicate: row => Same(
                left: row.TargetId, right: Site)).Status.ShouldBe(expected: CampActionStatus.Accepted);
        long sequence = 200;
        List<string> statuses = [];
        foreach (string spelling in Spellings(real: Site))
        {
            statuses.Add(item: "build " + Refused(session: session, kind: "camp-build", sequence: ++sequence,
                    request: CampOrderTests.Request(site: spelling, price: 20)));
        }

        CampReservesTests.Place(session: session, survivorId: SurvivorsMeleeTests.Owner,
                x: CampOrderTests.Relative(session: session, x: 0));
        _ = Paged(session: session, definitionId: "IT-08", quantity: 3, count: 1);
        CampSaleTests.Stock(session: session, food: "IT-08").ShouldBeGreaterThan(expected: 0);
        foreach (string spelling in Spellings(real: "IT-08"))
        {
            statuses.Add(item: "sell " + Refused(session: session, kind: "camp-sell", sequence: ++sequence,
                    request: JsonSerializer.SerializeToElement(value: new
                    {
                        Food = spelling,
                        Quantity = 1,
                        UnitPrice = 1,
                    })));
        }

        return statuses;
    }

    /// <summary>
    /// Spells a real ID five wrong ways: first letter upper-cased, a combining acute appended, the last digit
    /// full-width, the first letter full-width, and a supplementary-plane character appended.
    /// </summary>
    private static string[] Spellings(string real)
    {
        char first = real[0];
        char upper = char.IsUpper(c: first) ? char.ToLowerInvariant(c: first) : char.ToUpperInvariant(c: first);
        return
        [
            upper + real[1..], real + "́", real[..^1] + (char)(real[^1] + 0xFEE0),
            (char)(first + 0xFEE0) + real[1..], real + "\U0001F600",
        ];
    }

    /// <summary>
    /// Formats ordinal 100 through FoundationCampCopy loaded from en.json bytes whose Survivor label gains a combining
    /// mark and a supplementary-plane character, byte for byte, while the People row ID stays survivor-100 (D-22).
    /// </summary>
    private static void Label(FoundationSession session)
    {
        string original = "\"text\": \"Survivor {ordinal}\"";
        string text = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/en.json"));
        text.Split(separator: original).Length.ShouldBe(expected: 2);
        var copy = FoundationCampCopy.Parse(catalog: Encoding.UTF8.GetBytes(s: text.Replace(oldValue: original,
                newValue: "\"text\": \"Survivoŕ {ordinal} \U0001F600\"", comparisonType: StringComparison.Ordinal)),
                catalogId: "TXT-01");
        Encoding.UTF8.GetBytes(s: copy.SurvivorName(ordinal: 100)).ShouldBe(
                expected: Encoding.UTF8.GetBytes(s: "Survivoŕ 100 \U0001F600"));
        CampRosterPerson person = CampRosterReader.People(world: session.ReadRunPublic()
                .ShouldNotBeNull().world).Single(predicate: row => row.Ordinal == 100);
        Same(left: person.Id, right: "survivor-100").ShouldBeTrue();
    }

    /// <summary>Lists the path of every array with two or more entries under Camp, and CampReceipts.</summary>
    private static IEnumerable<string[]> ArrayPaths(JsonNode? node, string[] prefix)
    {
        if (prefix.Length == 0 && node is JsonObject top)
        {
            return
            [
                .. ArrayPaths(node: top["Camp"], prefix: ["Camp"]),
                .. ArrayPaths(node: top["CampReceipts"], prefix: ["CampReceipts"]),
            ];
        }

        return node switch
        {
            JsonObject parent => parent.SelectMany(selector: pair => ArrayPaths(node: pair.Value,
                    prefix: [.. prefix, pair.Key])),
            JsonArray rows => [.. rows.Count >= 2 ? [prefix] : Array.Empty<string[]>(), .. rows.SelectMany(
                    selector: (row, index) => ArrayPaths(node: row, prefix: [.. prefix, Index(value: index)]))],
            _ => [],
        };
    }

    /// <summary>Formats an array index path element.</summary>
    private static string Index(int value)
    {
        return "#" + value.ToString(provider: CultureInfo.InvariantCulture);
    }

    /// <summary>Reverses the array at the path in place.</summary>
    private static void Reverse(JsonObject root, string[] path)
    {
        JsonNode node = root;
        foreach (string step in path)
        {
            node = step.StartsWith(value: '#') ? node.AsArray()[int.Parse(s: step[1..],
                    provider: CultureInfo.InvariantCulture)].ShouldNotBeNull() : node[step].ShouldNotBeNull();
        }

        JsonArray rows = node.AsArray();
        JsonNode?[] reversed = [.. rows.Reverse().Select(selector: row => row?.DeepClone())];
        rows.Clear();
        foreach (JsonNode? row in reversed)
        {
            rows.Add(item: row);
        }
    }

    /// <summary>
    /// After restore, survivor-99 and survivor-100 at the fire choose between two equal piles 10 u away on either
    /// side: the ordinally smaller survivor-100 decides first and takes the ordinally smaller pile.
    /// </summary>
    private static void HaulTie()
    {
        FoundationSession session = Source(read: Packaged);
        session.Step(elapsedMilliseconds: 1000);
        CampRecruitTests.Grow(session: session, count: 94, role: "melee-warrior");
        CampRecruitTests.Assign(session: session, role: "melee-warrior", ids: [.. Opening]);
        foreach (string id in new[] { "survivor-99", "survivor-100" })
        {
            _ = CampReservesTests.Wear(session: session, survivorId: id, slot: "torso-clothing",
                    definitionId: "IT-11");
            CampReservesTests.Place(session: session, survivorId: id, x: CampSafetyTests.FireX,
                    role: "unassigned");
        }

        _ = CampHaulTests.Pile(session: session, pileId: "pile.a", x: -12_000, items: [(CampHaulTests.Boots, 1)]);
        _ = CampHaulTests.Pile(session: session, pileId: "pile.b", x: 8_000, items: [(CampHaulTests.Boots, 1)]);
        FoundationSession restored = Restore(data: session.CaptureRunSnapshot(), read: Packaged);
        LockStep(first: session, second: restored, steps: [1000]);
        CampPeopleState people = Root(session: restored).Camp.People;
        people.ActivityOf(survivorId: "survivor-100").ShouldNotBeNull().TargetId.ShouldBe(expected: "pile.a");
        people.ActivityOf(survivorId: "survivor-99").ShouldNotBeNull().TargetId.ShouldBe(expected: "pile.b");
    }

    /// <summary>
    /// Formats the wall-1 tier block anchor of structures.json, from maximumHealth through repairFee: the loader
    /// requires a first tier's rebuild price and full valuation to equal its price, its rebuild work its work, and
    /// its fee the ceiling of half the valuation.
    /// </summary>
    private static string WallTier(int maximum, int price, int seconds, int fee)
    {
        string head = FormattableString.Invariant(
                formattable: $"\"maximumHealth\": {maximum},\n      \"price\": {price},");
        string work = FormattableString.Invariant(formattable: $"\n      \"workerSeconds\": {seconds},");
        return head + "\n      \"priceKind\": \"new-build\"," + work + "\n      " + Valuation(rebuild: price,
                seconds: seconds, valuation: price, fee: fee);
    }

    /// <summary>Formats a wall tier's rebuild, valuation and repair-fee anchor lines of structures.json.</summary>
    private static string Valuation(int rebuild, int seconds, int valuation, int fee)
    {
        return FormattableString.Invariant(formattable: $"\"rebuildPrice\": {rebuild},\n")
                + FormattableString.Invariant(formattable: $"      \"rebuildWorkerSeconds\": {seconds},\n")
                + FormattableString.Invariant(formattable: $"      \"fullValuation\": {valuation},\n")
                + FormattableString.Invariant(formattable: $"      \"repairFee\": {fee},");
    }

    /// <summary>Starts an authored camp from packaged content and runs its opening 1 000 ms Step.</summary>
    private static FoundationSession Opened()
    {
        FoundationSession session = Source(read: Packaged);
        session.Step(elapsedMilliseconds: 1000);
        return session;
    }

    /// <summary>
    /// Builds the AC-44 camp from packaged content: a bought left.wall.1 frame at WorkDone 5 of 20, a bought
    /// left.clearing.1 at 10 of its total, a bought repair of right.wall.1 at Health 150 of 250, and a completed
    /// right.wall.2 at its full 250; three workers have hammers, a level-2 main building has room for a recruit, and
    /// the player then waits at the main building.
    /// </summary>
    private static FoundationSession Accepted()
    {
        FoundationSession session = Opened();
        CampSafetyTests.Seed(session: session, edit: root =>
                CampSafetyTests.Clearing(root: root, id: "right.clearing.1")["Cleared"] = true);
        CampCrew.Workers(session: session);
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 2);
        CampRepairTests.Completed(session: session, id: "right.wall.1", tier: 1, health: 150);
        CampRepairTests.Completed(session: session, id: "right.wall.2", tier: 1);
        Buy(session: session, x: -25_000, kind: "camp-build", target: Wall, sequence: 1);
        Buy(session: session, x: -50_000, kind: "camp-clear", target: "left.clearing.1", sequence: 2);
        Buy(session: session, x: 25_000, kind: "camp-repair", target: "right.wall.1", sequence: 3);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            Order(root: root, id: Wall)["WorkDone"] = 5;
            CampClearingTests.Order(root: root, id: "left.clearing.1")["WorkDone"] = 10;
        });
        CampReservesTests.Place(session: session, survivorId: SurvivorsMeleeTests.Owner,
                x: CampOrderTests.Relative(session: session, x: 0));
        return session;
    }

    /// <summary>
    /// Steps until the repair has closed and left.wall.1 is complete: on a Step that credits repair worker-seconds
    /// the Health rises by 20 per worker-second, construction never takes the new work total, and exactly one
    /// OrderCompleted names right.wall.1, which ends at its stored maximum 250.
    /// </summary>
    private static void RepairAtNewRate(FoundationSession session)
    {
        const string Repaired = "right.wall.1";
        (bool rated, int closed) = (false, 0);
        for (int step = 0; Structure(session: session, id: Repaired).Order is not null
                || Structure(session: session, id: Wall).CompletedTier == 0; step++)
        {
            step.ShouldBeLessThan(expected: 120);
            SiteOrder? before = Structure(session: session, id: Repaired).Order;
            decimal health = CampRepairTests.Health(session: session, id: Repaired);
            long next = Root(session: session).Camp.NextEventSequence;
            session.Step(elapsedMilliseconds: 1000);
            closed += Root(session: session).Camp.Events.Count(predicate: row => row.Sequence >= next
                    && row.Kind == CampEventKind.OrderCompleted && Same(left: row.Subject, right: Repaired));
            Structure(session: session, id: Wall).Order?.WorkTotal.ShouldBe(expected: 20m);
            decimal now = CampRepairTests.Health(session: session, id: Repaired);
            if (before is not null && Structure(session: session, id: Repaired).Order is { } after
                    && after.WorkDone > before.WorkDone)
            {
                (now - health).ShouldBe(expected: 20m * (after.WorkDone - before.WorkDone));
                rated = true;
            }
        }

        rated.ShouldBeTrue();
        closed.ShouldBe(expected: 1);
        WorldDefense wall = CampOrderTests.Defense(session: session, id: Repaired).ShouldNotBeNull();
        (wall.Health, wall.Maximum).ShouldBe(expected: (250m, (decimal?)250m));
    }

    /// <summary>
    /// New purchases after the change pay current prices: a recruit at the old 12 is a StaleQuote without a charge
    /// and at 13 charges 13; the recruit's gatherer job at the old 8 is a StaleQuote and at 9 charges 9.
    /// </summary>
    private static void CurrentPrices(FoundationSession session)
    {
        CampRepairTests.Purse(session: session, amount: 22);
        long money = CampPaymentTests.Carried(session: session);
        CampRecruitTests.Recruit(session: session, sequence: 10, price: 12).ShouldBe(
                expected: (CampActionStatus.StaleQuote, false));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: money);
        CampRecruitTests.Recruit(session: session, sequence: 11, price: 13).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: money - 13);
        Job(session: session, price: 8, sequence: 12).ShouldBe(expected: (CampActionStatus.StaleQuote, false));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: money - 13);
        Job(session: session, price: 9, sequence: 13).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: money - 22);
    }

    /// <summary>Submits the gatherer job for the new recruit survivor-07 at the given price.</summary>
    private static (CampActionStatus, bool) Job(FoundationSession session, int price, long sequence)
    {
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Survivor = "survivor-07",
            From = "unassigned",
            Role = "gatherer",
            Price = price,
        });
        return RunCampActions.Submit(session: session, controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                kind: "camp-role", request: request);
    }

    /// <summary>
    /// A Stage-0 hauler carrying about 12 kg of meat restores under a return fraction lowered from 0.8 to 0.5
    /// (16 kg to 10 kg), turns back on the next Step and delivers every cargo item to the stash.
    /// </summary>
    private static void HaulerReturns()
    {
        const string Hauler = "survivor-02";
        FoundationSession session = Opened();
        CampReservesTests.Place(session: session, survivorId: Hauler, x: 10_000, role: "unassigned");
        _ = CampReservesTests.Wear(session: session, survivorId: Hauler, slot: "backpack", definitionId: "IT-24");
        _ = CampReservesTests.Carry(session: session, survivorId: Hauler, definitionId: "IT-10", quantity: 22);
        long[] cargo = [.. session.Inventory.CarriedBy(survivorId: Hauler).Where(predicate: item =>
                Same(left: item.DefinitionId, right: "IT-10")).Select(selector: item => item.Id)];
        long[] pile = CampHaulTests.Pile(session: session, pileId: CampHaulTests.TestPile, x: 60_000,
                items: [(CampHaulTests.Boots, 1)]);
        CampHuntTests.Record(session: session, survivorId: Hauler, kind: CampActivityKind.Hauling,
                target: CampHaulTests.TestPile, cargo: cargo, reserved: [(pile[0], 1)]);
        CampHaulTests.Load(session: session, survivorId: Hauler).ShouldBeInRange(from: 10m, to: 16m);
        FoundationSession restored = Restore(data: session.CaptureRunSnapshot(), read: Reconfigured(edits:
        [
            (JobsPath, "\"returnSoftLoadFraction\": 0.8,", "\"returnSoftLoadFraction\": 0.5,"),
            (InventoryPath, "\"returnSoftLoadFraction\": 0.8,", "\"returnSoftLoadFraction\": 0.5,"),
            (JobsPath, "\"returnKilograms\": 16,", "\"returnKilograms\": 10,"),
        ]));
        restored.Step(elapsedMilliseconds: 1000);
        CampActivity trip = Root(session: restored).Camp.People.ActivityOf(survivorId: Hauler)
                .ShouldNotBeNull();
        (trip.Kind, trip.Stage, trip.TargetId).ShouldBe(expected: (CampActivityKind.Hauling, 1,
                RunWorld.StashId));
        CampHuntTests.Until(session: restored, done: () => cargo.All(predicate: id =>
                restored.Inventory.Find(itemId: id)?.Location is StashCell), limit: 60);
    }

    /// <summary>The berry dawn stock edits in food-wildlife.json and on each DT-09 berry plant.</summary>
    private static (string Path, string Old, string New)[] Berry(int stock)
    {
        string text = stock.ToString(provider: CultureInfo.InvariantCulture);
        return
        [
            (FoodPath, "\"plantId\": \"berry\",\n      \"itemRef\": \"IT-08\",\n      \"dawnStock\": 8",
                    "\"plantId\": \"berry\",\n      \"itemRef\": \"IT-08\",\n      \"dawnStock\": " + text),
            .. BerryPlants.Select(selector: x => (MapPath, "\"x\": " + x + ",\n      \"dawnStock\": 8,",
                    "\"x\": " + x + ",\n      \"dawnStock\": " + text + ",")),
        ];
    }

    /// <summary>
    /// Starts an opened authored camp whose survivor-02 is a gatherer working at left.berry.1 (Stage 1) with the
    /// given gather progress in its Harvest row.
    /// </summary>
    private static FoundationSession Harvesting(decimal work)
    {
        FoundationSession session = Opened();
        CampReservesTests.Place(session: session, survivorId: "survivor-02", x: -10_000, role: "gatherer");
        CampHuntTests.Record(session: session, survivorId: "survivor-02",
                kind: CampActivityKind.Gathering, target: "left.berry.1", stage: 1);
        CampSafetyTests.Seed(session: session, edit: root => CampSeamTests.Rows(root: root,
                section: "Resources", name: "Harvests").Add(item: new JsonObject
                {
                    ["SurvivorId"] = "survivor-02",
                    ["PlantId"] = "left.berry.1",
                    ["WorkMilliseconds"] = work,
                }));
        return session;
    }

    /// <summary>Loads definitions over the edited bytes and expects success or RUN_DEFINITION_INVALID.</summary>
    private static void Loads((string Path, string Old, string New)[] edits, bool accepted)
    {
        Func<string, int, byte[]?> read = Reconfigured(edits: edits);
        if (accepted)
        {
            RunDefinitions.Load(read: read).ShouldNotBeNull();
            return;
        }

        Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(read: read)).Message.ShouldStartWith(
                expected: "RUN_DEFINITION_INVALID", caseSensitivity: Case.Sensitive);
    }

    /// <summary>Sets left.berry.1's Stock in a parsed capture.</summary>
    private static void Stock(JsonObject root, int value)
    {
        CampSeamTests.Rows(root: root, section: "Resources", name: "Plants").Single(predicate: row => Same(
                left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(), right: "left.berry.1"))
                .ShouldNotBeNull()["Stock"] = value;
    }

    /// <summary>Sets the only Harvest row's gather progress in a parsed capture.</summary>
    private static void Work(JsonObject root, decimal value)
    {
        CampSeamTests.Rows(root: root, section: "Resources", name: "Harvests")[0].ShouldNotBeNull()
                ["WorkMilliseconds"] = value;
    }

    /// <summary>
    /// Restores the capture into a fresh session over edited content: null when it restores whole (re-capturing the
    /// same bytes), otherwise the error of an atomic rejection.
    /// </summary>
    private static string? Relocated(byte[] data, (string Path, string Old, string New)[] edits)
    {
        FoundationSession fresh = Source(read: Reconfigured(edits: edits));
        byte[] before = fresh.CaptureRunSnapshot();
        if (fresh.TryRestoreRunSnapshot(data: data, error: out string? error))
        {
            fresh.CaptureRunSnapshot().ShouldBe(expected: data);
            return null;
        }

        fresh.CaptureRunSnapshot().ShouldBe(expected: before);
        return error;
    }

    /// <summary>Appends a copy of the first row.</summary>
    private static void Duplicate(JsonArray rows)
    {
        rows.Add(item: rows[0].ShouldNotBeNull().DeepClone());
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

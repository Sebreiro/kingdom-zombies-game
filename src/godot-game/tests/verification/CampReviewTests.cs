using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using CampAudio = KingdomZombies.Foundation.Camp.Audio.FoundationCampAudio;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Sites = KingdomZombies.Foundation.Camp.FoundationCampSites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// 07-29 regression methods for hand-off ledger rows and review findings of the whole-phase review. Each method
/// names its K row or finding ID and goes through the delivered seams.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampReviewTests
{
    /// <summary>
    /// K-20 (07-27 finding 4 note, AC-41): a guest installs its private camp scope before its public world, so when
    /// the open clearing completes the scope drops its row while the world still shows the clearing ordered and
    /// uncleared. While the scope is newer than the world the open clearing stays in reach, and the panel closes
    /// silently once the world shows it cleared. A consistent readback (scope not newer) keeps 07-24's row-only
    /// rule, so walking away still closes with access lost.
    /// </summary>
    [Fact]
    public void ClearingPanel_ScopeAheadOfWorld_ClosesSilentlyOnCompletion()
    {
        (FoundationRunReadback baseline, long epoch, string owner) = Solo();
        long world = baseline.Roster.Revision;
        FoundationRunReadback gap = Seeded(baseline: baseline, epoch: epoch, owner: owner, state: "Unbuilt",
                scopeRevision: world + 1);
        Sites.InReach(readback: gap, epoch: epoch, survivor: owner).ShouldNotBeNull().ShouldBeEmpty();
        Sites.InReach(readback: gap, epoch: epoch, survivor: owner, open: Clearing).ShouldBe(expected: [Clearing]);
        Sites.InReach(readback: gap, epoch: epoch, survivor: owner, open: "left.wall.1").ShouldNotBeNull()
                .ShouldBeEmpty();
        FoundationRunReadback consistent = Seeded(baseline: baseline, epoch: epoch, owner: owner, state: "Unbuilt",
                scopeRevision: world);
        Sites.InReach(readback: consistent, epoch: epoch, survivor: owner, open: Clearing).ShouldNotBeNull()
                .ShouldBeEmpty();
        Model panel = Opened(epoch: epoch);
        Observe(model: panel, readback: gap, epoch: epoch, owner: owner).ShouldBe(expected: CampWindowClosing.None);
        panel.Site.ShouldBe(expected: Clearing);
        FoundationRunReadback cleared = Seeded(baseline: baseline, epoch: epoch, owner: owner, state: "Completed",
                scopeRevision: world + 1);
        Sites.InReach(readback: cleared, epoch: epoch, survivor: owner, open: Clearing).ShouldNotBeNull()
                .ShouldBeEmpty();
        Observe(model: panel, readback: cleared, epoch: epoch, owner: owner).ShouldBe(
                expected: CampWindowClosing.Silent);
        Model walked = Opened(epoch: epoch);
        Observe(model: walked, readback: consistent, epoch: epoch, owner: owner).ShouldBe(
                expected: CampWindowClosing.AccessLost);
    }

    /// <summary>
    /// K-22 (07-25 H-46, WINDOWS 57; E155, A-15): the camp sound ledger uses the visual cue's window, so a committed
    /// event first seen 1999 ms after its At plays once and one first seen exactly 2000 ms after it is handled
    /// silently, matching the cue that is no longer shown at 2000 ms.
    /// </summary>
    [Fact]
    public void CampAudio_EventSeenAtTwoSeconds_PlaysNoSound()
    {
        ImmutableDictionary<string, CampAudioRoute> routes = CampAudio.ParseCatalog(catalog: File.ReadAllBytes(
                path: Path.Combine(
                        path1: ProofProtocol.Root,
                        path2: "src/godot-game/game",
                        path3: CampAudio.CatalogPath)))
                .Routes;
        FoundationSession session = SurvivorsInventoryTests.Start();
        session.Step(elapsedMilliseconds: 600_000);
        session.Step(elapsedMilliseconds: 1999);
        new CampAudioLedger(routes: routes).Take(world: CampClockTests.World(session: session), sessionId: "run")
                .ShouldHaveSingleItem().At.ShouldBe(expected: 600_000L);
        session.Step(elapsedMilliseconds: 1);
        new CampAudioLedger(routes: routes).Take(world: CampClockTests.World(session: session), sessionId: "run")
                .ShouldBeEmpty();
    }

    /// <summary>
    /// 1A-WR-01 (AC-43, O-04): the camp keeps at most 256 events at every commit point, so a restored 256-event camp
    /// that accepts one camp command still captures a snapshot that restores whole.
    /// </summary>
    [Fact]
    public void CampEvents_CommandAfterFullJournal_CaptureRestores()
    {
        FoundationSession restored = CampSaleTests.Start();
        byte[] full = Filled(data: CampSaleTests.Start().CaptureRunSnapshot(), count: RunCamp.MaximumEvents);
        restored.TryRestoreRunSnapshot(data: full, error: out string? error).ShouldBeTrue(customMessage: error);
        CampSaleTests.Sell(session: restored, sequence: 1, food: "IT-08", quantity: 1, unitPrice: 1)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        ImmutableArray<CampEvent> events = CampSaleTests.Events(session: restored);
        events.Length.ShouldBe(expected: RunCamp.MaximumEvents);
        events[^1].Kind.ShouldBe(expected: CampEventKind.SaleProceeds);
        CampSaleTests.Start().TryRestoreRunSnapshot(data: restored.CaptureRunSnapshot(), error: out string? again)
                .ShouldBeTrue(customMessage: again);
    }

    /// <summary>
    /// 1B-WR-01 (AC-26, AC-19, O-03): a gatherer whose reserve is the plant's own food keeps that reserve personal.
    /// The gathered unit goes to a cargo stack, never onto the reserve stack, so the delivery deposits only the
    /// gathered unit and the reserve stays carried at its quantity.
    /// </summary>
    [Fact]
    public void GatherCargo_ReserveOfPlantFood_StaysPersonal()
    {
        const string Berry = "IT-08";
        const string Worker = CampSafetyTests.Worker;
        FoundationSession session = CampSafetyTests.Camp();
        session.Step(elapsedMilliseconds: 0);
        CampGatherTests.Gatherer(session: session, survivorId: Worker, x: 4000, reserve: Berry);
        CampGatherTests.Stocks(session: session, edits: CampGatherTests.Only(plantId: "right.berry.1",
                stock: 1));
        long reserve = session.Inventory.CarriedBy(survivorId: Worker).Single(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.DefinitionId, y: Berry)).Id;
        int stash = RunStash.StashQuantity(inventory: session.Inventory, definitionId: Berry);
        long next = session.Inventory.NextItemId;
        foreach (long step in (long[])[0, 1000, 2999, 1])
        {
            session.Step(elapsedMilliseconds: step);
        }

        CampSafetyTests.Activity(session: session).Cargo.ToArray().ShouldBe(expected: [next]);
        session.Inventory.Find(itemId: reserve).ShouldNotBeNull().Quantity.ShouldBe(expected: 3);
        session.Step(elapsedMilliseconds: 1000);
        RunStash.StashQuantity(inventory: session.Inventory, definitionId: Berry).ShouldBe(expected: stash + 1);
        session.Inventory.CarriedBy(survivorId: Worker).Single(predicate: item => item.Id == reserve).Quantity
                .ShouldBe(expected: 3);
    }

    /// <summary>
    /// 1C1-WR-01 (AN-12): the work pose uses the host's work reach for each structure, so a survivor building or
    /// repairing the main building poses within its 4 u (inventory.json mainBuildingUnits) and not beyond it, while
    /// a wall keeps its 3 u DT-09 radius.
    /// </summary>
    [Fact]
    public void WorkPose_MainBuildingWork_UsesTheHostReach()
    {
        CampArtCatalog art = CampWorldCueTests.Packaged();
        (string Activity, string Target, decimal X, string? Action)[] cases =
        [
            ("Building", "main", 3500, "Build"), ("Repairing", "main", -4000, "Repair"),
            ("Building", "main", 4001, null), ("Building", "left.wall.1", -21_500, null),
            ("Repairing", "left.wall.1", -22_000, "Repair"),
        ];
        foreach ((string activity, string target, decimal x, string? action) in cases)
        {
            var rows = new CampWorkRows(world: Worked(activity: activity, target: target, x: x));
            FoundationCampCueState.WorkAction(rows: rows, survivorId: "survivor-02", art: art).ShouldBe(
                    expected: action, customMessage: activity + " " + x);
        }
    }

    /// <summary>
    /// 1A-IN-01 (AC-46, D-22): restore rejects a living ordinary survivor whose ID is not the canonical survivor- plus
    /// D2 ordinal that the People projection reads, so a restored session never throws RUN_CAMP_ORDINAL on its next
    /// public read; the canonical document still restores.
    /// </summary>
    [Fact]
    public void SurvivorIds_NonCanonicalOrdinal_RejectAtomically()
    {
        byte[] captured = SurvivorsMeleeTests.Start().CaptureRunSnapshot();
        string text = Encoding.UTF8.GetString(bytes: captured);
        text.Contains(value: "\"survivor-02\"", comparisonType: StringComparison.Ordinal).ShouldBeTrue();
        foreach (string renamed in new[] { "survivor-002", "survivor-2", "ally" })
        {
            byte[] edited = Encoding.UTF8.GetBytes(s: text.Replace(oldValue: "\"survivor-02\"",
                    newValue: "\"" + renamed + "\"", comparisonType: StringComparison.Ordinal));
            CampCoherenceTests.Rejects(session: SurvivorsMeleeTests.Start(), data: edited, label: renamed)
                    .ShouldBe(expected: "RUN_SNAPSHOT_CAMP_RECRUIT_ORDINAL", customMessage: renamed);
        }

        FoundationSession restored = SurvivorsMeleeTests.Start();
        restored.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.ReadRunPublic().ShouldNotBeNull();
    }

    /// <summary>
    /// 1A-IN-02 (AC-42; spec "a new run starts at dawn on day 1"): DT-01 initialDay is pinned to 1 like initialPhase
    /// dawn, so a configured later start day rejects instead of being silently ignored.
    /// </summary>
    [Fact]
    public void OpeningDay_OtherThanOne_RejectsTheDefinitions()
    {
        CampDefinitionsTests.RejectChange(path: "content/config/run.json", original: "\"initialDay\": 1",
                changed: "\"initialDay\": 2", field: "initialDay");
        FoundationSession session = SurvivorsInventoryTests.Start();
        session.Step(elapsedMilliseconds: 0);
        CampSeamTests.Root(session: session).Camp.Clock.Day.ShouldBe(
                expected: session.Definitions.Camp.Opening.InitialDay);
    }

    /// <summary>
    /// 1B-IN-02 (O-04, AC-46, D-26): restore bounds every activity's stage to the stages the host writes for its kind
    /// (Crafting 3; Hunting, Hauling and Sawing 2; Gathering, RestockingFood, CollectingEquipment, the three work
    /// kinds, Sheltering, Foraging and Defending 1; every other kind 0), so a restored stage never changes duty
    /// behavior; the host's own stages still restore.
    /// </summary>
    [Fact]
    public void ActivityStage_BeyondTheKindsStages_RejectsAtomically()
    {
        FoundationSession source = CampSafetyTests.Camp();
        source.Step(elapsedMilliseconds: 1000);
        byte[] captured = source.CaptureRunSnapshot();
        (CampActivityKind Kind, int Stage, string? Problem)[] cases =
        [
            (CampActivityKind.RestockingFood, 2, "PEOPLE_STAGE"),
            (CampActivityKind.CollectingEquipment, 2, "PEOPLE_STAGE"),
            (CampActivityKind.Gathering, 5, "PEOPLE_STAGE"),
            (CampActivityKind.Idle, 1, "PEOPLE_STAGE"),
            (CampActivityKind.Hunting, 3, "PEOPLE_HAUL_STAGE"),
            (CampActivityKind.Hauling, 3, "PEOPLE_HAUL_STAGE"),
            (CampActivityKind.Sheltering, 2, "PEOPLE_STAGE"),
            (CampActivityKind.Mustering, 1, "PEOPLE_STAGE"),
            (CampActivityKind.Defending, 2, "PEOPLE_STAGE"),
            (CampActivityKind.Sawing, 3, "PEOPLE_STAGE"),
            (CampActivityKind.Crafting, 4, "PEOPLE_STAGE"),
            (CampActivityKind.Foraging, 2, "PEOPLE_STAGE"),
            (CampActivityKind.Idle, 0, null),
            (CampActivityKind.RestockingFood, 1, null),
            (CampActivityKind.Hunting, 2, null),
            (CampActivityKind.Hauling, 2, null),
            (CampActivityKind.Sawing, 2, null),
            (CampActivityKind.Crafting, 3, null),
            (CampActivityKind.Defending, 1, null),
            (CampActivityKind.Foraging, 1, null),
        ];
        foreach ((CampActivityKind kind, int stage, string? problem) in cases)
        {
            JsonObject root = JsonNode.Parse(utf8Json: captured).ShouldNotBeNull().AsObject();
            JsonNode row = CampSafetyTests.Activities(root: root).First().ShouldNotBeNull();
            (row["Kind"], row["Stage"], row["TargetId"], row["Cargo"]) = ((int)kind, stage, null, new JsonArray());
            byte[] edited = Encoding.UTF8.GetBytes(s: root.ToJsonString());
            FoundationSession target = CampSafetyTests.Camp();
            if (problem is null)
            {
                target.TryRestoreRunSnapshot(data: edited, error: out string? error).ShouldBeTrue(
                        customMessage: kind + " " + error);
            }
            else
            {
                CampCoherenceTests.Rejects(session: target, data: edited, label: kind + " " + stage).ShouldBe(
                        expected: "RUN_SNAPSHOT_CAMP_" + problem, customMessage: kind + " " + stage);
            }
        }
    }

    /// <summary>
    /// 1B-IN-01 (AC-43, AC-46): on an authored map restore cross-checks each structure record against its Defense
    /// row, so a paid order the tick could never advance (a Construction on a site with no frame, an Upgrade or
    /// Repair on a structure that is not a completed living one) and a completed tier drawn by a frame row reject as
    /// STRUCTURE_STATE; the captured camp still restores.
    /// </summary>
    [Fact]
    public void StructureRecords_WithoutTheirBody_RejectAtomically()
    {
        FoundationSession source = CampSafetyTests.Camp();
        source.Step(elapsedMilliseconds: 1000);
        byte[] captured = source.CaptureRunSnapshot();
        Action<JsonObject>[] edits =
        [
            root => Structure(root: root, id: "right.wall.1")["Order"] = JsonNode.Parse(json: CampOrderTests
                    .OrderJson(kind: SiteOrderKind.Construction, tier: 1, paid: 20, total: 20, done: 0)),
            root =>
            {
                JsonObject wall = Structure(root: root, id: "right.wall.1");
                (wall["CompletedTier"], wall["LastCompletedTier"]) = (1, 1);
                wall["Order"] = JsonNode.Parse(json: CampOrderTests.OrderJson(
                        kind: SiteOrderKind.Repair, tier: 1, paid: 5, total: null, done: 0));
            },
            root =>
            {
                JsonObject wall = Structure(root: root, id: "right.wall.1");
                (wall["CompletedTier"], wall["LastCompletedTier"]) = (1, 1);
                CampOrderTests.Body(root: root, id: "right.wall.1", x: wall["X"].ShouldNotBeNull().GetValue<long>(),
                        completed: false, wall: true, health: 62.5m, maximum: 250);
            },
        ];
        foreach (Action<JsonObject> edit in edits)
        {
            JsonObject root = JsonNode.Parse(utf8Json: captured).ShouldNotBeNull().AsObject();
            edit(obj: root);
            CampCoherenceTests.Rejects(session: CampSafetyTests.Camp(), data: Encoding.UTF8.GetBytes(
                    s: root.ToJsonString())).ShouldBe(expected: "RUN_SNAPSHOT_CAMP_STRUCTURE_STATE");
        }

        CampSafetyTests.Camp().TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(
                customMessage: error);
    }

    /// <summary>
    /// 1B-IN-04 (C-07): animals live on the same world x axis as every other DT-09 row, so in an authored camp whose
    /// origin is not 0 (the shifted test worlds) each admitted animal stands inside its DT-09 zone in world x, and its
    /// arrow box is centred on that same x.
    /// </summary>
    [Fact]
    public void Wildlife_ShiftedOrigin_StaysInsideItsDt09Zone()
    {
        FoundationSession session = CampOrderTests.Authored(contactX: 100_000);
        RunPublication before = CampSeamTests.Root(session: session);
        before.World.Origin.X.ShouldNotBe(expected: 0);
        session.Step(elapsedMilliseconds: 0);
        RunPublication root = CampSeamTests.Root(session: session);
        ImmutableArray<CampAnimal> animals = root.Camp.Resources.Animals;
        animals.ShouldNotBeEmpty();
        foreach (CampAnimal animal in animals)
        {
            WildlifeZone zone = root.Definitions.Camp.Sites.WildlifeZones.Single(predicate: row =>
                    StringComparer.Ordinal.Equals(x: row.Id, y: animal.Zone));
            Math.Abs(value: animal.X - zone.CenterSubunits).ShouldBeLessThanOrEqualTo(
                    expected: (decimal)zone.WidthSubunits / 2, customMessage: animal.Id);
            (decimal left, _, decimal right, _) = CampWildlifeResources.Box(world: root.World, animal: animal);
            ((left + right) / 2).ShouldBe(expected: animal.X, customMessage: animal.Id);
        }
    }

    /// <summary>
    /// 1C2-IN-01 (D-14, AU-25): a guest's camp command and a newer non-camp action (the Stash tab's page request)
    /// answered in the same frame both reach the guest; the single run-action slot keeps the newer one, and the camp
    /// slot keeps the camp command's own result, so the camp window still resolves its request in flight.
    /// </summary>
    [Fact]
    public void GuestCampResult_NewerActionSameFrame_StaysResolvable()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        room.Exchange(sender: 2, guest: guest);
        (long sale, string pending) = guest.SubmitRunAction(kind: "camp-sell", request: JsonSerializer
                .SerializeToElement(value: new { Food = "IT-08", Quantity = 1, UnitPrice = 999 })).ShouldNotBeNull();
        pending.ShouldBe(expected: "Pending");
        (long page, _) = guest.SubmitRunAction(kind: "nearby-page", request: JsonSerializer.SerializeToElement(
                value: new { Page = 1 })).ShouldNotBeNull();
        page.ShouldBeGreaterThan(expected: sale);
        room.Exchange(sender: 2, guest: guest);
        guest.RunActionFeedback.ShouldNotBeNull().sequence.ShouldBe(expected: page);
        (long sequence, string kind, string status, bool replayed) camp = guest.CampActionFeedback.ShouldNotBeNull();
        (camp.sequence, camp.kind, camp.replayed).ShouldBe(expected: (sale, "camp-sell", false));
        StringComparer.Ordinal.Equals(x: camp.status, y: "Pending").ShouldBeFalse(customMessage: "answered");
        var model = new Model();
        _ = model.Requests.Track(tab: CampWindowTab.Food, terms: new CampWindowTerms(kind: "camp-sell",
                request: default, subject: "IT-08", quantity: 1, price: 999), receipt: (sale, pending), watermark: 0,
                now: 0);
        model.Requests.Resolve(feedback: (camp.sequence, camp.status, camp.replayed), now: 0).ShouldNotBeNull().Status
                .ShouldBe(expected: camp.status);
    }

    /// <summary>
    /// D-30 (2026-12-02; lane C2 question 3): E at the main building before this epoch's first camp scope arrives
    /// opens the camp window in its opening state, never the Phase 6 nearby workspace; the public world's own People
    /// row decides while the scope is absent, and away from the main building E still delegates.
    /// </summary>
    [Fact]
    public void CampWindow_ScopeNotYetArrived_OpensInOpeningState()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, read: SurvivorsLoadTests.Resource);
        solo.Update(elapsedMilliseconds: 0);
        CampSaleTests.Near(session: SurvivorsPublicationTests.Session(coordinator: solo));
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        (string owner, long epoch, long _) = solo.LocalRunControl.ShouldNotBeNull();
        FoundationRunReadback readback = solo.ReadRunRender().ShouldNotBeNull();
        var early = new FoundationRunReadback(roster: readback.Roster, world: readback.World,
                views: readback.Views.Remove(key: Model.CampScope), feedback: null);
        Model.WorldAtMainBuilding(readback: early, survivor: owner).ShouldBeTrue();
        var model = new Model();
        model.Observe(signal: Model.Read(readback: early, epoch: epoch), epoch: epoch, connected: true)
                .ShouldBe(expected: CampWindowClosing.None);
        model.Current.ShouldBeNull();
        model.Decide(command: InputWorkspaceCommand.Interact, workspaceOpen: false,
                worldAtMainBuilding: Model.WorldAtMainBuilding(readback: early, survivor: owner)).ShouldBe(
                        expected: CampWindowRoute.Open);
        model.Show(epoch: epoch);
        (model.Open, model.Pending).ShouldBe(expected: (true, true));
        model.Observe(signal: Model.Read(readback: readback, epoch: epoch), epoch: epoch, connected: true)
                .ShouldBe(expected: CampWindowClosing.None);
        (model.Open, model.Pending).ShouldBe(expected: (true, false));
        new Model().Decide(command: InputWorkspaceCommand.Interact, workspaceOpen: false,
                worldAtMainBuilding: false).ShouldBe(expected: CampWindowRoute.Delegate);
    }

    /// <summary>
    /// D-30 (round 2, lane R1 question 1; orchestrator ruling): the opening-state path needs a live session. While the
    /// peer is disconnected, E at the main building delegates and never opens the window from the last cached
    /// public row; once the connection is back, the same row opens it.
    /// </summary>
    [Fact]
    public void CampWindow_PeerDisconnected_KeepsTheWindowClosed()
    {
        var model = new Model();
        model.Observe(signal: null, epoch: 1, connected: false).ShouldBe(expected: CampWindowClosing.None);
        model.Decide(command: InputWorkspaceCommand.Interact, workspaceOpen: false,
                worldAtMainBuilding: true).ShouldBe(expected: CampWindowRoute.Delegate);
        model.Open.ShouldBeFalse();
        model.Observe(signal: null, epoch: 1, connected: true).ShouldBe(expected: CampWindowClosing.None);
        model.Decide(command: InputWorkspaceCommand.Interact, workspaceOpen: false,
                worldAtMainBuilding: true).ShouldBe(expected: CampWindowRoute.Open);
    }

    private const string Clearing = "left.clearing.1";

    /// <summary>Finds one structure record of a parsed snapshot.</summary>
    private static JsonObject Structure(JsonObject root, string id)
    {
        return CampSeamTests.Rows(root: root, section: "Sites", name: "Structures").Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(),
                        y: id)).ShouldNotBeNull().AsObject();
    }

    /// <summary>Builds a public world: the main building at 0, left.wall.1 at -25 u and one working survivor.</summary>
    private static JsonElement Worked(string activity, string target, decimal x)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Elapsed = 5000L,
            OriginX = 0L,
            Ground = 0L,
            Actors = new[] { new { Id = "survivor-02", X = x, Y = 0m } },
            Sites = new object[]
            {
                WorkedSite(id: "main", kind: "Main", side: "Center", x: 0, order: "Upgrade", orderTier: 2, total: 30),
                WorkedSite(id: "left.wall.1", kind: "Wall", side: "Left", x: -25_000, order: "Repair",
                        orderTier: 1, total: null),
            },
            People = new[]
            {
                new
                {
                    Id = "survivor-02", Ordinal = 2, Role = "worker", Activity = activity, TargetId = target,
                    Reason = (string?)null, AtMainBuilding = false, ControllerSlot = (int?)null,
                },
            },
        });
    }

    private static object WorkedSite(string id, string kind, string side, long x, string order, int orderTier,
            double? total)
    {
        return new
        {
            Id = id,
            Kind = kind,
            Side = side,
            X = x,
            Tier = 1,
            State = "Completed",
            Health = 100d,
            Maximum = 250d,
            Order = order,
            OrderTier = orderTier,
            WorkDone = total is null ? (double?)null : 1d,
            WorkTotal = total,
            Workers = 1,
            Waiting = (string?)null,
        };
    }

    /// <summary>Appends valid Payment events at the capture instant until the camp journal holds the count.</summary>
    private static byte[] Filled(byte[] data, int count)
    {
        JsonObject root = JsonNode.Parse(utf8Json: data).ShouldNotBeNull().AsObject();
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
        return Encoding.UTF8.GetBytes(s: root.ToJsonString());
    }

    /// <summary>Starts an ordinary solo coordinator with its camp scope requested and reads it back.</summary>
    private static (FoundationRunReadback readback, long epoch, string owner) Solo()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, read: SurvivorsLoadTests.Resource);
        solo.Update(elapsedMilliseconds: 0);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        (string survivor, long generation, long _) = solo.LocalRunControl.ShouldNotBeNull();
        return (solo.ReadRunRender().ShouldNotBeNull(), generation, survivor);
    }

    /// <summary>Opens a site panel model on the clearing while its row is in reach.</summary>
    private static Model Opened(long epoch)
    {
        var model = new Model();
        _ = model.Observe(signal: new CampWindowSignal(epoch: epoch, atMainBuilding: false), epoch: epoch,
                connected: true);
        model.SiteState.ObserveSites(sites: [Clearing], cleared: false, epoch: epoch, connected: true).ShouldBe(
                expected: CampWindowClosing.None);
        model.SiteState.ShowSite(epoch: epoch).ShouldBeTrue();
        model.Site.ShouldBe(expected: Clearing);
        return model;
    }

    /// <summary>Feeds the model the readback's in-reach list with its open site and the cleared flag.</summary>
    private static CampWindowClosing Observe(Model model, FoundationRunReadback readback, long epoch, string owner)
    {
        bool cleared = model.Site is { } open && Sites.Cleared(world: readback.World, site: open);
        return model.SiteState.ObserveSites(sites: Sites.InReach(readback: readback, epoch: epoch, survivor: owner,
                open: model.Site), cleared: cleared, epoch: epoch, connected: true);
    }

    /// <summary>
    /// Builds a readback whose public world holds the actor 18 u from the ordered clearing and whose camp scope has
    /// no row for it, at the given scope revision beside the world (roster) revision of the baseline.
    /// </summary>
    private static FoundationRunReadback Seeded(FoundationRunReadback baseline, long epoch, string owner,
            string state, long scopeRevision)
    {
        bool done = state is "Completed";
        JsonElement world = JsonSerializer.SerializeToElement(value: new
        {
            Ground = 0L,
            Actors = new object[] { new { Id = owner, X = -22_000m, Y = 0m } },
            Sites = new object[]
            {
                new
                {
                    Id = Clearing, Kind = "Clearing", Side = "Left", X = -40_000L, Tier = 0, State = state,
                    Health = (double?)null, Maximum = (double?)null, Order = done ? null : "Clearing",
                    OrderTier = (int?)null, WorkDone = done ? (double?)null : 29.9, WorkTotal = done ? (double?)null
                            : 30d, Workers = done ? 0 : 1, Waiting = (string?)null,
                },
            },
            Guards = Array.Empty<object>(),
            CampEvents = Array.Empty<object>(),
        });
        JsonElement header = JsonSerializer.SerializeToElement(value: new
        {
            AtMainBuilding = false,
            StashMoney = 0,
            Foods = Array.Empty<object>(),
            Tools = (object?)null,
            Population = 1,
            PopulationCap = 6,
        });
        var camp = new FoundationRunView(revision: scopeRevision, epoch: epoch, token: 0, header: header,
                rows: []);
        return new FoundationRunReadback(roster: baseline.Roster, world: world,
                views: baseline.Views.SetItem(key: Model.CampScope, value: camp), feedback: null);
    }
}

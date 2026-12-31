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
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using ViewScope = (string scope, long generation, long token, System.Text.Json.JsonElement header,
        System.Collections.Immutable.ImmutableArray<System.Text.Json.JsonElement> rows);

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the camp wire contract: commands, public camp world, private camp scope and protocol 11.</summary>
[Trait("Tier", "1")]
public sealed class CampWireTests
{
    /// <summary>A guest camp command crosses the wire and returns the Core status as action feedback.</summary>
    [Fact]
    public void CampCommand_GuestBuild_ReturnsCoreStatusFeedback()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        RunPublication before = CampSeamTests.Root(session: host);
        (long sequence, string status) = guest.SubmitRunAction(kind: "camp-build", request: Empty())
                .ShouldNotBeNull();
        status.ShouldBe(expected: "Pending");
        room.Exchange(sender: 2, guest: guest);
        guest.RunActionFeedback.ShouldBe(expected: (sequence, "camp-build", "InvalidAction", false));
        RunPublication after = CampSeamTests.Root(session: host);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        after.Camp.ShouldBeSameAs(expected: before.Camp);
        after.Inventory.ShouldBeSameAs(expected: before.Inventory);
    }

    /// <summary>The last eight receipts stay readable in their order, so results of one frame hide none.</summary>
    [Fact]
    public void RecentReceipts_ManyCommands_KeepTheLastEight()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false);
        long[] sent = [.. Enumerable.Range(start: 0, count: 10).Select(selector: _ =>
                solo.SubmitRunAction(kind: "camp-clear", request: Empty()).ShouldNotBeNull().sequence)];
        solo.Requests.RecentReceipts.Select(selector: receipt => receipt.sequence)
                .ShouldBe(expected: sent.TakeLast(count: 8));
        solo.Requests.RecentReceipts[^1].ShouldBe(expected: solo.RunActionFeedback.ShouldNotBeNull());
        solo.Requests.RunActionFeedback = null;
        solo.Requests.RecentReceipts.ShouldBeEmpty();
    }

    /// <summary>A host-local camp command records one receipt that a repeated key replays.</summary>
    [Fact]
    public void CampCommand_HostLocalClear_ReplaysItsReceipt()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: solo);
        long revision = session.Snapshot.Revision;
        (long sequence, string status) = solo.SubmitRunAction(kind: "camp-clear", request: Empty()).ShouldNotBeNull();
        status.ShouldBe(expected: "InvalidAction");
        solo.RunActionFeedback.ShouldBe(expected: (sequence, "camp-clear", "InvalidAction", false));
        (string survivor, long generation, long _) = solo.ReadBoundRunControl(sender: 0).ShouldNotBeNull();
        (string again, bool replayed, long after) = solo.DispatchBoundRunAction(sender: 0,
                key: (survivor, generation, sequence), kind: "camp-clear", request: Empty());
        (again, replayed).ShouldBe(expected: ("InvalidAction", true));
        after.ShouldBe(expected: revision);
        session.Snapshot.Revision.ShouldBe(expected: revision);
    }

    /// <summary>Wrong epochs, unknown bindings and dead controllers lose camp access before any handler runs.</summary>
    [Fact]
    public void CampCommand_StaleOrDeadControl_ReturnsAccessLost()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        long revision = session.Snapshot.Revision;
        Camp(session: session, binding: "local", epoch: 2, sequence: 1).ShouldBe(expected: "AccessLost");
        Camp(session: session, binding: "stranger", epoch: 1, sequence: 1).ShouldBe(expected: "AccessLost");
        session.Snapshot.Revision.ShouldBe(expected: revision);
        SurvivorsMeleeTests.Enemy(session: session, id: "camp-killer", x: -7000);
        session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 5, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "camp-killer", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
        long dead = session.Snapshot.Revision;
        Camp(session: session, binding: "local", epoch: 1, sequence: 2).ShouldBe(expected: "AccessLost");
        session.Snapshot.Revision.ShouldBe(expected: dead);
    }

    /// <summary>Every camp kind decodes as an action, an unknown kind rejects, as the version before does.</summary>
    [Fact]
    public void CampEnvelope_EachCampKind_DecodesAndUnknownKindRejects()
    {
        foreach (string kind in RunCamp.ActionKinds)
        {
            FoundationProtocol.Decode(bytes: FoundationProtocol.Encode(envelope: Action(kind: kind))).Game
                    .ShouldNotBeNull().Action.ShouldBe(expected: kind);
        }

        Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.Decode(
                bytes: FoundationProtocol.Encode(envelope: Action(kind: "camp-bogus"))));
        FoundationSession session = SurvivorsMeleeTests.Start();
        Camp(session: session, binding: "local", epoch: 1, sequence: 1, kind: "camp-bogus")
                .ShouldBe(expected: "InvalidAction");
        string hello = Encoding.UTF8.GetString(bytes: FoundationProtocol.Encode(envelope: new FoundationEnvelope(
                kind: "hello", playerId: "peer", label: "Guest")));
        hello.ShouldStartWith(expected: "{\"ProtocolVersion\":11,");
        byte[] old = Encoding.UTF8.GetBytes(s: hello.Replace(oldValue: "\"ProtocolVersion\":11",
                newValue: "\"ProtocolVersion\":" + (FoundationProtocol.Version - 1),
                comparisonType: StringComparison.Ordinal));
        Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.Decode(bytes: old)).Message
                .ShouldBe(expected: "WIRE_INCOMPATIBLE");
    }

    /// <summary>
    /// A fresh session projects six people with ordinals, the opening clock and no camp rows but the Works row of the
    /// main building.
    /// </summary>
    [Fact]
    public void CampPeople_FreshSession_ProjectsOrdinalsAndRoles()
    {
        RunPublication root = CampSeamTests.Root(session: SurvivorsMeleeTests.Start());
        ImmutableArray<JsonElement> people = CampProjections.CampPeople(root: root);
        people.Select(selector: row => (Text(row: row, name: "Id"), row.GetProperty(propertyName: "Ordinal")
                .GetInt64())).ShouldBe(expected: [.. Enumerable.Range(start: 1, count: 6).Select(selector: ordinal =>
                        (FormattableString.Invariant(formattable: $"survivor-{ordinal:D2}"), (long)ordinal))]);
        foreach (JsonElement row in people)
        {
            Text(row: row, name: "Role").ShouldBe(expected: root.Definitions.InitialRole);
            Text(row: row, name: "Activity").ShouldBe(expected: "Idle");
            row.GetProperty(propertyName: "TargetId").ValueKind.ShouldBe(expected: JsonValueKind.Null);
            row.GetProperty(propertyName: "Reason").ValueKind.ShouldBe(expected: JsonValueKind.Null);
            row.GetProperty(propertyName: "AtMainBuilding").GetBoolean().ShouldBeFalse();
            JsonElement slot = row.GetProperty(propertyName: "ControllerSlot");
            (slot.ValueKind == JsonValueKind.Null ? (int?)null : slot.GetInt32()).ShouldBe(expected:
                    Text(row: row, name: "Id") is SurvivorsMeleeTests.Owner ? 1 : null);
        }

        CampProjections.CampClock(root: root).GetRawText().ShouldBe(
                expected: "{\"Day\":1,\"Night\":false,\"PhaseStartedAt\":0,\"PhaseEndsAt\":null,\"Stage\":0}");
        foreach ((string name, ImmutableArray<JsonElement> rows) in CampCollections(root: root))
        {
            rows.Length.ShouldBe(expected: name switch { "People" => 6, "Works" => 1, _ => 0 }, customMessage: name);
        }

        JsonElement main = CampWorksRows.Public(root: root).Single();
        Text(row: main, name: "Id").ShouldBe(expected: RunCampSites.MainId);
        main.GetProperty(propertyName: "Inside").GetInt32().ShouldBe(expected: 0);
        main.GetProperty(propertyName: "Places").GetInt32().ShouldBe(expected: 6);
        main.GetProperty(propertyName: "Alarm").GetBoolean().ShouldBeFalse();
    }

    /// <summary>Only canonical survivor IDs derive an ordinal; every other form rejects.</summary>
    [Fact]
    public void SurvivorOrdinal_CanonicalIds_ParseAndOthersReject()
    {
        CampProjections.SurvivorOrdinal(survivorId: "survivor-01").ShouldBe(expected: 1);
        CampProjections.SurvivorOrdinal(survivorId: "survivor-08").ShouldBe(expected: 8);
        CampProjections.SurvivorOrdinal(survivorId: "survivor-99").ShouldBe(expected: 99);
        CampProjections.SurvivorOrdinal(survivorId: "survivor-100").ShouldBe(expected: 100);
        foreach (string id in new[] { "survivor-1", "survivor-001", "survivor-00", "Survivor-01", "survivor-x1",
            "survivor-٠١", "survivor-" + new string(c: '9', count: 20), "survivor-", "survivor-+1" })
        {
            Should.Throw<InvalidDataException>(actual: () => CampProjections.SurvivorOrdinal(survivorId: id))
                    .Message.ShouldBe(expected: "RUN_CAMP_ORDINAL", customMessage: id);
        }
    }

    /// <summary>A seeded camp serializes every section row with enum names in its documented order.</summary>
    [Fact]
    public void CampCollections_SeededCamp_SerializeEveryRow()
    {
        RunPublication root = CampSeamTests.Root(session: SeededCamp());
        ImmutableArray<JsonElement> sites = CampProjections.CampSites(root: root);
        sites.Select(selector: row => (Text(row: row, name: "Id"), Text(row: row, name: "Kind"),
                Text(row: row, name: "State"))).ShouldBe(expected:
        [
            ("left.clearing.1", "Clearing", "Completed"), ("left.tower.1", "Tower", "Destroyed"),
            ("left.wall.1", "Wall", "Frame"), ("right.clearing.1", "Clearing", "Unbuilt"),
            ("right.tower.1", "Tower", "Completed"), ("right.wall.1", "Wall", "Unbuilt"),
        ]);
        sites[2].GetRawText().ShouldBe(expected: "{\"Id\":\"left.wall.1\",\"Kind\":\"Wall\",\"Side\":\"Left\","
                + "\"X\":-15000,\"Tier\":0,\"State\":\"Frame\",\"Health\":40,\"Maximum\":null,"
                + "\"Order\":\"Construction\",\"OrderTier\":1,\"WorkDone\":4.5,\"WorkTotal\":30,\"Workers\":2,"
                + "\"Waiting\":null}");
        Text(row: sites[3], name: "Order").ShouldBe(expected: "Clearing");
        Text(row: sites[3], name: "Side").ShouldBe(expected: "Right");
        string.Join(separator: "|", values: CampProjections.CampPortals(root: root).Select(selector: row =>
                row.GetRawText())).ShouldBe(expected: "{\"Id\":\"left.portal.1\",\"X\":-40000,\"Health\":2500,"
                        + "\"Maximum\":2500,\"DestroyedAt\":null}|{\"Id\":\"right.portal.1\",\"X\":40000,"
                        + "\"Health\":0,\"Maximum\":2500,\"DestroyedAt\":500}");
        CampaignProjections.Explored(root: root).ShouldHaveSingleItem().GetRawText().ShouldBe(
                expected: "{\"Id\":\"explored\",\"Spans\":[-40000,40000]}");
        ImmutableArray<JsonElement> plants = CampProjections.CampPlants(root: root);
        plants.Length.ShouldBe(expected: 6);
        plants[0].GetRawText().ShouldBe(
                expected: "{\"Id\":\"left.berry.1\",\"Food\":\"IT-08\",\"X\":-10000,\"Stock\":3}");
        CampProjections.CampWildlife(root: root).Single().GetRawText().ShouldBe(expected: "{\"Id\":"
                + "\"left.wildlife.1.d1.deer.1\",\"Species\":\"deer\",\"X\":-45000.5,\"Facing\":-1}");
        CampProjections.CampGuards(root: root).Single().GetRawText().ShouldBe(expected: "{\"Id\":"
                + "\"left.tower.1.guard-0\",\"StructureId\":\"left.tower.1\",\"TargetId\":null}");
        string.Join(separator: "|", values: CampProjections.CampEvents(root: root).Select(selector: row =>
                row.GetRawText())).ShouldBe(expected: "{\"Id\":1,\"Kind\":\"Dawn\",\"At\":100,"
                        + "\"Subject\":\"dawn-001\"}|"
                        + "{\"Id\":2,\"Kind\":\"Payment\",\"At\":500,\"Subject\":\"survivor-01\"}");
        CampProjections.CampPeople(root: root).Length.ShouldBe(expected: 6);
    }

    /// <summary>
    /// Stash money, the direct stock of the four foods and the free tools of each job with a tool appear only while
    /// the actor reaches the stash.
    /// </summary>
    [Fact]
    public void CampView_StashReach_GatesStashValues()
    {
        FoundationSession away = SurvivorsMeleeTests.Start();
        JsonElement far = View(session: away).header;
        far.GetProperty(propertyName: "AtMainBuilding").GetBoolean().ShouldBeFalse();
        foreach (string name in new[] { "StashMoney", "Foods", "Tools" })
        {
            far.GetProperty(propertyName: name).ValueKind.ShouldBe(expected: JsonValueKind.Null, customMessage: name);
        }

        Counts(header: far).ShouldBe(expected: RunCampPeople.Capacity(root: CampSeamTests.Root(session: away)));

        FoundationSession near = SurvivorsMeleeTests.Start(world: NearStash());
        JsonElement header = View(session: near).header;
        header.GetProperty(propertyName: "AtMainBuilding").GetBoolean().ShouldBeTrue();
        header.GetProperty(propertyName: "StashMoney").GetInt64().ShouldBe(expected: 2000);
        header.GetProperty(propertyName: "StashMoney").GetInt64().ShouldBe(expected: Direct(session: near,
                definitionId: near.Definitions.Camp.Jobs.MoneyItemId));
        Counts(header: header).ShouldBe(expected: RunCampPeople.Capacity(
                root: CampSeamTests.Root(session: near)));
        Foods(header: header).ShouldBe(expected:
        [
            ("IT-08", Direct(session: near, definitionId: "IT-08")),
            ("IT-09", Direct(session: near, definitionId: "IT-09")),
            ("IT-10", Direct(session: near, definitionId: "IT-10")),
            ("IT-28", Direct(session: near, definitionId: "IT-28")),
        ]);
        (string role, long stock)[] tools = Tools(header: header);
        tools.Select(selector: row => row.role).ShouldBe(
                expected: ["hunter", "melee-warrior", "warrior-archer", "worker", "lumberjack"]);
        tools.ShouldContain(expected: ("worker", Direct(session: near, definitionId: "IT-25")));
        tools.ShouldContain(expected: ("lumberjack", Direct(session: near, definitionId: "IT-26")));
        tools.ShouldAllBe(elementPredicate: row => row.stock > 0);
        Foods(header: header)[0].stock.ShouldBe(expected: 20);
        InventoryItem bag = near.Inventory.Items.First(predicate: item => item.DefinitionId is "IT-23"
                && item.Location is StashCell);
        ItemDefinition rule = near.Definitions.Items["IT-08"];
        long id = near.Inventory.NextItemId;
        near.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Add(
                item: new InventoryItem(id: id, definitionId: rule.Id, quantity: 3, condition: null,
                        location: RunItemTransfer.Container(definition: rule, containerId: bag.Id, x: 0, y: 0),
                        storageGrid: null)), nextItemId: id + 1)).ShouldBeTrue();
        near.Inventory.Find(itemId: id).ShouldNotBeNull();
        Foods(header: View(session: near).header)[0].ShouldBe(expected: ("IT-08", 20L));
    }

    /// <summary>Camp rows mirror Core eligibility without OutOfReach rows and carry no display text.</summary>
    [Fact]
    public void CampView_EligibilityRows_MirrorCoreWithoutOutOfReach()
    {
        FoundationSession session = SurvivorsMeleeTests.Start(world: NearStash());
        RunPublication root = CampSeamTests.Root(session: session);
        RunSurvivor owner = SurvivorsMeleeTests.Survivor(session: session);
        ViewScope view = CampProjections.CampView(root: root, actor: owner, generation: 1);
        (view.scope, view.generation, view.token).ShouldBe(expected: ("camp", 1L, 0L));
        view.rows.Select(selector: Eligibility).ShouldBe(expected: [.. RunCampActions.Eligibilities(root: root,
                actor: owner).Where(predicate: row => row.Status != CampActionStatus.OutOfReach).Select(
                        selector: row => (row.Kind, row.TargetId, row.Price, row.Status.ToString()))]);
        view.rows.Select(selector: Eligibility).Select(selector: row => (row.kind, row.target)).Distinct().Count()
                .ShouldBe(expected: view.rows.Length);
        NoWhitespace(value: view.header);
        foreach (JsonElement row in view.rows)
        {
            NoWhitespace(value: row);
        }

        RunPublication seeded = CampSeamTests.Root(session: SeededCamp());
        NoWhitespace(value: CampProjections.CampClock(root: seeded));
        foreach (JsonElement row in CampCollections(root: seeded).SelectMany(selector: pair => pair.rows))
        {
            NoWhitespace(value: row);
        }
    }

    /// <summary>
    /// Each wire vocabulary equals the Core enum names in declaration order. The words of the camp buildings, the alarm
    /// and the tool jobs stand near the end of their lists, and the words of the assault come after them.
    /// </summary>
    [Fact]
    public void CampProtocol_Vocabularies_MatchCoreEnums()
    {
        Same(actual: FoundationCampProtocol.SiteKinds, expected: Enum.GetNames<SiteKind>());
        Same(actual: FoundationCampProtocol.Sides, expected: Enum.GetNames<SiteSide>());
        Same(actual: FoundationCampProtocol.SiteStates, expected: Enum.GetNames<SiteState>());
        Same(actual: FoundationCampProtocol.OrderKinds, expected: Enum.GetNames<SiteOrderKind>());
        Same(actual: FoundationCampProtocol.WaitingReasons, expected: Enum.GetNames<SiteWaiting>());
        Same(actual: FoundationCampProtocol.Activities, expected: Enum.GetNames<CampActivityKind>());
        Same(actual: FoundationCampProtocol.Interruptions, expected: Enum.GetNames<CampInterruption>());
        Same(actual: FoundationCampProtocol.EventKinds, expected: Enum.GetNames<CampEventKind>());
        Same(actual: FoundationCampProtocol.Statuses, expected: Enum.GetNames<CampActionStatus>());
        Same(actual: FoundationCampProtocol.ActionKinds, expected: [.. RunCamp.ActionKinds]);
        Same(actual: FoundationCampProtocol.SiteKinds, expected:
                ["Main", "Wall", "Tower", "Clearing", "Barracks", "Sawmill", "Workshop"]);
        Same(actual: [.. FoundationCampProtocol.Activities.TakeLast(count: 7)], expected:
                ["Sheltering", "Mustering", "Sawing", "Crafting", "Foraging", "Assaulting", "AssaultReturning"]);
        Same(actual: [.. FoundationCampProtocol.EventKinds.TakeLast(count: 2)], expected: ["AlarmRung", "AlarmEnded"]);
        Same(actual: [.. FoundationCampProtocol.Statuses.TakeLast(count: 8)], expected:
        [
            "JobFull", "AlarmActive", "QueueFull", "JobChanged",
            "SquadReturning", "SquadOut", "NoTarget", "NotEnoughReady",
        ]);
        Same(actual: [.. FoundationCampProtocol.ActionKinds.TakeLast(count: 5)], expected:
                ["camp-bell", "camp-craft", "camp-uncraft", "camp-assault", "camp-recall"]);
        Same(actual: FoundationCampProtocol.Collections, expected:
        [
            "Explored", "Portals", "Rallies",
            "Sites", "Plants", "Wildlife", "People", "Guards", "CampEvents", "Works",
        ]);
        FoundationCampProtocol.IsCollection(name: "Works").ShouldBeTrue();
        FoundationCampProtocol.IsCollection(name: "CampEvents").ShouldBeTrue();
        FoundationCampProtocol.IsCollection(name: "Actors").ShouldBeFalse();
    }

    /// <summary>Builder output validates, and each malformed camp value rejects.</summary>
    [Fact]
    public void CampProtocol_BuilderOutput_ValidatesAndMutationsReject()
    {
        RunPublication root = CampSeamTests.Root(session: SeededCamp());
        JsonElement clock = CampProjections.CampClock(root: root);
        FoundationCampProtocol.ValidateClock(clock: clock);
        foreach ((string name, ImmutableArray<JsonElement> rows) in CampCollections(root: root))
        {
            foreach (JsonElement row in rows)
            {
                FoundationCampProtocol.ValidateRow(collection: name, row: row);
            }
        }

        ViewScope away = View(session: SurvivorsMeleeTests.Start());
        ViewScope near = View(session: SurvivorsMeleeTests.Start(world: NearStash()));
        FoundationCampProtocol.ValidCampScope(frame: Frame(view: away), body: away.header).ShouldBeTrue();
        FoundationCampProtocol.ValidCampScope(frame: Frame(view: near), body: near.header).ShouldBeTrue();
        RejectRows(root: root);
        Rejects(check: () => Clock(clock: Edit(source: clock, change: node => node["Day"] = 0)));
        Rejects(check: () => Clock(clock: Edit(source: clock, change: node =>
        {
            node["PhaseStartedAt"] = 500;
            node["PhaseEndsAt"] = 100;
        })));
        RejectScopes(away: away, near: near);
    }

    /// <summary>The public world carries the camp clock and collections and survives world-part reassembly.</summary>
    [Fact]
    public void CampWorld_SeededCamp_ReassemblesFromParts()
    {
        FoundationSession session = SeededCamp(extraAnimals: 600);
        RunPublication root = CampSeamTests.Root(session: session);
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        world.GetProperty(propertyName: "Clock").GetRawText().ShouldBe(
                expected: CampProjections.CampClock(root: root).GetRawText());
        foreach ((string name, ImmutableArray<JsonElement> rows) in CampCollections(root: root))
        {
            Raw(rows: world.GetProperty(propertyName: name).EnumerateArray()).ShouldBe(expected: Raw(rows: rows),
                    customMessage: name);
        }

        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        ImmutableArray<byte[]> parts = FoundationPublicWorld.Encode(roster: roster, world: world);
        parts.Length.ShouldBeGreaterThan(expected: 1);
        var assembler = new FoundationPublicWorld();
        (FoundationSnapshot roster, JsonElement world)? complete = null;
        foreach (byte[] part in parts)
        {
            part.Length.ShouldBeLessThanOrEqualTo(expected: FoundationProtocol.MaximumBytes);
            complete = assembler.Offer(envelope: FoundationProtocol.Decode(bytes: part));
        }

        complete.ShouldNotBeNull().world.GetRawText().ShouldBe(expected: world.GetRawText());
    }

    /// <summary>Each malformed camp header, collection, row, enum, ordinal or duplicate rejects the world.</summary>
    [Fact]
    public void CampWorld_MalformedCampData_Rejects()
    {
        FoundationSession session = SeededCamp();
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        Rejects(check: () => FoundationProtocol.ValidateWorld(body: Edit(source: world,
                change: node => _ = node.Remove(propertyName: "Clock"))));
        Rejects(check: () => FoundationProtocol.ValidateWorld(body: Edit(source: world,
                change: node => node["Moats"] = new JsonArray())));
        Rejects(check: () => FoundationProtocol.ValidateWorld(body: Edit(source: world,
                change: node => First(node: node, name: "Sites")["Extra"] = 1)));
        Rejects(check: () => FoundationProtocol.ValidateWorld(body: Edit(source: world,
                change: node => First(node: node, name: "Sites")["Kind"] = "Moat")));
        Rejects(check: () => FoundationProtocol.ValidateWorld(body: Edit(source: world,
                change: node => First(node: node, name: "People")["Ordinal"] = 0)));
        Rejects(check: () => FoundationProtocol.ValidateWorld(body: Edit(source: world,
                change: node => node["Sites"].ShouldNotBeNull().AsArray()[1].ShouldNotBeNull()["Id"] =
                        First(node: node, name: "Sites")["Id"].ShouldNotBeNull().GetValue<string>())));
        FoundationEnvelope part = FoundationProtocol.Decode(bytes: FoundationPublicWorld.Encode(roster: roster,
                world: world)[0]);
        FoundationRunFrame frame = part.Game.ShouldNotBeNull();
        var headless = new FoundationEnvelope(kind: part.Kind, sessionId: part.SessionId, revision: part.Revision,
                snapshot: part.Snapshot, attemptId: part.AttemptId, game: frame with
                {
                    Body = Edit(source: frame.Body.ShouldNotBeNull(),
                            change: node => _ = node.Remove(propertyName: "Clock")),
                });
        Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.Decode(
                bytes: FoundationProtocol.Encode(envelope: headless)));
    }

    /// <summary>The private projection appends one camp scope only on request and only for living control.</summary>
    [Fact]
    public void CampScope_PrivateRequest_AppendsOnlyWhenAsked()
    {
        FoundationSession session = SurvivorsMeleeTests.Start(world: NearStash());
        foreach (bool items in new[] { false, true })
        {
            string[] delivered = Scopes(views: session.ReadRunViews(identity: Identity(session: session),
                    includeItems: items).ShouldNotBeNull().views);
            Scopes(views: Private(session: session, items: items, camp: false)).ShouldBe(expected: delivered);
            ImmutableArray<ViewScope> asked = Private(session: session, items: items, camp: true);
            Scopes(views: asked).ShouldBe(expected: [.. delivered, ScopeText(view: View(session: session))]);
            asked[^1].scope.ShouldBe(expected: "camp");
        }

        SurvivorsMeleeTests.Enemy(session: session, id: "camp-killer", x: -7000);
        session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 5, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "camp-killer", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
        foreach (bool camp in new[] { false, true })
        {
            ImmutableArray<ViewScope> dead = Private(session: session, items: true, camp: camp);
            dead.Select(selector: view => view.scope).ShouldBe(expected: ["status"]);
            dead[0].generation.ShouldBe(expected: 0);
        }
    }

    /// <summary>The camp scope travels as view parts, and forged camp frames fail decoding.</summary>
    [Fact]
    public void CampScope_ViewParts_DecodeAndForgeriesReject()
    {
        ViewScope near = View(session: SurvivorsMeleeTests.Start(world: NearStash()));
        ViewScope away = View(session: SurvivorsMeleeTests.Start());
        foreach (byte[] bytes in CampParts(view: near, template: Frame(view: near)))
        {
            FoundationRunFrame frame = FoundationProtocol.Decode(bytes: bytes).Game.ShouldNotBeNull();
            (frame.Scope, frame.Epoch, frame.Token).ShouldBe(expected: ("camp", 1L, 0L));
        }

        JsonElement row = near.rows[0];
        RejectParts(view: near, template: Frame(view: near) with { Token = 1 });
        RejectParts(view: near with { rows = [Edit(source: row, change: node => node["Status"] = "OutOfReach")] },
                template: Frame(view: near));
        RejectParts(view: near with { rows = [Edit(source: row, change: node => node["Kind"] = "camp-bogus")] },
                template: Frame(view: near));
        RejectParts(view: away, template: Frame(view: away) with
        {
            Body = Edit(source: away.header, change: node => node["StashMoney"] = 5),
        });
        FoundationEnvelope request = Action(kind: "camp-view",
                body: JsonSerializer.SerializeToElement(value: new { Open = true }));
        FoundationProtocol.Decode(bytes: FoundationProtocol.Encode(envelope: request)).Game.ShouldNotBeNull()
                .Action.ShouldBe(expected: "camp-view");
    }

    /// <summary>No public world part of a near-stash camp names stash money, food stock or free tools.</summary>
    [Fact]
    public void CampPrivacy_PublicBytes_CarryNoStashValues()
    {
        FoundationSession session = SurvivorsMeleeTests.Start(world: NearStash());
        View(session: session).header.GetProperty(propertyName: "AtMainBuilding").GetBoolean().ShouldBeTrue();
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        foreach (byte[] part in FoundationPublicWorld.Encode(roster: roster, world: world))
        {
            string text = Encoding.UTF8.GetString(bytes: part);
            text.ShouldNotContain(expected: "StashMoney");
            text.ShouldNotContain(expected: "\"Foods\"");
            text.ShouldNotContain(expected: "\"Tools\"");
            text.ShouldNotContain(expected: "\"Quantity\"");
        }
    }

    /// <summary>The DEBUG structure-attack route reaches its stub only for the local fixture binding.</summary>
    [Fact]
    public void FixtureStructureAttack_LocalFixtureBinding_ReturnsStubStatus()
    {
        FoundationSession fixture = RunCombatFixture.Create(mode: "field", sessionId: "combat", playerId: "host",
                actorId: "actor", definitions: RunDefinitions.Default);
        long revision = fixture.Snapshot.Revision;
        Structure(session: fixture, sequence: 1).ShouldBe(expected: ("Unavailable", false, revision));
        Structure(session: fixture, sequence: 0).ShouldBe(expected: ("StaleRequest", false, revision));
        FoundationSession production = SurvivorsMeleeTests.Start();
        long before = production.Snapshot.Revision;
        Structure(session: production, sequence: 1).ShouldBe(expected: ("AccessLost", false, before));
    }

    /// <summary>The host-local camp scope appears only while requested by the current living controller.</summary>
    [Fact]
    public void CampScope_HostLocalRequest_AppearsOnlyWhileOpen()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: solo);
        string[] delivered = Keys(coordinator: solo);
        delivered.Contains(value: "camp", comparer: StringComparer.Ordinal).ShouldBeFalse();
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        Keys(coordinator: solo).ShouldBe(expected: [.. delivered.Append(element: "camp")
                .Order(comparer: StringComparer.Ordinal)]);
        FoundationRunView open = solo.ReadRunRender().ShouldNotBeNull().Views["camp"];
        ViewScope expected = HostCamp(session: session, binding: solo.BindingId, player: solo.PlayerId);
        (open.Epoch, open.Header.GetRawText()).ShouldBe(expected: (expected.generation, expected.header.GetRawText()));
        Raw(rows: open.Rows).ShouldBe(expected: Raw(rows: expected.rows));
        solo.RequestRunCamp(open: false).ShouldBeTrue();
        Keys(coordinator: solo).ShouldBe(expected: delivered);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        (string survivor, long generation, long _) = solo.LocalRunControl.ShouldNotBeNull();
        Kill(session: session, survivor: survivor);
        Keys(coordinator: solo).Contains(value: "camp", comparer: StringComparer.Ordinal).ShouldBeFalse();
        solo.RequestRunCamp(open: true).ShouldBeFalse();
        solo.Update(elapsedMilliseconds: 1000);
        _ = solo.SubmitRunAction(kind: "respawn", request: JsonSerializer.SerializeToElement(value: new object()))
                .ShouldNotBeNull();
        solo.Update(elapsedMilliseconds: 0);
        solo.LocalRunControl.ShouldNotBeNull().generation.ShouldBeGreaterThan(expected: generation);
        Keys(coordinator: solo).Contains(value: "camp", comparer: StringComparer.Ordinal).ShouldBeFalse();
    }

    /// <summary>
    /// A guest camp scope equals the host projection for that guest and reaches no other participant: with the host and
    /// one guest (D-27) the host's own readback holds no camp view, and before its request the guest received no camp
    /// frame (<see cref="OpenGuestCamp"/>).
    /// </summary>
    [Fact]
    public void CampScope_GuestRequest_ConvergesWithHostProjection()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = OpenGuestCamp(room: room);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        FoundationRunReadback readback = guest.ReadRunRender().ShouldNotBeNull();
        FoundationRunView view = readback.Views["camp"];
        ViewScope expected = HostCamp(session: host, binding: guest.BindingId, player: guest.PlayerId);
        (view.Epoch, view.Token, view.Header.GetRawText()).ShouldBe(
                expected: (expected.generation, 0L, expected.header.GetRawText()));
        Raw(rows: view.Rows).ShouldBe(expected: Raw(rows: expected.rows));
        view.Revision.ShouldBeLessThanOrEqualTo(expected: host.Snapshot.Revision);
        JsonElement world = readback.World.ShouldNotBeNull();
        JsonElement authority = host.ReadRunPublic().ShouldNotBeNull().world;
        foreach (string name in FoundationCampProtocol.Collections)
        {
            Raw(rows: world.GetProperty(propertyName: name).EnumerateArray()).ShouldBe(
                    expected: Raw(rows: authority.GetProperty(propertyName: name).EnumerateArray()),
                    customMessage: name);
        }

        room.Exchange(sender: 2, guest: guest);
        room.Host.ReadRunRender().ShouldNotBeNull().Views.ContainsKey(key: "camp").ShouldBeFalse();
        CampFrames(room: room, peer: 2, from: 0).ShouldNotBeEmpty();
    }

    /// <summary>Closing the guest request revokes the guest's camp scope and stops its publication.</summary>
    [Fact]
    public void CampScope_GuestClose_RevokesStaleScope()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = OpenGuestCamp(room: room);
        int mark = room.History.Count;
        guest.RequestRunCamp(open: false).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest);
        room.History.Skip(count: mark).Where(predicate: row => row.Peer == 2).Select(selector: row =>
                FoundationProtocol.Decode(bytes: row.Payload)).Any(predicate: envelope =>
                        envelope is { Kind: "view-revoke", Game.Scope: "camp" }).ShouldBeTrue();
        guest.ReadRunRender().ShouldNotBeNull().Views.ContainsKey(key: "camp").ShouldBeFalse();
        int closed = room.History.Count;
        room.Exchange(sender: 2, guest: guest, elapsed: 200);
        CampFrames(room: room, peer: 2, from: closed).ShouldBeEmpty();
        guest.ReadRunRender().ShouldNotBeNull().Views.ContainsKey(key: "camp").ShouldBeFalse();
    }

    /// <summary>Malformed requests change nothing, and death or a stale epoch leaves no camp scope.</summary>
    [Fact]
    public void CampScope_DeathOrForgedRequest_GivesNothing()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = OpenGuestCamp(room: room);
        foreach (JsonElement body in new[]
        {
            JsonSerializer.SerializeToElement(value: new { Open = 1 }),
            JsonSerializer.SerializeToElement(value: new { Open = true, Extra = 0 }),
        })
        {
            (long sequence, _) = guest.SubmitRunAction(kind: "camp-view", request: body).ShouldNotBeNull();
            room.Exchange(sender: 2, guest: guest);
            guest.RunActionFeedback.ShouldBe(expected: (sequence, "camp-view", "InvalidAction", false));
            guest.ReadRunRender().ShouldNotBeNull().Views.ContainsKey(key: "camp").ShouldBeTrue();
        }

        guest.Submit(direction: 1).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest, elapsed: 2000);
        guest.Submit(direction: 0).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest);
        (string survivor, long generation, long _) = guest.LocalRunControl.ShouldNotBeNull();
        FoundationEnvelope sent = room.GuestPort(sender: 2).Sent.Last(predicate: row => row.Envelope.Kind is "action"
                && row.Envelope.Game?.Action is "camp-view").Envelope;
        Kill(session: SurvivorsPublicationTests.Session(coordinator: room.Host), survivor: survivor);
        int mark = room.History.Count;
        room.Exchange(sender: 2, guest: guest, elapsed: 1000);
        guest.LocalRunControl.ShouldNotBeNull().generation.ShouldBe(expected: 0);
        guest.ReadRunRender().ShouldNotBeNull().Views.ContainsKey(key: "camp").ShouldBe(expected: false);
        CampFrames(room: room, peer: 2, from: mark).ShouldBeEmpty();
        guest.RequestRunCamp(open: true).ShouldBeFalse();
        var stale = new FoundationEnvelope(kind: "action", sessionId: sent.SessionId, playerId: sent.PlayerId,
                actorId: sent.ActorId, bindingId: sent.BindingId, attemptId: sent.AttemptId, sequence: 1000,
                game: sent.Game.ShouldNotBeNull() with
                {
                    Survivor = survivor,
                    Epoch = generation,
                    Body = JsonSerializer.SerializeToElement(value: new { Open = true }),
                });
        room.HostPort.Enqueue(sender: 2, envelope: stale);
        room.Exchange(sender: 2, guest: guest);
        room.HostPort.Sent.Last(predicate: row => row.Envelope.Kind is "action-result").Envelope.Game.ShouldNotBeNull()
                .Status.ShouldBe(expected: "AccessLost");
        CampFrames(room: room, peer: 2, from: mark).ShouldBeEmpty();
    }

    /// <summary>The guest inbox rejects a camp scope whose parts repeat an eligibility pair.</summary>
    [Fact]
    public void CampInbox_DuplicateEligibilityRows_RejectsTheScope()
    {
        FoundationSession session = SurvivorsMeleeTests.Start(world: NearStash());
        ViewScope status = session.ReadRunViews(identity: Identity(session: session), includeItems: false)
                .ShouldNotBeNull().views.Single(predicate: view => view.scope is "status");
        ViewScope near = View(session: session);
        var inbox = new FoundationViewInbox();
        inbox.Offer(envelope: Part(session: session, frame: Frame(view: status)), now: 0).ShouldBeTrue();
        FoundationRunFrame split = Frame(view: near) with { View = 2, Parts = 2 };
        inbox.Offer(envelope: Part(session: session, frame: split with { Part = 0, Rows = [near.rows[0]] }), now: 0)
                .ShouldBeTrue();
        inbox.Offer(envelope: Part(session: session, frame: split with { Part = 1, Rows = [near.rows[0]] }), now: 0)
                .ShouldBeFalse();
        inbox.Views.ContainsKey(key: "camp").ShouldBeFalse();
        inbox.Offer(envelope: Part(session: session, frame: Frame(view: near) with { View = 3 }), now: 0)
                .ShouldBeTrue();
        Raw(rows: inbox.Views["camp"].Rows).ShouldBe(expected: Raw(rows: near.rows));
    }

    private static FoundationCoordinator OpenGuestCamp(SurvivorsPublicationTests.Room room)
    {
        FoundationCoordinator guest = room.Join(sender: 2);
        room.Exchange(sender: 2, guest: guest);
        CampFrames(room: room, peer: 2, from: 0).ShouldBeEmpty();
        guest.ReadRunRender().ShouldNotBeNull().Views.ContainsKey(key: "camp").ShouldBeFalse();
        guest.RequestRunCamp(open: true).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest);
        guest.RunActionFeedback.ShouldNotBeNull().status.ShouldBe(expected: "Ready");
        guest.ReadRunRender().ShouldNotBeNull().Views.ContainsKey(key: "camp").ShouldBeTrue();
        return guest;
    }

    private static FoundationRunFrame[] CampFrames(SurvivorsPublicationTests.Room room, int peer, int from)
    {
        return [.. room.History.Skip(count: from).Concat(second: room.HostPort.WireSent).Where(predicate: row =>
                row.Peer == peer).Select(selector: row => FoundationProtocol.Decode(bytes: row.Payload))
                .Where(predicate: envelope => envelope is { Kind: "view-part", Game.Scope: "camp" })
                .Select(selector: envelope => envelope.Game.ShouldNotBeNull())];
    }

    private static ViewScope HostCamp(FoundationSession session, string binding, string player)
    {
        return session.ReadRunViews(identity: (session.Snapshot.SessionId, binding, player), includeCamp: true)
                .ShouldNotBeNull().views.Single(predicate: view => view.scope is "camp");
    }

    private static string[] Keys(FoundationCoordinator coordinator)
    {
        return [.. coordinator.ReadRunRender().ShouldNotBeNull().Views.Keys.Order(comparer: StringComparer.Ordinal)];
    }

    private static void Kill(FoundationSession session, string survivor)
    {
        decimal x = SurvivorsMeleeTests.Survivor(session: session, id: survivor).PositionSubunitsExact + 1000;
        SurvivorsMeleeTests.Enemy(session: session, id: "camp-killer", x: x);
        session.TryUpdateVitals(survivorId: survivor, health: 5, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "camp-killer", sequence: 1).Hits.Any(predicate: hit => hit.Lethal)
                .ShouldBeTrue();
    }

    private static FoundationEnvelope Part(FoundationSession session, FoundationRunFrame frame)
    {
        return FoundationProtocol.Decode(bytes: FoundationProtocol.Encode(envelope: new FoundationEnvelope(
                kind: "view-part", sessionId: session.Snapshot.SessionId, playerId: "host", actorId: "actor",
                bindingId: "local", revision: session.Snapshot.Revision, attemptId: "visit", game: frame)));
    }

    private static JsonElement Empty()
    {
        return JsonSerializer.SerializeToElement(value: new { });
    }

    private static string Camp(FoundationSession session, string binding, long epoch, long sequence,
            string kind = "camp-build")
    {
        return session.DispatchRunAction(identity: (session.Snapshot.SessionId, binding, "host"),
                key: (SurvivorsMeleeTests.Owner, epoch, sequence), kind: kind, request: Empty()).status;
    }

    private static (string status, bool replayed, long revision) Structure(FoundationSession session,
            long sequence)
    {
        return session.DispatchRunAction(identity: Identity(session: session),
                key: (SurvivorsMeleeTests.Owner, 1, sequence), kind: "fixture-structure-attack", request: Empty());
    }

    private static (string session, string binding, string player) Identity(FoundationSession session)
    {
        return (session.Snapshot.SessionId, "local", "host");
    }

    private static ImmutableArray<ViewScope> Private(FoundationSession session, bool items, bool camp)
    {
        return session.UnderInventoryAuthority(action: root => RunProjections.Private(session: session, root: root,
                identity: Identity(session: session), ownGrid: null, externalGrid: null, includeItems: items,
                ownWindows: [], externalWindows: [], nearbyPage: 1, externalPage: default, includeExternal: false,
                includeCamp: camp)).ShouldNotBeNull().views;
    }

    private static string[] Scopes(ImmutableArray<ViewScope> views)
    {
        return [.. views.Select(selector: ScopeText)];
    }

    private static string ScopeText(ViewScope view)
    {
        return string.Join(separator: "|", values: [view.scope, view.generation.ToString(
                provider: CultureInfo.InvariantCulture), view.token.ToString(provider: CultureInfo.InvariantCulture),
            view.header.GetRawText(), .. view.rows.Select(selector: row => row.GetRawText())]);
    }

    private static ImmutableArray<byte[]> CampParts(ViewScope view, FoundationRunFrame template)
    {
        return FoundationProtocol.EncodeView(rows: view.rows, envelope: part => new FoundationEnvelope(
                kind: "view-part", sessionId: "combat", playerId: "host", actorId: "actor", bindingId: "local",
                revision: 1, attemptId: "visit", game: part), template: template);
    }

    private static void RejectParts(ViewScope view, FoundationRunFrame template)
    {
        foreach (byte[] bytes in CampParts(view: view, template: template))
        {
            Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.Decode(bytes: bytes));
        }
    }

    private static string[] Raw(IEnumerable<JsonElement> rows)
    {
        return [.. rows.Select(selector: row => row.GetRawText())];
    }

    private static JsonNode First(JsonObject node, string name)
    {
        return node[name].ShouldNotBeNull().AsArray()[0].ShouldNotBeNull();
    }

    private static void RejectRows(RunPublication root)
    {
        JsonElement site = CampProjections.CampSites(root: root)[2];
        JsonElement person = CampProjections.CampPeople(root: root)[0];
        JsonElement plant = CampProjections.CampPlants(root: root)[0];
        JsonElement animal = CampProjections.CampWildlife(root: root)[0];
        Rejects(check: () => Row(name: "Sites", row: Edit(source: site, change: node =>
                _ = node.Remove(propertyName: "Waiting"))));
        Rejects(check: () => Row(name: "Sites", row: Edit(source: site, change: node => node["Extra"] = 1)));
        Rejects(check: () => Row(name: "Sites", row: Edit(source: site, change: node => node["Kind"] = "Moat")));
        Rejects(check: () => Row(name: "Sites", row: Edit(source: site, change: node => node["Workers"] = -1)));
        Rejects(check: () => Row(name: "Sites", row: Edit(source: site, change: node => node["Health"] = -1)));
        Rejects(check: () => Row(name: "Sites", row: Edit(source: site, change: node => node["Tier"] = 4)));
        Rejects(check: () => Row(name: "Sites", row: Edit(source: site, change: node => node["OrderTier"] = 0)));
        Rejects(check: () => Row(name: "People", row: Edit(source: person, change: node => node["Ordinal"] = 0)));
        Rejects(check: () => Row(name: "People", row: Edit(source: person,
                change: node => node["ControllerSlot"] = 5)));
        Rejects(check: () => Row(name: "People", row: Edit(source: person,
                change: node => node["Activity"] = "Dancing")));
        Rejects(check: () => Row(name: "Plants", row: Edit(source: plant, change: node => node["Stock"] = -1)));
        Rejects(check: () => Row(name: "Wildlife", row: Edit(source: animal, change: node => node["Facing"] = 0)));
        Rejects(check: () => Row(name: "Moats", row: site));
    }

    private static void RejectScopes(ViewScope away, ViewScope near)
    {
        JsonElement row = near.rows[0];
        Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: away),
                body: Edit(source: away.header, change: node => node["StashMoney"] = 5)));
        Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: near) with { Token = 1 },
                body: near.header));
        Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: near) with { Epoch = 0 },
                body: near.header));
        Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: near) with
        {
            Rows = [Edit(source: row, change: node => node["Status"] = "OutOfReach")],
        }, body: near.header));
        Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: near) with
        {
            Rows = [row, row],
        }, body: near.header));
        Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: near) with
        {
            Rows = [Edit(source: row, change: node => node["Kind"] = "camp-bogus")],
        }, body: near.header));
        Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: near),
                body: Edit(source: near.header, change: node => node["Population"] = null)));
        Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: near),
                body: Edit(source: near.header, change: node => node["Fireside"] = 0)));
        Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: near),
                body: Edit(source: near.header, change: node => node["Tools"] = null)));
        Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: near),
                body: Edit(source: near.header, change: node => First(node: node, name: "Tools")["Stock"] = -1)));
        string many = "[" + string.Join(separator: ',', values: Enumerable.Range(start: 0, count: 33)
                .Select(selector: job => "{\"Role\":\"job-" + job + "\",\"Stock\":1}")) + "]";
        foreach (string tools in (string[])["{}", "[7]", "[{\"Role\":\"a\"}]", "[{\"Role\":\"\",\"Stock\":1}]",
            "[{\"Role\":\"a\",\"Stock\":1,\"More\":1}]",
            "[{\"Role\":\"a\",\"Stock\":1},{\"Role\":\"a\",\"Stock\":2}]", many])
        {
            Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: near),
                    body: Edit(source: near.header, change: node => node["Tools"] = JsonNode.Parse(json: tools))));
        }

        Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: away),
                body: Edit(source: away.header, change: node => node["Tools"] = new JsonArray())));
        Rejects(check: () => FoundationCampProtocol.ValidCampScope(frame: Frame(view: near),
                body: Edit(source: near.header, change: node => _ = node.Remove(propertyName: "Foods"))));
    }

    /// <summary>
    /// Seeds the authored camp: the seam sites, two events, the six DT-09 plants, the seeded deer plus
    /// <paramref name="extraAnimals"/> canonical left.wildlife.1 day-1 rabbits (an authored map holds exactly its
    /// DT-09 plants, so a large world grows through wildlife rows), and the left.tower.1 guard slot.
    /// </summary>
    private static FoundationSession SeededCamp(int extraAnimals = 0)
    {
        (FoundationSession session, _) = CampSeamTests.Seeded(seed: root =>
        {
            CampSeamTests.SeedSites(root: root);
            SeedPortals(root: root);
            JsonObject camp = CampSeamTests.Camp(root: root);
            camp["Events"] = JsonNode.Parse(json: """
                    [{"Sequence":1,"Kind":0,"At":100,"Subject":"dawn-001"},
                    {"Sequence":2,"Kind":2,"At":500,"Subject":"survivor-01"}]
                    """);
            camp["NextEventSequence"] = 3;
            JsonObject resources = CampSeamTests.Section(root: root, name: "Resources");
            resources["Plants"] = CampSeamTests.AuthoredPlants();
            resources["PlantDay"] = 1;
            var animals = new JsonArray(CampSeamTests.SeededDeer());
            foreach (int ordinal in Enumerable.Range(start: 1, count: extraAnimals).OrderBy(keySelector: ordinal =>
                    CampWildlifeResources.AnimalId(zone: "left.wildlife.1", day: 1, species: "rabbit",
                            ordinal: ordinal),
                    comparer: StringComparer.Ordinal))
            {
                animals.Add(value: JsonNode.Parse(json: FormattableString.Invariant(formattable: $$"""
                        {"Id":"left.wildlife.1.d1.rabbit.{{ordinal}}","Species":"rabbit","Zone":"left.wildlife.1",
                        "Day":1,"X":{{-45000 + ordinal}},"Facing":1,"Health":15}
                        """)));
            }

            resources["Animals"] = animals;
            CampSeamTests.SeedSlot(root: root);
        });
        RunWorld world = CampSeamTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses:
        [
            new WorldDefense(id: "left.tower.1", contact: new WorldPoint(x: -20000, y: 0), completed: true,
                    living: false, isWall: false),
            new WorldDefense(id: "left.wall.1", contact: new WorldPoint(x: -15000, y: 0), completed: false,
                    living: true, isWall: true, health: 40),
            new WorldDefense(id: "right.tower.1", contact: new WorldPoint(x: 20000, y: 0), completed: true,
                    living: true, isWall: false, health: 75),
        ])).ShouldBeTrue();
        return session;
    }

    /// <summary>
    /// Gives the camp the six portals that a campaign needs. The two of the seam sites are on explored ground, and the
    /// right one of them is destroyed.
    /// </summary>
    private static void SeedPortals(JsonObject root)
    {
        JsonArray places = CampSeamTests.Rows(root: root, section: "Territory", name: "Portals");
        foreach (int ordinal in new[] { 2, 3 })
        {
            places.Insert(index: ordinal - 1, item: Portal(side: 0, ordinal: ordinal));
            places.Add(value: Portal(side: 1, ordinal: ordinal));
        }

        JsonObject campaign = CampaignRootTests.Section(root: root);
        campaign["Secret"] = new string(c: 'A', count: 64);
        campaign["NextTrigger"] = 1;
        campaign["Portals"] = new JsonArray(items: [.. places.Select(selector: row => row.ShouldNotBeNull())
                .Select(selector: row => new JsonObject
                {
                    ["Id"] = row["Id"].ShouldNotBeNull().DeepClone(),
                    ["Health"] = row["Active"].ShouldNotBeNull().GetValue<bool>() ? 2500 : 0,
                    ["DestroyedAt"] = row["Active"].ShouldNotBeNull().GetValue<bool>() ? null : 500,
                    ["LastDefenseAt"] = null,
                    ["Defenses"] = 0,
                })]);
        campaign["Explored"] = new JsonArray(new JsonObject { ["From"] = -40_000, ["To"] = 40_000 });
    }

    private static JsonObject Portal(int side, int ordinal)
    {
        return new JsonObject
        {
            ["Id"] = (side == 0 ? "left" : "right") + FormattableString.Invariant(formattable: $".portal.{ordinal}"),
            ["Side"] = side,
            ["X"] = (side == 0 ? -100_000 : 100_000) * ordinal,
            ["Active"] = true,
        };
    }

    private static RunWorld NearStash()
    {
        return new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                ranges: RunWorld.DefaultRanges, defenses: [], blockers: [], hostiles: [],
                anchors: [new WorldAnchor(id: RunWorld.StashId, contact: new WorldPoint(x: -6100, y: 0),
                        kind: WorldAccess.Stash)]);
    }

    private static CampPeopleLimits Counts(JsonElement header)
    {
        return new CampPeopleLimits(population: header.GetProperty(propertyName: "Population").GetInt32(),
                populationCap: header.GetProperty(propertyName: "PopulationCap").GetInt32());
    }

    private static ViewScope View(FoundationSession session)
    {
        return CampProjections.CampView(root: CampSeamTests.Root(session: session),
                actor: SurvivorsMeleeTests.Survivor(session: session), generation: 1);
    }

    private static (string name, ImmutableArray<JsonElement> rows)[] CampCollections(
            RunPublication root)
    {
        return
        [
            ("Explored", CampaignProjections.Explored(root: root)),
            ("Portals", CampProjections.CampPortals(root: root)),
            ("Rallies", CampaignProjections.Rallies(root: root)), ("Sites", CampProjections.CampSites(root: root)),
            ("Plants", CampProjections.CampPlants(root: root)), ("Wildlife", CampProjections.CampWildlife(root: root)),
            ("People", CampProjections.CampPeople(root: root)), ("Guards", CampProjections.CampGuards(root: root)),
            ("CampEvents", CampProjections.CampEvents(root: root)), ("Works", CampWorksRows.Public(root: root)),
        ];
    }

    private static FoundationRunFrame Frame(ViewScope view)
    {
        return new FoundationRunFrame
        {
            Scope = view.scope,
            Epoch = view.generation,
            Token = view.token,
            View = 1,
            Parts = 1,
            Body = view.header,
            Rows = view.rows,
        };
    }

    private static long Direct(FoundationSession session, string definitionId)
    {
        return session.Inventory.Items.Where(predicate: item => item.Location is StashCell
                && StringComparer.Ordinal.Equals(x: item.DefinitionId, y: definitionId))
                .Sum(selector: item => (long)item.Quantity);
    }

    private static (string id, long stock)[] Foods(JsonElement header)
    {
        return [.. header.GetProperty(propertyName: "Foods").EnumerateArray().Select(selector: row =>
                (Text(row: row, name: "DefinitionId"), row.GetProperty(propertyName: "Stock").GetInt64()))];
    }

    private static (string role, long stock)[] Tools(JsonElement header)
    {
        return [.. header.GetProperty(propertyName: "Tools").EnumerateArray().Select(selector: row =>
                (Text(row: row, name: "Role"), row.GetProperty(propertyName: "Stock").GetInt64()))];
    }

    private static (string kind, string? target, int? price, string status) Eligibility(JsonElement row)
    {
        JsonElement target = row.GetProperty(propertyName: "TargetId");
        JsonElement price = row.GetProperty(propertyName: "Price");
        return (Text(row: row, name: "Kind"), target.ValueKind == JsonValueKind.Null ? null : target.GetString(),
                price.ValueKind == JsonValueKind.Null ? null : price.GetInt32(), Text(row: row, name: "Status"));
    }

    private static string Text(JsonElement row, string name)
    {
        return row.GetProperty(propertyName: name).GetString().ShouldNotBeNull();
    }

    private static void NoWhitespace(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.String:
                value.GetString().ShouldNotBeNull().Any(predicate: char.IsWhiteSpace).ShouldBeFalse(
                        customMessage: value.GetRawText());
                break;
            case JsonValueKind.Object:
                foreach (JsonProperty property in value.EnumerateObject())
                {
                    NoWhitespace(value: property.Value);
                }

                break;
            case JsonValueKind.Array:
                foreach (JsonElement item in value.EnumerateArray())
                {
                    NoWhitespace(value: item);
                }

                break;
            default:
                break;
        }
    }

    private static void Same(ImmutableArray<string> actual, string[] expected)
    {
        actual.ToArray().ShouldBe(expected: expected);
    }

    private static JsonElement Edit(JsonElement source, Action<JsonObject> change)
    {
        JsonObject node = JsonNode.Parse(json: source.GetRawText()).ShouldNotBeNull().AsObject();
        change(obj: node);
        return JsonSerializer.SerializeToElement(value: node);
    }

    private static void Rejects(Func<bool> check)
    {
        bool accepted;
        try
        {
            accepted = check();
        }
        catch (InvalidDataException)
        {
            accepted = false;
        }

        accepted.ShouldBeFalse();
    }

    private static bool Row(string name, JsonElement row)
    {
        FoundationCampProtocol.ValidateRow(collection: name, row: row);
        return true;
    }

    private static bool Clock(JsonElement clock)
    {
        FoundationCampProtocol.ValidateClock(clock: clock);
        return true;
    }

    private static FoundationEnvelope Action(string kind, JsonElement? body = null)
    {
        return new FoundationEnvelope(kind: "action", sessionId: "camp", playerId: "guest", actorId: "actor",
                bindingId: "binding", sequence: 1, attemptId: "attempt", game: new FoundationRunFrame
                {
                    Action = kind,
                    Survivor = SurvivorsMeleeTests.Owner,
                    Epoch = 1,
                    Body = body ?? Empty(),
                });
    }
}

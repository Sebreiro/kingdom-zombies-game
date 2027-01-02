using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that whoever loads a run controls the right survivor from the first key on.</summary>
[Trait("Tier", "1")]
public sealed class RunResumeTests
{
    /// <summary>
    /// The host sent 5,000 moves, an attack, a meal and a camp order. In the opened run the next numbers count at
    /// once. The number 1 is refused, so a client that starts to count again would have to press each key for a long
    /// time.
    /// </summary>
    [Fact]
    public void Open_AfterManyCommands_TheFirstOneCounts()
    {
        FoundationSession session = CampRolesTests.Camp();
        _ = CampRecruitTests.Fund(session: session, amount: 40);
        InventoryItem meal = CampSaleTests.Carry(session: session, definitionId: "IT-08", quantity: 3, x: 1);
        session.TryUpdateVitals(survivorId: Owner, health: 50, stamina: 100).ShouldBeTrue();
        for (int sequence = 1; sequence <= 5000; sequence++)
        {
            Walk(session: session, sequence: sequence, direction: sequence % 2).ShouldBeTrue();
        }

        session.Attack(controller: Control(session: session), sequence: 5001).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 2000);
        session.ConsumeFood(controller: Control(session: session), sequence: 5002, request: new FoodRequest(
                expected: session.Inventory.PathTo(itemId: meal.Id).ShouldNotBeNull())).Status.ShouldBe(
                        expected: FoodStatus.Consumed);
        CampRolesTests.Change(session: session, survivor: "survivor-03", role: "hunter", price: 15, sequence: 5003)
                .Item1.ShouldBe(expected: CampActionStatus.Accepted);

        FoundationSession opened = Open(session: session);
        long last = RunResume.LastSequence(session: opened);
        last.ShouldBe(expected: 5003);
        Walk(session: opened, sequence: 1).ShouldBeFalse();
        Walk(session: opened, sequence: last + 1).ShouldBeTrue();
        opened.Attack(controller: Control(session: opened), sequence: last + 2).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        opened.ItemActions.Submit(controller: Control(session: opened), sequence: last + 3,
                request: new DropItemRequest(expected: opened.Inventory.PathTo(itemId: meal.Id).ShouldNotBeNull()))
                .Status.ShouldBe(expected: ItemActionStatus.Applied);
        RunResume.LastSequence(session: opened).ShouldBe(expected: last + 3);
        RunResume.LastSequence(session: CampRolesTests.Camp()).ShouldBe(expected: 0);
    }

    /// <summary>The host held the key for right and for sprint. After the load it stands until the next key.</summary>
    [Fact]
    public void Open_HeldMovement_Stops()
    {
        FoundationSession session = CampRolesTests.Camp();
        session.TryAcceptMotion(controller: Control(session: session), sequence: 7, input: new LocomotionInput(
                left: false, right: true, sprint: true, jump: false, look: 1)).accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 500);
        FoundationSession opened = Open(session: session);
        decimal place = Place(session: opened);
        opened.Step(elapsedMilliseconds: 1000);
        Place(session: opened).ShouldBe(expected: place);
        session.Step(elapsedMilliseconds: 1000);
        Place(session: session).ShouldBeGreaterThan(expected: place);
        Walk(session: opened, sequence: 8).ShouldBeTrue();
        opened.Step(elapsedMilliseconds: 1000);
        Place(session: opened).ShouldBeGreaterThan(expected: place);
    }

    /// <summary>The stash was open at the save. Nobody has a window open after a load.</summary>
    [Fact]
    public void Open_OpenStash_IsClosed()
    {
        FoundationSession session = CampRolesTests.Camp();
        session.ItemActions.Submit(controller: Control(session: session), sequence: 1, request:
                new SelectTargetRequest(target: new ExternalAccessTarget(kind: WorldAccess.Stash,
                        id: RunWorld.StashId))).Status.ShouldBe(expected: ItemActionStatus.Ready);
        View(session: session).Selection.ShouldNotBeNull();
        ItemActionView view = View(session: Open(session: session));
        view.Selection.ShouldBeNull();
        view.StashEffect.ShouldBeNull();
        view.External.ShouldBeEmpty();
        view.Sequence.ShouldBe(expected: 1);
    }

    /// <summary>
    /// One guest lives and one is dead and waits. After the load only the host takes part, and the run knows the
    /// survivor of each guest. The living one does its job again.
    /// </summary>
    [Fact]
    public void Open_Guests_AreGoneAndRemembered()
    {
        FoundationSession session = Crowd(victim: "third");
        EatAndRecruit(session: session, binding: "guest");
        string[] answers = ["Intents", "FoodReceipts", "CampReceipts", "RespawnReceipts", "ItemReceipts"];
        JsonObject saved = Capture(session: session);
        answers.Where(predicate: rows => saved[propertyName: rows].ShouldNotBeNull().AsArray().All(
                predicate: row => Binding(row: row) is "local")).ShouldBeEmpty(
                        customMessage: "each list needs a row of a guest before the load");
        FoundationSession opened = Open(session: session);
        opened.Snapshot.Participants.ShouldHaveSingleItem().BindingId.ShouldBe(expected: "local");
        Links(session: opened).ShouldBe(expected: [("guest-player", "survivor-02"), ("third-player", "survivor-03")]);
        opened.Population.Leases.ShouldHaveSingleItem().SurvivorId.ShouldBe(expected: Owner);
        JsonObject run = Capture(session: opened);
        foreach (string rows in answers)
        {
            run[propertyName: rows].ShouldNotBeNull().AsArray().ShouldAllBe(elementPredicate: row =>
                    Binding(row: row) == "local");
        }

        CampRolesTests.Root(session: opened).Succession.Waiting.ShouldBeEmpty();
        CampRolesTests.Root(session: opened).Camp.People.ActivityOf(survivorId: "survivor-02").ShouldBeNull();
        opened.Step(elapsedMilliseconds: 1000);
        opened.Step(elapsedMilliseconds: 1000);
        CampRolesTests.Root(session: opened).Camp.People.ActivityOf(survivorId: "survivor-02").ShouldNotBeNull();
    }

    /// <summary>
    /// A player who is not the host of the save loads it and controls its own survivor again: as a guest of the save,
    /// with an older link, with a survivor that went away with a squad, and when the old host is dead and waits. The
    /// run knows the survivor of the old host from then on and goes on for one game day. Only the squad brings zombies
    /// that destroy the main building of its weak camp, and they do the same when the old host loads the run. The steps
    /// are short, because in long ones people and zombies walk past each other and no blow lands.
    /// </summary>
    [Theory]
    [InlineData("guest")]
    [InlineData("older")]
    [InlineData("squad")]
    [InlineData("waiting")]
    public void Open_OtherProfile_TakesItsOwnSurvivor(string scene)
    {
        FoundationSession session = scene switch
        {
            "guest" => Crowd(victim: "third"),
            "older" => Open(session: Crowd(victim: "third")),
            "squad" => Squad(),
            _ => Crowd(victim: "local"),
        };
        string own = scene is "squad" ? "survivor-04" : "survivor-02";
        long generation = session.Population.LastControlGeneration;
        FoundationSession opened = Open(session: session, player: "guest-player");
        ControlLease lease = opened.Population.Leases.ShouldHaveSingleItem();
        (lease.SurvivorId, lease.PlayerId, lease.BindingId, lease.Generation).ShouldBe(
                expected: (own, "guest-player", "local", generation + 1));
        opened.Snapshot.Participants.ShouldHaveSingleItem().Actor.PositionSubunits.ShouldBe(
                expected: (long)SurvivorsMeleeTests.Survivor(session: opened, id: own).PositionSubunitsExact);
        CampRolesTests.Root(session: opened).Succession.Waiting.ShouldBeEmpty();
        CampRolesTests.Root(session: opened).Campaign.Orders.ShouldAllBe(elementPredicate: order =>
                !order.Members.Contains(item: own));
        Links(session: opened).ShouldContain(expected: ("host", Owner));
        Links(session: opened).ShouldNotContain(elementPredicate: row => row.player == "guest-player");

        decimal place = SurvivorsMeleeTests.Survivor(session: opened, id: own).PositionSubunitsExact;
        Walk(session: opened, sequence: RunResume.LastSequence(session: opened) + 1, direction: -1).ShouldBeTrue();
        opened.Step(elapsedMilliseconds: 1000);
        SurvivorsMeleeTests.Survivor(session: opened, id: own).PositionSubunitsExact.ShouldBeLessThan(
                expected: place);
        Open(session: opened, player: "guest-player").Population.Leases.ShouldBe(expected: opened.Population.Leases);
        FoundationSession kept = Open(session: session);
        foreach (FoundationSession run in new[] { opened, kept })
        {
            for (int step = 0; step < 900; step++)
            {
                run.Step(elapsedMilliseconds: 1000);
            }
        }

        opened.Ended.ShouldBe(expected: kept.Ended);
        opened.Ended.ShouldBe(expected: scene is "squad");
    }

    /// <summary>
    /// Without a living survivor of its own the player takes over the place of the old host: the run knows nothing
    /// about the player, its survivor is dead, its survivor is the one of the host, or the host itself is dead. Only
    /// the names and the links differ from the run that the old host opens.
    /// </summary>
    [Theory]
    [InlineData("unknown")]
    [InlineData("dead")]
    [InlineData("shared")]
    [InlineData("waiting")]
    public void Open_OtherProfile_FallsBack(string scene)
    {
        FoundationSession session = Crowd(victim: scene is "waiting" ? "local" : "third");
        if (scene is "shared")
        {
            session.Persistence.Links = session.Persistence.Links.With(player: "stranger", survivor: Owner);
        }

        string player = scene is "dead" ? "third-player" : "stranger";
        FoundationSession opened = Open(session: session, player: player);
        Links(session: opened).ShouldContain(expected: ("host", Owner));
        Links(session: opened).ShouldNotContain(elementPredicate: row => row.player == player);
        JsonObject other = Capture(session: opened);
        JsonObject first = Capture(session: Open(session: session));
        other["Participants"].ShouldNotBeNull()[index: 0].ShouldNotBeNull()["Label"] = "Host";
        other["Participants"].ShouldNotBeNull()[index: 0].ShouldNotBeNull()["ActorId"] = "actor";
        other["Participants"].ShouldNotBeNull()[index: 0].ShouldNotBeNull()["PlayerId"] = "host";
        foreach (JsonObject run in new[] { first, other })
        {
            run["Links"] = new JsonArray();
            foreach (JsonNode? lease in run["Population"].ShouldNotBeNull()["Leases"].ShouldNotBeNull().AsArray()
                    .Concat(second: run["Loot"].ShouldNotBeNull()["Deaths"].ShouldNotBeNull().AsArray().Select(
                            selector: row => row.ShouldNotBeNull()["Lease"])))
            {
                if (lease is not null && Binding(row: lease) is "local")
                {
                    lease["PlayerId"] = "host";
                }
            }
        }

        other.ToJsonString().ShouldBe(expected: first.ToJsonString());
    }

    /// <summary>
    /// The run refuses the change of the survivor, because its revision cannot grow. The host keeps its place in the
    /// queue, and nothing of the run is different.
    /// </summary>
    [Fact]
    public void Open_OtherProfile_PublishFails_KeepsTheHostsSurvivor()
    {
        FoundationSession session = Open(session: Crowd(victim: "local"));
        RunPublication root = CampRolesTests.Root(session: session);
        root.Succession.Waiting.ShouldHaveSingleItem();
        session.Publication = new RunPublication(snapshot: new FoundationSnapshot(
                sessionId: root.Snapshot.SessionId, revision: long.MaxValue,
                participants: root.Snapshot.Participants), world: root.World,
                elapsedMilliseconds: root.ElapsedMilliseconds, definitions: root.Definitions,
                population: root.Population, inventory: root.Inventory, combat: root.Combat, loot: root.Loot,
                succession: root.Succession, camp: root.Camp, campaign: root.Campaign);
        byte[] before = session.CaptureRunSnapshot();
        RunResume.TakeSurvivor(session: session, survivorId: "survivor-02");
        session.CaptureRunSnapshot().ShouldBe(expected: before);
        session.Publication = root;
        RunResume.TakeSurvivor(session: session, survivorId: "survivor-02");
        session.Population.Leases.ShouldHaveSingleItem().SurvivorId.ShouldBe(expected: "survivor-02");
    }

    /// <summary>
    /// The host is dead at the save. It gets the same survivor at the same time as in the run that was not saved: when
    /// a survivor becomes free, and when the wait for a respawn is over.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Open_DeadHost_StaysInTheQueue(bool waiting)
    {
        FoundationSession session = waiting ? Crowd(victim: "local", alone: true) : CampDefeatTests.Away();
        if (!waiting)
        {
            CampDefeatTests.Slay(session: session, victims: Owner);
            session.Step(elapsedMilliseconds: 400);
        }

        FoundationSession opened = Open(session: session);
        CampRolesTests.Root(session: opened).Succession.Waiting.Length.ShouldBe(expected: waiting ? 1 : 0);
        opened.Population.FindLease(bindingId: "local").ShouldBeNull();
        if (waiting)
        {
            session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        }

        foreach (FoundationSession run in new[] { session, opened })
        {
            if (!waiting)
            {
                Respawn(session: run, binding: "local").ShouldBe(expected: SuccessionStatus.Early);
                run.Step(elapsedMilliseconds: (long)run.Definitions.RespawnDelay - 400);
                Respawn(session: run, binding: "local", sequence: 2).ShouldBe(expected: SuccessionStatus.Assigned);
            }

            run.Step(elapsedMilliseconds: 1000);
        }

        ControlLease next = opened.Population.FindLivingControl(bindingId: "local").ShouldNotBeNull();
        next.ShouldBe(expected: session.Population.FindLivingControl(bindingId: "local"));
        opened.LocalWorld.elapsedMilliseconds.ShouldBe(expected: session.LocalWorld.elapsedMilliseconds);
        Walk(session: opened, sequence: RunResume.LastSequence(session: opened) + 1).ShouldBeTrue();
    }

    /// <summary>A last number without room for the next commands is refused, and so is a run that is lost.</summary>
    [Fact]
    public void Open_LastNumberTooHigh_IsRefused()
    {
        FoundationSession session = CampRolesTests.Camp();
        SavedRun Fed(long sequence)
        {
            return Edited(session: session, edit: run => run["FoodReceipts"] = new JsonArray(items: new JsonObject
            {
                ["BindingId"] = "local",
                ["Generation"] = 1,
                ["Sequence"] = sequence,
                ["Status"] = 0,
            }));
        }

        RunResume.LastSequence(session: Resume(saved: Fed(sequence: long.MaxValue / 2))).ShouldBe(
                expected: long.MaxValue / 2);
        foreach (long sequence in new[] { (long.MaxValue / 2) + 1, long.MaxValue })
        {
            Should.Throw<InvalidDataException>(actual: () => Resume(saved: Fed(sequence: sequence))).Message.ShouldBe(
                    expected: "SAVED_RUN_SEQUENCE");
        }

        CampDefeatTests.Batter(session: session, health: 0);
        var lost = new SavedRun(documents: session.Documents,
                settings: RunSettings.From(documents: session.Documents), run: session.Persistence.Pin()());
        Should.Throw<InvalidDataException>(actual: () => Resume(saved: lost)).Message.ShouldBe(
                expected: "SAVED_RUN_DEFEAT");
    }

    /// <summary>
    /// A body that is no JSON and a run that breaks a rule give one kind of exception with the first cause inside. The
    /// exception of a rule file passes as it is, so the reader of a save still knows the file and the value.
    /// </summary>
    [Fact]
    public void Open_BrokenContent_GivesOneKindOfException()
    {
        Should.Throw<InvalidDataException>(actual: () => SavedRun.FromBody(json: "{"u8.ToArray())).InnerException
                .ShouldBeAssignableTo<JsonException>();
        FoundationSession session = CampRolesTests.Camp();
        SavedRun linked = Edited(session: session, edit: run => run["Links"] = JsonNode.Parse(
                json: """[{"PlayerId":"guest-player","SurvivorId":"nobody"}]"""));
        Should.Throw<InvalidDataException>(actual: () => Resume(saved: linked)).Message.ShouldContain(
                expected: "RUN_SNAPSHOT");
        JsonObject body = JsonNode.Parse(utf8Json: SavedRunTests.Body(session: session)).ShouldNotBeNull().AsObject();
        JsonNode files = body["documents"].ShouldNotBeNull();
        JsonNode rules = JsonNode.Parse(json: files[RunDocuments.SessionPath].ShouldNotBeNull().GetValue<string>())
                .ShouldNotBeNull();
        rules["session"].ShouldNotBeNull()["participantLimit"] = 99;
        files[RunDocuments.SessionPath] = rules.ToJsonString();
        InvalidDataException read = Should.Throw<InvalidDataException>(actual: () => RunDocuments.Read(
                read: (path, _) => Encoding.UTF8.GetBytes(s: files[path].ShouldNotBeNull().GetValue<string>())));
        InvalidDataException passed = Should.Throw<InvalidDataException>(actual: () => SavedRun.FromBody(
                json: Encoding.UTF8.GetBytes(s: body.ToJsonString())));
        passed.Message.ShouldBe(expected: read.Message);
        passed.InnerException.ShouldNotBeNull().Message.ShouldBe(expected: read.InnerException?.Message);
    }

    /// <summary>
    /// A run whose things all follow the present rules opens like a new one, without saved rules for old things. With
    /// one changed footprint the saved rules are there, and the run gives the same bytes again.
    /// </summary>
    [Fact]
    public void Restore_NothingOld_HasNoSavedLayout()
    {
        FoundationSession session = CampRolesTests.Camp();
        session.Inventory.SavedLayout.ShouldBeNull();
        Open(session: session).Inventory.SavedLayout.ShouldBeNull();
        FoundationSession restored = CampRolesTests.Camp();
        restored.TryRestoreRunSnapshot(data: session.CaptureRunSnapshot(), error: out string? error).ShouldBeTrue(
                customMessage: error);
        restored.Inventory.SavedLayout.ShouldBeNull();
        restored.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());

        InventoryItem bow = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand");
        JsonObject run = Capture(session: session);
        JsonNode layout = run["Inventory"].ShouldNotBeNull()["Items"].ShouldNotBeNull().AsArray().Single(
                predicate: row => row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<long>() == bow.Id)
                .ShouldNotBeNull()["Layout"].ShouldNotBeNull();
        layout["Footprint"].ShouldNotBeNull()["Width"] = 3;
        restored.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: run.ToJsonString()), error: out error)
                .ShouldBeTrue(customMessage: error);
        RunSavedLayout saved = restored.Inventory.SavedLayout.ShouldNotBeNull();
        saved.Items.ShouldHaveSingleItem().Key.ShouldBe(expected: bow.Id);
        saved.Items[bow.Id].legacy.ShouldBeTrue();
        layout["Legacy"] = true;
        Capture(session: restored).ToJsonString().ShouldBe(expected: run.ToJsonString());
    }

    /// <summary>Lets the host walk with this number, and says whether the session took it.</summary>
    internal static bool Walk(FoundationSession session, long sequence, int direction = 1)
    {
        return session.TryAcceptMotion(controller: Control(session: session), sequence: sequence,
                input: new LocomotionInput(left: direction < 0, right: direction > 0, sprint: false, jump: false))
                .accepted;
    }

    /// <summary>Saves a session and opens it for this player.</summary>
    internal static FoundationSession Open(FoundationSession session, string player = "host")
    {
        return Resume(saved: SavedRun.FromBody(json: SavedRunTests.Body(session: session)), player: player);
    }

    private const string Owner = SurvivorsMeleeTests.Owner;
    private static readonly string[] _guests = ["guest", "third"];

    private static FoundationSession Resume(SavedRun saved, string player = "host")
    {
        return RunResume.Open(saved: saved, sessionId: "combat", playerId: player,
                actorId: player is "host" ? "actor" : "other-actor", label: player is "host" ? "Host" : "Other");
    }

    /// <summary>Gives the present moment of a session as a save whose run has this edit.</summary>
    private static SavedRun Edited(FoundationSession session, Action<JsonObject> edit)
    {
        JsonObject body = JsonNode.Parse(utf8Json: SavedRunTests.Body(session: session)).ShouldNotBeNull().AsObject();
        edit(obj: body["run"].ShouldNotBeNull().AsObject());
        return SavedRun.FromBody(json: Encoding.UTF8.GetBytes(s: body.ToJsonString()));
    }

    private static JsonObject Capture(FoundationSession session)
    {
        return JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
    }

    private static string? Binding(JsonNode? row)
    {
        return row?["BindingId"]?.GetValue<string>();
    }

    private static (string player, string survivor)[] Links(FoundationSession session)
    {
        return [.. session.Persistence.Links.Capture().Select(selector: row => (row.PlayerId, row.SurvivorId))];
    }

    private static ItemActionController Control(FoundationSession session)
    {
        return new ItemActionController(sessionId: "combat", bindingId: "local",
                generation: session.Population.FindLease(bindingId: "local").ShouldNotBeNull().Generation);
    }

    /// <summary>A guest eats a berry of its own and asks for a recruit, so the run keeps both answers.</summary>
    private static void EatAndRecruit(FoundationSession session, string binding)
    {
        ControlLease lease = session.Population.FindLease(bindingId: binding).ShouldNotBeNull();
        var player = new ItemActionController(sessionId: "combat", bindingId: binding, generation: lease.Generation);
        InventoryItem meal = CampSaleTests.Carry(session: session, definitionId: "IT-08", quantity: 1,
                owner: lease.SurvivorId, x: 1);
        session.TryUpdateVitals(survivorId: lease.SurvivorId, health: 50, stamina: 100).ShouldBeTrue();
        session.ConsumeFood(controller: player, sequence: 2, request: new FoodRequest(expected:
                session.Inventory.PathTo(itemId: meal.Id).ShouldNotBeNull())).Status.ShouldBe(
                        expected: FoodStatus.Consumed);
        _ = CampRecruitTests.Recruit(session: session, sequence: 3, controller: player);
    }

    private static ItemActionView View(FoundationSession session)
    {
        return session.ItemActions.Read(controller: Control(session: session)).ShouldNotBeNull();
    }

    private static decimal Place(FoundationSession session)
    {
        return SurvivorsMeleeTests.Survivor(session: session).PositionSubunitsExact;
    }

    private static SuccessionStatus Respawn(FoundationSession session, string binding, long sequence = 1)
    {
        return session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: binding,
                deathGeneration: session.ReadSuccession(bindingId: binding).ShouldNotBeNull().DeathGeneration
                        .GetValueOrDefault(), sequence: sequence)]).Single().Status;
    }

    /// <summary>
    /// Starts a run with two guests, or with one alone, in which this player is dead and waits, because no other
    /// survivor is free. The guests have sent commands before.
    /// </summary>
    private static FoundationSession Crowd(string victim, bool alone = false)
    {
        FoundationSession session = CampDefeatTests.Away();
        foreach (string binding in alone ? _guests[..1] : _guests)
        {
            ItemActionController player = SurvivorsDeathTests.Join(session: session, binding: binding);
            session.TryAcceptMotion(controller: player, sequence: 1, input: new LocomotionInput()).accepted
                    .ShouldBeTrue();
            session.ItemActions.Read(controller: player).ShouldNotBeNull();
        }

        string[] kept = [.. session.Population.Leases.Where(predicate: lease => !StringComparer.Ordinal.Equals(
                x: lease.BindingId, y: victim)).Select(selector: lease => lease.SurvivorId)];
        CampDefeatTests.Slay(session: session, victims: [.. CampDefeatTests.People(session: session).Except(
                second: kept, comparer: StringComparer.Ordinal)]);
        session.Step(elapsedMilliseconds: (long)session.Definitions.RespawnDelay);
        Respawn(session: session, binding: victim).ShouldBe(expected: SuccessionStatus.Waiting);
        return session;
    }

    /// <summary>
    /// Starts a run with a paid squad on its way. One member is the survivor that the run remembers for a player who
    /// is not there.
    /// </summary>
    private static FoundationSession Squad()
    {
        FoundationSession session = RallyOrderTests.Ready();
        RallyOrderTests.Send(session: session, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
        session.Step(elapsedMilliseconds: 1000);
        CampRolesTests.Root(session: session).Campaign.Orders.ShouldHaveSingleItem().Members.ShouldContain(
                expected: "survivor-04", comparer: StringComparer.Ordinal);
        session.Persistence.Links = session.Persistence.Links.With(player: "guest-player", survivor: "survivor-04");
        return session;
    }
}

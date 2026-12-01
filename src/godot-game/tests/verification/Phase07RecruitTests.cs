using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves recruit purchases at the main building: exact terms, one basic recruit and one commit.</summary>
[Trait("Tier", "1")]
public sealed class Phase07RecruitTests
{
    /// <summary>A visible price buys one basic unassigned recruit with the buyer's carried money, once.</summary>
    [Fact]
    public void Recruit_VisiblePrice_CommitsOneBasicRecruitOnce()
    {
        FoundationSession session = Start();
        _ = Fund(session: session, amount: 12);
        FoundationSession.RunPublication before = Root(session: session);
        Recruit(session: session, sequence: 1).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        FoundationSession.RunPublication after = Root(session: session);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        RunPopulation.Survivor recruit = Phase06MeleeTests.Survivor(session: session, id: "survivor-09");
        RunWorld.Anchor stash = after.World.Anchors.Single(predicate: anchor =>
                StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId));
        recruit.PositionSubunits.ShouldBe(expected: stash.Contact.X - after.World.Origin.X);
        (recruit.Role, recruit.Health, recruit.Stamina, recruit.Hostile).ShouldBe(expected:
                (session.Definitions.InitialRole, session.Definitions.MaximumHealth,
                        session.Definitions.MaximumStamina, false));
        Unleased(session: session, survivorId: recruit.Id);
        Outfit(session: session, survivorId: recruit.Id).ShouldBe(expected:
                [("IT-11", "torso-clothing"), ("IT-12", "legs"), ("IT-17", "boots")], ignoreOrder: true);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0);
        NewEvents(before: before, after: after).ShouldBe(expected:
                [(RunCamp.EventKind.Recruited, "survivor-09"), (RunCamp.EventKind.Payment, Phase06MeleeTests.Owner)]);
        People(session: session).NextRecruitOrdinal.ShouldBe(expected: 10);
    }

    /// <summary>Exactly twelve carried money buys one recruit; eleven buys nothing.</summary>
    [Fact]
    public void Phase07_E047_ExactMoneyBuysOneBasicRecruit()
    {
        FoundationSession session = Start();
        _ = Fund(session: session, amount: 12);
        long next = session.Inventory.NextItemId;
        Recruit(session: session, sequence: 1).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0);
        session.Inventory.NextItemId.ShouldBe(expected: next + 3);
        RunInventory.Item[] owned = [.. session.Inventory.CarriedBy(survivorId: "survivor-09")];
        owned.Select(selector: item => item.DefinitionId).Order(comparer: StringComparer.Ordinal)
                .ShouldBe(expected: ["IT-11", "IT-12", "IT-17"]);
        owned.All(predicate: item => item.Location is RunInventory.Equipment).ShouldBeTrue();
        FoundationSession short11 = Start();
        _ = Fund(session: short11, amount: 11);
        FoundationSession.RunPublication root = Root(session: short11);
        Recruit(session: short11, sequence: 1).ShouldBe(expected: (RunCamp.Status.InsufficientMoney, false));
        Root(session: short11).ShouldBeSameAs(expected: root);
        Phase07PaymentTests.Carried(session: short11).ShouldBe(expected: 11);
    }

    /// <summary>A recruit spends only the buyer's money, creates nothing else and needs the 4 u reach.</summary>
    [Fact]
    public void Phase07_E048_RecruitTouchesOnlyBuyerMoneyAndNewSurvivor()
    {
        FoundationSession session = Start();
        RunInventory.Item money = Fund(session: session, amount: 12);
        _ = Fund(session: session, amount: 50, owner: "survivor-03");
        FoundationSession.RunPublication before = Root(session: session);
        Recruit(session: session, sequence: 1).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        FoundationSession.RunPublication after = Root(session: session);
        after.Inventory.Items.Where(predicate: item => item.Id < before.Inventory.NextItemId).ShouldBe(
                expected: before.Inventory.Items.Where(predicate: item => item.Id != money.Id));
        after.Population.Survivors.Where(predicate: survivor => survivor.Id is not "survivor-09")
                .ShouldBe(expected: before.Population.Survivors);
        after.Population.Leases.ShouldBe(expected: before.Population.Leases);
        Phase07SaleTests.StashMoney(session: session).ShouldBe(expected: 200);
        Phase07PaymentTests.Carried(session: session, survivorId: "survivor-03").ShouldBe(expected: 50);
        RunCampPeople.Row row = RunCampPeople.Rows(root: after).Single(predicate: item =>
                item.SurvivorId is "survivor-09");
        (row.AtMainBuilding, row.ControllerSlot).ShouldBe(expected: (true, (int?)null));
        foreach ((long offset, RunCamp.Status status) in new[]
        {
            (4000L, RunCamp.Status.Accepted), (4001L, RunCamp.Status.OutOfReach),
        })
        {
            FoundationSession edge = Start();
            _ = Fund(session: edge, amount: 12);
            Stash(session: edge, offset: offset);
            FoundationSession.RunPublication root = Root(session: edge);
            Recruit(session: edge, sequence: 1).ShouldBe(expected: (status, false), customMessage: offset.ToString(
                    provider: System.Globalization.CultureInfo.InvariantCulture));
            if (status != RunCamp.Status.Accepted)
            {
                Root(session: edge).ShouldBeSameAs(expected: root);
            }
        }
    }

    /// <summary>No money, an empty request or a dead buyer's stale control buys nothing; no waiter takes it.</summary>
    [Fact]
    public void Phase07_E049_EmptyFundsRequestOrControlBuyNothing()
    {
        FoundationSession session = Start();
        FoundationSession.RunPublication root = Root(session: session);
        Recruit(session: session, sequence: 1).ShouldBe(expected: (RunCamp.Status.InsufficientMoney, false));
        using var empty = JsonDocument.Parse(json: "{}");
        RunCampActions.Submit(session: session, controller: Phase06MeleeTests.Control(), sequence: 2,
                kind: "camp-recruit", request: empty.RootElement)
                .ShouldBe(expected: (RunCamp.Status.InvalidAction, false));
        Root(session: session).ShouldBeSameAs(expected: root);
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        _ = Fund(session: session, amount: 12);
        _ = Fund(session: session, amount: 12, owner: "survivor-02");
        Kill(session: session);
        int receipts = Receipts(session: session);
        root = Root(session: session);
        Recruit(session: session, sequence: 3).ShouldBe(expected: (RunCamp.Status.AccessLost, false));
        Root(session: session).ShouldBeSameAs(expected: root);
        Receipts(session: session).ShouldBe(expected: receipts);
        Recruit(session: session, sequence: 1, controller: guest)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        RunPopulation.Survivor recruit = Phase06MeleeTests.Survivor(session: session, id: "survivor-09");
        Unleased(session: session, survivorId: recruit.Id);
        session.UnderInventoryAuthority(action: current => current?.Succession).ShouldNotBeNull().Waiting
                .ShouldBeEmpty();
    }

    /// <summary>Recruit terms are exactly one integer price; other shapes or prices change nothing.</summary>
    [Fact]
    public void Phase07_E051_RecruitTermsAreExactIntegers()
    {
        FoundationSession session = Start();
        _ = Fund(session: session, amount: 5);
        _ = Fund(session: session, amount: 7, x: 1);
        FoundationSession.RunPublication root = Root(session: session);
        long sequence = 0;
        foreach (string json in new[]
        {
            """{"Price":12.5}""", """{"Price":"12"}""", """{}""", """{"Price":12,"Extra":0}""",
            """{"Price":12,"Price":12}""",
        })
        {
            sequence++;
            Raw(session: session, sequence: sequence, json: json)
                    .ShouldBe(expected: (RunCamp.Status.InvalidAction, false), customMessage: json);
        }

        foreach (int price in new[] { 11, 13 })
        {
            Recruit(session: session, sequence: ++sequence, price: price)
                    .ShouldBe(expected: (RunCamp.Status.StaleQuote, false));
        }

        Root(session: session).ShouldBeSameAs(expected: root);
        Recruit(session: session, sequence: ++sequence).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0);
        session.Inventory.CarriedBy(survivorId: Phase06MeleeTests.Owner).Any(predicate: item =>
                item.DefinitionId is "IT-01").ShouldBeFalse();
        RunPopulation.Survivor recruit = Phase06MeleeTests.Survivor(session: session, id: "survivor-09");
        (recruit.Health, recruit.Stamina).ShouldBe(expected: (session.Definitions.MaximumHealth,
                session.Definitions.MaximumStamina));
        foreach (RunInventory.Item item in session.Inventory.CarriedBy(survivorId: "survivor-09"))
        {
            item.Condition.ShouldBe(expected: session.Definitions.Items[item.DefinitionId].MaximumCondition);
        }
    }

    /// <summary>A repeated recruit command replays without a second recruit, also after snapshot restore.</summary>
    [Fact]
    public void Phase07_E052_RepeatedRecruitCommitsOnce()
    {
        FoundationSession session = Start();
        Assign(session: session, role: "gatherer", ids: "survivor-03");
        _ = Fund(session: session, amount: 24);
        Recruit(session: session, sequence: 1).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        FoundationSession.RunPublication root = Root(session: session);
        Recruit(session: session, sequence: 1).ShouldBe(expected: (RunCamp.Status.Accepted, true));
        Root(session: session).ShouldBeSameAs(expected: root);
        CheckOneRecruit(session: session);
        byte[] data = session.CaptureRunSnapshot();
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        Recruit(session: session, sequence: 1).ShouldBe(expected: (RunCamp.Status.Accepted, true));
        session.CaptureRunSnapshot().ShouldBe(expected: data);
        CheckOneRecruit(session: session);
        Recruit(session: session, sequence: 2).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        _ = Phase06MeleeTests.Survivor(session: session, id: "survivor-10");
        People(session: session).NextRecruitOrdinal.ShouldBe(expected: 11);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0);
    }

    /// <summary>Starts a combat session with every starting survivor at the main building.</summary>
    internal static FoundationSession Start()
    {
        return Phase07SaleTests.Start();
    }

    /// <summary>Places the stash anchor exactly at the local survivor's contact point.</summary>
    internal static void AtCamp(FoundationSession session)
    {
        Stash(session: session, offset: 0);
    }

    /// <summary>Submits one recruit purchase with the given visible price through the real camp command.</summary>
    internal static (RunCamp.Status, bool) Recruit(FoundationSession session, long sequence, int price = 12,
            RunItemActions.Controller? controller = null)
    {
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Price = price,
        });
        return RunCampActions.Submit(session: session, controller: controller ?? Phase06MeleeTests.Control(),
                sequence: sequence, kind: "camp-recruit", request: request);
    }

    /// <summary>Gives the owner one carried money stack of at most one hundred in its shirt.</summary>
    internal static RunInventory.Item Fund(FoundationSession session, int amount,
            string owner = Phase06MeleeTests.Owner, int x = 0)
    {
        amount.ShouldBeInRange(from: 1, to: 100);
        return Phase07SaleTests.Carry(session: session, definitionId: "IT-01", quantity: amount, owner: owner, x: x);
    }

    /// <summary>Edits the captured run snapshot and restores it into the same session.</summary>
    internal static void Edit(FoundationSession session, Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        edit(obj: root);
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()), error: out string? error)
                .ShouldBeTrue(customMessage: error);
    }

    /// <summary>Sets the role of each named population survivor.</summary>
    internal static void Assign(FoundationSession session, string role, params string[] ids)
    {
        Edit(session: session, edit: root =>
        {
            foreach (JsonNode? row in Survivors(root: root))
            {
                if (ids.Contains(value: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(),
                        comparer: StringComparer.Ordinal))
                {
                    row["Role"] = role;
                }
            }
        });
    }

    /// <summary>Adds clones of the last ordinary survivor with the next canonical IDs and moves the counter.</summary>
    internal static void Grow(FoundationSession session, int count, string role)
    {
        Edit(session: session, edit: root =>
        {
            JsonArray survivors = Survivors(root: root);
            JsonNode template = survivors.Last(predicate: row =>
                    !row.ShouldNotBeNull()["Hostile"].ShouldNotBeNull().GetValue<bool>()).ShouldNotBeNull();
            JsonObject people = Phase07CampSeamTests.Section(root: root, name: "People");
            long next = people["NextRecruitOrdinal"].ShouldNotBeNull().GetValue<long>();
            for (int index = 0; index < count; index++)
            {
                JsonNode clone = template.DeepClone();
                clone["Id"] = RunPopulation.SurvivorId(ordinal: next + index);
                clone["Role"] = role;
                survivors.Add(item: clone);
            }

            people["NextRecruitOrdinal"] = next + count;
        });
    }

    /// <summary>Sets one survivor's position in subunits.</summary>
    internal static void Place(FoundationSession session, string id, long position)
    {
        Edit(session: session, edit: root => Row(root: root, id: id)["Position"] = position);
    }

    /// <summary>Finds one population survivor row in a parsed snapshot.</summary>
    internal static JsonNode Row(JsonObject root, string id)
    {
        return Survivors(root: root).Single(predicate: row => StringComparer.Ordinal.Equals(
                x: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(), y: id)).ShouldNotBeNull();
    }

    /// <summary>Reads the committed camp people state.</summary>
    internal static RunCampPeople.State People(FoundationSession session)
    {
        return Root(session: session).Camp.People;
    }

    /// <summary>Reads the current publication.</summary>
    internal static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session);
    }

    /// <summary>Kills the named survivors, the local one by default, with an armed hostile named enemy.</summary>
    internal static void Kill(FoundationSession session, params string[] victims)
    {
        string[] dead = victims.Length == 0 ? [Phase06MeleeTests.Owner] : victims;
        Phase06MeleeTests.Enemy(session: session, id: "enemy",
                x: Phase06MeleeTests.Survivor(session: session, id: dead[0]).PositionSubunits + 500);
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand", owner: "enemy");
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand", owner: "enemy");
        foreach (string victim in dead)
        {
            session.TryUpdateVitals(survivorId: victim, health: 1, stamina: 100).ShouldBeTrue();
        }

        session.AttackUncontrolled(survivorId: "enemy", sequence: 1).Hits.Count(predicate: hit => hit.Lethal)
                .ShouldBe(expected: dead.Length);
    }

    /// <summary>Moves one survivor six units beyond the camp's far side and kills it there alone.</summary>
    internal static void KillAlone(FoundationSession session, string victim)
    {
        Place(session: session, id: victim, position: RunPopulation.StartingPosition - 6000);
        Kill(session: session, victims: victim);
    }

    /// <summary>Lists the events appended between two publications.</summary>
    internal static (RunCamp.EventKind kind, string subject)[] NewEvents(FoundationSession.RunPublication before,
            FoundationSession.RunPublication after)
    {
        return [.. after.Camp.Events.Where(predicate: item => item.Sequence >= before.Camp.NextEventSequence)
                .Select(selector: item => (item.Kind, item.Subject))];
    }

    /// <summary>Moves the stash anchor the given subunits beyond the local survivor's contact point.</summary>
    internal static void Stash(FoundationSession session, long offset)
    {
        RunWorld world = Root(session: session).World;
        RunWorld.Point contact = world.ActorContact(survivor: Phase06MeleeTests.Survivor(session: session));
        var target = new RunWorld.Point(x: contact.X + offset, y: contact.Y);
        if (world.Anchors.Any(predicate: anchor => StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId)
                && anchor.Contact == target))
        {
            return;
        }

        session.TryReplaceRunWorld(candidate: world.WithAnchors(anchors: [.. world.Anchors.Select(selector: anchor =>
                StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId)
                        ? new RunWorld.Anchor(id: anchor.Id, contact: target, kind: anchor.Kind) : anchor)]))
                .ShouldBeTrue();
    }

    /// <summary>Asserts that no lease controls the survivor.</summary>
    internal static void Unleased(FoundationSession session, string survivorId)
    {
        session.Population.Leases.ShouldNotContain(elementPredicate: lease =>
                StringComparer.Ordinal.Equals(x: lease.SurvivorId, y: survivorId));
    }

    private static (string definition, string slot)[] Outfit(FoundationSession session, string survivorId)
    {
        return [.. session.Inventory.CarriedBy(survivorId: survivorId).Select(selector: item => (item.DefinitionId,
                item.Location is RunInventory.Equipment equipment ? equipment.Slot : string.Empty))];
    }

    private static void CheckOneRecruit(FoundationSession session)
    {
        session.Population.Survivors.Count(predicate: survivor => survivor.Id is "survivor-09" or "survivor-10")
                .ShouldBe(expected: 1);
        People(session: session).NextRecruitOrdinal.ShouldBe(expected: 10);
        Phase07SaleTests.Events(session: session).Select(selector: item => item.Kind).ShouldBe(expected:
                [RunCamp.EventKind.Recruited, RunCamp.EventKind.Payment]);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 12);
    }

    private static (RunCamp.Status, bool) Raw(FoundationSession session, long sequence, string json)
    {
        using var request = JsonDocument.Parse(json: json);
        return RunCampActions.Submit(session: session, controller: Phase06MeleeTests.Control(), sequence: sequence,
                kind: "camp-recruit", request: request.RootElement);
    }

    private static int Receipts(FoundationSession session)
    {
        return JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull()["CampReceipts"]
                .ShouldNotBeNull().AsArray().Count;
    }

    private static JsonArray Survivors(JsonObject root)
    {
        return root["Population"].ShouldNotBeNull()["Survivors"].ShouldNotBeNull().AsArray();
    }
}

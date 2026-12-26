using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves recruit purchases at the main building: exact terms, one basic recruit and one commit.</summary>
[Trait("Tier", "1")]
public sealed class CampRecruitTests
{
    /// <summary>A visible price buys one basic unassigned recruit with the buyer's carried money, once.</summary>
    [Fact]
    public void Recruit_VisiblePrice_CommitsOneBasicRecruitOnce()
    {
        FoundationSession session = Roomy();
        _ = Fund(session: session, amount: 12);
        RunPublication before = Root(session: session);
        Recruit(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunPublication after = Root(session: session);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        RunSurvivor recruit = SurvivorsMeleeTests.Survivor(session: session, id: "survivor-07");
        WorldAnchor stash = after.World.Anchors.Single(predicate: anchor =>
                StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId));
        recruit.PositionSubunits.ShouldBe(expected: stash.Contact.X - after.World.Origin.X);
        (recruit.Role, recruit.Health, recruit.Stamina, recruit.Hostile).ShouldBe(expected:
                (session.Definitions.InitialRole, session.Definitions.MaximumHealth,
                        session.Definitions.MaximumStamina, false));
        Unleased(session: session, survivorId: recruit.Id);
        Outfit(session: session, survivorId: recruit.Id).ShouldBe(expected:
                [("IT-11", "torso-clothing"), ("IT-12", "legs"), ("IT-17", "boots")], ignoreOrder: true);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        NewEvents(before: before, after: after).ShouldBe(expected:
                [(CampEventKind.Recruited, "survivor-07"), (CampEventKind.Payment, SurvivorsMeleeTests.Owner)]);
        People(session: session).NextRecruitOrdinal.ShouldBe(expected: 8);
    }

    /// <summary>Exactly twelve carried money buys one recruit; eleven buys nothing.</summary>
    [Fact]
    public void Phase07_E047_ExactMoneyBuysOneBasicRecruit()
    {
        FoundationSession session = Roomy();
        _ = Fund(session: session, amount: 12);
        long next = session.Inventory.NextItemId;
        Recruit(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        session.Inventory.NextItemId.ShouldBe(expected: next + 3);
        InventoryItem[] owned = [.. session.Inventory.CarriedBy(survivorId: "survivor-07")];
        owned.Select(selector: item => item.DefinitionId).Order(comparer: StringComparer.Ordinal)
                .ShouldBe(expected: ["IT-11", "IT-12", "IT-17"]);
        owned.All(predicate: item => item.Location is Equipment).ShouldBeTrue();
        FoundationSession short11 = Roomy();
        _ = Fund(session: short11, amount: 11);
        RunPublication root = Root(session: short11);
        Recruit(session: short11, sequence: 1).ShouldBe(expected: (CampActionStatus.InsufficientMoney, false));
        Root(session: short11).ShouldBeSameAs(expected: root);
        CampPaymentTests.Carried(session: short11).ShouldBe(expected: 11);
    }

    /// <summary>A recruit spends only the buyer's money, creates nothing else and needs the 4 u reach.</summary>
    [Fact]
    public void Phase07_E048_RecruitTouchesOnlyBuyerMoneyAndNewSurvivor()
    {
        FoundationSession session = Roomy();
        InventoryItem money = Fund(session: session, amount: 12);
        _ = Fund(session: session, amount: 50, owner: "survivor-03");
        RunPublication before = Root(session: session);
        Recruit(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunPublication after = Root(session: session);
        after.Inventory.Items.Where(predicate: item => item.Id < before.Inventory.NextItemId).ShouldBe(
                expected: before.Inventory.Items.Where(predicate: item => item.Id != money.Id));
        after.Population.Survivors.Where(predicate: survivor => survivor.Id is not "survivor-07")
                .ShouldBe(expected: Reaching(before: before));
        after.Population.Leases.ShouldBe(expected: before.Population.Leases);
        CampSaleTests.StashMoney(session: session).ShouldBe(expected: 2000);
        CampPaymentTests.Carried(session: session, survivorId: "survivor-03").ShouldBe(expected: 50);
        CampPeopleRow row = RunCampPeople.Rows(root: after).Single(predicate: item =>
                item.SurvivorId is "survivor-07");
        (row.AtMainBuilding, row.ControllerSlot).ShouldBe(expected: (true, (int?)null));
        foreach ((long offset, CampActionStatus status) in new[]
        {
            (4000L, CampActionStatus.Accepted), (4001L, CampActionStatus.OutOfReach),
        })
        {
            FoundationSession edge = Roomy();
            _ = Fund(session: edge, amount: 12);
            Stash(session: edge, offset: offset);
            RunPublication root = Root(session: edge);
            Recruit(session: edge, sequence: 1).ShouldBe(expected: (status, false), customMessage: offset.ToString(
                    provider: System.Globalization.CultureInfo.InvariantCulture));
            if (status != CampActionStatus.Accepted)
            {
                Root(session: edge).ShouldBeSameAs(expected: root);
            }
        }
    }

    /// <summary>No money, an empty request or a dead buyer's stale control buys nothing; no waiter takes it.</summary>
    [Fact]
    public void Phase07_E049_EmptyFundsRequestOrControlBuyNothing()
    {
        FoundationSession session = Roomy();
        RunPublication root = Root(session: session);
        Recruit(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.InsufficientMoney, false));
        using var empty = JsonDocument.Parse(json: "{}");
        RunCampActions.Submit(session: session, controller: SurvivorsMeleeTests.Control(), sequence: 2,
                kind: "camp-recruit", request: empty.RootElement)
                .ShouldBe(expected: (CampActionStatus.InvalidAction, false));
        Root(session: session).ShouldBeSameAs(expected: root);
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        _ = Fund(session: session, amount: 12);
        _ = Fund(session: session, amount: 12, owner: "survivor-02");
        Kill(session: session);
        int receipts = Receipts(session: session);
        root = Root(session: session);
        Recruit(session: session, sequence: 3).ShouldBe(expected: (CampActionStatus.AccessLost, false));
        Root(session: session).ShouldBeSameAs(expected: root);
        Receipts(session: session).ShouldBe(expected: receipts);
        Recruit(session: session, sequence: 1, controller: guest)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunSurvivor recruit = SurvivorsMeleeTests.Survivor(session: session, id: "survivor-07");
        Unleased(session: session, survivorId: recruit.Id);
        session.UnderInventoryAuthority(action: current => current?.Succession).ShouldNotBeNull().Waiting
                .ShouldBeEmpty();
    }

    /// <summary>Recruit terms are exactly one integer price; other shapes or prices change nothing.</summary>
    [Fact]
    public void Phase07_E051_RecruitTermsAreExactIntegers()
    {
        FoundationSession session = Roomy();
        _ = Fund(session: session, amount: 5);
        _ = Fund(session: session, amount: 7, x: 1);
        RunPublication root = Root(session: session);
        long sequence = 0;
        foreach (string json in new[]
        {
            """{"Price":12.5}""", """{"Price":"12"}""", """{}""", """{"Price":12,"Extra":0}""",
            """{"Price":12,"Price":12}""",
        })
        {
            sequence++;
            Raw(session: session, sequence: sequence, json: json)
                    .ShouldBe(expected: (CampActionStatus.InvalidAction, false), customMessage: json);
        }

        foreach (int price in new[] { 11, 13 })
        {
            Recruit(session: session, sequence: ++sequence, price: price)
                    .ShouldBe(expected: (CampActionStatus.StaleQuote, false));
        }

        Root(session: session).ShouldBeSameAs(expected: root);
        Recruit(session: session, sequence: ++sequence).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        session.Inventory.CarriedBy(survivorId: SurvivorsMeleeTests.Owner).Any(predicate: item =>
                item.DefinitionId is "IT-01").ShouldBeFalse();
        RunSurvivor recruit = SurvivorsMeleeTests.Survivor(session: session, id: "survivor-07");
        (recruit.Health, recruit.Stamina).ShouldBe(expected: (session.Definitions.MaximumHealth,
                session.Definitions.MaximumStamina));
        foreach (InventoryItem item in session.Inventory.CarriedBy(survivorId: "survivor-07"))
        {
            item.Condition.ShouldBe(expected: session.Definitions.Items[item.DefinitionId].MaximumCondition);
        }
    }

    /// <summary>A repeated recruit command replays without a second recruit, also after snapshot restore.</summary>
    [Fact]
    public void Phase07_E052_RepeatedRecruitCommitsOnce()
    {
        FoundationSession session = Roomy();
        _ = Fund(session: session, amount: 24);
        Recruit(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunPublication root = Root(session: session);
        Recruit(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, true));
        Root(session: session).ShouldBeSameAs(expected: root);
        CheckOneRecruit(session: session);
        byte[] data = session.CaptureRunSnapshot();
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        Recruit(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, true));
        session.CaptureRunSnapshot().ShouldBe(expected: data);
        CheckOneRecruit(session: session);
        Recruit(session: session, sequence: 2).ShouldBe(expected: (CampActionStatus.Accepted, false));
        _ = SurvivorsMeleeTests.Survivor(session: session, id: "survivor-08");
        People(session: session).NextRecruitOrdinal.ShouldBe(expected: 9);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
    }

    /// <summary>Recruit IDs follow the persisted counter in commit order; waiting players take them in turn.</summary>
    [Fact]
    public void Phase07_E050_RecruitIdsAndRespawnsFollowOneOrder()
    {
        FoundationSession session = Roomy();
        _ = Fund(session: session, amount: 36);
        for (long sequence = 1; sequence <= 3; sequence++)
        {
            RunPublication before = Root(session: session);
            Recruit(session: session, sequence: sequence).ShouldBe(expected: (CampActionStatus.Accepted, false));
            NewEvents(before: before, after: Root(session: session))[0].ShouldBe(expected:
                    (CampEventKind.Recruited, RunPopulation.SurvivorId(ordinal: 6 + sequence)));
        }

        FoundationSession seeded = Roomy();
        Edit(session: seeded, edit: root =>
                CampSeamTests.Section(root: root, name: "People")["NextRecruitOrdinal"] = 99);
        _ = Fund(session: seeded, amount: 24);
        Recruit(session: seeded, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Recruit(session: seeded, sequence: 2).ShouldBe(expected: (CampActionStatus.Accepted, false));
        string[] order = [.. seeded.Population.Survivors.Select(selector: survivor => survivor.Id)];
        order[^3..].ShouldBe(expected: ["survivor-06", "survivor-100", "survivor-99"]);
        byte[] data = seeded.CaptureRunSnapshot();
        FoundationSession restored = CampSeamTests.Load(data: data);
        restored.Population.Survivors.Select(selector: survivor => survivor.Id).ShouldBe(expected: order);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
        CampProjections.SurvivorOrdinal(survivorId: "survivor-100").ShouldBe(expected: 100);
        People(session: seeded).NextRecruitOrdinal.ShouldBe(expected: 101);
        CheckRespawnOrder();
    }

    /// <summary>Host and guest racing for the last place, or the last of the total cap, admit one recruit.</summary>
    [Fact]
    public async Task Phase07_E053_LastPlaceRaceAdmitsOneRecruit()
    {
        FoundationSession places = Start();
        MainTier(session: places, tier: 2);
        Grow(session: places, count: 1, role: "unassigned");
        await Race(session: places);
        FoundationSession cap = Capped(cap: 10);
        CampCrew.Building(session: cap, kind: SiteKind.Barracks);
        Grow(session: cap, count: 3, role: "unassigned");
        await Race(session: cap);
    }

    /// <summary>Starts a combat session with every starting survivor at the main building. The camp is full.</summary>
    internal static FoundationSession Start()
    {
        return CampSaleTests.Start();
    }

    /// <summary>Starts the same session with a main building of level 3, so four recruits find a place.</summary>
    internal static FoundationSession Roomy()
    {
        FoundationSession session = Start();
        MainTier(session: session, tier: 3);
        return session;
    }

    /// <summary>Starts a combat session of the given survivor count with the initial role, at camp.</summary>
    internal static FoundationSession Small(int count)
    {
        RunDefinitions baseline = RunDefinitions.Default;
        var start = new StartSettings(survivorCount: count, playerLimit: 4, role: baseline.InitialRole,
                outfit: baseline.StartingOutfit, stash: []);
        var vitals = new SurvivorSettings(maximumHealth: 100, maximumStamina: 100,
                refugeUnits: 12, dangerUnits: 12);
        var inventory = new InventorySettings(stashGrid: baseline.StashGrid,
                maximumContainerLevels: 3, quickSlotCount: 4, localUnits: 3, stashUnits: 4);
        var definitions = new RunDefinitions(start: start, survivors: vitals, inventory: inventory,
                items: baseline.Items, food: baseline.Food, combat: baseline.Combat);
        var session = new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor", secret: "combat",
                world: RunWorld.Foundation, definitions: definitions);
        AtCamp(session: session);
        return session;
    }

    /// <summary>
    /// Starts a combat session from the packaged content with a lower total cap, at camp. The cap is 10 or more: the
    /// last level of the main building has 10 places, and the content refuses a lower cap.
    /// </summary>
    internal static FoundationSession Capped(int cap)
    {
        string text = cap.ToString(provider: System.Globalization.CultureInfo.InvariantCulture);
        var session = FoundationSession.CreateFromResources(sessionId: "combat", playerId: "host",
                actorId: "actor", secret: "combat", read: (path, limit) =>
                {
                    string content = Encoding.UTF8.GetString(bytes: SurvivorsLoadTests.Resource(path: path,
                            limit: limit));
                    string capped = content.Replace(oldValue: "\"recruitedSurvivorCap\": 100",
                            newValue: "\"recruitedSurvivorCap\": " + text, comparisonType: StringComparison.Ordinal)
                            .Replace(oldValue: "\"populationCap\": 100", newValue: "\"populationCap\": " + text,
                                    comparisonType: StringComparison.Ordinal);
                    return Encoding.UTF8.GetBytes(s: capped);
                });
        AtCamp(session: session);
        return session;
    }

    /// <summary>Seeds the completed tier of the camp Main structure, optionally with a pending upgrade.</summary>
    internal static void MainTier(FoundationSession session, int tier, int? upgradeTo = null)
    {
        Edit(session: session, edit: root =>
        {
            JsonArray structures = CampSeamTests.Rows(root: root, section: "Sites", name: "Structures");
            JsonNode? main = structures.FirstOrDefault(predicate: row =>
                    row.ShouldNotBeNull()["Kind"].ShouldNotBeNull().GetValue<int>() == (int)SiteKind.Main);
            if (main is null)
            {
                main = JsonNode.Parse(json: """{"Id":"main","Kind":0,"Side":2,"X":0,"Order":null}""")
                        .ShouldNotBeNull();
                structures.Add(item: main);
            }

            main["CompletedTier"] = tier;
            main["LastCompletedTier"] = tier;
            main["Order"] = upgradeTo is not { } target ? null : JsonNode.Parse(json: FormattableString.Invariant(
                    formattable: $$"""
                            {"Kind":1,"TargetTier":{{target}},"Paid":0,"WorkTotal":null,"WorkDone":0,
                            "Contributors":[],"AcceptedAt":0}
                            """));
        });
    }

    /// <summary>Places the stash anchor exactly at the local survivor's contact point.</summary>
    internal static void AtCamp(FoundationSession session)
    {
        Stash(session: session, offset: 0);
    }

    /// <summary>Submits one recruit purchase with the given visible price through the real camp command.</summary>
    internal static (CampActionStatus, bool) Recruit(FoundationSession session, long sequence, int price = 12,
            ItemActionController? controller = null)
    {
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Price = price,
        });
        return RunCampActions.Submit(session: session, controller: controller ?? SurvivorsMeleeTests.Control(),
                sequence: sequence, kind: "camp-recruit", request: request);
    }

    /// <summary>Gives the owner one carried money stack of at most one hundred in its shirt.</summary>
    internal static InventoryItem Fund(FoundationSession session, int amount,
            string owner = SurvivorsMeleeTests.Owner, int x = 0)
    {
        amount.ShouldBeInRange(from: 1, to: 100);
        return CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: amount, owner: owner, x: x);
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
            JsonObject people = CampSeamTests.Section(root: root, name: "People");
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
    internal static CampPeopleState People(FoundationSession session)
    {
        return Root(session: session).Camp.People;
    }

    /// <summary>
    /// Gets the survivors after an accepted camp action: the buyer reaches out, and nobody else changes.
    /// </summary>
    internal static RunSurvivor[] Reaching(RunPublication before)
    {
        return [.. before.Population.Survivors.Select(selector: survivor => survivor.Id is SurvivorsMeleeTests.Owner
                ? survivor with { ReachAt = before.ElapsedMilliseconds } : survivor)];
    }

    /// <summary>Reads the current publication.</summary>
    internal static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    /// <summary>Kills the named survivors, the local one by default, with an armed hostile named enemy.</summary>
    internal static void Kill(FoundationSession session, params string[] victims)
    {
        string[] dead = victims.Length == 0 ? [SurvivorsMeleeTests.Owner] : victims;
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy",
                x: SurvivorsMeleeTests.Survivor(session: session, id: dead[0]).PositionSubunits + 500);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand", owner: "enemy");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand", owner: "enemy");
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
    internal static (CampEventKind kind, string subject)[] NewEvents(RunPublication before,
            RunPublication after)
    {
        return [.. after.Camp.Events.Where(predicate: item => item.Sequence >= before.Camp.NextEventSequence)
                .Select(selector: item => (item.Kind, item.Subject))];
    }

    /// <summary>Moves the stash anchor the given subunits beyond the local survivor's contact point.</summary>
    internal static void Stash(FoundationSession session, long offset)
    {
        RunWorld world = Root(session: session).World;
        WorldPoint contact = world.ActorContact(survivor: SurvivorsMeleeTests.Survivor(session: session));
        var target = new WorldPoint(x: contact.X + offset, y: contact.Y);
        if (world.Anchors.Any(predicate: anchor => StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId)
                && anchor.Contact == target))
        {
            return;
        }

        session.TryReplaceRunWorld(candidate: world.WithAnchors(anchors: [.. world.Anchors.Select(selector: anchor =>
                StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId)
                        ? new WorldAnchor(id: anchor.Id, contact: target, kind: anchor.Kind) : anchor)]))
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
                item.Location is Equipment equipment ? equipment.Slot : string.Empty))];
    }

    private static void CheckOneRecruit(FoundationSession session)
    {
        session.Population.Survivors.Count(predicate: survivor => survivor.Id is "survivor-07" or "survivor-08")
                .ShouldBe(expected: 1);
        People(session: session).NextRecruitOrdinal.ShouldBe(expected: 8);
        CampSaleTests.Events(session: session).Select(selector: item => item.Kind).ShouldBe(expected:
                [CampEventKind.Recruited, CampEventKind.Payment]);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 12);
    }

    private static void CheckRespawnOrder()
    {
        FoundationSession session = Small(count: 3);
        _ = SurvivorsDeathTests.Join(session: session);
        ItemActionController third = SurvivorsDeathTests.Join(session: session, binding: "third");
        _ = Fund(session: session, amount: 24, owner: "survivor-03");
        Kill(session: session, victims: [SurvivorsMeleeTests.Owner, "survivor-02"]);
        session.Step(elapsedMilliseconds: 1000);
        Respawn(session: session, binding: "guest").Status.ShouldBe(expected: SuccessionStatus.Waiting);
        session.Step(elapsedMilliseconds: 1);
        Respawn(session: session, binding: "local").Status.ShouldBe(expected: SuccessionStatus.Waiting);
        long generation = session.Population.LastControlGeneration;
        Recruit(session: session, sequence: 1, controller: third)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Control(session: session, binding: "guest").ShouldBe(expected: ("survivor-04", (long?)(generation + 1)));
        session.ReadSuccession(bindingId: "local").ShouldNotBeNull().Status
                .ShouldBe(expected: SuccessionStatus.Waiting);
        Recruit(session: session, sequence: 2, controller: third)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Control(session: session, binding: "local").ShouldBe(expected: ("survivor-05", (long?)(generation + 2)));
        Control(session: session, binding: "guest").ShouldBe(expected: ("survivor-04", (long?)(generation + 1)));
        session.UnderInventoryAuthority(action: current => current?.Succession).ShouldNotBeNull().Waiting
                .ShouldBeEmpty();
    }

    private static (string? survivor, long? generation) Control(FoundationSession session, string binding)
    {
        SuccessionView view = session.ReadSuccession(bindingId: binding).ShouldNotBeNull();
        return (view.SurvivorId, view.Generation);
    }

    private static SuccessionOutcome Respawn(FoundationSession session, string binding)
    {
        long death = session.ReadSuccession(bindingId: binding).ShouldNotBeNull().DeathGeneration
                .GetValueOrDefault();
        return session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: binding,
                deathGeneration: death, sequence: 1)]).Single();
    }

    private static async Task Race(FoundationSession session)
    {
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        _ = Fund(session: session, amount: 12);
        _ = Fund(session: session, amount: 12, owner: "survivor-02");
        session.CanReach(bindingId: "guest", kind: WorldAccess.Stash, targetId: RunWorld.StashId).ShouldBeTrue();
        RunPublication before = Root(session: session);
        Task<(CampActionStatus, bool)> host = Task.Run(function: () => Recruit(session: session, sequence: 1));
        Task<(CampActionStatus, bool)> other = Task.Run(function: () => Recruit(session: session, sequence: 1,
                controller: guest));
        (CampActionStatus, bool)[] results = await Task.WhenAll(tasks: [host, other]);
        results.Select(selector: result => result.Item1).ShouldBe(expected:
                [CampActionStatus.Accepted, CampActionStatus.PopulationLimit], ignoreOrder: true);
        bool hostWon = results[0].Item1 == CampActionStatus.Accepted;
        CampPaymentTests.Carried(session: session, survivorId: hostWon ? "survivor-02" : SurvivorsMeleeTests.Owner)
                .ShouldBe(expected: 12);
        CampPaymentTests.Carried(session: session, survivorId: hostWon ? SurvivorsMeleeTests.Owner : "survivor-02")
                .ShouldBe(expected: 0);
        session.Population.Survivors.Length.ShouldBe(expected: before.Population.Survivors.Length + 1);
        NewEvents(before: before, after: Root(session: session)).Select(selector: item => item.kind)
                .ShouldBe(expected: [CampEventKind.Recruited, CampEventKind.Payment]);
    }

    private static (CampActionStatus, bool) Raw(FoundationSession session, long sequence, string json)
    {
        using var request = JsonDocument.Parse(json: json);
        return RunCampActions.Submit(session: session, controller: SurvivorsMeleeTests.Control(), sequence: sequence,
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

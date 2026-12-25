using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that each zombie type plays with its own numbers and that everybody else keeps the common ones.
/// </summary>
[Trait("Tier", "1")]
public sealed class ZombieArchetypeTests
{
    /// <summary>
    /// A brute hits with its own fists and rhythm, is seen where it stands and survives a restore. It would also strike
    /// by itself in a step, so the first step is empty and its target is gone when the last cooldown ends.
    /// </summary>
    [Fact]
    public void ZombieTracer_Brute_StrikesFollowsAndRestores()
    {
        FoundationSession session = CampaignRootTests.Authored();
        CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: Target, x: -5000));
        string brute = Zombie(session: session, archetype: "brute", x: -3900);
        brute.ShouldBe(expected: "zombie-000001");
        CampOrderTests.Seed(session: session, edit: root => Contact(root: root, id: brute)["X"] = 9100);
        SurvivorsDeathTests.Join(session: session).BindingId.ShouldBe(expected: "guest");
        RunSurvivor body = Body(session: session, id: brute);
        (body.Health, body.Stamina, body.PositionSubunitsExact).ShouldBe(expected: (240m, 100m, -3900m));
        ContactOf(session: session, id: brute).ShouldBe(expected: new WorldPoint(x: 9100, y: 0));

        session.Step(elapsedMilliseconds: 0);
        ContactOf(session: session, id: brute).ShouldBe(expected: new WorldPoint(x: 4100, y: 0));
        decimal before = Body(session: session, id: Target).Health;
        session.AttackUncontrolled(survivorId: brute, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session, id: Target).Health.ShouldBe(expected: before - 22);
        Body(session: session, id: brute).Stamina.ShouldBe(expected: 97);
        byte[] captured = session.CaptureRunSnapshot();
        CampSeamTests.Load(data: captured).CaptureRunSnapshot().ShouldBe(expected: captured);

        session.Step(elapsedMilliseconds: 1599);
        session.AttackUncontrolled(survivorId: brute, sequence: 2).Status.ShouldBe(expected: CombatStatus.Cooldown);
        CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: Target, x: -8000));
        session.Step(elapsedMilliseconds: 1);
        session.AttackUncontrolled(survivorId: brute, sequence: 3).Status.ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>
    /// Only a contact that differs from its living body is replaced, in its place in the list. A contact without a
    /// living body stays, and without a difference the same candidate comes back.
    /// </summary>
    [Fact]
    public void Contacts_OnlyDifferingOnes_AreReplaced()
    {
        FoundationSession session = CampaignRootTests.Authored();
        string first = Zombie(session: session, archetype: "shambler", x: 100_000);
        string second = Zombie(session: session, archetype: "runner", x: 120_000.5m);
        CampBundle settled = RunCampPolicy.Of(root: CampSafetyTests.Root(session: session));
        HostileContacts.Follow(candidate: settled).ShouldBeSameAs(expected: settled);

        WorldHostile loose = CampSafetyTests.Stand(x: 5);
        var fallen = new WorldHostile(id: "fallen", contact: new WorldPoint(x: 6, y: 7));
        RunSurvivor corpse = Body(session: session, id: first) with
        {
            Id = fallen.Id,
            Health = 0,
        };
        var wrong = new WorldHostile(id: second, contact: new WorldPoint(x: 0, y: 0));
        var right = new WorldHostile(id: first, contact: ContactOf(session: session, id: first));
        CampBundle quiet = With(bundle: settled, population: settled.Population.Add(survivor: corpse),
                hostiles: [loose, right, fallen]);
        HostileContacts.Follow(candidate: quiet).ShouldBeSameAs(expected: quiet);

        CampBundle followed = HostileContacts.Follow(candidate: With(bundle: quiet, population: quiet.Population,
                hostiles: [loose, wrong, fallen, right]));
        followed.World.Hostiles.ShouldBe(expected:
        [
            loose, new WorldHostile(id: second, contact: new WorldPoint(x: 128_000, y: 0)), fallen, right,
        ]);
        followed.Population.ShouldBeSameAs(expected: quiet.Population);
        followed.Inventory.ShouldBeSameAs(expected: quiet.Inventory);
        followed.Camp.ShouldBeSameAs(expected: quiet.Camp);
        followed.Combat.ShouldBeSameAs(expected: quiet.Combat);
    }

    /// <summary>
    /// Each type covers its own distance in a second, also when it is asked to sprint, and the traced motion ends at
    /// the same place.
    /// </summary>
    [Theory]
    [InlineData("shambler", 1500)]
    [InlineData("runner", 2700)]
    [InlineData("brute", 1000)]
    [InlineData("armored", 1300)]
    [InlineData("spitter", 1200)]
    [InlineData("archer", 1400)]
    [InlineData("bloater", 1000)]
    public void Archetype_EachRow_WalksItsOwnSpeed(string archetype, int distance)
    {
        RunPublication root = CampSafetyTests.Root(session: CampaignRootTests.Authored());
        RunSurvivor zombie = Walker(role: archetype);
        Walk(root: root, walker: zombie, inventory: root.Inventory).ShouldBe(expected: distance);
        Walk(root: root, walker: zombie, inventory: root.Inventory, sprint: true).ShouldBe(expected: distance);
    }

    /// <summary>The common load factor acts on the speed of the type.</summary>
    [Fact]
    public void Archetype_WithASevereLoad_IsSlowedLikeEverybody()
    {
        RunPublication root = CampSafetyTests.Root(session: CampaignRootTests.Authored());
        RunInventory loaded = root.Inventory.WithItems(items: root.Inventory.Items.Add(item: new InventoryItem(
                id: root.Inventory.NextItemId, definitionId: "IT-20", quantity: 5, condition: 200,
                location: new Equipment(survivorId: "walker", slot: "body-armor"), storageGrid: null)));
        Walk(root: root, walker: Walker(role: "runner"), inventory: loaded).ShouldBe(expected: 1485);
    }

    /// <summary>A person and a stand-in keep the common speeds, also when the role of a person names a type.</summary>
    [Theory]
    [InlineData("unassigned", false)]
    [InlineData("brute", false)]
    [InlineData("hostile", true)]
    [InlineData("Brute", true)]
    public void Profile_EverybodyElse_KeepsTheCommonNumbers(string role, bool hostile)
    {
        RunPublication root = CampSafetyTests.Root(session: CampaignRootTests.Authored());
        RunSurvivor walker = Walker(role: role) with { Hostile = hostile };
        Walk(root: root, walker: walker, inventory: root.Inventory).ShouldBe(expected: 3000);
        Walk(root: root, walker: walker, inventory: root.Inventory, sprint: true).ShouldBe(expected: 5000);
        ActorProfile.Of(definitions: root.Definitions, survivor: walker).ShouldBe(expected: new ActorProfile(
                maximumHealth: 100, walkSpeed: 3, sprintSpeed: 5, maximumStamina: 100, staminaPerSecond: 14,
                staminaDelay: 500, fists: root.Definitions.Combat.Fists, weaponFactor: 1));
    }

    /// <summary>
    /// One long step, many short ones and a restore in between give the same place, stamina and contact. A brute
    /// walks 1 u in a second with empty pockets, so 1,500 ms bring it 1,500 subunits nearer to the camp on its left.
    /// A zombie gets 12 stamina in a second and a person 14, both from 500 ms after the last spend.
    /// </summary>
    [Fact]
    public void Archetype_Partition_GivesTheSamePositionAndStamina()
    {
        FoundationSession whole = Tired();
        whole.Step(elapsedMilliseconds: 1500);
        FoundationSession sliced = Tired();
        FoundationSession restored = Tired();
        for (int step = 0; step < 15; step++)
        {
            if (step == 7)
            {
                restored = CampSeamTests.Load(data: restored.CaptureRunSnapshot());
            }

            sliced.Step(elapsedMilliseconds: 100);
            restored.Step(elapsedMilliseconds: 100);
        }

        const string Brute = "zombie-000001";
        foreach (FoundationSession session in new[] { whole, sliced, restored })
        {
            RunSurvivor body = Body(session: session, id: Brute);
            (body.Stamina, body.PositionSubunitsExact).ShouldBe(expected: (62m, 98_500m));
            ContactOf(session: session, id: Brute).ShouldBe(expected: new WorldPoint(x: 106_500, y: 0));
            Body(session: session, id: Target).Stamina.ShouldBe(expected: 64);
        }

        RunPublication root = CampSafetyTests.Root(session: whole);
        RunSurvivor walker = Walker(role: "runner") with { Stamina = 50, LastStaminaSpend = 0 };
        RunSurvivor once = Advance(root: root, walker: walker, inventory: root.Inventory, from: 0, to: 1000);
        for (int step = 0; step < 10; step++)
        {
            walker = Advance(root: root, walker: walker, inventory: root.Inventory, from: step * 100,
                    to: (step + 1) * 100);
        }

        (walker.PositionSubunitsExact, walker.Stamina).ShouldBe(expected: (2700m, 56m));
        (once.PositionSubunitsExact, once.Stamina).ShouldBe(expected: (2700m, 56m));
    }

    /// <summary>
    /// The factor of a type acts exactly on the damage of its weapon and its arrow, and never on its own fists. The
    /// armor rule gets the number without a rounding.
    /// </summary>
    [Fact]
    public void Phase08_E027_MultipliersStayExact()
    {
        Strike(archetype: "runner", item: "IT-03").Raw.ShouldBe(expected: 9.0m);
        Strike(archetype: "brute", item: "IT-05").Raw.ShouldBe(expected: 35.1m);
        Strike(archetype: "brute", item: "IT-06").Raw.ShouldBe(expected: 43.2m);
        Strike(archetype: "spitter", item: "IT-04").Raw.ShouldBe(expected: 15.3m);
        string[] archetypes = ["shambler", "runner", "brute", "armored", "spitter", "archer", "bloater"];
        archetypes.Select(selector: archetype => Strike(archetype: archetype).Raw)
                .ShouldBe(expected: [8m, 6m, 22m, 10m, 6m, 6m, 12m]);

        FoundationSession session = CampaignRootTests.Authored();
        string spitter = Zombie(session: session, archetype: "spitter", x: 0);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: spitter);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: spitter);
        session.AttackUncontrolled(survivorId: spitter, sequence: 1, aim: new CombatAim(x: 0, y: 1000)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        CampSafetyTests.Root(session: session).Combat.Arrows.ShouldHaveSingleItem().Damage.ShouldBe(expected: 18.7m);

        FoundationSession armored = CampaignRootTests.Authored();
        InventoryItem vest = SurvivorsMeleeTests.Equip(session: armored, id: "IT-20", slot: "body-armor");
        DamageHit hit = Strike(archetype: "spitter", item: "IT-04", session: armored);
        (hit.TargetId, hit.Raw, hit.Damage).ShouldBe(expected: (SurvivorsMeleeTests.Owner, 15.3m, 9.18m));
        armored.Inventory.Find(itemId: vest.Id).ShouldNotBeNull().Condition.ShouldBe(expected: 196.94m);
    }

    /// <summary>The fists of a zombie reach 1,100 subunits and not one more.</summary>
    [Fact]
    public void Reach_OwnFists_IsInclusive()
    {
        FoundationSession near = CampaignRootTests.Authored();
        string first = Zombie(session: near, archetype: "shambler", x: -6900);
        near.AttackUncontrolled(survivorId: first, sequence: 1).Hits.ShouldHaveSingleItem();
        FoundationSession far = CampaignRootTests.Authored();
        string second = Zombie(session: far, archetype: "shambler", x: -6899);
        CombatOutcome missed = far.AttackUncontrolled(survivorId: second, sequence: 1);
        missed.Status.ShouldBe(expected: CombatStatus.Accepted);
        missed.Hits.ShouldBeEmpty();
    }

    /// <summary>The standing distance is the shortest reach of the hands that would strike, or none.</summary>
    [Fact]
    public void MeleeReach_Hands_TellsTheStandingDistance()
    {
        Reach().ShouldBe(expected: 1100);
        Reach(("IT-04", "right-hand", null)).ShouldBe(expected: 1400);
        Reach(("IT-03", "left-hand", null), ("IT-04", "right-hand", null)).ShouldBe(expected: 1100);
        Reach(("IT-04", "left-hand", null), ("IT-03", "right-hand", null)).ShouldBe(expected: 1100);
        Reach(("IT-04", "left-hand", 0), ("IT-05", "right-hand", null)).ShouldBe(expected: 1500);
        Reach(("IT-07", "left-hand", null), ("IT-02", "right-hand", null)).ShouldBeNull();
        Reach(("IT-03", "left-hand", 0), ("IT-04", "right-hand", 0)).ShouldBeNull();
    }

    /// <summary>
    /// An update of the vitals ends at the maximum of the row it changes. A new stand-in has the maximum of a person.
    /// </summary>
    [Fact]
    public void Vitals_ZombieRow_UsesItsOwnMaximum()
    {
        FoundationSession session = CampCoherenceTests.Source(read: CampCoherenceTests.Reconfigured(edits:
                (Table, "\"stamina\": 100,", "\"stamina\": 150,")));
        string brute = Zombie(session: session, archetype: "brute", x: 100_000, health: 50);
        session.TryUpdateVitals(survivorId: brute, health: 240.001m, stamina: 100).ShouldBeFalse();
        session.TryUpdateVitals(survivorId: brute, health: 240, stamina: 150.001m).ShouldBeFalse();
        session.TryUpdateVitals(survivorId: brute, health: 240, stamina: 150).ShouldBeTrue();
        session.TryUpdateVitals(survivorId: Target, health: 100.001m, stamina: 50).ShouldBeFalse();
        session.TryUpdateVitals(survivorId: Target, health: 100, stamina: 100.001m).ShouldBeFalse();
        session.TryUpdateVitals(survivorId: Target, health: 100, stamina: 50).ShouldBeTrue();
        session.TryAddHostile(id: "strong", position: 100_000, facing: 1, health: 100.001m).ShouldBeFalse();
        session.TryAddHostile(id: "strong", position: 100_000, facing: 1, health: 100).ShouldBeTrue();
        Body(session: session, id: "strong").Stamina.ShouldBe(expected: 100);
    }

    /// <summary>
    /// A table with weaker brutes takes nothing from a living one and refuses neither the run nor its fatal hit.
    /// </summary>
    [Fact]
    public void Restore_ChangedTable_KeepsTheLivingZombie()
    {
        Func<string, int, byte[]?> weaker = CampCoherenceTests.Reconfigured(edits:
                (Table, "\"health\": 240,", "\"health\": 200,"));
        FoundationSession session = CampCoherenceTests.Source(read: CampCoherenceTests.Packaged);
        string living = Zombie(session: session, archetype: "brute", x: 100_000);
        FoundationSession changed = CampCoherenceTests.Restore(data: session.CaptureRunSnapshot(), read: weaker);
        changed.Definitions.Campaign.Zombies.Archetypes["brute"].Health.ShouldBe(expected: 200);
        changed.Step(elapsedMilliseconds: 1000);
        Body(session: changed, id: living).Health.ShouldBe(expected: 240);

        string fallen = Zombie(session: session, archetype: "brute", x: -7000, health: 8);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1).Hits.ShouldHaveSingleItem().Lethal
                .ShouldBeTrue();
        CampOrderTests.Seed(session: session, edit: root => Overkill(root: root, health: 240));
        changed = CampCoherenceTests.Restore(data: session.CaptureRunSnapshot(), read: weaker);
        DamageHit hit = CampSafetyTests.Root(session: changed).Combat.FatalHits.ShouldHaveSingleItem();
        (hit.TargetId, hit.HealthBefore).ShouldBe(expected: (fallen, 240m));
    }

    /// <summary>
    /// The limits of a restored zombie are the ends of the ranges a table can have. A stand-in and a person keep the
    /// limits of a person, also in a fatal hit.
    /// </summary>
    [Fact]
    public void Restore_ForgedValues_AreRefused()
    {
        FoundationSession session = CampaignRootTests.Authored();
        string brute = Zombie(session: session, archetype: "brute", x: 100_000, health: 1_000_000);
        CampSafetyTests.Threat(session: session, id: "stand-in", x: 100_000);
        CampOrderTests.Seed(session: session, edit: Forge(id: brute, member: "Stamina", value: 10_000));
        byte[] baseline = session.CaptureRunSnapshot();
        foreach (Action<JsonObject> edit in new[]
        {
            Forge(id: brute, member: "Health", value: 1_000_000.001m),
            Forge(id: brute, member: "Stamina", value: 10_000.001m),
            Forge(id: "stand-in", member: "Health", value: 100.001m),
            Forge(id: "stand-in", member: "Stamina", value: 100.001m),
            Forge(id: Target, member: "Health", value: 100.001m),
            Forge(id: Target, member: "Stamina", value: 100.001m),
        })
        {
            CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: edit,
                    problem: "RUN_SNAPSHOT_SURVIVOR");
        }

        CampSafetyTests.Threat(session: session, id: "weak", x: -7000, health: 8);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1).Hits.ShouldHaveSingleItem().Lethal
                .ShouldBeTrue();
        CampOrderTests.Seed(session: session, edit: root => Overkill(root: root, health: 100));
        CampSeamTests.RejectEdit(session: session, baseline: session.CaptureRunSnapshot(),
                edit: root => Overkill(root: root, health: 100.001m), problem: "RUN_SNAPSHOT_FATAL_HIT");
    }

    /// <summary>
    /// The dearest attack is a blow with a bat in each hand under a severe load, here one armor of 40 kg. It takes
    /// 30 stamina, the least that the table may give a zombie, so every zombie can strike at some time.
    /// </summary>
    [Theory]
    [InlineData(30.0, true)]
    [InlineData(29.9, false)]
    public void DearestAttack_TakesTheLowestStaminaOfTheTable(double stamina, bool strikes)
    {
        FoundationSession session = CampCoherenceTests.Source(read: CampCoherenceTests.Reconfigured(edits:
                ("content/config/items.json", "\"weightKilograms\": 7,", "\"weightKilograms\": 40,")));
        string brute = Zombie(session: session, archetype: "brute", x: -7000);
        foreach (string slot in new[] { "left-hand", "right-hand" })
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: slot, owner: brute);
        }

        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-20", slot: "body-armor", owner: brute);
        CampOrderTests.Seed(session: session, edit: Forge(id: brute, member: "Stamina", value: (decimal)stamina));
        session.AttackUncontrolled(survivorId: brute, sequence: 1).Status.ShouldBe(expected: strikes
                ? CombatStatus.Accepted : CombatStatus.InsufficientStamina);
        Body(session: session, id: brute).Stamina.ShouldBe(expected: strikes ? 0 : (decimal)stamina);
    }

    /// <summary>A stand-in near the camp neither moves nor attacks by itself.</summary>
    [Fact]
    public void StandIn_LongRun_StaysPassive()
    {
        FoundationSession session = CampaignRootTests.Authored();
        CampSafetyTests.Threat(session: session, id: "stand-in", x: -3000);
        RunSurvivor before = Body(session: session, id: "stand-in");
        WorldPoint contact = ContactOf(session: session, id: "stand-in");
        for (int step = 0; step < 100; step++)
        {
            session.Step(elapsedMilliseconds: 100);
        }

        RunSurvivor after = Body(session: session, id: "stand-in");
        (after.PositionSubunitsExact, after.Stamina, after.AttackAvailableAt, after.StrikeAt).ShouldBe(
                expected: (before.PositionSubunitsExact, before.Stamina, null, null));
        ContactOf(session: session, id: "stand-in").ShouldBe(expected: contact);
        session.Population.Ordinary().ShouldAllBe(elementPredicate: row => row.Health == 100 && row.FlinchAt == null);
    }

    /// <summary>
    /// Puts one zombie of the type into an authored run: a body with full stamina and empty hands that looks at the
    /// camp, its contact and its campaign record. The place has the coordinates of the exact survivor position. The
    /// source is the nearest living portal of its side, and the wave is a regular one that is already gone. Items are
    /// added with <see cref="SurvivorsMeleeTests.Equip"/>. Returns the ID.
    /// </summary>
    internal static string Zombie(FoundationSession session, string archetype, decimal x, decimal? health = null,
            string? wave = null, string? source = null)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        long number = root.Campaign.LastZombie + 1;
        string id = "zombie-" + number.ToString(format: "D6", provider: CultureInfo.InvariantCulture);
        long main = root.World.MainBuilding.X;
        SiteSide side = root.World.Origin.X + x < main ? SiteSide.Left : SiteSide.Right;
        string portal = source ?? root.Camp.Territory.Portals.Where(predicate: row => row.Side == side && row.Active)
                .MinBy(keySelector: row => Math.Abs(value: row.X - main)).ShouldNotBeNull().Id;
        CampSafetyTests.Threat(session: session, id: id, x: x, health: 1, facing: side == SiteSide.Left ? 1 : -1);
        CampOrderTests.Seed(session: session, edit: snapshot =>
        {
            JsonObject body = CampSafetyTests.Survivor(root: snapshot, id: id);
            body["Role"] = archetype;
            body["Health"] = health ?? root.Definitions.Campaign.Zombies.Archetypes[archetype].Health;
            body["Stamina"] = root.Definitions.Campaign.Zombies.Stamina;
            CampaignRootTests.Section(root: snapshot)["LastZombie"] = number;
            CampaignRootTests.Rows(root: snapshot, name: "Zombies").Add(value: new JsonObject
            {
                ["Id"] = id,
                ["WaveId"] = wave ?? "wave.regular.2." + portal,
                ["SourceId"] = portal,
                ["Mode"] = (int)ZombieMode.Attack,
                ["DestinationId"] = null,
                ["TargetId"] = null,
                ["Direction"] = 0,
                ["StopX"] = null,
            });
        });
        return id;
    }

    private const string Target = "survivor-02";
    private const string Table = "content/config/zombies.json";

    private static CampBundle With(CampBundle bundle, RunPopulation population, ImmutableArray<WorldHostile> hostiles)
    {
        return new CampBundle(camp: bundle.Camp, population: population, inventory: bundle.Inventory,
                world: bundle.World.WithHostiles(hostiles: hostiles), combat: bundle.Combat);
    }

    /// <summary>
    /// Gives a run with a distant brute and a person that spent stamina at 0 ms and have 50 left. The brute has made
    /// its first choice, as every released zombie has, so it walks from the first millisecond of the next step.
    /// </summary>
    private static FoundationSession Tired()
    {
        FoundationSession session = CampaignRootTests.Authored();
        string brute = Zombie(session: session, archetype: "brute", x: 100_000);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            foreach (string id in new[] { brute, Target })
            {
                JsonObject row = CampSafetyTests.Survivor(root: root, id: id);
                row["Stamina"] = 50;
                row["LastStaminaSpend"] = 0;
            }
        });
        session.Step(elapsedMilliseconds: 0);
        return session;
    }

    private static Action<JsonObject> Forge(string id, string member, decimal value)
    {
        return root => CampSafetyTests.Survivor(root: root, id: id)[member] = value;
    }

    /// <summary>Turns the only fatal hit of a snapshot into one that took this health at once.</summary>
    private static void Overkill(JsonObject root, decimal health)
    {
        JsonObject hit = root["Combat"].ShouldNotBeNull()["FatalHits"].ShouldNotBeNull().AsArray()
                .ShouldHaveSingleItem().ShouldNotBeNull().AsObject();
        hit["Raw"] = health;
        hit["Damage"] = health;
        hit["HealthBefore"] = health;
    }

    private static RunSurvivor Walker(string role)
    {
        return new RunSurvivor(id: "walker", positionSubunits: 0, facing: 1, health: 40, stamina: 100, role: role)
        {
            Hostile = true,
        };
    }

    private static RunSurvivor Advance(RunPublication root, RunSurvivor walker, RunInventory inventory, decimal from,
            decimal to, bool sprint = false)
    {
        return RunLocomotion.Advance(survivor: walker, definitions: root.Definitions, inventory: inventory,
                world: root.World, intent: new FoundationHeldIntent(sequence: 1, direction: 1, sprint: sprint),
                generation: 0, previous: from, current: to);
    }

    /// <summary>Walks from 0 for one second and gives the place. The traced slices must lead there in order.</summary>
    private static decimal Walk(RunPublication root, RunSurvivor walker, RunInventory inventory, bool sprint = false)
    {
        decimal end = Advance(root: root, walker: walker, inventory: inventory, from: 0, to: 1000, sprint: sprint)
                .PositionSubunitsExact;
        decimal traced = 0;
        foreach (LocomotionMotion slice in RunLocomotion.Trace(survivor: walker, definitions: root.Definitions,
                inventory: inventory, intent: new FoundationHeldIntent(sequence: 1, direction: 1, sprint: sprint),
                generation: 0, previous: 0, until: 1000, world: root.World))
        {
            slice.X.ShouldBe(expected: traced);
            traced += slice.Velocity * (slice.To - slice.From);
        }

        traced.ShouldBe(expected: end);
        return end;
    }

    /// <summary>Lets a new zombie hit the first survivor from 1,000 subunits, with an item or its own fists.</summary>
    private static DamageHit Strike(string archetype, string? item = null, FoundationSession? session = null)
    {
        session ??= CampaignRootTests.Authored();
        string id = Zombie(session: session, archetype: archetype, x: -7000);
        if (item is not null)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: item, slot: "right-hand", owner: id);
        }

        return session.AttackUncontrolled(survivorId: id, sequence: 1).Hits.ShouldHaveSingleItem();
    }

    private static decimal? Reach(params (string item, string slot, decimal? condition)[] hands)
    {
        FoundationSession session = CampaignRootTests.Authored();
        string id = Zombie(session: session, archetype: "shambler", x: 100_000);
        foreach ((string item, string slot, decimal? condition) in hands)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: item, slot: slot, owner: id, condition: condition);
        }

        return RunCombat.MeleeReach(definitions: session.Definitions, inventory: session.Inventory,
                survivor: Body(session: session, id: id));
    }

    private static RunSurvivor Body(FoundationSession session, string id)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: id);
    }

    private static WorldPoint ContactOf(FoundationSession session, string id)
    {
        return CampSafetyTests.Root(session: session).World.Hostiles.Single(predicate: row =>
                CampSafetyTests.Same(left: row.Id, right: id)).Contact;
    }

    private static JsonObject Contact(JsonObject root, string id)
    {
        return root["World"].ShouldNotBeNull()["Hostiles"].ShouldNotBeNull().AsArray()
                .Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => CampSafetyTests.Same(
                        left: row["Id"].ShouldNotBeNull().GetValue<string>(), right: id))["Contact"]
                .ShouldNotBeNull().AsObject();
    }
}

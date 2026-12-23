using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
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
    /// <summary>A brute hits with its own fists and rhythm, is seen where it stands and survives a restore.</summary>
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

        session.Step(elapsedMilliseconds: 100);
        ContactOf(session: session, id: brute).ShouldBe(expected: new WorldPoint(x: 4100, y: 0));
        decimal before = Body(session: session, id: Target).Health;
        session.AttackUncontrolled(survivorId: brute, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session, id: Target).Health.ShouldBe(expected: before - 22);
        Body(session: session, id: brute).Stamina.ShouldBe(expected: 97);
        byte[] captured = session.CaptureRunSnapshot();
        CampSeamTests.Load(data: captured).CaptureRunSnapshot().ShouldBe(expected: captured);

        session.Step(elapsedMilliseconds: 1599);
        session.AttackUncontrolled(survivorId: brute, sequence: 2).Status.ShouldBe(expected: CombatStatus.Cooldown);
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

    private static CampBundle With(CampBundle bundle, RunPopulation population, ImmutableArray<WorldHostile> hostiles)
    {
        return new CampBundle(camp: bundle.Camp, population: population, inventory: bundle.Inventory,
                world: bundle.World.WithHostiles(hostiles: hostiles), combat: bundle.Combat);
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

using System;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that everybody sees the fight of a zombie in the short rows of its chunk, that an idle zombie costs nothing
/// more than before, and that a crowd in a fight stays within the size of the public world.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightRowsTests
{
    /// <summary>
    /// The blow of a zombie shows with its beginning and its landing time from the beginning until its interval is
    /// over, with the same times before and after it lands.
    /// </summary>
    [Theory]
    [InlineData("shambler", 450)]
    [InlineData("brute", 700)]
    public void WindUp_ShowsFromTheBeginningUntilTheIntervalIsOver(string kind, int windUp)
    {
        FoundationSession session = Facing(kind: kind);
        FightSight.Seen(session: session, id: Zombie).WindUp.ShouldBeNull();
        session.Step(elapsedMilliseconds: 16);
        var blow = new EquipmentProjectionWindUp { At = 16, LandsAt = 16 + windUp };
        FightSight.Seen(session: session, id: Zombie).WindUp.ShouldBe(expected: blow);
        session.Step(elapsedMilliseconds: windUp - 1);
        EquipmentProjectionSubject seen = FightSight.Seen(session: session, id: Zombie);
        (seen.WindUp, seen.StrikeAt).ShouldBe(expected: (blow, 16));
        FightSight.Seen(session: session, id: Person).Hit.ShouldBeNull();
        session.Step(elapsedMilliseconds: 1);
        FightSight.Seen(session: session, id: Zombie).WindUp.ShouldBe(expected: blow);
        EquipmentProjectionHit hit = FightSight.Seen(session: session, id: Person).Hit.ShouldNotBeNull();
        (hit.At, hit.Kind, hit.Side, hit.Heavy).ShouldBe(expected: (16 + windUp, "punch", 1, false));
        decimal ready = Body(session: session).AttackAvailableAt.ShouldNotBeNull();
        FightDriver.Stagger(session: session, id: Zombie, milliseconds: 5000);
        session.Step(elapsedMilliseconds: (long)ready - 16 - windUp - 1);
        FightSight.Seen(session: session, id: Zombie).WindUp.ShouldBe(expected: blow);
        session.Step(elapsedMilliseconds: 1);
        FightSight.Seen(session: session, id: Zombie).WindUp.ShouldBeNull();
    }

    /// <summary>
    /// A cancelled blow stops showing at once and does not come back at its landing time, although its interval runs
    /// on.
    /// </summary>
    [Fact]
    public void WindUp_ThatIsCancelled_StopsShowing()
    {
        FoundationSession session = Facing(kind: "shambler");
        session.Step(elapsedMilliseconds: 16);
        session.Step(elapsedMilliseconds: 100);
        FightSight.Seen(session: session, id: Zombie).WindUp.ShouldNotBeNull();
        FightDriver.Stagger(session: session, id: Zombie, milliseconds: 600);
        foreach (int wait in new[] { 0, 349, 1, 50 })
        {
            session.Step(elapsedMilliseconds: wait);
            EquipmentProjectionSubject seen = FightSight.Seen(session: session, id: Zombie);
            (seen.WindUp, seen.StrikeAt).ShouldBe(expected: (null, 16));
        }
    }

    /// <summary>
    /// A knife is faster than the wind-up of a brute and of a bloater. Its blow still shows whole: the strike and the
    /// wind-up stay from the beginning until 400 ms after the landing, although the interval of the knife is over long
    /// before that.
    /// </summary>
    [Theory]
    [InlineData("brute", 700)]
    [InlineData("bloater", 600)]
    public void Strike_WithAnIntervalShorterThanItsWindUp_ShowsUntilAfterTheLanding(string kind, int windUp)
    {
        FoundationSession session = Knife(kind: kind);
        session.Step(elapsedMilliseconds: 16);
        Body(session: session).AttackAvailableAt.ShouldBe(expected: 516);
        FightDriver.Change(session: session, id: Zombie, edit: row => row with { Stamina = 0 });
        var blow = new EquipmentProjectionWindUp { At = 16, LandsAt = 16 + windUp };
        long now = 16;
        foreach (int age in new[] { 0, 499, 500, 550, windUp - 1, windUp, windUp + 1, windUp + 200,
            windUp + 399 })
        {
            session.Step(elapsedMilliseconds: 16 + age - now);
            now = 16 + age;
            EquipmentProjectionSubject seen = FightSight.Seen(session: session, id: Zombie);
            (seen.StrikeAt, seen.StrikeUntil, seen.WindUp).ShouldBe(expected: (16, 16 + windUp + 400, blow),
                    customMessage: age.ToString(provider: CultureInfo.InvariantCulture));
            (FightSight.Seen(session: session, id: Person).Hit is not null).ShouldBe(expected: age >= windUp);
            FightDriver.Change(session: session, id: Zombie, edit: row => row with { Stamina = 0 });
        }

        session.Step(elapsedMilliseconds: 1);
        EquipmentProjectionSubject over = FightSight.Seen(session: session, id: Zombie);
        (over.StrikeAt, over.WindUp).ShouldBe(expected: (null, null));
    }

    /// <summary>
    /// Such a zombie begins no blow while one is in the air, so the strike and the wind-up that show always belong
    /// together. The next blow begins in the step of the landing.
    /// </summary>
    [Theory]
    [InlineData("brute", 700)]
    [InlineData("bloater", 600)]
    public void Strike_AfterAStrike_NeverOverlaps(string kind, int windUp)
    {
        FoundationSession session = Knife(kind: kind);
        for (int step = 1; step <= 3 * windUp / 50; step++)
        {
            session.Step(elapsedMilliseconds: 50);
            double begun = 50 + ((step - 1) * 50 / windUp * windUp);
            EquipmentProjectionSubject seen = FightSight.Seen(session: session, id: Zombie);
            (seen.StrikeAt, seen.WindUp).ShouldBe(expected: (begun, new EquipmentProjectionWindUp
            {
                At = begun,
                LandsAt = begun + windUp,
            }));
        }
    }

    /// <summary>
    /// A blow that is cancelled after the interval of its knife is over takes its strike away with it.
    /// </summary>
    [Fact]
    public void Strike_CancelledAfterItsInterval_IsGone()
    {
        FoundationSession session = Knife(kind: "brute");
        session.Step(elapsedMilliseconds: 16);
        session.Step(elapsedMilliseconds: 550);
        FightSight.Seen(session: session, id: Zombie).StrikeAt.ShouldBe(expected: 16);
        FightDriver.Stagger(session: session, id: Zombie, milliseconds: 600);
        EquipmentProjectionSubject seen = FightSight.Seen(session: session, id: Zombie);
        (seen.StrikeAt, seen.WindUp).ShouldBe(expected: (null, null));
    }

    /// <summary>
    /// The hit of a zombie has everything that the hit of a person has: here the heavy blow of a bat that throws it
    /// down. The fall shows until the zombie acts again.
    /// </summary>
    [Fact]
    public void HitAndFall_OfAZombie_ShowLikeThoseOfAPerson()
    {
        FoundationSession session = Facing(kind: "shambler");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand");
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, hand: CombatHand.Right, heavy: true)
                .Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 400);
        EquipmentProjectionSubject seen = FightSight.Seen(session: session, id: Zombie);
        seen.Hit.ShouldBe(expected: new EquipmentProjectionHit
        {
            At = 400,
            Kind = "swing",
            Heavy = true,
            Side = -1,
            Effect = "down",
            Push = 20,
            Number = 1,
        });
        seen.Fall.ShouldBe(expected: new EquipmentProjectionFall { At = 400, Until = 1800, Side = -1 });
        session.Step(elapsedMilliseconds: 999);
        FightSight.Seen(session: session, id: Zombie).Hit.ShouldNotBeNull();
        session.Step(elapsedMilliseconds: 1);
        seen = FightSight.Seen(session: session, id: Zombie);
        (seen.Hit, seen.Fall?.Until).ShouldBe(expected: (null, 1800));
        session.Step(elapsedMilliseconds: 400);
        FightSight.Seen(session: session, id: Zombie).Fall.ShouldBeNull();
    }

    /// <summary>
    /// Each kind, effect and side of a hit survives the short row, with the heavy blow and without it.
    /// </summary>
    [Theory]
    [InlineData(RunImpact.Fists, "punch")]
    [InlineData("IT-03", "thrust")]
    [InlineData("IT-04", "swing")]
    [InlineData("IT-05", "swing")]
    [InlineData("IT-06", "swing")]
    [InlineData("IT-25", "swing")]
    [InlineData("IT-26", "swing")]
    [InlineData(RunImpact.Kick, "kick")]
    [InlineData(RunImpact.Arrow, "arrow")]
    [InlineData(RunImpact.Spit, "spit")]
    public void Hit_OfEachKind_SurvivesTheShortRow(string by, string kind)
    {
        FoundationSession session = Facing(kind: "bloater");
        foreach (HitEffect effect in Enum.GetValues<HitEffect>())
        {
            foreach (int side in new[] { -1, 1 })
            {
                FightDriver.Change(session: session, id: Zombie, edit: row => row with
                {
                    LastHit = new BodyHit(at: 0, by: by, side: side, effect: effect, push: 1250, heavy: side > 0),
                    Hits = 7,
                });
                EquipmentProjectionHit hit = FightSight.Seen(session: session, id: Zombie).Hit.ShouldNotBeNull();
                (hit.Kind, hit.Heavy, hit.Side, hit.Push, hit.Number).ShouldBe(expected: (kind, side > 0, side, 13,
                        7));
                hit.Effect.ShouldBe(expected: HostileFights.Effects[index: (int)effect]);
            }
        }

        if (RunDefinitions.Default.Combat.Weapons.ContainsKey(key: by))
        {
            RigStrike.Choose(left: new EquipmentProjectionLayer(slot: "left", item: "Empty", broken: false),
                    right: new EquipmentProjectionLayer(slot: "right", item: by, broken: false), strike: 1).Style
                    .ShouldBe(expected: kind);
        }
    }

    /// <summary>
    /// A zombie looks hurt at exactly 35 percent of the highest health of its own kind and not above it.
    /// </summary>
    [Theory]
    [InlineData("shambler")]
    [InlineData("runner")]
    [InlineData("brute")]
    public void Hurt_CountsTheHealthOfTheKind(string kind)
    {
        FoundationSession session = Facing(kind: kind);
        decimal limit = session.Definitions.Campaign.Zombies.Archetypes[kind].Health * 0.35m;
        FightSight.Seen(session: session, id: Zombie).Hurt.ShouldBeFalse();
        FightDriver.Change(session: session, id: Zombie, edit: row => row with { Health = limit + 0.01m });
        FightSight.Seen(session: session, id: Zombie).Hurt.ShouldBeFalse();
        FightDriver.Change(session: session, id: Zombie, edit: row => row with { Health = limit });
        FightSight.Seen(session: session, id: Zombie).Hurt.ShouldBeTrue();
    }

    /// <summary>
    /// The chunk of an idle zombie has exactly the text that it had before fights were shown, and it is the same again
    /// when a fight is over.
    /// </summary>
    [Fact]
    public void IdleZombie_HasTheChunkOfBefore()
    {
        const string Idle = "{\"Id\":\"h.0\",\"Ids\":[\"zombie-000001\"],\"X\":[6000],\"Bits\":[0],\"Looks\":[\"\"],"
                + "\"Strikes\":[],\"Flinches\":[],\"Heights\":[]}";
        FoundationSession session = SurvivorsMeleeTests.Start();
        HostileRowsTests.Explore(session: session);
        HostileRowsTests.Enter(session: session, arrivals: [(HostileRowsTests.Zombie(
                definitions: session.Definitions, id: Zombie, role: "shambler", x: 60_000), [])]);
        Chunk(session: session).ShouldBe(expected: Idle);
        FightDriver.Change(session: session, id: Zombie, edit: row => Fighting(row: row, now: 0));
        Chunk(session: session).ShouldBe(expected: Idle.Replace(oldValue: "\"Bits\":[0]",
                newValue: "\"Bits\":[128]", comparisonType: StringComparison.Ordinal).Replace(
                        oldValue: "\"Strikes\":[],\"Flinches\":[],\"Heights\":[]", newValue:
                                "\"Strikes\":[[0,0,1000,null,null,1]],\"Flinches\":[[0,0]],\"Heights\":[],"
                                        + "\"Hits\":[[0,0,82,20,123]],\"Falls\":[[0,0,1400,1]],\"WindUps\":[[0,0,450]]",
                        comparisonType: StringComparison.Ordinal));
        FightDriver.Change(session: session, id: Zombie, edit: row => row with
        {
            Health = 60,
            LastHit = null,
            FlinchAt = null,
            StrikeAt = null,
            ActsAt = null,
            LandsAt = null,
        });
        Chunk(session: session).ShouldBe(expected: Idle);
    }

    /// <summary>
    /// 300 zombies that all strike, were just hit and lie on the ground, with 300 corpses and 100 survivors, stay
    /// within the 8 parts of the public world and arrive complete.
    /// </summary>
    [Fact]
    public void FightingCrowd_StaysWithinTheParts()
    {
        FoundationSession session = HostileRowsTests.Crowd(zombies: 300, corpses: 300, survivors: 100);
        RunPublication root = CampOrderTests.Root(session: session);
        var population = new RunPopulation(survivors: [.. root.Population.Survivors.Select(selector: row =>
                Fighting(row: row, now: root.ElapsedMilliseconds + 123_456.5m))], leases: root.Population.Leases,
                issuedBindings: root.Population.IssuedBindings,
                lastControlGeneration: root.Population.LastControlGeneration);
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, population: population).ShouldBeTrue();
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        ImmutableArray<byte[]> parts = FoundationPublicWorld.Encode(roster: roster, world: world);
        TestContext.Current.TestOutputHelper?.WriteLine(message: FormattableString.Invariant(
                formattable: $"FIGHTING_CROWD parts={parts.Length} bytes={parts.Sum(selector: part => part.Length)}"));
        parts.Length.ShouldBeLessThanOrEqualTo(expected: 8);
        parts.Max(selector: part => part.Length).ShouldBeLessThanOrEqualTo(expected: FoundationProtocol.MaximumBytes);
        var assembler = new FoundationPublicWorld();
        (FoundationSnapshot roster, JsonElement world)? received = null;
        foreach (byte[] part in parts)
        {
            received = assembler.Offer(envelope: FoundationProtocol.Decode(bytes: part));
        }

        received.ShouldNotBeNull().world.GetRawText().ShouldBe(expected: world.GetRawText());
        EquipmentProjectionSubject[] zombies = [.. FoundationEquipmentProjection.Read(revision: 1,
                world: received.ShouldNotBeNull().world).Actors.Where(predicate: row => row.Archetype is not null)];
        zombies.Length.ShouldBe(expected: 300);
        zombies.ShouldAllBe(elementPredicate: row => row.Hit != null && row.Fall != null && row.WindUp != null
                && row.Hurt);
    }

    /// <summary>
    /// One value of the list of a fight is changed. The value at the limit is taken, and the next one outside is
    /// refused. A list without a row is refused, because the host leaves it out.
    /// </summary>
    [Theory]
    [InlineData("Hits", "[[0,5,93,0,1]]", "[]")]
    [InlineData("Hits", "[[0,5,93,0,1]]", "[[0,5,93,0]]")]
    [InlineData("Hits", "[[1,5,93,0,1]]", "[[2,5,93,0,1]]")]
    [InlineData("Hits", "[[0,0,0,0,1]]", "[[0,-1,0,0,1]]")]
    [InlineData("Hits", "[[0,5,5,0,1]]", "[[0,5,6,0,1]]")]
    [InlineData("Hits", "[[0,5,93,0,1]]", "[[0,5,96,0,1]]")]
    [InlineData("Hits", "[[0,5,0,0,1]]", "[[0,5,-1,0,1]]")]
    [InlineData("Hits", "[[0,5,93,0,1]]", "[[0,5,93,-1,1]]")]
    [InlineData("Hits", "[[0,5,93,2,1]]", "[[0,5,93,2.5,1]]")]
    [InlineData("Hits", "[[0,5,93,0,2147483647]]", "[[0,5,93,0,0]]")]
    [InlineData("Falls", "[[0,5,6,1]]", "[]")]
    [InlineData("Falls", "[[0,5,6,1]]", "[[0,5,5,1]]")]
    [InlineData("Falls", "[[0,5,6,-1]]", "[[0,5,6,0]]")]
    [InlineData("Falls", "[[0,5,6,1]]", "[[0,5,6,2]]")]
    [InlineData("Falls", "[[0,5,6,1]]", "[[0,5,6]]")]
    [InlineData("WindUps", "[[0,5,5]]", "[]")]
    [InlineData("WindUps", "[[0,5,5]]", "[[0,5,4]]")]
    [InlineData("WindUps", "[[0,5,5],[1,5,5]]", "[[1,5,5],[0,5,5]]")]
    [InlineData("WindUps", "[[0,5,5]]", "[[0,5,null]]")]
    public void ShortRow_ChangedValue_IsRefused(string column, string accepted, string refused)
    {
        JsonElement good = Living(column: column, value: accepted);
        FoundationProtocol.ValidatePublicRow(collection: "Hostiles", row: good);
        HostileRows.Read(collection: "Hostiles", row: good, ground: 0).Length.ShouldBe(expected: 2);
        Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.ValidatePublicRow(collection: "Hostiles",
                row: Living(column: column, value: refused))).Message.ShouldBe(expected: "WIRE_HOSTILES");
    }

    /// <summary>A chunk of corpses has no list of a fight.</summary>
    [Fact]
    public void Corpses_HaveNoFight()
    {
        using var chunk = JsonDocument.Parse(json: "{\"Id\":\"b.0\",\"Ids\":[\"z1\"],\"Targets\":[\"c1\"],\"X\":[1],"
                + "\"Bits\":[0],\"Looks\":[\"\"],\"Heights\":[],\"Died\":[5],\"Falls\":[[0,5,6,1]]}");
        Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.ValidatePublicRow(collection: "Bodies",
                row: chunk.RootElement)).Message.ShouldBe(expected: "WIRE_BODIES");
    }

    /// <summary>
    /// The core and the client count the kinds and the effects of a hit in the same order.
    /// </summary>
    [Fact]
    public void Numbers_OfKindsAndEffects_AreTheSameOnBothSides()
    {
        Enum.GetNames<HitKind>().Select(selector: name => name.ToLowerInvariant()).ShouldBe(
                expected: HostileFights.Kinds);
        Enum.GetNames<HitEffect>().Select(selector: name => name.ToLowerInvariant()).ShouldBe(
                expected: HostileFights.Effects);
    }

    /// <summary>
    /// In a crowd a zombie that was just hit, lies on the ground or winds up a blow moves in every frame. One whose
    /// blow landed waits for its turn again.
    /// </summary>
    [Fact]
    public void Crowd_FightingZombie_AlwaysMoves()
    {
        FoundationSession session = Facing(kind: "shambler");
        Always(session: session, elapsed: 0).ShouldBeFalse();
        FightDriver.Throw(session: session, id: Zombie);
        Always(session: session, elapsed: 0).ShouldBeTrue();
        FightDriver.Calm(session: session);
        FightDriver.Change(session: session, id: Zombie, edit: row => row with
        {
            LastHit = new BodyHit(at: 0, by: RunImpact.Kick, side: 1, effect: HitEffect.Stagger, push: 0),
            Hits = 1,
        });
        Always(session: session, elapsed: 400).ShouldBeTrue();
        Always(session: session, elapsed: 900).ShouldBeFalse();
        FightDriver.Calm(session: session);
        FightDriver.Change(session: session, id: Zombie, edit: row => row with { StrikeAt = 0, LandsAt = 450 });
        Always(session: session, elapsed: 449).ShouldBeTrue();
        Always(session: session, elapsed: 450).ShouldBeFalse();
    }

    private const string Person = SpitAndAcidTests.Person;
    private const string Zombie = SpitAndAcidTests.First;

    private static bool Always(FoundationSession session, long elapsed)
    {
        return CrowdBudget.Always(subject: FightSight.Seen(session: session, id: Zombie), own: null,
                elapsed: elapsed);
    }

    /// <summary>Gives a run with a person at 20,000 and one zombie in contact at 20,500 on known ground.</summary>
    private static FoundationSession Facing(string kind)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        SpitAndAcidTests.Add(session: session, archetype: kind, at: 20_500).ShouldBe(expected: Zombie);
        HostileRowsTests.Explore(session: session);
        return session;
    }

    /// <summary>Gives the zombie of <see cref="Facing"/> a knife.</summary>
    private static FoundationSession Knife(string kind)
    {
        FoundationSession session = Facing(kind: kind);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "right-hand", owner: Zombie);
        return session;
    }

    private static RunSurvivor Body(FoundationSession session)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: Zombie);
    }

    /// <summary>Puts a zombie into every state of a fight at once; everybody else stays as it is.</summary>
    private static RunSurvivor Fighting(RunSurvivor row, decimal now)
    {
        return !row.Hostile || row.Health <= 0 ? row : row with
        {
            Health = 1,
            Strikes = 1,
            StrikeAt = now,
            AttackAvailableAt = now + 1000,
            LandsAt = now + 450,
            FlinchAt = now,
            LastHit = new BodyHit(at: now, by: "IT-06", side: 1, effect: HitEffect.Down, push: 2000),
            Hits = 123,
            DownAt = now,
            DownSide = 1,
            ActsAt = now + 1400,
        };
    }

    private static string Chunk(FoundationSession session)
    {
        return session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Hostiles").EnumerateArray()
                .Single().GetRawText();
    }

    /// <summary>Makes a good chunk of two living zombies with one list of a fight.</summary>
    private static JsonElement Living(string column, string value)
    {
        using var chunk = JsonDocument.Parse(json: "{\"Id\":\"h.0\",\"Ids\":[\"z1\",\"z2\"],\"X\":[1,2],"
                + "\"Bits\":[1,8],\"Looks\":[\"\",\"\"],\"Strikes\":[],\"Flinches\":[],\"Heights\":[],\"" + column
                + "\":" + value + "}");
        return chunk.RootElement.Clone();
    }
}

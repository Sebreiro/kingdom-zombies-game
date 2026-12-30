using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that every hit of the state shows once, at its contact, with its attacker, on the host and on a guest, and
/// that it holds the bodies it shakes.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightHitsTests
{
    /// <summary>
    /// A new number is a new hit, and the same one stays silent in all later frames. It lands when the drawn blow does,
    /// and it names the hand that struck.
    /// </summary>
    [Fact]
    public void Follow_ANewNumber_LandsOnceAtTheContact()
    {
        var hits = new FightHits();
        var seen = new List<(long At, FightHit Hit)>();
        for (long time = 900; time < 2000; time += 10)
        {
            EquipmentProjectionHit? hit = time < 1000 ? null : Hit(kind: "swing", side: -1, number: time < 1600 ? 1 : 2,
                    at: time < 1600 ? 1000 : 1600);
            seen.AddRange(collection: Due(hits: hits, elapsed: time, actors: [Person(id: "me", right: "IT-06",
                    strike: time < 1000 ? null : time < 1600 ? 1000 : 1600), Zombie(id: "z", x: 1000, hit: hit)]));
        }

        seen.Select(selector: item => item.At).ShouldBe(expected: [1050, 1650]);
        seen.Select(selector: item => item.Hit.Blow?.Item).ShouldBe(expected: ["IT-06", "IT-06"]);
        seen.Select(selector: item => item.Hit.Place).ShouldBe(expected: [FightPlace.Chest, FightPlace.Shoulder]);
        seen.Select(selector: item => (item.Hit.Victim, item.Hit.Count)).ShouldBe(expected: [("z", 1), ("z", 1)]);
    }

    /// <summary>A hit from before a join is over, and the time of another run begins anew.</summary>
    [Fact]
    public void Follow_AnOldHitOrAnotherRun_ForgetsIt()
    {
        var hits = new FightHits();
        EquipmentProjectionSubject zombie = Zombie(id: "z", x: 1000, hit: Hit(kind: "swing", side: -1, number: 7));
        Due(hits: hits, elapsed: 1400, actors: [zombie]).ShouldBeEmpty();
        Due(hits: hits, elapsed: 1000, actors: [Person(id: "me", right: "IT-06", strike: 1000), zombie])
                .ShouldBeEmpty();
        Due(hits: hits, elapsed: 1060, actors: [Person(id: "me", right: "IT-06", strike: 1000), zombie]).Length
                .ShouldBe(expected: 1);
        Due(hits: hits, elapsed: 1070, corpses: [Corpse(survivor: "old", died: 500)]).ShouldBeEmpty();
    }

    /// <summary>
    /// Who joins does not know how often a body was hit before, so its next hit counts once. A body that appears later
    /// is known from its first hit on.
    /// </summary>
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 3)]
    public void FirstHit_OfABodyFromBeforeTheJoin_CountsOnce(bool before, int count)
    {
        var hits = new FightHits();
        EquipmentProjectionSubject me = Person(id: "me", right: "IT-06", strike: 1000);
        Due(hits: hits, elapsed: 900, actors: before ? [me, Zombie(id: "z", x: 1000)] : [me]).ShouldBeEmpty();
        Due(hits: hits, elapsed: 950, actors: [me, Zombie(id: "z", x: 1000)]).ShouldBeEmpty();
        Times(hits: hits, actors: [me, Zombie(id: "z", x: 1000, hit: Hit(kind: "swing", side: -1, number: 6))])
                .ShouldHaveSingleItem().Hit.Count.ShouldBe(expected: count);
        Times(hits: hits, actors: [me, Zombie(id: "z", x: 1000, hit: Hit(kind: "swing", side: -1, number: 8,
                at: 1490))], start: 1490).ShouldHaveSingleItem().Hit.Count.ShouldBe(expected: 2);
    }

    /// <summary>
    /// The attacker is the one whose blow was due then, whose weapon fits and who stands on the side of the hit; not a
    /// nearer one that struck before, and nobody of the own side.
    /// </summary>
    [Fact]
    public void Attacker_FitsTheMomentTheKindAndTheSide()
    {
        EquipmentProjectionHit hit = Hit(kind: "swing", side: 1, number: 1);
        FightHit found = Only(hit: hit, strikers: [Person(id: "early", x: 300, right: "IT-06", strike: 700),
            Person(id: "knife", x: 400, right: "IT-03", strike: 1000), Zombie(id: "friend", x: 200),
            Person(id: "left", x: -500, right: "IT-06", strike: 1000),
            Person(id: "right", x: 900, right: "IT-06", strike: 1000)]);
        found.Blow.ShouldNotBeNull().Actor.Id.ShouldBe(expected: "right");
        Only(hit: hit, strikers: [Person(id: "far", x: 9000, right: "IT-06", strike: 1000)]).Blow.ShouldBeNull();
        FightHit broke = Only(hit: hit, strikers: [Person(id: "a", x: 900, right: "IT-04!", strike: 1000)]);
        broke.Blow.ShouldNotBeNull().Item.ShouldBe(expected: "IT-04");
        FightBlow fist = Only(hit: Hit(kind: "punch", side: 1, number: 1), strikers: [Person(id: "a", x: 900,
                strike: 1000)]).Blow.ShouldNotBeNull();
        fist.Stained.ShouldBe(expected: StainMemory.Fist(right: fist.Right));
    }

    /// <summary>
    /// A blow with both hands that hits twice shows each hand at its own contact, whether the state tells both hits at
    /// once or one after the other.
    /// </summary>
    [Fact]
    public void BothHands_ThatHit_ShowOneAfterTheOther()
    {
        EquipmentProjectionSubject both = Person(id: "me", right: "IT-06", left: "IT-03", strike: 1000);
        var together = new FightHits();
        Due(hits: together, elapsed: 980, actors: [both]).ShouldBeEmpty();
        Due(hits: together, elapsed: 990, actors: [both, Zombie(id: "z", x: 1000)]).ShouldBeEmpty();
        FightHit[] first = [.. Times(hits: together, actors: [both, Zombie(id: "z", x: 1000, hit: Hit(kind: "thrust",
                side: -1, number: 2))]).Select(selector: item => item.Hit)];
        first.Select(selector: hit => (hit.Kind, hit.Blow?.Item)).ShouldBe(expected: [("thrust", "IT-03"),
            ("swing", "IT-06")], ignoreOrder: true);
        Math.Abs(value: first[1].Contact - first[0].Contact).ShouldBe(expected: 140, tolerance: 1);
    }

    /// <summary>
    /// A shove lands with the drawn foot, on the hips, and names no weapon. Its attacker is the one who kicked.
    /// </summary>
    [Fact]
    public void Shove_LandsWithTheFootAndStainsNothing()
    {
        FightHit kick = Only(hit: Hit(kind: "kick", side: -1, number: 1, effect: "stagger"), strikers: [Person(id: "me",
                x: -900, right: "IT-06", shove: 1000)]);
        (kick.Contact, kick.Place, kick.Force).ShouldBe(expected: (1050, FightPlace.Hips, FightForce.Stagger));
        FightBlow blow = kick.Blow.ShouldNotBeNull();
        (blow.Actor.Id, blow.Stained).ShouldBe(expected: ("me", null));
        FightPlacesTests.Harm().Of(hit: kick, victim: Zombie(id: "z", x: 0)).ShouldBe(expected: 0);
    }

    /// <summary>
    /// A death that a blow or an arrow caused shows once, under the name that the character had. One of hunger, with
    /// nobody near, makes no impact on a side.
    /// </summary>
    [Fact]
    public void Kill_ShowsOnceFromTheNewBody()
    {
        var hits = new FightHits();
        EquipmentProjectionSubject me = Person(id: "me", x: -900, right: "IT-06", strike: 1000);
        EquipmentProjectionSubject body = Corpse(survivor: "z", died: 1000);
        FightHit kill = Times(hits: hits, actors: [me], corpses: [body]).ShouldHaveSingleItem().Hit;
        (kill.Victim, kill.Force, kill.Contact, kill.Side).ShouldBe(expected: ("z", FightForce.Kill, 1050, -1));
        kill.Blow.ShouldNotBeNull().Item.ShouldBe(expected: "IT-06");
        FightHit shot = Times(hits: new FightHits(), actors: [me], corpses: [body], impacts:
                [new EquipmentProjectionImpact(id: 1, at: (10, 900), velocity: (-20, 1), kind: "actor", target: "z",
                        time: 990)]).ShouldHaveSingleItem().Hit;
        (shot.Kind, shot.Side, shot.Blow).ShouldBe(expected: ("arrow", 1, null));
        shot.Shot.ShouldBe(expected: ((10, 900), (-20, 1)));
        Times(hits: new FightHits(), actors: [Person(id: "me", x: -900)], corpses: [body]).ShouldBeEmpty();
    }

    /// <summary>
    /// The real rules and the public state give the same on the host and on a guest: a blow with a bat, a shove and a
    /// blow that kills show once each, at the same moment and with the same attacker.
    /// </summary>
    [Fact]
    public void RealFight_OnTheHostAndAGuest_ShowsTheSame()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.Step(elapsedMilliseconds: 1000);
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7_500, health: 60);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand");
        var host = new FightHits();
        var guest = new FightHits();
        var seen = new List<string>();
        Step(steps: 1);
        Strike(sequence: 1);
        Step(steps: 90);
        FightDriver.Change(session: session, id: "enemy", edit: row => row with { PositionSubunitsExact = -7_500 });
        session.Shove(controller: SurvivorsMeleeTests.Control(), sequence: 2, aim: new CombatAim(x: 100_000,
                y: SurvivorsMeleeTests.LevelAim)).Status.ShouldBe(expected: CombatStatus.Accepted);
        Step(steps: 90);
        FightDriver.Change(session: session, id: "enemy", edit: row => row with { PositionSubunitsExact = -7_500 });
        Strike(sequence: 3);
        Step(steps: 90);
        seen.ShouldBe(expected: [$"swing Stagger 50 {SurvivorsMeleeTests.Owner} IT-06",
            $"kick Stagger 50 {SurvivorsMeleeTests.Owner} ", $"swing Kill 50 {SurvivorsMeleeTests.Owner} IT-06"]);

        void Strike(long sequence)
        {
            session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence, hand: CombatHand.Right,
                    heavy: false).Status.ShouldBe(expected: CombatStatus.Accepted);
        }

        void Step(int steps)
        {
            for (int step = 0; step < steps; step++)
            {
                (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
                string[] own = Read(hits: host, world: world);
                Read(hits: guest, world: Sent(roster: roster, world: world)).ShouldBe(expected: own);
                seen.AddRange(collection: own);
                session.Step(elapsedMilliseconds: 10);
            }
        }
    }

    /// <summary>
    /// The hold of a hit keeps the drawn motion and the push at the contact, and then both catch up without a jump.
    /// With the switch off everything runs on.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Pause_HoldsTheMotionAndThePush(bool on)
    {
        var pause = new HitPause(length: FightSamples.Packaged().HitPause) { On = on };
        var push = new BodyPush(drawn: pause.Drawn);
        var hits = new FightHits();
        var places = new SortedDictionary<long, (long Drawn, double X)>();
        EquipmentProjectionSubject me = Person(id: "me", x: -900, right: "IT-06", strike: 1000);
        for (long time = 1000; time <= 1500; time += 10)
        {
            EquipmentProjectionFrame frame = push.Follow(frame: Frame(elapsed: time, actors: [me, Zombie(id: "z",
                    x: 800, hit: Hit(kind: "swing", side: -1, number: 1, effect: "stagger", push: 8))]));
            hits.Follow(frame: frame);
            foreach (FightHit hit in hits.Fresh)
            {
                pause.Hold(hit: hit, elapsed: time);
            }

            pause.Drawn(actor: "me", elapsed: time).ShouldBe(expected: pause.Drawn(actor: "z", elapsed: time));
            places[time] = (pause.Drawn(actor: "z", elapsed: time), frame.Actors[1].At.x);
        }

        places[1050].ShouldBe(expected: (1050, 0));
        places[1110].ShouldBe(expected: on ? (1050, 0) : (1110, places[1110].X));
        places[1110].X.ShouldBe(expected: on ? 0 : 600, tolerance: on ? 0.001 : 200);
        places.Values.Select(selector: place => place.Drawn).ShouldBeInOrder();
        places.Values.Select(selector: place => place.X).ShouldBeInOrder();
        places[1500].ShouldBe(expected: (1500, 800));
        places.Values.Zip(second: places.Values.Skip(count: 1), resultSelector: (one, two) => two.X - one.X).Max()
                .ShouldBeLessThan(expected: 260);
    }

    /// <summary>
    /// A stain rises with the blows of the hand that struck, and on the clothes of the body, and fades with the time;
    /// a body keeps it when it dies.
    /// </summary>
    [Fact]
    public void Stains_FollowTheBlowsAndFade()
    {
        var stains = new StainMemory(numbers: FightSamples.Packaged().Stains);
        FightHit hit = Only(hit: Hit(kind: "swing", side: 1, number: 1), strikers: [Person(id: "me", x: 900,
                right: "IT-06", strike: 1000)]);
        FightHit kill = Times(hits: new FightHits(), actors: [Person(id: "me", x: 900, right: "IT-06", strike: 1000)],
                corpses: [Corpse(survivor: "z", died: 1000)]).ShouldHaveSingleItem().Hit;
        string weapon = StainMemory.Weapon(actor: "me", item: "IT-06");
        double once = Stain(hit: hit, at: 1050);
        double twice = Stain(hit: kill, at: 1060);
        once.ShouldBeGreaterThan(expected: 0);
        twice.ShouldBeGreaterThan(expected: once);
        stains.Of(key: weapon, elapsed: 1060).Level.ShouldBeGreaterThan(expected: 0);
        stains.Of(key: "z", elapsed: 30_000).Level.ShouldBeLessThan(expected: twice);
        stains.Of(key: "z", elapsed: 1_000_000).Level.ShouldBe(expected: 0);
        stains.Of(key: weapon, elapsed: 1_000_000).Level.ShouldBe(expected: 0);

        double Stain(FightHit hit, double at)
        {
            FightImpact impact = FightImpacts.Make(hit: hit, victim: Zombie(id: "z", x: 0), at: (0, 0), ground: 540,
                    distance: 0, damage: 32, elapsed: at);
            stains.Body(actor: impact.Victim.ShouldNotBeNull(), damage: impact.Damage, colour: default, at: at);
            stains.Weapon(actor: impact.Attacker.ShouldNotBeNull(), item: impact.Weapon.ShouldNotBeNull(),
                    damage: impact.Damage, colour: default, at: at);
            return stains.Of(key: "z", elapsed: at).Level;
        }
    }

    /// <summary>
    /// Three hundred bodies of which every one is hit four times in a second for ten seconds: each hit shows once, and
    /// the pictures stay within their limits. With hits that are over a frame brings nothing.
    /// </summary>
    [Fact]
    public void Crowd_ThatFights_StaysWithinTheLimits()
    {
        var hits = new FightHits();
        FightHarm harm = FightPlacesTests.Harm();
        var ledger = new FightLedger(numbers: FightSamples.Packaged());
        int shown = 0;
        for (long time = 1000; time < 11_500; time += 25)
        {
            long at = time;
            EquipmentProjectionFrame frame = Frame(elapsed: time, actors: [.. Enumerable.Range(start: 0, count: 300)
                    .Select(selector: body => Fighter(body: body, time: at))]);
            hits.Follow(frame: frame);
            foreach (FightHit hit in hits.Due())
            {
                EquipmentProjectionSubject victim = frame.Actors.First(predicate: actor => StringComparer.Ordinal
                        .Equals(x: actor.Id, y: hit.Victim));
                double damage = harm.Of(hit: hit, victim: victim);
                ledger.Start(impact: FightImpacts.Make(hit: hit, victim: victim, at: (victim.At.x / 62.5, 500),
                        ground: 540, distance: Math.Abs(value: victim.At.x) / 1000, damage: damage, elapsed: time));
                shown++;
            }

            ledger.Show(elapsed: time);
            (ledger.Air.Count + ledger.Ground.Count).ShouldBeLessThanOrEqualTo(expected: ledger.Limit);
        }

        shown.ShouldBe(expected: 300 * 40);
        ledger.Limit.ShouldBeLessThanOrEqualTo(expected: 500);

        static EquipmentProjectionSubject Fighter(int body, long time)
        {
            long beat = Math.Min(val1: 39, val2: (time - 1000 - (body % 10 * 25)) / 250);
            bool begun = time - 1000 >= body % 10 * 25;
            double at = 1000 + (body % 10 * 25) + (beat * 250);
            EquipmentProjectionHit? hit = begun ? Hit(kind: "swing", side: 1, number: (int)beat + 1, at: at) : null;
            double x = (body - 150) * 200;
            return body % 2 == 0 ? Person(id: "p" + body, x: x, right: "IT-06", strike: begun ? at : null, hit: hit)
                    : Zombie(id: "z" + body, x: x, hit: hit);
        }
    }

    private static string[] Read(FightHits hits, JsonElement world)
    {
        EquipmentProjectionFrame frame = FoundationEquipmentProjection.Read(revision: 1, world: world);
        hits.Follow(frame: frame);
        return [.. hits.Due().Select(selector: hit => $"{hit.Kind} {hit.Force} {hit.Contact - hit.Blow?.Start} "
                + $"{hit.Blow?.Actor.Id} {hit.Blow?.Stained}")];
    }

    private static JsonElement Sent(FoundationSnapshot roster, JsonElement world)
    {
        var assembler = new FoundationPublicWorld();
        (FoundationSnapshot roster, JsonElement world)? received = null;
        foreach (byte[] part in FoundationPublicWorld.Encode(roster: roster, world: world))
        {
            received = assembler.Offer(envelope: FoundationProtocol.Decode(bytes: part));
        }

        return received.ShouldNotBeNull().world;
    }

    private static FightHit Only(EquipmentProjectionHit hit, EquipmentProjectionSubject[] strikers)
    {
        return Times(hits: new FightHits(), actors: [.. strikers, Zombie(id: "z", x: 0, hit: hit)])
                .ShouldHaveSingleItem().Hit;
    }

    /// <summary>Shows a state from its hit on, half a second long.</summary>
    private static (long At, FightHit Hit)[] Times(FightHits hits, EquipmentProjectionSubject[] actors,
            EquipmentProjectionSubject[]? corpses = null, EquipmentProjectionImpact[]? impacts = null,
            long start = 1000)
    {
        return [.. Enumerable.Range(start: 0, count: 50).SelectMany(selector: step => Due(hits: hits,
                elapsed: start + (step * 10), actors: actors, corpses: corpses, impacts: impacts))];
    }

    private static ImmutableArray<(long At, FightHit Hit)> Due(FightHits hits, long elapsed,
            EquipmentProjectionSubject[]? actors = null, EquipmentProjectionSubject[]? corpses = null,
            EquipmentProjectionImpact[]? impacts = null)
    {
        hits.Follow(frame: Frame(elapsed: elapsed, actors: actors ?? [], corpses: corpses, impacts: impacts));
        return [.. hits.Due().Select(selector: hit => (elapsed, hit))];
    }

    private static EquipmentProjectionFrame Frame(long elapsed, EquipmentProjectionSubject[] actors,
            EquipmentProjectionSubject[]? corpses = null, EquipmentProjectionImpact[]? impacts = null)
    {
        return new EquipmentProjectionFrame(revision: elapsed, elapsed: elapsed, origin: 0, ground: 0,
                actors: [.. actors], corpses: [.. corpses ?? []], arrows: [], impacts: [.. impacts ?? []]);
    }

    private static EquipmentProjectionHit Hit(string kind, int side, int number, string effect = "none", int push = 0,
            double at = 1000)
    {
        return RigFightSamples.Hit(kind: kind, side: side, effect: effect, push: push, number: number, at: at);
    }

    private static EquipmentProjectionSubject Person(string id, double x = 0, string right = "Empty",
            string left = "Empty", double? strike = null, double? shove = null, EquipmentProjectionHit? hit = null)
    {
        EquipmentProjectionSubject actor = SoundStage.Person(id: id, x: x, right: right, left: left);
        return new EquipmentProjectionSubject(id: id, body: "CH-01", at: actor.At, facing: 1, layers: actor.Layers,
                crowned: false, hostile: false, movement: "idle", strikeAt: strike, strikeUntil: strike + 700)
        {
            Stamina = 100,
            Strike = 1,
            StrikeHand = strike is null ? null : left is "Empty" ? "right" : "both",
            StrikeTurn = strike is null ? null : 1,
            ShoveAt = shove,
            Hit = hit,
        };
    }

    private static EquipmentProjectionSubject Zombie(string id, double x, EquipmentProjectionHit? hit = null)
    {
        return new EquipmentProjectionSubject(id: id, body: "CH-02", at: (x, 0), facing: 1, layers: [],
                crowned: false, hostile: true, movement: "idle")
        {
            Hit = hit,
        };
    }

    private static EquipmentProjectionSubject Corpse(string survivor, double died)
    {
        return new EquipmentProjectionSubject(id: "corpse-" + survivor, body: "CH-02", at: (0, 0), facing: 1,
                layers: [], crowned: false, hostile: true, movement: "idle", diedAt: died)
        {
            Survivor = survivor,
        };
    }
}

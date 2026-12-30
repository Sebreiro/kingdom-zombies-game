using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Sound.Characters;
using KingdomZombies.Foundation.Sound.Library;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a fight is heard as it is drawn: the loudest moment of each swing, kick and fall meets the contact, a
/// miss has no hit, a cancelled blow falls silent, and one hit sounds once. Nobody can hear a test, so the times to the
/// loudest moment are the measured ones of the sound generator.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightSoundTests
{
    /// <summary>
    /// The voice of a zombie comes at the start of the wind-up, the swing is loudest at the landing, and the hit, the
    /// blood and the cry come with the published hit, each once.
    /// </summary>
    [Theory]
    [InlineData("Empty", "swing.fist.left", 95, "punch", "zombie.claw", 250)]
    [InlineData("Empty", "swing.fist.left", 95, "punch", "zombie.claw", 450)]
    [InlineData("IT-03", "swing.knife.right", 80, "thrust", "hit.flesh.blade", 500)]
    [InlineData("IT-05", "swing.machete.right", 125, "swing", "hit.flesh.blade", 600)]
    [InlineData("IT-04", "swing.club.right", 145, "swing", "hit.flesh.blunt", 450)]
    [InlineData("IT-06", "swing.bat.right", 150, "swing", "hit.flesh.blunt", 700)]
    public void ZombieBlow_ThatHits_IsLoudestAtTheLanding(string item, string swing, double peak, string kind,
            string cue, double windUp)
    {
        SoundStage stage = Zombie();
        double start = stage.Elapsed + 1;
        double lands = start + windUp;
        stage.Actors["z"] = Fighter(id: "z", item: item, start: start, lands: lands);
        PlayUntil(stage: stage, moment: lands);
        stage.After(cue: "zombie.attack", moment: start).ShouldBeInRange(from: 0, to: 16);
        Loudest(stage: stage, cue: swing, peak: peak).ShouldBe(expected: lands, tolerance: 1);
        stage.Heard.ShouldNotContain(elementPredicate: heard => Hits(cue: heard.Play.Cue));
        stage.Actors[SoundStage.Me] = Wounded(id: SoundStage.Me, hit: Hit(at: lands, kind: kind, side: 1));
        _ = stage.Play(milliseconds: 900);
        foreach (string heard in new[] { cue, "blood.splat" })
        {
            stage.After(cue: heard, moment: lands).ShouldBeInRange(from: 0, to: 32);
        }

        stage.After(cue: "hurt", moment: lands).ShouldBeInRange(from: 40, to: 72);
        stage.Take().Where(predicate: heard => heard is not "hit.cloth").ShouldBe(
                expected: ["zombie.attack", swing, cue, "blood.splat", "hurt"], ignoreOrder: true);
    }

    /// <summary>Two weapons of a zombie land one after the other, and each has its own swing and hit.</summary>
    [Fact]
    public void ZombieBlow_WithTwoWeapons_LandsTwice()
    {
        SoundStage stage = Zombie();
        double lands = stage.Elapsed + 1 + SoundStage.ZombieWindUp;
        stage.Actors["z"] = Fighter(id: "z", item: "IT-04", start: lands - SoundStage.ZombieWindUp, lands: lands,
                left: "IT-03");
        PlayUntil(stage: stage, moment: lands);
        stage.Actors[SoundStage.Me] = Wounded(id: SoundStage.Me, hit: Hit(at: lands, kind: "swing", side: 1,
                number: 2));
        _ = stage.Play(milliseconds: 600);
        Loudest(stage: stage, cue: "swing.club.right", peak: 145).ShouldBe(expected: lands, tolerance: 1);
        Loudest(stage: stage, cue: "swing.knife.left", peak: 80).ShouldBe(expected: lands + 140, tolerance: 1);
        stage.After(cue: "hit.flesh.blunt", moment: lands).ShouldBeInRange(from: 0, to: 32);
        stage.After(cue: "hit.flesh.blade", moment: lands).ShouldBeInRange(from: 140, to: 156);
    }

    /// <summary>A blow that misses keeps its voice and its swing, and nothing is hit.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Blow_ThatMisses_HasOnlyItsSwing(bool zombie)
    {
        SoundStage stage = Zombie(item: "IT-04");
        double start = stage.Elapsed + 1;
        string id = zombie ? "z" : SoundStage.Me;
        stage.Actors[id] = Fighter(id: id, item: "IT-04", start: start, lands: start + 400);
        stage.Play(milliseconds: 900).Take().ShouldBe(expected: zombie ? ["zombie.attack", "swing.club.right"]
                : ["heavy.club.right"]);
        stage.Stopped.ShouldBeEmpty();
    }

    /// <summary>
    /// A blow that is cancelled before its swing began never swings, and one that is cancelled later fades at once.
    /// It is the same for an attacker that staggers and for one that is gone.
    /// </summary>
    [Theory]
    [InlineData(true, 100, false)]
    [InlineData(true, 100, true)]
    [InlineData(true, 380, false)]
    [InlineData(true, 380, true)]
    [InlineData(false, 64, false)]
    [InlineData(false, 300, false)]
    [InlineData(false, 300, true)]
    public void Blow_ThatIsCancelled_FallsSilent(bool zombie, int after, bool gone)
    {
        SoundStage stage = Zombie(item: "IT-04");
        double start = stage.Elapsed + 1;
        string id = zombie ? "z" : SoundStage.Me;
        string swing = zombie ? "swing.club.right" : "heavy.club.right";
        stage.Actors[id] = Fighter(id: id, item: "IT-04", start: start, lands: start + 400);
        _ = stage.Play(milliseconds: after);
        string? tag = stage.Heard.Where(predicate: heard => Same(first: heard.Play.Cue, second: swing)).Select(
                selector: heard => heard.Play.Tag).SingleOrDefault();
        (tag is not null).ShouldBe(expected: after >= 300);
        stage.Stopped.ShouldBeEmpty();
        if (gone)
        {
            _ = stage.Actors.Remove(key: id);
        }
        else
        {
            stage.Actors[id] = Fighter(id: id, item: "IT-04", start: start, lands: null);
        }

        _ = stage.Play();
        if (tag is not null)
        {
            stage.Stopped.ShouldBe(expected: [tag]);
        }

        _ = stage.Take();
        stage.Play(milliseconds: 900).Take().ShouldBeEmpty();
    }

    /// <summary>A zombie whose interval ends at the landing has landed its blow: the swing is not faded.</summary>
    [Fact]
    public void Blow_WhoseIntervalEndsFirst_IsNotCancelled()
    {
        SoundStage stage = Zombie();
        double lands = stage.Elapsed + 1 + SoundStage.ZombieWindUp;
        stage.Actors["z"] = Fighter(id: "z", item: "IT-04", start: lands - SoundStage.ZombieWindUp, lands: lands);
        PlayUntil(stage: stage, moment: lands);
        stage.Actors["z"] = SoundStage.Person(id: "z", x: 900, right: "IT-04", hostile: true, body: "CH-02");
        _ = stage.Play(milliseconds: 100);
        stage.Stopped.ShouldBeEmpty();
    }

    /// <summary>
    /// Each heavy swing is loudest at the landing, for both hands, without the breath of a light strike. The hit comes
    /// at the landing, once and louder than a light one.
    /// </summary>
    [Theory]
    [InlineData("Empty", "fist", 160, "punch", "hit.flesh.fist")]
    [InlineData("IT-03", "knife", 140, "thrust", "hit.flesh.blade")]
    [InlineData("IT-05", "machete", 185, "swing", "hit.flesh.blade")]
    [InlineData("IT-26", "machete", 185, "swing", "hit.flesh.blade")]
    [InlineData("IT-04", "club", 270, "swing", "hit.flesh.blunt")]
    [InlineData("IT-25", "club", 270, "swing", "hit.flesh.blunt")]
    [InlineData("IT-06", "bat", 235, "swing", "hit.flesh.blunt")]
    public void HeavyBlow_OfEachWeapon_IsLoudestAtTheLanding(string item, string weapon, double peak, string kind,
            string cue)
    {
        foreach (string hand in new[] { "right", "left" })
        {
            SoundStage stage = Zombie(item: hand is "right" ? item : "Empty", left: hand is "left" ? item : "Empty");
            double lands = stage.Elapsed + 1 + 400;
            stage.Actors[SoundStage.Me] = Fighter(id: SoundStage.Me, item: hand is "right" ? item : "Empty",
                    left: hand is "left" ? item : "Empty", start: lands - 400, lands: lands, hand: hand);
            PlayUntil(stage: stage, moment: lands);
            string swing = "heavy." + weapon + "." + hand;
            Loudest(stage: stage, cue: swing, peak: peak).ShouldBe(expected: lands, tolerance: 1);
            stage.Actors["z"] = Wounded(id: "z", hit: Hit(at: lands, kind: kind, side: -1, heavy: true));
            _ = stage.Play(milliseconds: 900);
            stage.After(cue: cue, moment: lands).ShouldBeInRange(from: 0, to: 32);
            SoundPlay blow = stage.Heard.Single(predicate: heard => Same(first: heard.Play.Cue, second: cue)).Play;
            SoundCue mix = stage.Catalog.Cues[cue];
            blow.Level.ShouldBeGreaterThan(expected: mix.Gain * (1 - mix.Spread) * 1.19);
            stage.Take().Where(predicate: heard => heard is not ("hit.cloth" or "zombie.hurt")).ShouldBe(
                    expected: [swing, cue, "blood.splat"], ignoreOrder: true);
        }
    }

    /// <summary>
    /// The other hand strikes normally during a heavy blow, and each blow keeps its own swing and its own hit.
    /// </summary>
    [Fact]
    public void HeavyBlow_WithAStrikeOfTheOtherHand_BothAreHeard()
    {
        SoundStage stage = Zombie(item: "IT-04");
        double start = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = Fighter(id: SoundStage.Me, item: "IT-04", start: start, lands: start + 400);
        _ = stage.Play(milliseconds: 192);
        double light = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = Person(id: SoundStage.Me, item: "IT-04", left: "Empty", strikeAt: light,
                strikeUntil: light + 700, windUp: new EquipmentProjectionWindUp
                {
                    At = start,
                    LandsAt = start + 400,
                    Hand = "right",
                }, hand: "left");
        stage.Actors["z"] = Wounded(id: "z", hit: Hit(at: light, kind: "punch", side: -1));
        PlayUntil(stage: stage, moment: start + 400);
        stage.Actors["z"] = Wounded(id: "z", hit: Hit(at: start + 400, kind: "swing", side: -1, heavy: true,
                number: 2));
        _ = stage.Play(milliseconds: 300);
        stage.Stopped.ShouldBeEmpty();
        stage.After(cue: "hit.flesh.fist", moment: light).ShouldBeInRange(from: 48, to: 66);
        stage.After(cue: "hit.flesh.blunt", moment: start + 400).ShouldBeInRange(from: 0, to: 32);
        stage.Take().Where(predicate: Blow).ShouldBe(expected: ["heavy.club.right", "swing.fist.left",
            "hit.flesh.fist", "hit.flesh.blunt"], ignoreOrder: true);
    }

    /// <summary>A heavy blow at a portal is heard on the metal when it lands, once.</summary>
    [Fact]
    public void HeavyBlow_AtAPortal_LandsOnTheMetal()
    {
        SoundStage stage = Zombie(item: "IT-04");
        _ = stage.Actors.Remove(key: "z");
        stage.Terrain = Portal(health: 200);
        _ = stage.Play();
        double lands = stage.Elapsed + 401;
        stage.Actors[SoundStage.Me] = Fighter(id: SoundStage.Me, item: "IT-04", start: lands - 400, lands: lands);
        PlayUntil(stage: stage, moment: lands);
        stage.Terrain = Portal(health: 150);
        _ = stage.Play(milliseconds: 900);
        stage.After(cue: "hit.wall.metal", moment: lands).ShouldBeInRange(from: 0, to: 32);
        stage.Take().ShouldBe(expected: ["heavy.club.right", "hit.wall.metal"]);
    }

    /// <summary>A shove swings and lands with the drawn foot. It takes no health, so nobody cries or bleeds.</summary>
    [Fact]
    public void Shove_ThatHits_LandsWithTheDrawnFoot()
    {
        SoundStage stage = Zombie();
        double at = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = Person(id: SoundStage.Me, shoveAt: at);
        stage.Actors["z"] = Wounded(id: "z", hit: Hit(at: at, kind: "kick", side: -1), flinches: false);
        _ = stage.Play(milliseconds: 900);
        Loudest(stage: stage, cue: "kick.swing", peak: 130).ShouldBe(expected: at + 50, tolerance: 16);
        stage.After(cue: "kick.hit", moment: at).ShouldBeInRange(from: 50, to: 66);
        stage.Take().ShouldBe(expected: ["kick.swing", "kick.hit"]);
        stage.Actors[SoundStage.Me] = Person(id: SoundStage.Me, shoveAt: stage.Elapsed + 1);
        stage.Play(milliseconds: 900).Take().ShouldBe(expected: ["kick.swing"]);
    }

    /// <summary>
    /// The thud of a fall meets the ground with the drawn body, and the breath of a person or the snarl of a zombie
    /// comes when it starts to get up.
    /// </summary>
    [Theory]
    [InlineData("fall_back_a", 370, true)]
    [InlineData("fall_back_b", 300, false)]
    [InlineData("fall_back_c", 260, true)]
    [InlineData("fall_front_a", 290, false)]
    [InlineData("fall_front_b", 350, true)]
    [InlineData(null, 315, false)]
    public void Fall_OfABody_ThudsOnTheGroundAndRises(string? clip, double ground, bool zombie)
    {
        SoundStage stage = Zombie();
        stage.FallClip = _ => clip;
        double at = stage.Elapsed + 1;
        string id = zombie ? "z" : SoundStage.Me;
        stage.Actors[id] = Person(id: id, fall: Fall(at: at));
        _ = stage.Play(milliseconds: 1_600);
        string rise = zombie ? "zombie.rise" : "effort.rise";
        Loudest(stage: stage, cue: "fall.body", peak: 70).ShouldBe(expected: at + ground, tolerance: 1);
        stage.After(cue: rise, moment: at).ShouldBeInRange(from: 800, to: 816);
        stage.Take().ShouldBe(expected: ["fall.body", rise]);
    }

    /// <summary>
    /// A body that dies on the ground does not get up, and while the run stands still neither a swing nor a thud nor a
    /// rise comes early.
    /// </summary>
    [Fact]
    public void Fall_ThatEndsOrWaits_StaysSilent()
    {
        SoundStage stage = Zombie(item: "IT-04");
        double at = stage.Elapsed + 1;
        stage.Actors["z"] = Person(id: "z", fall: Fall(at: at));
        stage.Actors[SoundStage.Me] = Fighter(id: SoundStage.Me, item: "IT-04", start: at, lands: at + 400);
        _ = stage.Play(milliseconds: 100);
        stage.Wait(milliseconds: 5_000);
        stage.Take().ShouldBeEmpty();
        stage.Play(milliseconds: 500).Take().ShouldBe(expected: ["heavy.club.right", "fall.body"],
                ignoreOrder: true);
        _ = stage.Actors.Remove(key: "z");
        stage.Play(milliseconds: 1_000).Take().ShouldBeEmpty();
    }

    /// <summary>
    /// Every hit that takes health has a little blood, whatever hit, and none is heard while the player does not want
    /// to see it. The rest of the hit stays.
    /// </summary>
    [Theory]
    [InlineData("punch", true)]
    [InlineData("arrow", true)]
    [InlineData("spit", true)]
    [InlineData("swing", false)]
    public void Blood_OfAHit_FollowsTheSwitch(string kind, bool blood)
    {
        SoundStage stage = Zombie();
        stage.Blood = blood;
        stage.Actors[SoundStage.Me] = Wounded(id: SoundStage.Me, hit: Hit(at: stage.Elapsed + 1, kind: kind, side: 1));
        string[] cues = stage.Play(milliseconds: 600).Take();
        cues.Count(predicate: cue => cue is "blood.splat").ShouldBe(expected: blood ? 1 : 0);
        cues.ShouldContain(expected: "hurt", comparer: StringComparer.Ordinal);
        cues.Any(predicate: cue => cue is not "hit.cloth" && Hits(cue: cue)).ShouldBe(
                expected: kind is "punch" or "swing");
    }

    /// <summary>
    /// In a fight of 300 zombies blood never sounds more than twice at once, ends at half the hearing distance and
    /// gives its place to everything else.
    /// </summary>
    [Fact]
    public void Blood_OfACrowd_StaysInItsLimits()
    {
        var stage = new SoundStage(seed: 9);
        var voices = new SoundVoices();
        var ends = new Dictionary<int, (string Cue, double End)>();
        (int splats, int most) = (0, 0);
        _ = Crowd(stage: stage, turn: -1).Play();
        for (int turn = 0; turn < 300; turn++)
        {
            _ = Crowd(stage: stage, turn: turn).Play();
            foreach (int slot in ends.Where(predicate: voice => voice.Value.End <= stage.Now).Select(
                    selector: voice => voice.Key).ToArray())
            {
                voices.Release(slot: slot);
                _ = ends.Remove(key: slot);
            }

            foreach (SoundPlay play in stage.Sounds.Plays)
            {
                splats += play.Cue is "blood.splat" ? 1 : 0;
                if (play.Cue is "blood.splat")
                {
                    play.Rank.ShouldBeLessThanOrEqualTo(expected: 1);
                    Math.Abs(value: play.At.x).ShouldBeLessThan(expected: SoundSpace.Audible / 2);
                }

                if (voices.Admit(cue: play.Cue, rank: play.Rank, loudness: play.Level, now: stage.Now,
                        limit: SoundVoices.Maximum) is { } slot)
                {
                    ends[slot] = (play.Cue, stage.Now + play.Sample.Seconds * 1_000);
                }
            }

            most = Math.Max(val1: most, val2: ends.Values.Count(predicate: voice => voice.Cue is "blood.splat"));
        }

        splats.ShouldBeGreaterThan(expected: 20);
        most.ShouldBe(expected: 2);
    }

    /// <summary>
    /// A blow on the helmet clanks. The helmet covers the head only, so about a third of the blows meet it, also when
    /// lighter armour covers the rest; a broken one does not count.
    /// </summary>
    [Theory]
    [InlineData("IT-18", null, 0.35)]
    [InlineData("IT-18", "IT-19", 0.35)]
    [InlineData("IT-18!", null, 0)]
    public void Helmet_ThatIsHit_SoundsLikePlate(string helmet, string? body, double share)
    {
        EquipmentProjectionSubject wearer = SoundStage.Person(id: SoundStage.Me, worn: body is null ? [helmet]
                : [helmet, body]);
        string?[] armor = [.. Enumerable.Range(start: 0, count: 100).Select(selector: place => SoundWear.Armor(
                actor: wearer, place: place / 100.0))];
        armor.Count(predicate: name => name is "plate").ShouldBe(expected: (int)(share * 100));
        armor.Where(predicate: name => name is not "plate").ShouldAllBe(elementPredicate: name =>
                name == (body == null ? null : "light"));
    }

    /// <summary>
    /// The number of a hit tells a new one: the same hit in the next frames is silent, and another one at the same
    /// moment sounds. An arrow that hits in the moment of a blow does not sound like the blow.
    /// </summary>
    [Fact]
    public void Hit_ByItsNumber_SoundsOnce()
    {
        SoundStage stage = Zombie();
        double at = stage.Elapsed + 1;
        stage.Actors["z"] = Wounded(id: "z", hit: Hit(at: at, kind: "swing", side: -1));
        _ = stage.Play(milliseconds: 100);
        stage.Actors["z"] = Wounded(id: "z", hit: Hit(at: at, kind: "swing", side: -1), x: 950);
        _ = stage.Play(milliseconds: 100);
        stage.Take().Count(predicate: cue => cue is "hit.flesh.blunt").ShouldBe(expected: 1);
        stage.Actors["z"] = Wounded(id: "z", hit: Hit(at: at, kind: "swing", side: -1, number: 2));
        stage.Play(milliseconds: 100).Take().Count(predicate: cue => cue is "hit.flesh.blunt").ShouldBe(expected: 1);
        double shot = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, right: "IT-04", strikeAt: shot);
        stage.Actors["z"] = Wounded(id: "z", hit: Hit(at: shot, kind: "arrow", side: -1, number: 3));
        stage.Play(milliseconds: 600).Take().ShouldNotContain(elementPredicate: cue => Hits(cue: cue));
    }

    /// <summary>
    /// The host lands a blow in the first step after its time, and the attacker can die in that step. The hit is heard
    /// once in both cases, and the weapon that broke in the blow still sounds like itself.
    /// </summary>
    [Theory]
    [InlineData("IT-04")]
    [InlineData("IT-04!")]
    [InlineData(null)]
    public void Hit_WithoutAFittingAttacker_FollowsItsKind(string? item)
    {
        SoundStage stage = Zombie();
        double lands = stage.Elapsed + 1 + SoundStage.ZombieWindUp;
        stage.Actors["z"] = Fighter(id: "z", item: "IT-04", start: lands - SoundStage.ZombieWindUp, lands: lands);
        PlayUntil(stage: stage, moment: lands + 48);
        if (item is null)
        {
            _ = stage.Actors.Remove(key: "z");
        }
        else
        {
            stage.Actors["z"] = Fighter(id: "z", item: item, start: lands - SoundStage.ZombieWindUp, lands: lands);
        }

        stage.Actors[SoundStage.Me] = Wounded(id: SoundStage.Me, hit: Hit(at: lands + 48, kind: "swing", side: 1));
        _ = stage.Play(milliseconds: 600);
        stage.After(cue: "hit.flesh.blunt", moment: lands + 48).ShouldBeInRange(from: 0, to: 32);
        stage.Take().Count(predicate: cue => cue is not "hit.cloth" && Hits(cue: cue)).ShouldBe(expected: 1);
    }

    /// <summary>
    /// The sound names the same attacker as the picture. Two fighters strike in the same moment: one with a bat on the
    /// wrong side of the hit, and one with a machete on the right side, which counts only when it can reach the body.
    /// </summary>
    [Theory]
    [InlineData(9_900, SoundStage.Me, "hit.flesh.blunt")]
    [InlineData(1_800, "far", "hit.flesh.blade")]
    public void Attacker_OfTheSound_IsThatOfThePicture(double x, string expected, string cue)
    {
        SoundStage stage = Zombie();
        double at = stage.Elapsed + 1;
        stage.Actors[SoundStage.Me] = SoundStage.Person(id: SoundStage.Me, right: "IT-06", strikeAt: at);
        stage.Actors["far"] = SoundStage.Person(id: "far", x: x, right: "IT-05", strikeAt: at);
        EquipmentProjectionHit hit = Hit(at: at, kind: "swing", side: 1);
        stage.Actors["z"] = Wounded(id: "z", hit: hit);
        var frame = new EquipmentProjectionFrame(revision: 1, elapsed: stage.Elapsed, origin: 0, ground: 0,
                actors: [.. stage.Actors.Values], corpses: [], arrows: []);
        FightStriker.Find(frame: frame, victim: stage.Actors["z"], at: at, hit: hit).ShouldHaveSingleItem()
                .Actor.Id.ShouldBe(expected: expected);
        stage.Play(milliseconds: 300).Take().Where(predicate: heard => heard is not "hit.cloth" && Hits(cue: heard))
                .ShouldBe(expected: [cue]);
    }

    /// <summary>
    /// The real rules and the public state give the same: a heavy blow and a shove of the player are heard at their
    /// contacts, and only the heavy one bleeds.
    /// </summary>
    [Fact]
    public void RealFight_HeavyBlowThenShove_IsHeardAtTheContacts()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7_500);
        var ears = new CampaignEars(local: SurvivorsMeleeTests.Owner);
        Step(steps: 1);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, hand: CombatHand.Right, heavy: true)
                .Status.ShouldBe(expected: CombatStatus.Accepted);
        long heavy = Step(steps: 0);
        _ = Step(steps: 45);
        At(cue: "heavy.fist.right").ShouldBeInRange(from: heavy + 240, to: heavy + 260);
        At(cue: "hit.flesh.fist").ShouldBeInRange(from: heavy + 400, to: heavy + 420);
        At(cue: "blood.splat").ShouldBeInRange(from: heavy + 400, to: heavy + 420);
        ears.Characters.ShouldNotContain(elementPredicate: heard => Same(first: heard.Play.Cue,
                second: "effort.strike"));
        ears.Characters.Clear();
        session.Shove(controller: SurvivorsMeleeTests.Control(), sequence: 2, aim: new CombatAim(x: 100_000,
                y: SurvivorsMeleeTests.LevelAim)).Status.ShouldBe(expected: CombatStatus.Accepted);
        long shove = Step(steps: 0);
        _ = Step(steps: 20);
        At(cue: "kick.swing").ShouldBeInRange(from: shove, to: shove + 20);
        At(cue: "kick.hit").ShouldBeInRange(from: shove + 50, to: shove + 70);
        ears.Characters.ShouldNotContain(elementPredicate: heard => Same(first: heard.Play.Cue, second: "blood.splat"));

        long At(string cue)
        {
            return ears.Characters.Single(predicate: heard => Same(first: heard.Play.Cue, second: cue)).At;
        }

        long Step(int steps)
        {
            ears.Hear(session: session);
            for (int step = 0; step < steps; step++)
            {
                session.Step(elapsedMilliseconds: 10);
                ears.Hear(session: session);
            }

            return (long)CampOrderTests.Root(session: session).ElapsedMilliseconds;
        }
    }

    /// <summary>Gets the run time at which the first sound of a cue is loudest.</summary>
    private static double Loudest(SoundStage stage, string cue, double peak)
    {
        (double at, SoundPlay play) = stage.Heard.First(predicate: heard => Same(first: heard.Play.Cue, second: cue));
        return at - play.Skip * 1_000 + peak;
    }

    private static bool Same(string first, string second)
    {
        return StringComparer.Ordinal.Equals(x: first, y: second);
    }

    private static bool Hits(string cue)
    {
        return cue is "zombie.claw" || cue.StartsWith(value: "hit.", comparisonType: StringComparison.Ordinal);
    }

    private static bool Blow(string cue)
    {
        return cue is not "hit.cloth" && (Hits(cue: cue)
                || cue.StartsWith(value: "swing.", comparisonType: StringComparison.Ordinal)
                || cue.StartsWith(value: "heavy.", comparisonType: StringComparison.Ordinal));
    }

    /// <summary>A stage with the own survivor and a zombie beside it, some frames after the start.</summary>
    private static SoundStage Zombie(string item = "Empty", string left = "Empty")
    {
        var stage = new SoundStage(seed: 5);
        stage.Actors[SoundStage.Me] = Person(id: SoundStage.Me, item: item, left: left);
        stage.Actors["z"] = Person(id: "z");
        _ = stage.Play(milliseconds: 200);
        _ = stage.Take();
        return stage;
    }

    /// <summary>Draws frames up to the last one before a moment.</summary>
    private static void PlayUntil(SoundStage stage, double moment)
    {
        while (stage.Elapsed + SoundStage.FrameMilliseconds < moment)
        {
            _ = stage.Play();
        }
    }

    /// <summary>
    /// Makes the zombie "z" or the own survivor with a blow that winds up, or with one that was cancelled when it has
    /// no landing time.
    /// </summary>
    private static EquipmentProjectionSubject Fighter(string id, string item, double start, double? lands,
            string left = "Empty", string hand = "right")
    {
        string? own = id is "z" ? null : hand;
        EquipmentProjectionWindUp? windUp = lands is { } at ? new EquipmentProjectionWindUp
        {
            At = start,
            LandsAt = at,
            Hand = own,
        }
                : null;
        return Person(id: id, item: item, left: left, strikeAt: start, strikeUntil: start + 1_050, windUp: windUp,
                hand: own, heavy: own is not null);
    }

    private static EquipmentProjectionSubject Wounded(string id, EquipmentProjectionHit hit, bool flinches = true,
            double x = 900)
    {
        return Person(id: id, hit: hit, flinchAt: flinches ? hit.At : null, x: x);
    }

    private static EquipmentProjectionSubject Person(string id, string item = "Empty", string left = "Empty",
            double? strikeAt = null, double? strikeUntil = null, EquipmentProjectionWindUp? windUp = null,
            string? hand = null, bool heavy = false, double? shoveAt = null, EquipmentProjectionHit? hit = null,
            double? flinchAt = null, EquipmentProjectionFall? fall = null, double x = 900)
    {
        bool zombie = id is not SoundStage.Me;
        EquipmentProjectionSubject plain = SoundStage.Person(id: id, right: item, left: left);
        return new EquipmentProjectionSubject(id: id, body: zombie ? "CH-02" : "CH-01", at: (zombie ? x : 0, 0),
                facing: 1, layers: plain.Layers, crowned: !zombie, hostile: zombie, movement: "idle",
                strikeAt: strikeAt, strikeUntil: strikeUntil, flinchAt: flinchAt)
        {
            Stamina = 100,
            WindUp = windUp,
            StrikeHand = hand,
            StrikeHeavy = heavy,
            ShoveAt = shoveAt,
            Hit = hit,
            Fall = fall,
        };
    }

    private static EquipmentProjectionHit Hit(double at, string kind, int side, bool heavy = false, int number = 1)
    {
        return new EquipmentProjectionHit
        {
            At = at,
            Kind = kind,
            Heavy = heavy,
            Side = side,
            Effect = "none",
            Push = 0,
            Number = number,
        };
    }

    private static EquipmentProjectionFall Fall(double at)
    {
        return new EquipmentProjectionFall { At = at, Until = at + 1_400, Side = 1 };
    }

    /// <summary>Lets every fifth of 300 zombies take a hit in this turn, from 0 to 60 u away.</summary>
    private static SoundStage Crowd(SoundStage stage, int turn)
    {
        for (int index = 0; index < 300; index++)
        {
            string id = "z" + index;
            if (turn < 0)
            {
                stage.Actors[id] = Person(id: id, x: index * 200);
            }
            else if (index % 5 == turn % 5)
            {
                stage.Actors[id] = Wounded(id: id, hit: Hit(at: stage.Elapsed + 1, kind: "swing", side: -1,
                        number: turn / 5 + 1), x: index * 200);
            }
        }

        return stage;
    }

    private static SoundTerrain Portal(double health)
    {
        return new SoundTerrain(patches: [], walls:
        [
            new SoundWall
            {
                Id = "portal",
                X = 1_500,
                HalfWidth = 500,
                Surface = "metal",
                Health = health,
                Portal = true,
            },
        ], camp: null, night: false);
    }
}

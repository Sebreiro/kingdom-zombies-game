using System;
using System.Linq;
using KingdomZombies.Foundation.Fight;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what a hit shows: which way the blood flies, where it lands, how it fades, what armour does, and that a
/// crowd stays within the limits.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightLedgerTests
{
    /// <summary>
    /// Most drops fly on with the blow and all of them reach the ground, where they lie as flat spots.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Start_StrongBlow_SpraysAwayAndLandsOnTheGround(int side)
    {
        FightLedger ledger = Ledger();
        ledger.Start(impact: FightSamples.Bat() with { Way = (side, 0) });
        ledger.Show(elapsed: 1100);
        int drops = ledger.Counts.Drops;
        drops.ShouldBeGreaterThan(expected: 15);
        FightMark[] red = [.. ledger.Air.Where(predicate: mark => !mark.Soft)];
        red.Count(predicate: mark => (mark.X - 100) * side > 0).ShouldBeGreaterThan(expected: red.Length * 2 / 3);
        ledger.Air.ShouldAllBe(elementPredicate: mark => mark.Soft || mark.Y < FightSamples.Ground + 0.01);
        ledger.Show(elapsed: 3000);
        ledger.Counts.ShouldBe(expected: (0, drops, 0, 0));
        ledger.Air.ShouldBeEmpty();
        ledger.Ground.Count.ShouldBe(expected: drops);
        ledger.Ground.ShouldAllBe(elementPredicate: mark => Math.Abs(value: mark.Y - FightSamples.Ground) < 0.5
                && mark.Along > 2 * mark.Across);
        ledger.Ground.Select(selector: mark => mark.Way).Distinct().ShouldBe(expected: [(1, 0)]);
    }

    /// <summary>The place of a drop follows from the time alone, so skipped frames change nothing.</summary>
    [Fact]
    public void Show_SkippedFrames_GivesTheSamePicture()
    {
        FightLedger slow = Ledger();
        FightLedger fast = Ledger();
        slow.Start(impact: FightSamples.Bat());
        fast.Start(impact: FightSamples.Bat());
        for (double time = 1000; time < 1900; time += 7)
        {
            fast.Show(elapsed: time);
        }

        slow.Show(elapsed: 1900);
        fast.Show(elapsed: 1900);
        slow.Ground.OrderBy(keySelector: mark => mark.X).ShouldBe(expected: fast.Ground.OrderBy(
                keySelector: mark => mark.X));
    }

    /// <summary>A spot stays as it is for a while, then grows pale and goes.</summary>
    [Fact]
    public void Show_SpotOnTheGround_FadesAndGoes()
    {
        SpotNumbers spots = FightSamples.Packaged().Spots;
        FightLedger ledger = Ledger();
        ledger.Start(impact: FightSamples.Bat());
        ledger.Show(elapsed: 4000);
        double fresh = ledger.Ground.Max(selector: mark => mark.Alpha);
        fresh.ShouldBe(expected: spots.Opacity);
        ledger.Show(elapsed: 1000 + spots.Length - (spots.Fade / 4));
        ledger.Ground.ShouldNotBeEmpty();
        ledger.Ground.ShouldAllBe(elementPredicate: mark => mark.Alpha < fresh / 2);
        ledger.Show(elapsed: 3000 + spots.Length);
        ledger.Ground.ShouldBeEmpty();
    }

    /// <summary>More damage gives more blood, a deadly blow still more, and armour holds it back.</summary>
    [Fact]
    public void Amount_DamageForceAndWear_ChangeIt()
    {
        DropNumbers drops = FightSamples.Packaged().Drops;
        double fist = Amount(damage: 8);
        double bat = Amount(damage: 32);
        fist.ShouldBeGreaterThan(expected: 1);
        bat.ShouldBeGreaterThan(expected: fist * 1.5);
        Amount(damage: 8, force: FightForce.Kill).ShouldBeGreaterThan(expected: fist);
        Amount(damage: 10_000, force: FightForce.Kill).ShouldBe(expected: drops.ImpactMaximum);
        double[] worn = [.. new[] { FightWear.Nothing, FightWear.Cloth, FightWear.Improvised, FightWear.Helmet,
            FightWear.Plate }.Select(selector: wear => Amount(damage: 32, wear: wear))];
        worn.ShouldBe(expected: worn.OrderDescending());
        worn.ShouldBeUnique();
        Amount(damage: 0, force: FightForce.Down).ShouldBe(expected: 0);
        Amount(damage: double.NaN).ShouldBe(expected: 0);

        double Amount(double damage, FightForce force = FightForce.Plain, FightWear wear = FightWear.Nothing)
        {
            return FightSpray.Amount(drops: drops, damage: damage, force: force, wear: wear);
        }
    }

    /// <summary>
    /// A blow that takes no health draws no blood. Metal still throws sparks, and padding gives dust and fibres.
    /// </summary>
    [Fact]
    public void Start_NoHealthLost_ShowsOnlyWhatTheArmourGives()
    {
        Counts(wear: FightWear.Nothing).ShouldBe(expected: (0, 0, 0, 0));
        (int drops, int _, int sparks, int dust) = Counts(wear: FightWear.Plate);
        (drops, dust).ShouldBe(expected: (0, 0));
        sparks.ShouldBeGreaterThan(expected: 4);
        Counts(wear: FightWear.Helmet).Sparks.ShouldBeGreaterThan(expected: 4);
        (drops, _, sparks, dust) = Counts(wear: FightWear.Improvised);
        (drops, sparks).ShouldBe(expected: (0, 0));
        dust.ShouldBeGreaterThan(expected: Counts(wear: FightWear.Cloth).Dust);

        static (int Drops, int Spots, int Sparks, int Dust) Counts(FightWear wear)
        {
            FightLedger ledger = Ledger();
            ledger.Start(impact: FightSamples.Bat() with { Damage = 0, Wear = wear });
            return ledger.Counts;
        }
    }

    /// <summary>A person bleeds red, a zombie dark, and a bloater in the colour of its acid.</summary>
    [Theory]
    [InlineData(nameof(FightBlood.Person))]
    [InlineData(nameof(FightBlood.Zombie))]
    [InlineData(nameof(FightBlood.Bloater))]
    public void Start_EachBody_BleedsInItsColour(string blood)
    {
        FightNumbers numbers = FightSamples.Packaged();
        FightBlood kind = Enum.Parse<FightBlood>(value: blood);
        FightColour colour = kind switch
        {
            FightBlood.Person => numbers.Person,
            FightBlood.Zombie => numbers.Zombie,
            _ => numbers.Acid,
        };
        FightLedger ledger = Ledger();
        ledger.Start(impact: FightSamples.Bat() with { Blood = kind });
        ledger.Show(elapsed: 1100);
        ledger.Air.ShouldNotBeEmpty();
        ledger.Air.ShouldAllBe(elementPredicate: mark => Math.Abs(value: (mark.Colour.Green * colour.Red)
                - (mark.Colour.Red * colour.Green)) < 1e-9);
    }

    /// <summary>With blood off nothing of it shows, also not what lies there; sparks and dust stay.</summary>
    [Fact]
    public void Blood_Off_LeavesSparksAndDust()
    {
        FightLedger ledger = Ledger();
        ledger.Start(impact: FightSamples.Bat());
        ledger.Show(elapsed: 3000);
        ledger.Ground.ShouldNotBeEmpty();
        ledger.Blood = false;
        ledger.Ground.ShouldBeEmpty();
        ledger.Start(impact: FightSamples.Bat(at: 3000) with { Wear = FightWear.Plate });
        ledger.Start(impact: FightSamples.Bat(at: 3000) with { Wear = FightWear.Improvised });
        (int drops, int spots, int sparks, int dust) = ledger.Counts;
        (drops, spots).ShouldBe(expected: (0, 0));
        sparks.ShouldBeGreaterThan(expected: 0);
        dust.ShouldBeGreaterThan(expected: 0);
        FightColour person = FightSamples.Packaged().Person;
        ledger.Show(elapsed: 3050);
        ledger.Air.ShouldAllBe(elementPredicate: mark => mark.Colour.Green > person.Green * 2);
    }

    /// <summary>A hit far from the own survivor costs less and at last nothing.</summary>
    [Fact]
    public void Start_FarImpact_ShowsLessAndThenNothing()
    {
        FightNumbers numbers = FightSamples.Packaged();
        int near = Drops(distance: numbers.FullRange);
        int half = Drops(distance: (numbers.FullRange + numbers.Range) / 2);
        near.ShouldBeGreaterThan(expected: half);
        half.ShouldBeGreaterThan(expected: 0);
        Drops(distance: numbers.Range).ShouldBe(expected: 0);
        Drops(distance: double.NaN).ShouldBe(expected: 0);

        static int Drops(double distance)
        {
            FightLedger ledger = Ledger();
            ledger.Start(impact: FightSamples.Bat() with { Distance = distance });
            return ledger.Counts.Drops;
        }
    }

    /// <summary>
    /// The worst case: forty bodies, each of which loses health with full force ten times in a second for a minute.
    /// Every pool keeps its limit, so the pictures and the arrays behind them do not grow.
    /// </summary>
    [Fact]
    public void Show_FortyBodiesForAMinute_StaysWithinTheLimits()
    {
        FightNumbers numbers = FightSamples.Packaged();
        FightLedger ledger = Ledger();
        (int drops, int spots, int sparks, int dust) most = default;
        for (int frame = 0; frame < 3600; frame++)
        {
            double time = 1000 + (frame * 1000 / 60.0);
            for (int body = frame % 6; body < 40; body += 6)
            {
                ledger.Start(impact: FightSamples.Bat(at: time) with
                {
                    X = body * 12,
                    Damage = 60,
                    Force = FightForce.Kill,
                    Wear = (FightWear)(body % 5),
                });
            }

            ledger.Show(elapsed: time);
            (int drops, int spots, int sparks, int dust) = ledger.Counts;
            most = (Math.Max(val1: most.drops, val2: drops), Math.Max(val1: most.spots, val2: spots),
                    Math.Max(val1: most.sparks, val2: sparks), Math.Max(val1: most.dust, val2: dust));
            (ledger.Air.Count + ledger.Ground.Count).ShouldBeLessThanOrEqualTo(expected: ledger.Limit);
        }

        most.drops.ShouldBeInRange(from: numbers.Drops.Limit / 2, to: numbers.Drops.Limit);
        most.spots.ShouldBe(expected: numbers.Spots.Limit);
        most.sparks.ShouldBeLessThanOrEqualTo(expected: numbers.SparkLimit);
        most.dust.ShouldBeLessThanOrEqualTo(expected: numbers.DustLimit);
        ledger.Limit.ShouldBeLessThanOrEqualTo(expected: 500);
        ledger.Ground[index: 0].Alpha.ShouldBeLessThan(expected: ledger.Ground[^1].Alpha / 4);
    }

    /// <summary>A run that was loaded goes far back in time, and nothing of the old one stays.</summary>
    [Fact]
    public void Show_TimeFarBack_ForgetsTheOldRun()
    {
        FightLedger ledger = Ledger();
        ledger.Start(impact: FightSamples.Bat(at: 60_000));
        ledger.Show(elapsed: 62_000);
        ledger.Show(elapsed: 61_900);
        ledger.Ground.ShouldNotBeEmpty();
        ledger.Show(elapsed: 5000);
        ledger.Ground.ShouldBeEmpty();
        ledger.Counts.ShouldBe(expected: (0, 0, 0, 0));
    }

    /// <summary>A hit that is known a little early shows nothing before its moment.</summary>
    [Fact]
    public void Show_BeforeTheHit_IsEmpty()
    {
        FightLedger ledger = Ledger();
        ledger.Start(impact: FightSamples.Bat(at: 1050));
        ledger.Show(elapsed: 1000);
        ledger.Air.ShouldBeEmpty();
        ledger.Show(elapsed: 1100);
        ledger.Air.ShouldNotBeEmpty();
    }

    private static FightLedger Ledger()
    {
        return new FightLedger(numbers: FightSamples.Packaged());
    }
}

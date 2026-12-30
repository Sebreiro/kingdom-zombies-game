using System;
using System.Collections.Generic;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Rig;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// Makes the pieces of one impact. The chance comes from the number of the impact, so nothing here needs a clock or a
/// random stream, and the same impact always looks the same.
/// </summary>
internal sealed class FightSpray
{
    /// <summary>The share is what the distance leaves of the effect, from 0 to 1.</summary>
    internal FightSpray(FightNumbers numbers, FightImpact impact, long serial, double share)
    {
        _numbers = numbers;
        _impact = impact;
        _serial = serial;
        _share = share;
        double size = Math.Sqrt(d: (impact.Way.x * impact.Way.x) + (impact.Way.y * impact.Way.y));
        _way = size > 0 && double.IsFinite(d: size) ? (impact.Way.x / size, impact.Way.y / size) : (0, 0);
        _colour = impact.Blood switch
        {
            FightBlood.Person => numbers.Person,
            FightBlood.Zombie => numbers.Zombie,
            _ => numbers.Acid,
        };
    }

    /// <summary>
    /// Gets how many drops an impact gives before its distance counts: more with the damage, less under armour, and
    /// none when it takes no health.
    /// </summary>
    internal static double Amount(DropNumbers drops, double damage, FightForce force, FightWear wear)
    {
        if (!(damage > 0))
        {
            return 0;
        }

        double full = (drops.Base + (drops.PerDamage * damage)) * (force is FightForce.Kill ? drops.KillFactor : 1);
        return Math.Min(val1: drops.ImpactMaximum, val2: full) * wear switch
        {
            FightWear.Cloth => drops.ClothShare,
            FightWear.Improvised => drops.ImprovisedShare,
            FightWear.Plate => drops.PlateShare,
            FightWear.Helmet => drops.HelmetShare,
            _ => 1,
        };
    }

    /// <summary>
    /// Gets the drops. Most of them fly on with the blow in a cone that points a little upwards, some fall back to the
    /// attacker. A large drop is slower than a small one.
    /// </summary>
    internal IEnumerable<FightPiece> Drops(double room)
    {
        DropNumbers drops = _numbers.Drops;
        int count = Count(amount: Amount(drops: drops, damage: _impact.Damage, force: _impact.Force,
                wear: _impact.Wear) * _share * room);
        double gravity = drops.Gravity * PixelsPerUnit / 1_000_000;
        double hard = _impact.Force switch
        {
            FightForce.Plain => 0.75,
            FightForce.Stagger => 0.9,
            _ => 1,
        };
        for (int index = 0; index < count; index++)
        {
            bool back = index > 1 && Chance(index: index, kind: 2) < BackShare;
            bool large = !back && ((index == 0 && count >= FewDrops)
                    || Chance(index: index, kind: 1) < drops.LargeShare);
            double fast = Chance(index: index, kind: 3);
            double speed = drops.Slowest + ((drops.Fastest - drops.Slowest) * hard * fast * (large ? 0.6 : 1)
                    * (back ? 0.3 : 1));
            (double x, double y) = Turn(index: index, back: back, spread: BloodSpread, lift: BloodLift);
            double top = Math.Min(val1: _impact.Y + (Wide(index: index, kind: 6) * 2), val2: _impact.Ground - 0.1);
            (double x, double y) moves = (x * speed * PixelsPerUnit / 1000, y * speed * Rise * PixelsPerUnit / 1000);
            double size = drops.Small * (0.75 + (0.5 * Chance(index: index, kind: 7)));
            yield return new FightPiece
            {
                Kind = FightPieceKind.Drop,
                X = _impact.X + Wide(index: index, kind: 8),
                Y = top,
                SpeedX = moves.x,
                SpeedY = moves.y,
                Gravity = gravity,
                Drag = large ? LargeDrag : SmallDrag,
                Size = large ? drops.Large * (0.75 + (0.25 * Chance(index: index, kind: 7))) : size,
                At = _impact.At + (Chance(index: index, kind: 9) * SpurtMilliseconds),
                Length = Falls(height: _impact.Ground - top, speed: moves.y, gravity: gravity),
                Opacity = 1,
                Colour = _colour.Lit(factor: 0.85 + (0.3 * Chance(index: index, kind: 10))),
            };
        }
    }

    /// <summary>
    /// Gets the clouds: mist of blood where it bleeds, dust of cloth and improvised armour, and the flash on metal.
    /// </summary>
    internal IEnumerable<FightPiece> Puffs(bool blood)
    {
        if (blood && _impact.Damage > 0 && !Metal)
        {
            double thick = _impact.Force is FightForce.Plain ? 0.7 : 1;
            foreach (FightPiece puff in Cloud(numbers: _numbers.Mist, colour: _colour, share: thick, drift: 0.045,
                    loose: 0, kind: 20))
            {
                yield return puff;
            }
        }

        if (_impact.Wear is FightWear.Cloth or FightWear.Improvised)
        {
            foreach (FightPiece puff in Cloud(numbers: _numbers.Dust, colour: _numbers.Dust.Colour ?? _colour,
                    share: DustShare, drift: 0.012, loose: 1, kind: 30))
            {
                yield return puff;
            }
        }
    }

    /// <summary>
    /// Gets the sparks of a hit on metal. They bounce back to the attacker and upwards, so they do not lie over the
    /// blood, which goes the other way.
    /// </summary>
    internal IEnumerable<FightPiece> Sparks()
    {
        return Metal ? Shards(kind: FightPieceKind.Spark, numbers: _numbers.Sparks, share: 1, back: true) : [];
    }

    /// <summary>Gets the fibres of a hit on cloth and on improvised armour.</summary>
    internal IEnumerable<FightPiece> Fibers()
    {
        return _impact.Wear is FightWear.Cloth or FightWear.Improvised ? Shards(kind: FightPieceKind.Fiber,
                numbers: _numbers.Fibers, share: DustShare, back: false) : [];
    }

    /// <summary>Gets how long a piece falls until it touches the ground, in milliseconds.</summary>
    internal static double Falls(double height, double speed, double gravity)
    {
        return Math.Max(val1: 1, val2: (Math.Sqrt(d: (speed * speed) + (2 * gravity * Math.Max(val1: 0,
                val2: height))) - speed) / gravity);
    }

    private const double PixelsPerUnit = FoundationSpectator.PixelsPerUnit;

    /// <summary>The time in which the blood leaves the wound.</summary>
    private const double SpurtMilliseconds = 40;

    /// <summary>How fast the air stops a small and a large drop, as a share in a millisecond.</summary>
    private const double SmallDrag = 0.006;
    private const double LargeDrag = 0.003;

    /// <summary>What is left of the speed upwards and downwards, so that no drop flies over the heads.</summary>
    private const double Rise = 0.6;

    /// <summary>From this many drops on one of them is large in any case.</summary>
    private const int FewDrops = 6;

    /// <summary>Which share of the drops falls back to the attacker.</summary>
    private const double BackShare = 0.16;

    /// <summary>How far a drop leaves the direction of the blow, in radians, and how much the cone is lifted.</summary>
    private const double BloodSpread = 0.65;
    private const double BloodLift = 0.3;

    private readonly FightNumbers _numbers;
    private readonly FightImpact _impact;
    private readonly long _serial;
    private readonly double _share;
    private readonly (double x, double y) _way;
    private readonly FightColour _colour;

    private bool Metal => _impact.Wear is FightWear.Plate or FightWear.Helmet;

    /// <summary>Clothes give half of the dust and the fibres that improvised armour gives.</summary>
    private double DustShare => _impact.Wear is FightWear.Improvised ? 1 : 0.5;

    /// <summary>
    /// Gets the puffs of a cloud. The puffs of a loose cloud are thin, differ much in size, begin farther apart and go
    /// their own ways, so dust breaks up; the puffs of a tight one stay together as one mist.
    /// </summary>
    private IEnumerable<FightPiece> Cloud(PuffNumbers numbers, FightColour colour, double share, double drift,
            double loose, int kind)
    {
        int count = Count(amount: numbers.Amount * _share * share);
        for (int index = 0; index < count; index++)
        {
            double least = 0.6 - (0.25 * loose);
            double large = least + ((1 - least) * Chance(index: index, kind: kind));
            double wide = numbers.Radius * (0.6 + (0.3 * loose));
            yield return new FightPiece
            {
                Kind = FightPieceKind.Puff,
                X = _impact.X + (Wide(index: index, kind: kind + 1) * wide),
                Y = _impact.Y + (Wide(index: index, kind: kind + 2) * wide),
                SpeedX = (_way.x + (loose * Wide(index: index, kind: kind + 4))) * drift * large,
                SpeedY = ((_way.y + (loose * Wide(index: index, kind: kind + 5) * 0.6)) * drift * large)
                        - (drift * 0.2 * (1 - loose)),
                Size = numbers.Radius * large,
                At = _impact.At,
                Length = numbers.Length * large,
                Opacity = numbers.Opacity * (1 - (0.55 * loose)),
                Colour = colour.Lit(factor: 0.9 + (0.2 * Chance(index: index, kind: kind + 3))),
            };
        }
    }

    private IEnumerable<FightPiece> Shards(FightPieceKind kind, SparkNumbers numbers, double share, bool back)
    {
        int count = Count(amount: numbers.Amount * _share * share);
        for (int index = 0; index < count; index++)
        {
            double fast = 0.35 + (0.65 * Chance(index: index, kind: 40));
            (double x, double y) = Turn(index: index, back: back, spread: 1.1, lift: 0.35);
            double speed = numbers.Fastest * fast * PixelsPerUnit / 1000;
            double length = numbers.Length * (0.45 + (0.55 * Chance(index: index, kind: 41)));
            double gravity = _numbers.Drops.Gravity * PixelsPerUnit / 1_000_000 * (back ? 1 : 0.35);
            yield return new FightPiece
            {
                Kind = kind,
                X = _impact.X,
                Y = _impact.Y,
                SpeedX = x * speed,
                SpeedY = y * speed,
                Gravity = gravity,
                Size = back ? 0.28 : 0.22,
                At = _impact.At,
                Length = Math.Min(val1: length, val2: Falls(height: _impact.Ground - _impact.Y, speed: y * speed,
                        gravity: gravity)),
                Opacity = 1,
                Colour = numbers.Colour.Lit(factor: 0.85 + (0.15 * Chance(index: index, kind: 42))),
            };
        }
    }

    /// <summary>
    /// Gets a direction in a cone around the blow, or against it. The middle of the cone is likelier than its edge.
    /// Without a direction of the blow the pieces go to both sides.
    /// </summary>
    private (double x, double y) Turn(int index, bool back, double spread, double lift)
    {
        (double x, double y) = _way == (0, 0) ? (index % 2 == 0 ? 1 : -1, 0) : _way;
        (x, y) = back ? (-x, -y) : (x, y);
        double angle = (Chance(index: index, kind: 4) + Chance(index: index, kind: 5) - 1) * spread;
        (double sin, double cos) = Math.SinCos(x: angle);
        (x, y) = ((x * cos) - (y * sin), (x * sin) + (y * cos) - lift);
        double size = Math.Max(val1: 0.001, val2: Math.Sqrt(d: (x * x) + (y * y)));
        return (x / size, y / size);
    }

    /// <summary>
    /// Rounds an amount. What is less than one piece shows now and then instead of never.
    /// </summary>
    private int Count(double amount)
    {
        return (int)Math.Floor(d: amount + Chance(index: 0, kind: 60));
    }

    /// <summary>Gets a number from -1 to below 1.</summary>
    private double Wide(int index, int kind)
    {
        return (Chance(index: index, kind: kind) * 2) - 1;
    }

    private double Chance(int index, int kind)
    {
        return RigChance.Of(moment: (_serial * 1000) + index, offset: 0, kind: kind);
    }
}

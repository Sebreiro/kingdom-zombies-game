using System;
using System.Collections.Generic;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// Remembers the pieces of the fight effects and lists what shows at a game time. The number of pieces has a fixed
/// limit for each kind, so a fight of any size costs no more than that. A drop in the air always gets to the ground:
/// when every place is taken, new drops are left out. The hits themselves are short, so this machine
/// has to remember them: a player who joins late does not see the old blood.
/// </summary>
internal sealed class FightLedger
{
    internal FightLedger(FightNumbers numbers)
    {
        _numbers = numbers;
        _drops = new FightPool(limit: numbers.Drops.Limit, finishes: true);
        _spots = new FightPool(limit: numbers.Spots.Limit);
        _sparks = new FightPool(limit: numbers.SparkLimit);
        _dust = new FightPool(limit: numbers.DustLimit);
    }

    /// <summary>Gets or sets whether blood shows. Without it sparks, dust and fibres stay.</summary>
    internal bool Blood
    {
        get;
        set
        {
            field = value;
            if (!value)
            {
                Clear();
            }
        }
    } = true;

    /// <summary>Gets what lies on the ground.</summary>
    internal IReadOnlyList<FightMark> Ground => _ground;

    /// <summary>Gets what is in the air, from the back to the front.</summary>
    internal IReadOnlyList<FightMark> Air => _air;

    /// <summary>Gets how many pieces of each kind there are.</summary>
    internal (int Drops, int Spots, int Sparks, int Dust) Counts => (_drops.Count, _spots.Count, _sparks.Count,
            _dust.Count);

    /// <summary>Gets the most pieces that can ever be there.</summary>
    internal int Limit => _drops.Limit + _spots.Limit + _sparks.Limit + _dust.Limit;

    /// <summary>
    /// Starts the pieces of an impact. A far one gives less or nothing, and one with a broken number nothing.
    /// </summary>
    internal void Start(FightImpact impact)
    {
        double share = FightRange.Share(distance: impact.Distance, full: _numbers.FullRange, none: _numbers.Range);
        if (share <= 0 || !double.IsFinite(d: impact.At + impact.X + impact.Y + impact.Ground + impact.Damage))
        {
            return;
        }

        _serial++;
        Land(elapsed: impact.At);
        var spray = new FightSpray(numbers: _numbers, impact: impact, serial: _serial, share: share);
        Fill(pool: _drops, pieces: Blood ? spray.Drops(room: _drops.Room) : []);
        Fill(pool: _dust, pieces: spray.Puffs(blood: Blood));
        Fill(pool: _dust, pieces: spray.Fibers());
        Fill(pool: _sparks, pieces: spray.Sparks());
    }

    /// <summary>
    /// Lists what shows at a game time in <see cref="Ground"/> and <see cref="Air"/>. A time far before the last one is
    /// another run, and the old pieces go.
    /// </summary>
    internal void Show(double elapsed)
    {
        if (elapsed < _last - BackMilliseconds)
        {
            Clear();
        }

        _last = elapsed;
        Land(elapsed: elapsed);
        _sparks.Prune(elapsed: elapsed);
        _dust.Prune(elapsed: elapsed);
        _ground.Clear();
        _air.Clear();
        for (int index = 0; index < _spots.Count; index++)
        {
            Lie(piece: _spots.Pieces[index: index], index: index, elapsed: elapsed);
        }

        foreach (FightPool pool in (ReadOnlySpan<FightPool>)[_dust, _drops, _sparks])
        {
            foreach (FightPiece piece in pool.Pieces)
            {
                if (piece.At <= elapsed)
                {
                    _air.Add(item: Fly(piece: piece, age: elapsed - piece.At));
                }
            }
        }
    }

    internal void Clear()
    {
        foreach (FightPool pool in (ReadOnlySpan<FightPool>)[_drops, _spots, _sparks, _dust])
        {
            pool.Clear();
        }

        _ground.Clear();
        _air.Clear();
    }

    /// <summary>A guest's drawn time may go back a little, but a run that was loaded goes back far.</summary>
    private const double BackMilliseconds = 1000;

    /// <summary>The last part of the pool of spots, in which the oldest ones fade before they are replaced.</summary>
    private const double Crowded = 0.25;

    /// <summary>How long a drop needs to spread on the ground.</summary>
    private const double SpreadMilliseconds = 90;

    /// <summary>How long blood needs to dry, and how dark it is then.</summary>
    private const double DryMilliseconds = 9000;
    private const double DryLight = 0.62;

    /// <summary>How flat a spot is.</summary>
    private const double Flat = 0.34;

    /// <summary>How far the middle of a spot is below the line of the ground, so that it lies in the soil.</summary>
    private const double SpotDepth = 0.2;

    /// <summary>How long the trail of a drop, of a spark and of a fibre is, in milliseconds of its flight.</summary>
    private const double DropTrail = 7;
    private const double SparkTrail = 16;
    private const double FiberTrail = 9;

    private readonly FightNumbers _numbers;
    private readonly FightPool _drops;
    private readonly FightPool _spots;
    private readonly FightPool _sparks;
    private readonly FightPool _dust;
    private readonly List<FightMark> _ground = [];
    private readonly List<FightMark> _air = [];
    private long _serial;
    private double _last = double.NegativeInfinity;

    private static void Fill(FightPool pool, IEnumerable<FightPiece> pieces)
    {
        foreach (FightPiece piece in pieces)
        {
            pool.Add(piece: piece);
        }
    }

    /// <summary>Turns the drops that have reached the ground into spots.</summary>
    private void Land(double elapsed)
    {
        foreach (FightPiece drop in _drops.Pieces)
        {
            if (drop.Ends > elapsed)
            {
                continue;
            }

            (double x, double y) = drop.Place(age: drop.Length);
            _spots.Add(piece: new FightPiece
            {
                Kind = FightPieceKind.Spot,
                X = x,
                Y = y,
                SpeedX = drop.Moves(age: drop.Length).x,
                Size = drop.Size,
                At = drop.Ends,
                Length = _numbers.Spots.Length,
                Opacity = _numbers.Spots.Opacity,
                Colour = drop.Colour,
            });
        }

        _drops.Prune(elapsed: elapsed);
        _spots.Prune(elapsed: elapsed);
    }

    /// <summary>
    /// Lists a spot. It spreads, dries and fades. When the pool gets full the oldest ones fade first, so none vanishes
    /// at once.
    /// </summary>
    private void Lie(FightPiece piece, int index, double elapsed)
    {
        double age = elapsed - piece.At;
        if (age < 0)
        {
            return;
        }

        double soft = Math.Max(val1: 1, val2: _spots.Limit * Crowded);
        double alpha = Math.Min(val1: Math.Min(val1: 1, val2: (piece.Length - age) / _numbers.Spots.Fade),
                val2: Math.Min(val1: 1, val2: (_spots.Limit - _spots.Count + index + 1) / soft));
        double spread = 0.5 + (0.5 * Math.Min(val1: 1, val2: age / SpreadMilliseconds));
        double along = ((piece.Size * 1.7) + Math.Min(val1: piece.Size * 2, val2: Math.Abs(value: piece.SpeedX) * 8))
                * spread;
        _ground.Add(item: new FightMark
        {
            X = piece.X,
            Y = piece.Y + SpotDepth,
            Along = along,
            Across = piece.Size * 1.7 * Flat,
            Way = (1, 0),
            Colour = piece.Colour.Lit(factor: 1 - ((1 - DryLight) * Math.Min(val1: 1, val2: age / DryMilliseconds))),
            Alpha = piece.Opacity * alpha,
        });
    }

    private static FightMark Fly(FightPiece piece, double age)
    {
        (double x, double y) = piece.Place(age: age);
        (double x, double y) moves = piece.Moves(age: age);
        double speed = Math.Sqrt(d: (moves.x * moves.x) + (moves.y * moves.y));
        double progress = age / piece.Length;
        bool puff = piece.Kind is FightPieceKind.Puff;
        double size = puff ? piece.Size * (0.4 + (0.6 * Math.Sqrt(d: progress))) : piece.Size;
        double trail = piece.Kind switch
        {
            FightPieceKind.Drop => speed * DropTrail,
            FightPieceKind.Spark => speed * SparkTrail * (1 - (0.6 * progress)),
            FightPieceKind.Fiber => speed * FiberTrail,
            _ => 0,
        };
        return new FightMark
        {
            X = x,
            Y = y,
            Along = size + trail,
            Across = size,
            Way = speed > 0 && !puff ? (moves.x / speed, moves.y / speed) : (1, 0),
            Colour = piece.Kind is FightPieceKind.Spark ? piece.Colour.Toward(other: new FightColour
            {
                Red = 1,
                Green = 0.97,
                Blue = 0.85,
            }, share: Math.Max(val1: 0, val2: 1 - (progress * 1.6))) : piece.Colour,
            Alpha = piece.Opacity * piece.Kind switch
            {
                FightPieceKind.Drop => 1,
                FightPieceKind.Puff => 1 - progress,
                _ => Math.Min(val1: 1, val2: 2.5 * (1 - progress)),
            },
            Soft = puff,
        };
    }
}

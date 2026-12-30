using System;
using System.Collections.Generic;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// A fixed number of pieces in the order in which they came. In a full pool a new one takes the place of the oldest,
/// or, where the pieces have to finish their way, is left out.
/// </summary>
internal sealed class FightPool
{
    internal FightPool(int limit, bool finishes = false)
    {
        Limit = limit;
        _finishes = finishes;
        _pieces = new List<FightPiece>(capacity: limit);
    }

    internal int Limit { get; }
    internal int Count => _pieces.Count;
    internal IReadOnlyList<FightPiece> Pieces => _pieces;

    /// <summary>
    /// Gets which share of an impact still has room. The first half of the pool is given away freely; then the impacts
    /// get smaller, so a crowd thins its own blood out instead of cutting off the drops in the air.
    /// </summary>
    internal double Room => Math.Clamp(value: 2.0 * (Limit - Count) / Limit, min: 0.2, max: 1);

    internal void Add(FightPiece piece)
    {
        if (_pieces.Count >= Limit)
        {
            if (_finishes)
            {
                return;
            }

            _pieces.RemoveAt(index: 0);
        }

        _pieces.Add(item: piece);
    }

    /// <summary>Removes what is over at a game time.</summary>
    internal void Prune(double elapsed)
    {
        _ = _pieces.RemoveAll(match: piece => piece.Ends <= elapsed);
    }

    internal void Clear()
    {
        _pieces.Clear();
    }

    private readonly bool _finishes;
    private readonly List<FightPiece> _pieces;
}

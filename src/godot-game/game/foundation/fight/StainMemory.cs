using System;
using System.Collections.Generic;
using System.Linq;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// Remembers how stained bodies and weapons are. A stain rises with each hit and fades with the game time. It is only
/// known on this machine, so a player who joins late sees clean clothes.
/// </summary>
internal sealed class StainMemory
{
    internal StainMemory(StainNumbers numbers)
    {
        _numbers = numbers;
    }

    /// <summary>Gets or sets whether stains show. They are remembered also while they do not.</summary>
    internal bool On { get; set; } = true;

    /// <summary>Gets how many bodies and weapons are remembered.</summary>
    internal int Count => _stains.Count;

    /// <summary>
    /// Gets the key of a weapon: a knife that the attacker puts away and takes again is still stained.
    /// </summary>
    internal static string Weapon(string actor, string item)
    {
        return actor + "\n" + item;
    }

    /// <summary>Gets the name that a bare hand has in place of an item.</summary>
    internal static string Fist(bool right)
    {
        return right ? "fist.right" : "fist.left";
    }

    /// <summary>Stains the clothes of a body that lost health.</summary>
    internal void Body(string actor, double damage, FightColour colour, double at)
    {
        Add(key: actor, amount: damage * _numbers.BodyPerDamage, colour: colour, at: at);
    }

    /// <summary>Stains the weapon that took the health.</summary>
    internal void Weapon(string actor, string item, double damage, FightColour colour, double at)
    {
        Add(key: Weapon(actor: actor, item: item), amount: damage * _numbers.WeaponPerDamage, colour: colour, at: at);
    }

    /// <summary>
    /// Gets the stain of a body by its ID, or of a weapon by its key, at a game time. The level is 0 when it is clean.
    /// </summary>
    internal FightStain Of(string key, double elapsed)
    {
        return On && _stains.TryGetValue(key: key, value: out (double amount, double at, FightColour colour) stain)
                ? new FightStain { Level = Left(stain: stain, elapsed: elapsed), Colour = stain.colour } : default;
    }

    /// <summary>
    /// Forgets the stains that faded away, once in a frame. With none left nobody asks for blood any more.
    /// </summary>
    internal void Fade(double elapsed)
    {
        foreach (KeyValuePair<string, (double amount, double at, FightColour colour)> row in _stains)
        {
            if (Left(stain: row.Value, elapsed: elapsed) <= 0)
            {
                _ = _stains.Remove(key: row.Key);
            }
        }
    }

    internal void Clear()
    {
        _stains.Clear();
    }

    /// <summary>How many stains are remembered. The weakest one goes first.</summary>
    private const int MostStains = 256;

    private readonly StainNumbers _numbers;
    private readonly Dictionary<string, (double amount, double at, FightColour colour)> _stains =
            new(comparer: StringComparer.Ordinal);

    private void Add(string key, double amount, FightColour colour, double at)
    {
        if (!(amount > 0))
        {
            return;
        }

        bool known = _stains.TryGetValue(key: key, value: out (double amount, double at, FightColour colour) old);
        double left = known ? Left(stain: old, elapsed: at) : 0;
        if (!known && _stains.Count >= MostStains)
        {
            _ = _stains.Remove(key: _stains.MinBy(keySelector: row => Left(stain: row.Value, elapsed: at)).Key);
        }

        double level = Math.Min(val1: 1, val2: left + amount);
        _stains[key] = (level, at, left > 0 ? old.colour.Toward(other: colour, share: Math.Min(val1: 1,
                val2: amount / level)) : colour);
    }

    private double Left((double amount, double at, FightColour colour) stain, double elapsed)
    {
        return Math.Clamp(value: stain.amount - (Math.Max(val1: 0, val2: elapsed - stain.at) / _numbers.Length),
                min: 0, max: 1);
    }
}

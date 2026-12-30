using System;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// The keys under which <see cref="StainMemory"/> knows the weapons and the fists of one figure. They are made anew
/// only when another actor or another item comes, so a figure that asks for its stains in every frame makes no text.
/// </summary>
internal sealed class StainKeys
{
    /// <summary>Takes the actor and what its hands hold now.</summary>
    internal void Follow(string actor, string right, string left)
    {
        bool same = StringComparer.Ordinal.Equals(x: actor, y: _actor);
        if (!same)
        {
            _actor = actor;
            _fists = (StainMemory.Weapon(actor: actor, item: StainMemory.Fist(right: true)),
                    StainMemory.Weapon(actor: actor, item: StainMemory.Fist(right: false)));
        }

        if (!same || !StringComparer.Ordinal.Equals(x: right, y: _items.Right))
        {
            _weapons.Right = StainMemory.Weapon(actor: actor, item: right);
        }

        if (!same || !StringComparer.Ordinal.Equals(x: left, y: _items.Left))
        {
            _weapons.Left = StainMemory.Weapon(actor: actor, item: left);
        }

        _items = (right, left);
    }

    /// <summary>Gets the key of the weapon in a hand.</summary>
    internal string Weapon(bool right)
    {
        return right ? _weapons.Right : _weapons.Left;
    }

    /// <summary>Gets the key of a bare hand.</summary>
    internal string Fist(bool right)
    {
        return right ? _fists.Right : _fists.Left;
    }

    private string? _actor;
    private (string Right, string Left) _items = ("", "");
    private (string Right, string Left) _weapons = ("", "");
    private (string Right, string Left) _fists = ("", "");
}

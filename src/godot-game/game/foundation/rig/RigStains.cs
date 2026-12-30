using System;
using System.Collections.Generic;
using Godot;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Fight.Drawing;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The blood on one rig: on the skin and the clothes, on the weapon in each hand and on the hands that struck without
/// one. It makes a paint only for what is stained, so a clean figure costs a few lookups and never a node, and nothing
/// while no blood is remembered. A weapon
/// keeps its stain for its owner: out of sight in the bag the blood goes on to fade, and what is left shows when the
/// weapon is taken again. In the hands of somebody else it is clean.
/// </summary>
internal sealed class RigStains : IDisposable
{
    /// <summary>Cleans every picture, for a rig that goes to another actor or away.</summary>
    public void Dispose()
    {
        _gateway.RequireThread();
        for (int index = 0; index < _paints.Length; index++)
        {
            _paints[index]?.Dispose();
            _paints[index] = null;
        }

        (_stained, _version) = (false, -1);
    }

    internal RigStains(RigLayers layers, RigPlaces places, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _layers = layers;
        _places = places;
    }

    /// <summary>
    /// Shows the stains of an actor at a game time. The seed gives the actor its own spots.
    /// </summary>
    internal void Show(FightEffects fight, string actor, int seed, double elapsed)
    {
        _gateway.RequireThread();
        if (fight.Stains.Count == 0 && !_stained)
        {
            return;
        }

        _keys.Follow(actor: actor, right: _layers.Item(right: true), left: _layers.Item(right: false));
        bool changed = _version != _layers.Version;
        FightStain body = fight.Stains.Of(key: actor, elapsed: elapsed);
        _stained = body.Level > 0;
        for (int side = 0; side < 2; side++)
        {
            bool right = side == 0;
            FightStain weapon = fight.Stains.Of(key: _keys.Weapon(right: right), elapsed: elapsed);
            if (_layers.Weapon(right: right) is { } piece)
            {
                Paint(fight: fight, index: Weapons + side, seed: seed, stain: weapon)?.Weapon(piece: piece,
                        grip: _places.Grip(right: right), stain: weapon);
            }
            else
            {
                _paints[Weapons + side]?.Clear();
            }

            FightStain fist = fight.Stains.Of(key: _keys.Fist(right: right), elapsed: elapsed);
            _stained |= weapon.Level > 0 || fist.Level > 0;
            Polygon2D? hand = fist.Level > body.Level ? _layers.Hand(right: right) : null;
            changed |= hand != _hands[side];
            _hands[side] = hand;
            if (hand is null)
            {
                _paints[Fists + side]?.Clear();
            }
            else
            {
                Paint(fight: fight, index: Fists + side, seed: seed, stain: fist)?.Weapon(piece: hand,
                        grip: _places.Shoulder(right: right), stain: fist);
            }
        }

        if (Paint(fight: fight, index: 0, seed: seed, stain: body) is { } paint)
        {
            if (changed)
            {
                Dress();
            }

            paint.Body(pieces: _pieces, stain: body);
        }

        _version = _paints[0] is null ? -1 : _layers.Version;
    }

    private const int Weapons = 1;
    private const int Fists = 3;

    private readonly MainThreadGateway _gateway;
    private readonly RigLayers _layers;
    private readonly RigPlaces _places;

    /// <summary>The paints of the body, of the right and the left weapon, and of the right and the left hand.</summary>
    private readonly StainPaint?[] _paints = new StainPaint?[5];
    private readonly StainKeys _keys = new();

    /// <summary>
    /// The pictures of the hands that are bloodier than the body. The paint of the body leaves them out, because a
    /// picture has one paint; on a body that is stained more, the hand is stained like the rest of it.
    /// </summary>
    private readonly Polygon2D?[] _hands = new Polygon2D?[2];
    private readonly List<Polygon2D> _pieces = [];

    /// <summary>
    /// Whether the last call found a stain. The next one then runs in any case, because it cleans the pictures.
    /// </summary>
    private bool _stained;

    /// <summary>The clothes that the paint of the body knows, or -1 without one.</summary>
    private int _version = -1;

    /// <summary>Gets the paint of a part, made at its first stain; null while there never was one.</summary>
    private StainPaint? Paint(FightEffects fight, int index, int seed, FightStain stain)
    {
        _gateway.RequireThread();
        return _paints[index] ??= stain.Level > 0 ? fight.Paint(seed: seed + (index * 7)) : null;
    }

    private void Dress()
    {
        _gateway.RequireThread();
        _pieces.Clear();
        foreach (Polygon2D piece in _layers.Clothes())
        {
            if (piece != _hands[0] && piece != _hands[1])
            {
                _pieces.Add(item: piece);
            }
        }
    }
}

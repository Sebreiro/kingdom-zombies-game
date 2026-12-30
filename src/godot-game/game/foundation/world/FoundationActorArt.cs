using System;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Fight.Drawing;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Physics;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// The art of one projected actor or corpse: a rig of its body under the actor node, dressed from the projected
/// equipment and moved by the rig motion on the game clock, and by the physics when the actor is dead. The actor node
/// keeps the bow stage as metadata for the draw observer.
/// </summary>
internal sealed class FoundationActorArt : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _rig.Dispose();
        _root.GetParent().RemoveChild(node: _root);
        _root.QueueFree();
    }

    /// <summary>Takes over a rig of the body that waits for a new actor, or builds one.</summary>
    internal FoundationActorArt(Node2D root, MainThreadGateway gateway, FoundationAppearanceAssets assets,
            string body, RigActor? waiting = null)
    {
        gateway.RequireThread();
        _root = root;
        _gateway = gateway;
        waiting?.Enter(root: root);
        _rig = waiting ?? new RigActor(root: root, gateway: gateway, library: assets.Rigs, body: body);
        RigFacts facts = assets.Facts(body: body, node: root.Name.ToString());
        _motion = new RigMotion(facts: facts);
        _offset = facts.Offset;
    }

    internal string Body => _rig.Body;

    /// <summary>Gets the audible moments of the motion in the last frame; none without a turn in it.</summary>
    internal ImmutableArray<RigBeat> Beats { get; private set; } = [];

    /// <summary>Gets the game time of the last turn, or none before the first one.</summary>
    internal long? TurnedAt { get; private set; }

    /// <summary>Gets whether this is or was the figure of a body.</summary>
    internal bool Fallen { get; private set; }

    /// <summary>Gets how the body lies in which nothing moves any more; none while it is alive or falls.</summary>
    internal RigRest? Rest => _rig.Rest;

    /// <summary>Gets where the parts of the drawn body and its weapons are.</summary>
    internal RigPlaces Places => _rig.Places;

    /// <summary>Shows the blood on the character, its clothes and its weapons at a game time.</summary>
    internal void Stain(FightEffects fight, string actor, double elapsed)
    {
        _gateway.RequireThread();
        _rig.Stain(fight: fight, actor: actor, seed: (int)(_offset * 1000), elapsed: elapsed);
    }

    /// <summary>
    /// Goes on as the body of its character under another node name, and falls out of the last pose of the living one.
    /// One that already falls goes on turning, and one that lies is not tipped over again.
    /// </summary>
    internal void Die(string name, EquipmentProjectionSubject corpse, EquipmentProjectionFrame frame)
    {
        _gateway.RequireThread();
        _root.Name = name;
        _root.RemoveMeta(name: "bow_stage");
        Fallen = true;
        _push = TurnedAt is null || frame.Elapsed - corpse.DiedAt > SeenMilliseconds ? null
                : DeathBlow.Push(body: corpse, frame: frame, way: _way, offset: _offset);
        if (_push is { } push && _roll is { } roll)
        {
            _push = push with { Tip = roll };
        }
    }

    /// <summary>
    /// Puts the figure at a place and on a layer above its parent's. Without a turn nothing else happens in a frame.
    /// </summary>
    internal void Place(Vector2 at, int layer)
    {
        _gateway.RequireThread();
        _root.Position = at;
        _root.ZIndex = layer;
        Beats = [];
    }

    /// <summary>Takes the figure out of the world and gets its rig for another actor.</summary>
    internal RigActor Release()
    {
        _gateway.RequireThread();
        _rig.Leave();
        _root.GetParent().RemoveChild(node: _root);
        _root.QueueFree();
        return _rig;
    }

    /// <summary>
    /// Gives the figure its turn: it shows the subject at a moment, a place and a layer above its parent's. The cursor
    /// is the live pointer of the local actor, and the target is what an archer without a public draw is about to shoot
    /// at. The rest is how the body lay when a figure last showed it. A hit can hold the motion at an earlier
    /// <paramref name="drawn"/> time, while the place goes on.
    /// </summary>
    internal void Apply(EquipmentProjectionSubject subject, long elapsed, Vector2 at,
            (double x, double y)? cursor, string? work = null, (double x, double y)? target = null, int layer = 0,
            RigRest? rest = null, long? drawn = null)
    {
        _gateway.RequireThread();
        long shown = drawn ?? elapsed;
        Place(at: at, layer: layer);
        if (_layers.IsDefault || _crowned != subject.Crowned
                || !Enumerable.SequenceEqual(first: subject.Layers, second: _layers))
        {
            _layers = subject.Layers;
            _crowned = subject.Crowned;
            _rig.Wear(layers: _layers, crowned: _crowned);
        }

        RigFrame frame = _motion.Advance(subject: subject, elapsed: shown, cursor: cursor,
                work: subject.DiedAt.HasValue ? null : work, target: target);
        if (frame.Dead && !_falls)
        {
            _falls = true;
            _rig.Fall(fall: new RigFall
            {
                Push = _push ?? default,
                Ground = (GroundY - at.Y) / RigNames.WorldScale,
                Offset = _offset,
                Late = _push is null,
                Rest = rest,
            });
        }

        _roll = frame.Roll;
        Move(subject: subject, elapsed: elapsed);
        (Beats, TurnedAt, Fallen) = (frame.Beats, elapsed, frame.Dead);
        _rig.Show(frame: frame, at: at, elapsed: shown);
        if (!frame.Dead)
        {
            _root.SetMeta(name: "bow_stage", value: frame.BowStage);
        }
    }

    /// <summary>A body that is first drawn this long after the death was not seen falling, and lies there.</summary>
    private const double SeenMilliseconds = 700;

    /// <summary>The line of the ground in the pixels of the world.</summary>
    private const float GroundY = WorldCamera.GroundWorldPixels;

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly RigActor _rig;
    private readonly RigMotion _motion;
    private readonly double _offset;
    private ImmutableArray<EquipmentProjectionLayer> _layers;
    private bool _crowned;
    private FallPush? _push;
    private bool _falls;

    /// <summary>How fast the living body turned over in its last frame; none when it stood.</summary>
    private double? _roll;
    private (double x, double y) _at;
    private (double x, double y) _way;

    /// <summary>
    /// Remembers how the living character moves, in subunits in a millisecond. A body flies on in this way.
    /// </summary>
    private void Move(EquipmentProjectionSubject subject, long elapsed)
    {
        if (TurnedAt is { } last && elapsed > last && !subject.DiedAt.HasValue)
        {
            double passed = elapsed - last;
            _way = ((_way.x + ((subject.At.x - _at.x) / passed)) / 2, (_way.y + ((subject.At.y - _at.y) / passed)) / 2);
        }

        _at = subject.At;
    }
}

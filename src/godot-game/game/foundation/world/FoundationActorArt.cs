using System;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// The art of one projected actor or corpse: a rig of its body under the actor node, dressed from the projected
/// equipment and moved by the rig motion on the game clock. The actor node keeps the bow stage as metadata for
/// the draw observer.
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
        _motion = new RigMotion(facts: _rig.Facts(offset: RigBodies.Hash(text: root.Name.ToString()) % 1000 / 1000.0,
                collapseMilliseconds: assets.CollapseMilliseconds));
    }

    internal string Body => _rig.Body;

    /// <summary>Gets the audible moments of the motion in the last frame; none without a turn in it.</summary>
    internal ImmutableArray<RigBeat> Beats { get; private set; } = [];

    /// <summary>Gets the game time of the last turn, or none before the first one.</summary>
    internal long? TurnedAt { get; private set; }

    /// <summary>Gets whether this is or was the figure of a body.</summary>
    internal bool Fallen { get; private set; }

    /// <summary>Gets whether this is a fallen body in which nothing moves any more.</summary>
    internal bool Rests { get; private set; }

    /// <summary>
    /// Goes on under another node name, so a body falls out of the last pose of its living character.
    /// </summary>
    internal void Rename(string name)
    {
        _gateway.RequireThread();
        _root.Name = name;
        _root.RemoveMeta(name: "bow_stage");
        Fallen = true;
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
    /// at.
    /// </summary>
    internal void Apply(EquipmentProjectionSubject subject, long elapsed, Vector2 at,
            (double x, double y)? cursor, string? work = null, (double x, double y)? target = null, int layer = 0)
    {
        _gateway.RequireThread();
        Place(at: at, layer: layer);
        if (_layers.IsDefault || _crowned != subject.Crowned
                || !Enumerable.SequenceEqual(first: subject.Layers, second: _layers))
        {
            _layers = subject.Layers;
            _crowned = subject.Crowned;
            _rig.Wear(layers: _layers, crowned: _crowned);
        }

        RigFrame frame = _motion.Advance(subject: subject, elapsed: elapsed, cursor: cursor,
                work: subject.DiedAt.HasValue ? null : work, target: target);
        (Beats, Rests, TurnedAt, Fallen) = (frame.Beats, frame.Rests, elapsed, subject.DiedAt.HasValue);
        _rig.Show(frame: frame);
        if (!subject.DiedAt.HasValue)
        {
            _root.SetMeta(name: "bow_stage", value: frame.BowStage);
        }
    }

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly RigActor _rig;
    private readonly RigMotion _motion;
    private ImmutableArray<EquipmentProjectionLayer> _layers;
    private bool _crowned;
}

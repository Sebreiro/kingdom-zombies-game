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

    internal FoundationActorArt(Node2D root, MainThreadGateway gateway, FoundationAppearanceAssets assets,
            string body)
    {
        gateway.RequireThread();
        _root = root;
        _gateway = gateway;
        _body = body;
        _rig = new RigActor(root: root, gateway: gateway, library: assets.Rigs, body: body);
        _motion = new RigMotion(facts: _rig.Facts(offset: RigBodies.Hash(text: root.Name.ToString()) % 1000 / 1000.0,
                collapseMilliseconds: assets.CollapseMilliseconds));
    }

    /// <summary>Gets the audible moments of the motion in the last frame.</summary>
    internal ImmutableArray<RigBeat> Beats { get; private set; } = [];

    /// <summary>
    /// Gets whether this character can be the one that lies there now: the same body, about the same place.
    /// </summary>
    internal bool Becomes(EquipmentProjectionSubject corpse)
    {
        return _shown is { DiedAt: null } living && living.Hostile == corpse.Hostile
                && StringComparer.Ordinal.Equals(x: _body, y: corpse.Body)
                && Math.Abs(value: living.At.x - corpse.At.x) < SameSubunits
                && Math.Abs(value: living.At.y - corpse.At.y) < SameSubunits;
    }

    /// <summary>
    /// Goes on under another node name, so a body falls out of the last pose of its living character.
    /// </summary>
    internal void Rename(string name)
    {
        _gateway.RequireThread();
        _root.Name = name;
        _root.RemoveMeta(name: "bow_stage");
    }

    /// <summary>
    /// Shows the subject at a moment and a place. The cursor is the live pointer of the local actor, and the target is
    /// what an archer without a public draw is about to shoot at.
    /// </summary>
    internal void Apply(EquipmentProjectionSubject subject, long elapsed, Vector2 at,
            (double x, double y)? cursor, string? work = null, (double x, double y)? target = null)
    {
        _gateway.RequireThread();
        _root.Position = at;
        _shown = subject;
        if (_layers.IsDefault || _crowned != subject.Crowned
                || !Enumerable.SequenceEqual(first: subject.Layers, second: _layers))
        {
            _layers = subject.Layers;
            _crowned = subject.Crowned;
            _rig.Wear(layers: _layers, crowned: _crowned);
        }

        RigFrame frame = _motion.Advance(subject: subject, elapsed: elapsed, cursor: cursor,
                work: subject.DiedAt.HasValue ? null : work, target: target);
        Beats = frame.Beats;
        _rig.Show(frame: frame);
        if (!subject.DiedAt.HasValue)
        {
            _root.SetMeta(name: "bow_stage", value: frame.BowStage);
        }
    }

    /// <summary>How far a character can come between its last living state and its body.</summary>
    private const double SameSubunits = 1500;

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly RigActor _rig;
    private readonly RigMotion _motion;
    private readonly string _body;
    private EquipmentProjectionSubject? _shown;
    private ImmutableArray<EquipmentProjectionLayer> _layers;
    private bool _crowned;
}

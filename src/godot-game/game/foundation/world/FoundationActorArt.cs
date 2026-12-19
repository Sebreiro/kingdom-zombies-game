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
        _rig = new RigActor(root: root, gateway: gateway, library: assets.Rigs, body: body);
        _motion = new RigMotion(walkStride: _rig.Stride(gait: "walk"), jogStride: _rig.Stride(gait: "jog"),
                runStride: _rig.Stride(gait: "run"),
                offset: RigBodies.Hash(text: root.Name.ToString()) % 1000 / 1000.0,
                collapseMilliseconds: CollapseMilliseconds);
    }

    internal void Apply(EquipmentProjectionSubject subject, long elapsed, Vector2 at,
            (double x, double y)? cursor, string? work = null)
    {
        _gateway.RequireThread();
        _root.Position = at;
        if (_layers.IsDefault || _crowned != subject.Crowned
                || !Enumerable.SequenceEqual(first: subject.Layers, second: _layers))
        {
            _layers = subject.Layers;
            _crowned = subject.Crowned;
            _rig.Wear(layers: _layers, crowned: _crowned);
        }

        RigFrame frame = _motion.Advance(subject: subject, elapsed: elapsed, cursor: cursor,
                work: subject.DiedAt.HasValue ? null : work);
        _rig.Show(frame: frame);
        if (!subject.DiedAt.HasValue)
        {
            _root.SetMeta(name: "bow_stage", value: frame.BowStage);
        }
    }

    private const double CollapseMilliseconds = 700;

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly RigActor _rig;
    private readonly RigMotion _motion;
    private ImmutableArray<EquipmentProjectionLayer> _layers;
    private bool _crowned;
}

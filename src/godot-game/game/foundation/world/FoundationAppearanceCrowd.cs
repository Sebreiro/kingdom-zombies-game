using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>Owns the figures of the characters and bodies of the drawn state, survivors and zombies alike.</summary>
internal sealed class FoundationAppearanceCrowd : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _cast.Clear();
    }

    /// <summary>The root holds the figures, and the beats take what they do that sounds.</summary>
    internal FoundationAppearanceCrowd(Node2D root, MainThreadGateway gateway, FoundationAppearanceAssets assets,
            RigBeats beats)
    {
        gateway.RequireThread();
        _root = root;
        _gateway = gateway;
        _assets = assets;
        _beats = beats;
        _cast = new AppearanceCast<FoundationActorArt>(create: Create, fall: (art, corpse) =>
                art.Rename(name: FoundationActorNode.Name(actorId: corpse.Id)));
    }

    /// <summary>
    /// Shows a state. The aim is the live pointer of the player's own character, the works name the camp work that a
    /// character does, and the prey is what a hunter aims at.
    /// </summary>
    internal void Project(EquipmentProjectionFrame frame, string? own, (double x, double y)? aim,
            IReadOnlyDictionary<string, string> works, IReadOnlyDictionary<string, (double x, double y)> prey)
    {
        _gateway.RequireThread();
        _cast.Follow(frame: frame, own: own);
        foreach (EquipmentProjectionSubject subject in frame.Actors.Concat(second: frame.Corpses))
        {
            if (_cast.Find(subject: subject) is not { } art)
            {
                continue;
            }

            art.Apply(subject: subject, elapsed: frame.Elapsed,
                    at: Point(frame: frame, position: subject.At, gateway: _gateway),
                    cursor: StringComparer.Ordinal.Equals(x: subject.Id, y: own) ? aim : null,
                    work: works.GetValueOrDefault(key: subject.Id),
                    target: ArcherSight.For(archer: subject, frame: frame, prey: prey),
                    layer: subject.Hostile ? 0 : SurvivorZ);
            foreach (RigBeat beat in art.Beats)
            {
                _beats.Add(actor: subject, beat: beat);
            }
        }
    }

    /// <summary>Gets a place of the state in pixels of the world layer.</summary>
    internal static Vector2 Point(EquipmentProjectionFrame frame, (double x, double y) position,
            MainThreadGateway gateway)
    {
        gateway.RequireThread();
        return new Vector2(x: (float)((position.x - frame.Origin) * 16 / 1000),
                y: 540 - (float)((position.y - frame.Ground) * 16 / 1000));
    }

    /// <summary>
    /// What a survivor adds to the layer of the characters. A survivor stands in front of the rocks of a portal, while
    /// a zombie comes out from behind them.
    /// </summary>
    private const int SurvivorZ = 2;

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationAppearanceAssets _assets;
    private readonly RigBeats _beats;
    private readonly AppearanceCast<FoundationActorArt> _cast;

    private FoundationActorArt Create(EquipmentProjectionSubject subject)
    {
        _gateway.RequireThread();
        var node = new Node2D { Name = FoundationActorNode.Name(actorId: subject.Id) };
        _root.AddChild(node: node);
        return new FoundationActorArt(root: node, gateway: _gateway, assets: _assets, body: subject.Body);
    }
}

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Builds the survivor that stands between the equipment slots: the survivor rig at rest in full colour, wearing the
/// given layers. The rig scene belongs to the engine's resource cache, so it is only dropped here, not freed.
/// </summary>
internal sealed class InventoryPaneFigure : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _scene = null;
    }

    internal InventoryPaneFigure(MainThreadGateway gateway)
    {
        _gateway = gateway;
    }

    /// <summary>
    /// Builds the figure, scaled to stand centred inside a frame of the given place and size. Every layer that is not
    /// worn is removed, and so are the animation nodes, because the figure never moves.
    /// </summary>
    internal Control Build(Vector2 position, Vector2 size, ImmutableArray<EquipmentProjectionLayer> worn)
    {
        _gateway.RequireThread();
        _scene ??= HubResources.Keep(resource: ResourceLoader.Load<PackedScene>(path: "res://"
                + RigBodies.ScenePath(body: RigBodies.Survivor)))
                ?? throw new InvalidDataException(message: "INVENTORY_SILHOUETTE");
        Node2D rig = _scene.Instantiate<Node2D>();
        rig.Name = "Rig";
        foreach (Node node in rig.GetChildren().Where(predicate: child => child is AnimationMixer))
        {
            Remove(node: node);
        }

        Dress(art: rig.GetNode(path: "Art"), worn: worn);
        float height = rig.GetMeta(name: "height").AsSingle();
        float scale = Math.Min(val1: size.X / (height * Aspect), val2: size.Y / (height * Margin));
        rig.Scale = new Vector2(x: scale, y: scale);
        rig.Position = new Vector2(x: size.X / 2, y: (size.Y + (height * scale)) / 2);
        var frame = new Control
        {
            Name = "Silhouette",
            Position = position,
            Size = size,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        };
        frame.AddChild(node: rig);
        return frame;
    }

    /// <summary>Width a standing figure needs, as a share of its height.</summary>
    private const float Aspect = 0.4f;
    /// <summary>Height a standing figure needs with a little air above and below, as a share of its height.</summary>
    private const float Margin = 1.06f;

    private readonly MainThreadGateway _gateway;
    private PackedScene? _scene;

    /// <summary>Shows the worn layers of the rig and removes the others. The body has no slot and stays.</summary>
    private void Dress(Node art, ImmutableArray<EquipmentProjectionLayer> worn)
    {
        _gateway.RequireThread();
        var broken = worn.ToDictionary(keySelector: layer => (layer.Slot, layer.Item),
                elementSelector: layer => layer.Broken);
        foreach (CanvasItem layer in art.GetChildren().OfType<CanvasItem>())
        {
            if (!layer.HasMeta(name: "slot"))
            {
                continue;
            }

            if (broken.TryGetValue(key: (layer.GetMeta(name: "slot").AsString(), layer.GetMeta(name: "item")
                    .AsString()), value: out bool tinted))
            {
                layer.Visible = true;
                layer.SelfModulate = tinted ? RigLayers.BrokenTint : Colors.White;
            }
            else
            {
                Remove(node: layer);
            }
        }
    }

    private void Remove(Node node)
    {
        _gateway.RequireThread();
        node.GetParent().RemoveChild(node: node);
        node.QueueFree();
    }
}

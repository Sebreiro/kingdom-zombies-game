using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.World;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// Reads for a draw record which characters, bodies and arrows of the state have a figure on the screen, and where.
/// </summary>
internal static class FoundationDrawFigures
{
    /// <summary>
    /// Gets one entry for each figure, one for the outline of the selected target, and one for the layer of what hits
    /// leave in the picture, which is there from the first of them on. A state without a run has none.
    /// </summary>
    internal static List<object> Observe(Node2D world, JsonElement sample, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var entries = new List<object>();
        if (!sample.TryGetProperty(propertyName: "survivors", value: out JsonElement phase)
                || phase.ValueKind is not JsonValueKind.Object
                || !phase.TryGetProperty(propertyName: "World", value: out JsonElement state)
                || state.ValueKind is not JsonValueKind.Object
                || world.GetNodeOrNull<Node2D>(path: "RunAppearance") is not { } native)
        {
            return entries;
        }

        if (world.GetNodeOrNull<Polygon2D>(path: "NearbySelection") is { } selection
                && selection.GetNodeOrNull<Line2D>(path: "NearbyOutline") is { } outline)
        {
            Vector2 screen = outline.GetGlobalTransformWithCanvas().Origin;
            entries.Add(item: new
            {
                id = selection.GetMeta(name: "subject").AsString(),
                kind = "NearbySelection",
                screenX = screen.X,
                screenY = screen.Y,
                visible = selection.IsVisibleInTree(),
                outlined = outline.IsVisibleInTree() && outline.Closed && outline.Points.Length >= 3
            });
        }

        if (world.GetNodeOrNull<Node2D>(path: "FightEffects") is { } effects)
        {
            entries.Add(item: Effects(layer: effects, root: world.GetParent<FoundationRoot>(), gateway: gateway));
        }

        foreach (string kind in new[] { "Actors", "Corpses", "Arrows" })
        {
            foreach (JsonElement row in state.GetProperty(propertyName: kind).EnumerateArray())
            {
                string id = row.GetProperty(propertyName: "Id").ToString();
                string name = kind is "Arrows" ? "Arrow_" + id : FoundationActorNode.Name(actorId: id);
                if (native.GetNodeOrNull<Node2D>(path: name) is { } found)
                {
                    Vector2 screen = found.GetGlobalTransformWithCanvas().Origin;
                    entries.Add(item: new
                    {
                        id,
                        kind,
                        screenX = screen.X,
                        screenY = screen.Y,
                        visible = found.IsVisibleInTree(),
                        crown = found.GetNodeOrNull<CanvasItem>(path: "Rig/Art/Crown")
                                ?.IsVisibleInTree() == true,
                        bowStage = found.GetMeta(
                                name: "bow_stage", @default: "inactive").AsString()
                    });
                }
            }
        }

        entries.AddRange(collection: Zombies(state: state, figures: native,
                camera: WorldCamera.At(worldOffsetX: world.Position.X), gateway: gateway));
        return entries;
    }

    /// <summary>
    /// Makes the entry of the layer of what hits leave. It has the number of blood drops in the air and of blood spots
    /// on the ground, because sparks and dust are in the layer too.
    /// </summary>
    private static object Effects(Node2D layer, FoundationRoot root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        (int drops, int spots, _, _) = Scene(root: root).Fight.Counts;
        return new { id = "fight", kind = "FightEffects", visible = layer.IsVisibleInTree(), drops, spots };
    }

    /// <summary>
    /// Reads the scene of the running game, which keeps it for itself. Only this observer looks at it, and it changes
    /// nothing.
    /// </summary>
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_scene")]
    private static extern ref readonly RootScene Scene(FoundationRoot root);

    private static IEnumerable<object> Zombies(JsonElement state, Node2D figures, double camera,
            MainThreadGateway gateway)
    {
        gateway.RequireThread();
        foreach ((string kind, string id, ImmutableArray<string> names) in DrawnZombies.Near(world: state,
                camera: camera))
        {
            if (names.Select(selector: name => figures.GetNodeOrNull<Node2D>(path: FoundationActorNode.Name(
                    actorId: name))).FirstOrDefault(predicate: node => node is not null) is { } found)
            {
                Vector2 screen = found.GetGlobalTransformWithCanvas().Origin;
                yield return new
                {
                    id,
                    kind,
                    screenX = screen.X,
                    screenY = screen.Y,
                    visible = found.IsVisibleInTree()
                };
            }
        }
    }
}

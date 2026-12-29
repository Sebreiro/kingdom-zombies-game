using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Ground;

/// <summary>
/// Draws the ground of the map once in a new world. The pictures are children of the node <c>GroundArt</c>, which the
/// scene of the world has behind everything that stands on the ground, and the node <c>Ground</c> is the earth below
/// them. Both are direct children of the world, so the light of the day falls on them.
/// </summary>
internal static class GroundView
{
    internal static void Build(Node2D world, GroundMap map, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        world.GetNode<Polygon2D>(path: "Ground").Color = Color.FromHtml(rgba: map.Deep);
        Node2D layer = world.GetNode<Node2D>(path: "GroundArt");
        layer.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        using Texture2D sheet = GD.Load<Texture2D>(path: map.Atlas);
        foreach (GroundPiece piece in map.Margins.AddRange(items: map.Pieces))
        {
            layer.AddChild(node: new Sprite2D
            {
                Texture = sheet,
                Centered = false,
                RegionEnabled = true,
                RegionFilterClipEnabled = true,
                RegionRect = new Rect2(x: piece.Source.X, y: piece.Source.Y, width: piece.Source.Width,
                        height: piece.Source.Height),
                Position = new Vector2(x: piece.X, y: piece.Y),
                Scale = Vector2.One * GroundLayout.Scale,
            });
        }
    }
}

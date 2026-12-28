using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Cloth.Drawing;

/// <summary>
/// The cloths of the camp in the world: the flags with their poles and the washing with its posts and its line. They
/// wave in the wind of the world clock, arrows tear them, and people and zombies push the washing. What is outside the
/// view does not move. Nothing here changes the game or goes over the network. Main thread only.
/// </summary>
internal sealed class FoundationCampCloth : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _hung.Clear();
        _stands.Dispose();
        foreach (Node2D node in new[] { _roof, _yard })
        {
            node.GetParent()?.RemoveChild(node: node);
            node.QueueFree();
        }
    }

    internal FoundationCampCloth(Node2D world, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _roof = new Node2D { Name = "CampFlags", ZIndex = CampWorldLayer.Structures };
        _yard = new Node2D { Name = "CampWashing", ZIndex = CampWorldLayer.Ground };
        world.AddChild(node: _roof);
        world.AddChild(node: _yard);
        _stands = new CampClothStands(roof: _roof, yard: _yard, gateway: gateway);
    }

    /// <summary>
    /// Shows the cloths of one public world and the characters and arrows of the drawn state. A camp that can not be
    /// read hides them, like the rest of the camp.
    /// </summary>
    internal void Project(JsonElement world, Func<CampArtCatalog> art, EquipmentProjectionFrame frame)
    {
        _gateway.RequireThread();
        _roof.Visible = _yard.Visible = Places(world: world, art: art, sites: out ImmutableArray<CampCueSite> sites,
                poles: out ImmutableArray<System.Numerics.Vector2> poles);
        if (!_roof.Visible)
        {
            return;
        }

        Hang(pieces: CampClothPlan.Pieces(sites: sites, poles: poles), day: Day(world: world));
        double seconds = _elapsed is { } before && frame.Elapsed > before ? (frame.Elapsed - before) / 1000.0 : 0;
        _elapsed = frame.Elapsed;
        var ground = new Godot.Vector2(x: -frame.Origin * FoundationSpectator.PixelsPerUnit / 1000f,
                y: WorldCamera.GroundWorldPixels);
        double time = frame.Elapsed / 1000.0;
        _stands.Draw(poles: poles, ground: ground, seconds: time);
        (int count, float each) = ClothStep.Divide(seconds: seconds);
        ImmutableArray<ClothBody> crowd = _crowd.Near(frame: frame, left: CampClothPlan.LineLeft,
                right: CampClothPlan.LineRight, seconds: seconds);
        Dictionary<long, System.Numerics.Vector2> arrows = Arrows(frame: frame);
        foreach (CampClothHung hung in _hung.Values)
        {
            float middle = _roof.GetGlobalTransformWithCanvas().Origin.X + ((ground.X + (hung.Piece.At.X
                    * FoundationSpectator.PixelsPerUnit)) * (float)WorldCamera.Zoom);
            if (middle < -ViewMargin || middle > _roof.GetViewportRect().Size.X + ViewMargin)
            {
                continue;
            }

            System.Numerics.Vector2 at = hung.Piece.At;
            Tear(hung: hung, frame: frame, arrows: arrows);
            hung.Show(step: new ClothStep
            {
                Seconds = each,
                Time = time,
                Origin = at,
                Floor = -at.Y,
                Bodies = hung.Piece.Kind is CampClothKind.Washing
                        ? [.. crowd.Select(selector: body => body with { At = body.At - at })] : [],
            }, count: count, ground: ground);
        }

        _arrows = arrows;
        _torn.Keep(flying: arrows.Keys.ToHashSet());
    }

    /// <summary>How far outside the view a cloth still moves, in pixels of the screen.</summary>
    private const float ViewMargin = 160;

    private readonly Node2D _roof;
    private readonly Node2D _yard;
    private readonly MainThreadGateway _gateway;
    private readonly CampClothStands _stands;
    private readonly CampClothCrowd _crowd = new();
    private readonly CampClothArrows _torn = new();
    private readonly Dictionary<string, CampClothHung> _hung = new(comparer: StringComparer.Ordinal);
    private Dictionary<long, System.Numerics.Vector2> _arrows = [];
    private long? _elapsed;
    private int? _day;

    private static bool Places(JsonElement world, Func<CampArtCatalog> art, out ImmutableArray<CampCueSite> sites,
            out ImmutableArray<System.Numerics.Vector2> poles)
    {
        (sites, poles) = ([], []);
        try
        {
            CampArtCatalog pictures = art();
            sites = FoundationCampCueState.Sites(world: world);
            poles = CampClothPlan.Poles(sites: sites, top: site =>
                    pictures.TopPixels(site: site) / (float)FoundationSpectator.PixelsPerUnit);
            return true;
        }
        catch (Exception error) when (error is InvalidDataException or KeyNotFoundException
                or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Hangs the cloths that are missing, takes away those without a place, and follows a new day.</summary>
    private void Hang(ImmutableArray<CampClothPiece> pieces, int? day)
    {
        _gateway.RequireThread();
        bool renewed = _day is not null && day != _day;
        _day = day;
        foreach (string id in _hung.Keys.Except(second: pieces.Select(selector: piece => piece.Id),
                comparer: StringComparer.Ordinal).ToArray())
        {
            _hung[id].Free();
            _ = _hung.Remove(key: id);
        }

        foreach (CampClothPiece piece in pieces)
        {
            if (_hung.TryGetValue(key: piece.Id, value: out CampClothHung? hung))
            {
                hung.Follow(piece: piece, renewed: renewed);
            }
            else
            {
                _hung.Add(key: piece.Id, value: new CampClothHung(parent: piece.Kind is CampClothKind.Flag ? _roof
                        : _yard, piece: piece, gateway: _gateway));
            }
        }
    }

    private void Tear(CampClothHung hung, EquipmentProjectionFrame frame,
            Dictionary<long, System.Numerics.Vector2> arrows)
    {
        foreach (EquipmentProjectionArrow arrow in frame.Arrows.Where(predicate: arrow => arrow.Type is not "Spit"))
        {
            System.Numerics.Vector2 at = arrows[arrow.Id] - hung.Piece.At;
            var velocity = new System.Numerics.Vector2(x: (float)(arrow.Velocity.x / 1000),
                    y: (float)(-arrow.Velocity.y / 1000));
            _ = _torn.Fly(arrow: arrow.Id, cloth: hung.Piece.Id, sheet: hung.Sheet,
                    from: _arrows.TryGetValue(key: arrow.Id, value: out System.Numerics.Vector2 before)
                            ? before - hung.Piece.At : at, to: at, velocity: velocity);
        }
    }

    private static int? Day(JsonElement world)
    {
        return world.TryGetProperty(propertyName: "Clock", value: out JsonElement clock)
                && clock.ValueKind is JsonValueKind.Object
                && clock.TryGetProperty(propertyName: "Day", value: out JsonElement day)
                && day.TryGetInt32(value: out int number) ? number : null;
    }

    private static Dictionary<long, System.Numerics.Vector2> Arrows(EquipmentProjectionFrame frame)
    {
        return frame.Arrows.DistinctBy(keySelector: arrow => arrow.Id).ToDictionary(keySelector: arrow => arrow.Id,
                elementSelector: arrow => new System.Numerics.Vector2(x: (float)(arrow.At.x / 1000),
                        y: (float)((frame.Ground - arrow.At.y) / 1000)));
    }
}

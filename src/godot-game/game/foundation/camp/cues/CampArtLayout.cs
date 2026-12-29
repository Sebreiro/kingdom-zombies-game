using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using static KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;
using static KingdomZombies.Foundation.Camp.Cues.CampArtJson;
using static KingdomZombies.Foundation.Camp.Cues.CampCueReadback;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// Lays out the drawn layers of a camp part at its <see cref="CampArtScale"/> factor (specification 17.3). The main
/// building's intact and damaged states are composed from their parts (facade, crates, fire and chest at the tier's
/// sourceComposition positions), so the hall and its props take their own factors; tier 1, whose facade is its
/// crates, also composes its rubble in the crates' place. Every other part, and the main building's frames and
/// tier 2 and 3 rubble, draws as one layer at its ground anchor. Authored map nodes (plants and portals) scale about
/// their base.
/// </summary>
internal static class CampArtLayout
{
    /// <summary>
    /// The empty rows of the environment sheet below a trunk and a stump, in art pixels. The trees of a clearing are
    /// drawn lower by these rows, so they stand on the ground.
    /// </summary>
    internal const int TreeMargin = 2;

    /// <summary>The end of the key of the lowest row of wood of a picture with empty rows below it.</summary>
    internal const string FootSuffix = ".foot";

    /// <summary>
    /// Gets the middle of the wood of a trunk or a stump, in art pixels from the left edge of its picture. The branches
    /// reach further on one side, so this is not the middle of the picture. The chop mark, the fall and the stump of a
    /// tree use it.
    /// </summary>
    internal static double TrunkMiddle(string part)
    {
        return part switch
        {
            "trunk-oak" => 32,
            "trunk-birch" => 22,
            "stump" or "stump-birch" => 14,
            _ => throw Fail(code: ArtCode, detail: part),
        };
    }

    /// <summary>Gets the stump that a felled trunk leaves: a birch leaves a birch stump.</summary>
    internal static string Stump(string trunk)
    {
        return trunk is "trunk-birch" ? "stump-birch" : "stump";
    }

    /// <summary>
    /// Composes one main-buildings.json tier's intact, damage-light and damage-heavy states from its
    /// sourceComposition: the facade, the crates when authored, the fire and the closed chest, the state suffix on the
    /// facade and the crates. The facade of a tier with separate crates is a hall, so it has a dark inside behind its
    /// openings; crates have none. Each layer's bottom-centre keeps its canvas x scaled by the hall factor about the
    /// canvas centre, and every layer stands on the ground line (the authored 10 art px facade set-back is dropped).
    /// A tier without separate crates (tier 1, whose facade is the crates) draws its defeated state as the facade's
    /// rubble part placed the same way, so the rubble lies where its crates stood at their scale. A missing or
    /// malformed field or part throws CAMP_CUE_ART.
    /// </summary>
    internal static void AddMain(CampArtModel model, JsonElement tier)
    {
        JsonElement states = ArtField(parent: tier, name: "states");
        JsonElement source = ArtField(parent: tier, name: "sourceComposition");
        string facade = ArtText(parent: source, name: "facade");
        (int X, int Y) position = ArtPair(value: ArtField(parent: source, name: "position"), detail: "position");
        (int X, int Y) fire = ArtPair(value: ArtField(parent: source, name: "fire"), detail: "fire");
        (int X, int Y) chest = ArtPair(value: ArtField(parent: source, name: "chest"), detail: "chest");
        JsonElement boxes = ArtField(parent: source, name: "boxes");
        (int X, int Y)? crates = boxes.ValueKind is JsonValueKind.Null ? null
                : ArtPair(value: boxes, detail: "boxes");
        double centre = Region(model: model, pack: MainBuildings, key: ArtText(parent: states, name: "intact"))
                .Width / 2.0;
        foreach (string state in new[] { "intact", "damage-light", "damage-heavy" })
        {
            string suffix = state is "intact" ? "" : "-" + state;
            ImmutableArray<CampArtLayer>.Builder layers = ImmutableArray.CreateBuilder<CampArtLayer>();
            layers.Add(item: Placed(model: model, key: facade + suffix, left: position.X, centre: centre) with
            {
                Inside = crates is not null,
            });
            if (crates is { } at)
            {
                layers.Add(item: Placed(model: model, key: "boxes" + suffix, left: at.X, centre: centre));
            }

            layers.Add(item: Placed(model: model, key: "fire", left: fire.X, centre: centre));
            layers.Add(item: Placed(model: model, key: "chest-closed", left: chest.X, centre: centre));
            model.Compositions[ArtText(parent: states, name: state)] = layers.ToImmutable();
        }

        if (crates is null)
        {
            model.Compositions[ArtText(parent: states, name: "defeated")] =
            [
                Placed(model: model, key: facade + "-rubble", left: position.X, centre: centre),
            ];
        }
    }

    /// <summary>
    /// Gets the drawn layers of a chosen part: the composition of a composed main-building state, otherwise one layer
    /// at the part's factor with its ground anchor at the origin (factor 1 draws exactly the authored size). A
    /// mirrored part's layer is flipped about the anchor: its box spans from the anchor as far left as the authored
    /// box spans right. A wall or a tower with empty rows below its picture has its foot after this layer.
    /// </summary>
    internal static ImmutableArray<CampArtLayer> Layers(CampArtModel model, CampArtPart part)
    {
        if (part.Pack is MainBuildings && model.Compositions.TryGetValue(key: part.Key,
                value: out ImmutableArray<CampArtLayer> composed))
        {
            return composed;
        }

        Rect rect = Region(model: model, pack: part.Pack, key: part.Key);
        double scale = CampArtScale.Pixels(factor: CampArtScale.Of(pack: part.Pack, key: part.Key));
        int left = part.Mirrored ? part.AnchorX - rect.Width : -part.AnchorX;
        var body = new CampArtLayer(pack: part.Pack, key: part.Key, x: left * scale, y: -part.AnchorY * scale,
                scale: scale, width: rect.Width * scale, height: rect.Height * scale)
        {
            Mirrored = part.Mirrored,
        };
        return [body, .. Foot(model: model, part: part, body: body)];
    }

    /// <summary>
    /// Gets the drawn layers of authored map nodes (a plant's base and stock, a portal's back and front): each node's
    /// environment part, rotation and z at its <see cref="CampArtScale"/> factor, scaled about a pivot at the
    /// bottom-centre of the first node's rect in map pixels (the plant's base, the portal's back), so a scaled plant
    /// keeps its base on the ground. At factor 1 a node draws at its map position × AuthoredArtScale. A missing node
    /// or part throws CAMP_CUE_ART.
    /// </summary>
    internal static ImmutableArray<CampArtLayer> Nodes(CampArtModel model, ImmutableArray<string> ids)
    {
        if (ids.IsEmpty)
        {
            return [];
        }

        CampMapNode first = Node(model: model, id: ids[0]);
        Rect root = Region(model: model, pack: Environment, key: first.Part);
        double pivotX = first.X + (root.Width / 2.0);
        double pivotY = first.Y + root.Height;
        double authored = CampArtScale.Pixels(factor: 1);
        ImmutableArray<CampArtLayer>.Builder layers = ImmutableArray.CreateBuilder<CampArtLayer>(
                initialCapacity: ids.Length);
        foreach (string id in ids)
        {
            CampMapNode node = Node(model: model, id: id);
            Rect rect = Region(model: model, pack: Environment, key: node.Part);
            double scale = CampArtScale.Pixels(factor: CampArtScale.Of(pack: Environment, key: node.Part));
            layers.Add(item: new CampArtLayer(pack: Environment, key: node.Part,
                    x: (pivotX * authored) + ((node.X - pivotX) * scale),
                    y: (pivotY * authored) + ((node.Y - pivotY) * scale), scale: scale, width: rect.Width * scale,
                    height: rect.Height * scale)
            {
                Rotation = node.Rotation,
                Z = node.Z,
            });
        }

        return layers.MoveToImmutable();
    }

    /// <summary>
    /// Gets the rows that a wall or a tower with empty rows below its picture is longer, from top to bottom: its
    /// lowest row of wood, repeated down to the ground. So its legs and its earth stand on the ground, and its archers
    /// keep their place. It is empty for every other part.
    /// </summary>
    private static ImmutableArray<CampArtLayer> Foot(CampArtModel model, CampArtPart part, CampArtLayer body)
    {
        if (part.Pack is not Defenses || !model.EmptyRows.TryGetValue(key: part.Key, value: out int rows))
        {
            return [];
        }

        string key = part.Key + FootSuffix;
        return
        [
            .. Enumerable.Range(start: 0, count: rows).Select(selector: row => new CampArtLayer(pack: part.Pack,
                    key: key, x: body.X, y: body.Y + body.Height - ((rows - row) * body.Scale), scale: body.Scale,
                    width: body.Width, height: body.Scale)
            {
                Mirrored = body.Mirrored,
            }),
        ];
    }

    /// <summary>Places one main-buildings part by its canvas left edge, standing on the ground line.</summary>
    private static CampArtLayer Placed(CampArtModel model, string key, int left, double centre)
    {
        Rect rect = Region(model: model, pack: MainBuildings, key: key);
        double scale = CampArtScale.Pixels(factor: CampArtScale.Of(pack: MainBuildings, key: key));
        double middle = (left + (rect.Width / 2.0) - centre) * CampArtScale.Pixels(factor: CampArtScale.Hall);
        double width = rect.Width * scale;
        double height = rect.Height * scale;
        return new CampArtLayer(pack: MainBuildings, key: key, x: middle - (width / 2), y: -height, scale: scale,
                width: width, height: height);
    }

    private static Rect Region(CampArtModel model, string pack, string key)
    {
        return model.Rects.TryGetValue(key: (pack, key), value: out Rect rect) ? rect
                : throw Fail(code: ArtCode, detail: key);
    }

    private static CampMapNode Node(CampArtModel model, string id)
    {
        return model.Nodes.TryGetValue(key: id, value: out CampMapNode? node) ? node
                : throw Fail(code: ArtCode, detail: id);
    }
}

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Hud;
using static KingdomZombies.Foundation.Camp.Cues.CampCueStyle;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// The label over a building that says how many people are inside (specification 17.9): the main building, a barracks
/// and a sawmill, while somebody is inside. It is a rule without the engine; FoundationCampCues draws it.
/// </summary>
internal sealed record CampInsideLabel
{
    internal const string CopyId = "camp.site.inside";

    /// <summary>
    /// The backplate: as wide as the widest barracks on the screen, with room for a number of three digits in 16 px
    /// text.
    /// </summary>
    internal const int Width = 160;
    internal const int Height = 28;

    /// <summary>Gets the stable key, <c>Inside:</c> and the site id.</summary>
    internal required string Key { get; init; }

    /// <summary>Gets the site id.</summary>
    internal required string Subject { get; init; }

    internal required int Count { get; init; }
    internal required string Text { get; init; }
    internal required Rect Frame { get; init; }

    /// <summary>
    /// Builds the labels of one frame. A label is centred over its building and stands above the picture, and never
    /// lower than the name of a player who stands in front of the building. It moves up over every frame in
    /// <paramref name="taken"/> that it would touch: the world cues and the names of the players. A label that does
    /// not fit between the side edges of the cue box is not made, so it leaves the screen together with its building
    /// and is not held at the edge.
    /// </summary>
    internal static ImmutableArray<CampInsideLabel> Build(FoundationCampCopy copy, JsonElement world,
            double worldOffsetX, double viewportWidth, CampArtCatalog art, IEnumerable<Rect> taken)
    {
        var people = CampWorksReader.Read(world: world, items: null).Where(predicate: row => row.Inside > 0)
                .ToImmutableDictionary(keySelector: row => row.Id, elementSelector: row => row.Inside ?? 0,
                        keyComparer: StringComparer.Ordinal);
        if (people.IsEmpty)
        {
            return [];
        }

        decimal origin = CampCueReadback.Decimal(row: world, name: "OriginX");
        List<Rect> frames = [.. taken];
        ImmutableArray<CampInsideLabel>.Builder labels = ImmutableArray.CreateBuilder<CampInsideLabel>();
        foreach (CampCueSite site in FoundationCampCueState.Sites(world: world).Where(predicate: site =>
                people.ContainsKey(key: site.Id)))
        {
            Rect frame = Above(middle: worldOffsetX + ((double)(site.X - origin) * FoundationSpectator.PixelsPerUnit
                    / 1000 * WorldCamera.Zoom), height: art.TopPixels(site: site) * WorldCamera.Zoom);
            if (frame.X < Box.X || frame.X + frame.Width > viewportWidth - Box.X)
            {
                continue;
            }

            frame = Free(frame: frame, taken: frames);
            frames.Add(item: frame);
            labels.Add(item: new CampInsideLabel
            {
                Key = "Inside:" + site.Id,
                Subject = site.Id,
                Count = people[site.Id],
                Text = copy.Format(id: CopyId, arguments: [CampCopyArgument.Integer(name: "count",
                        value: people[site.Id])]),
                Frame = frame,
            });
        }

        return labels.ToImmutable();
    }

    /// <summary>
    /// Centres the frame on a screen x with its bottom <see cref="GapPixels"/> above the picture, or above the place
    /// where the name of a player begins (<see cref="ActorTopPixels"/>) when the picture is lower.
    /// </summary>
    private static Rect Above(double middle, double height)
    {
        int top = WorldCamera.GroundScreenPixels - (int)Math.Round(value: Math.Max(val1: height, val2: ActorTopPixels),
                mode: MidpointRounding.AwayFromZero);
        return new Rect(x: (int)Math.Round(value: middle - (Width / 2.0), mode: MidpointRounding.AwayFromZero),
                y: top - GapPixels - Height, width: Width, height: Height);
    }

    /// <summary>
    /// Moves the frame up over every taken frame it touches, <see cref="StackGapPixels"/> apart, and at most to the
    /// top of the cue box.
    /// </summary>
    private static Rect Free(Rect frame, List<Rect> taken)
    {
        while (taken.Where(predicate: other => other.Intersects(other: frame)).Select(selector: other => other.Y)
                .DefaultIfEmpty(defaultValue: int.MaxValue).Min() is < int.MaxValue and var top)
        {
            frame = frame with { Y = top - StackGapPixels - frame.Height };
        }

        return frame with { Y = Math.Max(val1: frame.Y, val2: Box.Y) };
    }
}

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using KingdomZombies.Foundation.Camp.Cues;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>
/// Says which cloths hang in the camp: a flag on both ends of the roof of the main building, and the washing on a line
/// at the side of the camp where no building stands.
/// </summary>
internal static class CampClothPlan
{
    /// <summary>The two posts of the washing line, in units from the middle of the camp.</summary>
    internal const float LineLeft = -14.6f;
    internal const float LineRight = -11.4f;

    /// <summary>The height of the washing line at its posts, in units.</summary>
    internal const float LineHeight = 2.15f;

    /// <summary>How far the line hangs down in its middle.</summary>
    internal const float LineSag = 0.16f;

    /// <summary>The height of a flag pole above the roof, in units.</summary>
    internal const float PoleHeight = 1.7f;

    /// <summary>
    /// Gets the places of the flag poles, their feet in units with y negative upward. There are none without a
    /// standing main building. The top is the height of the drawn building in units.
    /// </summary>
    internal static ImmutableArray<Vector2> Poles(ImmutableArray<CampCueSite> sites, Func<CampCueSite, float> top)
    {
        return Hall(sites: sites) is not { } main ? [] : [.. new[] { -PoleOffset, PoleOffset }.Select(selector: side =>
                new Vector2(x: (main.X / 1000f) + side, y: -top(arg: main)))];
    }

    /// <summary>Gets the flags for the poles, as worn as the building is damaged, and the washing.</summary>
    internal static ImmutableArray<CampClothPiece> Pieces(ImmutableArray<CampCueSite> sites,
            ImmutableArray<Vector2> poles)
    {
        double wear = Hall(sites: sites) is { Health: { } health, Maximum: { } most and > 0 }
                ? Math.Round(value: 1 - (health / most), digits: 1) : 0;
        return [.. poles.Select(selector: (pole, index) => new CampClothPiece
        {
            Id = "Flag" + (index + 1),
            Kind = CampClothKind.Flag,
            At = new Vector2(x: pole.X, y: pole.Y - PoleHeight + FlagBelowTop),
            Shape = _flag,
            Colours = _flagColours,
            Settings = _flagSettings,
            Wear = wear,
        }), .. _washing];
    }

    /// <summary>Gets a place on the washing line at a moment. The wind moves the line a little.</summary>
    internal static Vector2 OnLine(float x, double seconds)
    {
        float along = (x - LineLeft) / (LineRight - LineLeft);
        float hang = 4 * along * (1 - along);
        float swing = ClothWind.At(place: new Vector2(x: x, y: -LineHeight), seconds: seconds, flutter: 0).X * 0.03f;
        return new Vector2(x: x + (swing * hang), y: -LineHeight + (LineSag * hang) - (MathF.Abs(x: swing) * hang));
    }

    private const float PoleOffset = 3.5f;
    private const float FlagBelowTop = 0.1f;

    private static readonly ClothSettings _flagSettings = new() { Gravity = 4, Drag = 7, Rounds = 8, Break = 2.2f };

    private static readonly ClothSettings _washingSettings = new()
    {
        Gravity = 9.8f,
        Drag = 3.2f,
        Flutter = 0.7f,
        Rounds = 6,
    };

    private static readonly ClothShape _flag = ClothShape.Of(picture: CampClothPicture.Flag,
            cell: CampClothPicture.Cell, pins: [.. Enumerable.Range(start: 0,
                    count: CampClothPicture.Flag.Length + 1).Select(selector: row =>
                            row * (CampClothPicture.Flag[0].Length + 1))]).Turned();

    private static readonly ImmutableArray<uint> _flagColours =
            CampClothPicture.Colours(picture: CampClothPicture.Flag);

    private static readonly ImmutableArray<CampClothPiece> _washing =
    [
        Washing(id: "Sheet", x: -14.35f, picture: CampClothPicture.Sheet, pins: [0, 5, 9, 14]),
        Washing(id: "Shirt", x: -13.3f, picture: CampClothPicture.Shirt, pins: [3, 9]),
        Washing(id: "Trousers", x: -12.45f, picture: CampClothPicture.Trousers, pins: [0, 4, 8]),
        Washing(id: "Towel", x: -11.85f, picture: CampClothPicture.Towel, pins: [0, 6]),
    ];

    private static CampCueSite? Hall(ImmutableArray<CampCueSite> sites)
    {
        return sites.FirstOrDefault(predicate: site => site.Kind is "Main" && site.State is "Completed");
    }

    private static CampClothPiece Washing(string id, float x, ImmutableArray<string> picture, ImmutableArray<int> pins)
    {
        return new CampClothPiece
        {
            Id = id,
            Kind = CampClothKind.Washing,
            At = new Vector2(x: x, y: -LineHeight),
            Shape = ClothShape.Of(picture: picture, cell: CampClothPicture.Cell, pins: pins),
            Colours = CampClothPicture.Colours(picture: picture),
            Settings = _washingSettings,
        };
    }
}

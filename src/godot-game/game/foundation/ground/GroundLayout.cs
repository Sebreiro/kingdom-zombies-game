using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using KingdomZombies.Foundation.Hud;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Ground;

/// <summary>
/// Lays the ground pictures along the map by the rule of the generator (<c>tools/ground-art/generate.cjs</c>). Each
/// stretch is filled with tiles from its left end, and the last one is cut at its right end. Then a joint lies over
/// every border between two stretches.
/// </summary>
internal static class GroundLayout
{
    /// <summary>The sheet pixels of one world unit, the scale of the trees and the rocks.</summary>
    internal const int SheetPixelsPerUnit = 8;

    /// <summary>The world pixels of one sheet pixel.</summary>
    internal const int Scale = FoundationSpectator.PixelsPerUnit / SheetPixelsPerUnit;

    /// <summary>How many pictures each kind has.</summary>
    internal const int Variants = 3;

    /// <summary>
    /// How many tiles lie beyond each edge of the map. They reach as far as the earth in <c>FoundationWorld.tscn</c>,
    /// because a view wider than 16:9 shows more than the map at its right edge.
    /// </summary>
    internal const int MarginTiles = 24;

    /// <summary>
    /// Gets which picture the tile with a number takes in the stretch that starts at a unit. It is never negative.
    /// </summary>
    internal static int Variant(int start, int index)
    {
        return ((((start * 7) + (index * 5) + ((index * index) >> 1)) % Variants) + Variants) % Variants;
    }

    /// <summary>
    /// Gets all pieces in the order in which they are drawn: the tiles from left to right, then the joints.
    /// </summary>
    internal static ImmutableArray<GroundPiece> Pieces(GroundTile tile, ImmutableArray<GroundStretch> stretches,
            IReadOnlyDictionary<(string Left, string Right), Rect> joints)
    {
        ImmutableArray<GroundPiece>.Builder pieces = ImmutableArray.CreateBuilder<GroundPiece>();
        foreach (GroundStretch stretch in stretches)
        {
            int end = stretch.To * SheetPixelsPerUnit;
            int index = 0;
            for (int left = stretch.From * SheetPixelsPerUnit; left < end; left += tile.Width)
            {
                Rect source = stretch.Kind.Tiles[index: Variant(start: stretch.From, index: index)];
                pieces.Add(item: At(tile: tile, left: left, source: source with
                {
                    Width = Math.Min(val1: tile.Width, val2: end - left),
                }));
                index++;
            }
        }

        for (int index = 1; index < stretches.Length; index++)
        {
            GroundStretch right = stretches[index: index];
            pieces.Add(item: At(tile: tile, left: (right.From * SheetPixelsPerUnit) - (tile.Joint / 2),
                    source: joints[(stretches[index: index - 1].Kind.Id, right.Kind.Id)]));
        }

        return pieces.ToImmutable();
    }

    /// <summary>
    /// Gets the tiles beyond the edges of the map, from the left edge outward and then from the right edge outward. The
    /// ground of each edge goes on there, as it does for the steps.
    /// </summary>
    internal static ImmutableArray<GroundPiece> Margins(GroundTile tile, ImmutableArray<GroundStretch> stretches)
    {
        ImmutableArray<GroundPiece>.Builder pieces = ImmutableArray.CreateBuilder<GroundPiece>();
        GroundStretch first = stretches[index: 0];
        GroundStretch last = stretches[index: stretches.Length - 1];
        for (int index = 0; index < MarginTiles; index++)
        {
            pieces.Add(item: At(tile: tile, left: (first.From * SheetPixelsPerUnit) - ((index + 1) * tile.Width),
                    source: first.Kind.Tiles[index: Variant(start: first.From, index: index)]));
        }

        for (int index = 0; index < MarginTiles; index++)
        {
            pieces.Add(item: At(tile: tile, left: (last.To * SheetPixelsPerUnit) + (index * tile.Width),
                    source: last.Kind.Tiles[index: Variant(start: last.To, index: index)]));
        }

        return pieces.ToImmutable();
    }

    private static GroundPiece At(GroundTile tile, int left, Rect source)
    {
        return new GroundPiece
        {
            Source = source,
            X = left * Scale,
            Y = WorldCamera.GroundWorldPixels - (tile.Above * Scale),
        };
    }
}

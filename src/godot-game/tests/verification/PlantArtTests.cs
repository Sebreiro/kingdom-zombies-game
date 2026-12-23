using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using KingdomZombies.Foundation.Camp.Cues;
using Shouldly;
using Xunit;
using Art = KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves on the packaged picture where the berries and the fruit of the plants are drawn.</summary>
[Trait("Tier", "1")]
public sealed class PlantArtTests
{
    /// <summary>
    /// Every berry and every fruit lies on its plant, and the heap of fallen fruit lies on the ground at the trunk.
    /// Nothing floats beside a plant.
    /// </summary>
    [Theory]
    [InlineData("left.berry.1", 4)]
    [InlineData("left.berry.2", 4)]
    [InlineData("left.fruit.1", 1)]
    [InlineData("right.berry.1", 4)]
    [InlineData("right.berry.2", 4)]
    [InlineData("right.fruit.1", 1)]
    public void Stock_LiesOnThePlant(string plant, int layers)
    {
        Art art = CampWorldCueTests.Packaged();
        HashSet<(int X, int Y)> leaves = Pixels(art: art, id: plant + ".base");
        for (int layer = 0; layer < layers; layer++)
        {
            HashSet<(int X, int Y)> stock = Pixels(art: art, id: plant + ".stock." + layer);
            stock.ShouldNotBeEmpty();
            stock.Except(second: leaves).ShouldBeEmpty(customMessage: plant + " layer " + layer);
        }
    }

    /// <summary>The second fruit layer is a heap that stands on the ground line under the leaves of its tree.</summary>
    [Theory]
    [InlineData("left.fruit.1")]
    [InlineData("right.fruit.1")]
    public void FallenFruit_LiesOnTheGround(string plant)
    {
        Art art = CampWorldCueTests.Packaged();
        HashSet<(int X, int Y)> tree = Pixels(art: art, id: plant + ".base");
        HashSet<(int X, int Y)> heap = Pixels(art: art, id: plant + ".stock.1");
        heap.Max(selector: pixel => pixel.Y).ShouldBe(expected: -1);
        heap.Min(selector: pixel => pixel.X).ShouldBeGreaterThan(expected: tree.Min(selector: pixel => pixel.X));
        heap.Max(selector: pixel => pixel.X).ShouldBeLessThan(expected: tree.Max(selector: pixel => pixel.X));
    }

    private static readonly Lazy<(int Width, byte[] Rows)> _atlas = new(valueFactory: Atlas);

    /// <summary>Gets the visible pixels of a map node in map pixels; the ground is at 0.</summary>
    private static HashSet<(int X, int Y)> Pixels(Art art, string id)
    {
        CampMapNode node = art.MapNode(id: id).ShouldNotBeNull();
        Rect rect = art.Region(pack: Art.Environment, key: node.Part).ShouldNotBeNull();
        (int width, byte[] rows) = _atlas.Value;
        return [.. from y in Enumerable.Range(start: 0, count: rect.Height)
                   from x in Enumerable.Range(start: 0, count: rect.Width)
                   where rows[((((rect.Y + y) * width) + rect.X + x) * 4) + 3] > 0
                   select (node.X + x, node.Y + y)];
    }

    /// <summary>Reads the environment sheet, an 8 bit RGBA picture, without Godot.</summary>
    private static (int Width, byte[] Rows) Atlas()
    {
        byte[] file = File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/assets/world/environment.png"));
        int width = BinaryPrimitives.ReadInt32BigEndian(source: file.AsSpan(start: 16));
        int height = BinaryPrimitives.ReadInt32BigEndian(source: file.AsSpan(start: 20));
        using var packed = new MemoryStream();
        for (int at = 8; at < file.Length;)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(source: file.AsSpan(start: at));
            if (file.AsSpan(start: at + 4, length: 4).SequenceEqual(other: "IDAT"u8))
            {
                packed.Write(buffer: file, offset: at + 8, count: length);
            }

            at += length + 12;
        }

        packed.Position = 0;
        using var plain = new ZLibStream(stream: packed, mode: CompressionMode.Decompress);
        int stride = width * 4;
        byte[] rows = new byte[stride * height];
        for (int y = 0; y < height; y++)
        {
            int filter = plain.ReadByte();
            Span<byte> row = rows.AsSpan(start: y * stride, length: stride);
            plain.ReadExactly(buffer: row);
            Span<byte> above = y == 0 ? new byte[stride] : rows.AsSpan(start: (y - 1) * stride, length: stride);
            for (int x = 0; x < stride; x++)
            {
                int left = x < 4 ? 0 : row[x - 4];
                row[x] += (byte)(filter switch
                {
                    1 => left,
                    2 => above[x],
                    3 => (left + above[x]) / 2,
                    4 => Paeth(left: left, up: above[x], corner: x < 4 ? 0 : above[x - 4]),
                    _ => 0,
                });
            }
        }

        return (width, rows);
    }

    private static int Paeth(int left, int up, int corner)
    {
        int guess = left + up - corner;
        (int a, int b, int c) = (Math.Abs(value: guess - left), Math.Abs(value: guess - up),
                Math.Abs(value: guess - corner));
        return a <= b && a <= c ? left : b <= c ? up : corner;
    }
}

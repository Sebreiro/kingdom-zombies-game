using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp.Cues;
using Shouldly;
using Xunit;
using Art = KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves on the packaged picture where the berries and the fruit of the plants are drawn, that the trees of the
/// clearings and the portals stand on the ground, and that the sky of the run scene is behind all of them.
/// </summary>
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

    /// <summary>
    /// The sky is an opaque picture of the whole screen. It lies on the layer the map gives it, behind every node of
    /// the map, so it does not cover the trees.
    /// </summary>
    [Fact]
    public void Sky_LiesBehindEveryNodeOfTheMap()
    {
        const string Layer = "z_index = ";
        string[] sky = [.. File.ReadAllLines(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/foundation/Foundation.tscn"))
                .SkipWhile(predicate: line => !line.StartsWith(value: "[node name=\"Sky\"",
                        comparisonType: StringComparison.Ordinal))
                .TakeWhile(predicate: line => line.Length > 0)];
        sky.ShouldNotBeEmpty();
        string layer = sky.SingleOrDefault(predicate: line => line.StartsWith(value: Layer,
                comparisonType: StringComparison.Ordinal)) ?? Layer + "0";
        int drawn = int.Parse(s: layer[Layer.Length..], provider: CultureInfo.InvariantCulture);
        using var map = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/world/map.json")));
        drawn.ShouldBe(expected: map.RootElement.GetProperty(propertyName: "layers").EnumerateArray().Single(
                predicate: row => row.GetProperty(propertyName: "id").GetString() is "sky")
                .GetProperty(propertyName: "z").GetInt32());
        map.RootElement.GetProperty(propertyName: "native").GetProperty(propertyName: "nodes").EnumerateArray()
                .Min(selector: node => node.GetProperty(propertyName: "z").GetInt32())
                .ShouldBeGreaterThan(expected: drawn);
    }

    /// <summary>
    /// The picture of a trunk and of a stump has empty rows below it. The drawn tree goes down by exactly these rows,
    /// so it stands on the ground and does not float above it.
    /// </summary>
    [Theory]
    [InlineData("trunk-oak")]
    [InlineData("trunk-birch")]
    [InlineData("stump")]
    [InlineData("stump-birch")]
    public void TreeMargin_IsTheEmptyRowsBelowTheTree(string part)
    {
        Rect rect = CampWorldCueTests.Packaged().Region(pack: Art.Environment, key: part).ShouldNotBeNull();
        (int width, byte[] rows) = _atlas.Value;
        int lowest = Enumerable.Range(start: 0, count: rect.Height).Last(predicate: y => Enumerable.Range(start: 0,
                count: rect.Width).Any(predicate: x => rows[((((rect.Y + y) * width) + rect.X + x) * 4) + 3] > 0));
        CampArtLayout.TreeMargin.ShouldBe(expected: rect.Height - 1 - lowest);
    }

    /// <summary>
    /// Both pictures of a portal have empty rows below the rock. The map places every portal lower by these rows, so
    /// its rock stands on the ground line.
    /// </summary>
    [Theory]
    [InlineData("left.portal.1")]
    [InlineData("left.portal.2")]
    [InlineData("left.portal.3")]
    [InlineData("right.portal.1")]
    [InlineData("right.portal.2")]
    [InlineData("right.portal.3")]
    public void Portal_StandsOnTheGround(string portal)
    {
        Art art = CampWorldCueTests.Packaged();
        foreach (string layer in new[] { ".0", ".1" })
        {
            Pixels(art: art, id: portal + layer).Max(selector: pixel => pixel.Y).ShouldBe(expected: -1);
        }
    }

    /// <summary>
    /// The middle of a trunk and of a stump is the middle of its wood in the picture, on a row without branches and
    /// roots. The chop mark and the stump are drawn there.
    /// </summary>
    [Theory]
    [InlineData("trunk-oak", 100)]
    [InlineData("trunk-birch", 62)]
    [InlineData("stump", 8)]
    [InlineData("stump-birch", 8)]
    public void TrunkMiddle_IsTheMiddleOfTheWood(string part, int row)
    {
        int[] wood = Wood(part: part, row: row);
        wood.Length.ShouldBe(expected: wood[^1] - wood[0] + 1);
        CampArtLayout.TrunkMiddle(part: part).ShouldBe(expected: (wood[0] + wood[^1] + 1) / 2.0);
    }

    /// <summary>A felled tree leaves the stump of its own kind.</summary>
    [Theory]
    [InlineData("trunk-oak", "stump")]
    [InlineData("trunk-birch", "stump-birch")]
    public void Stump_IsOfTheKindOfTheTree(string trunk, string stump)
    {
        CampArtLayout.Stump(trunk: trunk).ShouldBe(expected: stump);
    }

    /// <summary>The map places the picture of every trunk with its lower edge on the ground line.</summary>
    [Fact]
    public void Trunks_PictureEndsOnTheGround()
    {
        Art art = CampWorldCueTests.Packaged();
        CampArtTree[] trees = [.. art.Model.Clearings.Values.SelectMany(selector: clearing => clearing.Trees)];
        trees.Length.ShouldBe(expected: 12);
        trees.Select(selector: tree => Bottom(art: art, id: tree.Trunk)).Distinct().ShouldBe(expected: [0]);
    }

    /// <summary>Gets the visible pixels of one row of a picture, from its left edge.</summary>
    internal static int[] Wood(string part, int row)
    {
        Rect rect = _parts.Value.Region(pack: Art.Environment, key: part).ShouldNotBeNull();
        (int width, byte[] rows) = _atlas.Value;
        return [.. Enumerable.Range(start: 0, count: rect.Width).Where(predicate: x =>
                rows[((((rect.Y + row) * width) + rect.X + x) * 4) + 3] > 0)];
    }

    /// <summary>
    /// Reads a sheet of the game, an 8 bit RGBA picture, without Godot. Each sheet is read once, and every test that
    /// asks for it gets the same rows to read.
    /// </summary>
    internal static (int Width, byte[] Rows) Atlas(string path)
    {
        return _sheets.GetOrAdd(key: path, valueFactory: Unpacked);
    }

    private static readonly ConcurrentDictionary<string, (int Width, byte[] Rows)> _sheets = new(
            comparer: StringComparer.Ordinal);

    /// <summary>The parts of the packaged pictures. Only their places are read here, which never change.</summary>
    private static readonly Lazy<Art> _parts = new(valueFactory: CampWorldCueTests.Packaged);

    private static readonly Lazy<(int Width, byte[] Rows)> _atlas = new(valueFactory: () => Atlas(
            path: "world/environment.png"));

    private static (int Width, byte[] Rows) Unpacked(string path)
    {
        byte[] file = File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/assets", path3: path));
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

    /// <summary>Gets the lower edge of a map node's picture in map pixels; the ground is at 0.</summary>
    private static int Bottom(Art art, string id)
    {
        CampMapNode node = art.MapNode(id: id).ShouldNotBeNull();
        return node.Y + art.Region(pack: Art.Environment, key: node.Part).ShouldNotBeNull().Height;
    }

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

    private static int Paeth(int left, int up, int corner)
    {
        int guess = left + up - corner;
        (int a, int b, int c) = (Math.Abs(value: guess - left), Math.Abs(value: guess - up),
                Math.Abs(value: guess - corner));
        return a <= b && a <= c ? left : b <= c ? up : corner;
    }
}

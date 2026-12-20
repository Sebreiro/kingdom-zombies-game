using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace KingdomZombies.Inspection.Rig;

/// <summary>
/// Marks the pixels that posed rig polygons cover in a mask image, so the hub can draw a selection outline around a
/// rig. The engine bends rig polygons on the graphics card and keeps no bent copy, so this class repeats the same
/// bone blend: each vertex moves with its weighted bones, each polygon is cut into triangles, and a mask pixel is
/// marked where a triangle covers it and the sheet is not transparent there.
/// </summary>
internal static class RigSilhouette
{
    /// <summary>
    /// Marks every visible textured polygon below the root. The mask has one pixel per unit of the root's space,
    /// and the offset is where the root's origin sits inside the mask.
    /// </summary>
    internal static void Mark(Image mask, Node2D root, Vector2 offset)
    {
        var sheets = new Dictionary<Texture2D, Sheet?>();
        foreach (Polygon2D layer in root.FindChildren(pattern: "*", type: "Polygon2D", recursive: true,
                owned: false).OfType<Polygon2D>())
        {
            if (layer.Texture is not { } texture || !Shown(node: layer, root: root))
            {
                continue;
            }

            if (!sheets.TryGetValue(key: texture, value: out Sheet? sheet))
            {
                sheet = Sheet.Read(texture: texture);
                sheets.Add(key: texture, value: sheet);
            }

            Vector2[] points = [.. Bent(layer: layer, root: root).Select(selector: point => point + offset)];
            Vector2[] coordinates = layer.UV.Length == points.Length ? layer.UV : layer.Polygon;
            foreach ((int a, int b, int c) in Triangles(layer: layer, count: points.Length))
            {
                Fill(mask: mask, sheet: sheet, corners: [points[a], points[b], points[c]],
                        coordinates: [coordinates[a], coordinates[b], coordinates[c]]);
            }
        }
    }

    /// <summary>Samples per pixel side; a pixel is marked when any of its samples is covered.</summary>
    private const int Samples = 3;

    /// <summary>Opacity, out of 255, from which a sheet pixel counts as part of the figure.</summary>
    private const byte Opaque = 64;

    private static bool Shown(Node node, Node root)
    {
        for (Node? current = node; current is not null && current != root; current = current.GetParent())
        {
            if (current is CanvasItem { Visible: false })
            {
                return false;
            }
        }

        return true;
    }

    private static Transform2D Within(Node node, Node root)
    {
        Transform2D result = Transform2D.Identity;
        for (Node? current = node; current is not null && current != root; current = current.GetParent())
        {
            if (current is Node2D placed)
            {
                result = placed.Transform * result;
            }
        }

        return result;
    }

    /// <summary>Returns the layer's vertices in the root's space, moved by their bones as the engine does.</summary>
    private static Vector2[] Bent(Polygon2D layer, Node2D root)
    {
        Vector2[] rest = layer.Polygon;
        Transform2D placed = Within(node: layer, root: root);
        if (layer.GetNodeOrNull<Skeleton2D>(path: layer.Skeleton) is not { } skeleton || layer.GetBoneCount() == 0)
        {
            return [.. rest.Select(selector: point => placed * point)];
        }

        Transform2D frame = Within(node: skeleton, root: root);
        Transform2D toSkeleton = frame.AffineInverse() * placed;
        var moved = new Vector2[rest.Length];
        float[] total = new float[rest.Length];
        for (int index = 0; index < layer.GetBoneCount(); index++)
        {
            if (skeleton.GetNodeOrNull<Bone2D>(path: layer.GetBonePath(index: index)) is not { } bone)
            {
                continue;
            }

            Transform2D pose = frame.AffineInverse() * Within(node: bone, root: root)
                    * bone.GetSkeletonRest().AffineInverse();
            float[] weights = layer.GetBoneWeights(index: index);
            for (int vertex = 0; vertex < Math.Min(val1: rest.Length, val2: weights.Length); vertex++)
            {
                moved[vertex] += (pose * (toSkeleton * rest[vertex])) * weights[vertex];
                total[vertex] += weights[vertex];
            }
        }

        return [.. rest.Select(selector: (point, vertex) => total[vertex] > 0
                ? frame * (moved[vertex] / total[vertex]) : placed * point)];
    }

    /// <summary>Cuts each face into triangles at rest, as the engine does, and returns their vertex numbers.</summary>
    private static IEnumerable<(int A, int B, int C)> Triangles(Polygon2D layer, int count)
    {
        Vector2[] rest = layer.Polygon;
        int[][] faces = layer.Polygons.Count == 0
                ? [[.. Enumerable.Range(start: 0, count: Math.Max(val1: 0, val2: count - layer.InternalVertexCount))]]
                : [.. layer.Polygons.Select(selector: face => face.AsInt32Array())];
        foreach (int[] face in faces.Where(predicate: face => face.All(predicate: index => index >= 0
                && index < count)))
        {
            int[] cut = Geometry2D.TriangulatePolygon(polygon: [.. face.Select(selector: index => rest[index])]);
            for (int index = 0; index + 2 < cut.Length; index += 3)
            {
                yield return (face[cut[index]], face[cut[index + 1]], face[cut[index + 2]]);
            }
        }
    }

    private static void Fill(Image mask, Sheet? sheet, Vector2[] corners, Vector2[] coordinates)
    {
        float area = (corners[1] - corners[0]).Cross(with: corners[2] - corners[0]);
        if (Math.Abs(value: area) < 0.0001f)
        {
            return;
        }

        int left = Math.Max(val1: 0, val2: (int)Math.Floor(d: corners.Min(selector: corner => corner.X)));
        int right = Math.Min(val1: mask.GetWidth() - 1,
                val2: (int)Math.Floor(d: corners.Max(selector: corner => corner.X)));
        int top = Math.Max(val1: 0, val2: (int)Math.Floor(d: corners.Min(selector: corner => corner.Y)));
        int bottom = Math.Min(val1: mask.GetHeight() - 1,
                val2: (int)Math.Floor(d: corners.Max(selector: corner => corner.Y)));
        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
            {
                if (Covered(sheet: sheet, corners: corners, coordinates: coordinates, area: area, x: x, y: y))
                {
                    mask.SetPixel(x: x, y: y, color: Colors.White);
                }
            }
        }
    }

    private static bool Covered(Sheet? sheet, Vector2[] corners, Vector2[] coordinates, float area, int x, int y)
    {
        for (int sample = 0; sample < Samples * Samples; sample++)
        {
            var at = new Vector2(x: x + (((sample % Samples) + 0.5f) / Samples),
                    y: y + (((sample / Samples) + 0.5f) / Samples));
            float second = (at - corners[0]).Cross(with: corners[2] - corners[0]) / area;
            float third = (corners[1] - corners[0]).Cross(with: at - corners[0]) / area;
            float first = 1 - second - third;
            if (first >= 0 && second >= 0 && third >= 0 && (sheet is null || sheet.Opaque(
                    at: (coordinates[0] * first) + (coordinates[1] * second) + (coordinates[2] * third))))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The pixels of one sheet texture, read once from a copy of the texture's image.</summary>
    private sealed class Sheet
    {
        internal static Sheet? Read(Texture2D texture)
        {
            using Image? source = texture.GetImage();
            if (source is null || source.IsEmpty())
            {
                return null;
            }

            using var image = (Image)source.Duplicate();
            if (image.IsCompressed() && image.Decompress() != Error.Ok)
            {
                return null;
            }

            image.Convert(format: Image.Format.Rgba8);
            return new Sheet(data: image.GetData(), width: image.GetWidth(), height: image.GetHeight());
        }

        internal bool Opaque(Vector2 at)
        {
            int x = Math.Clamp(value: (int)Math.Floor(d: at.X), min: 0, max: _width - 1);
            int y = Math.Clamp(value: (int)Math.Floor(d: at.Y), min: 0, max: _height - 1);
            return _data[(((y * _width) + x) * 4) + 3] >= RigSilhouette.Opaque;
        }

        private readonly byte[] _data;
        private readonly int _width;
        private readonly int _height;

        private Sheet(byte[] data, int width, int height)
        {
            _data = data;
            _width = width;
            _height = height;
        }
    }
}

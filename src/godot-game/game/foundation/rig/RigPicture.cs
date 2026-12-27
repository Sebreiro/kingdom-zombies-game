using System;
using System.Collections.Generic;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>The pixels of a picture sheet, to find out where something is drawn on it.</summary>
internal sealed class RigPicture
{
    /// <summary>Reads a sheet. One that cannot be read counts as drawn all over.</summary>
    internal static RigPicture Of(Texture2D texture, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        using Image? image = texture.GetImage();
        if (image is null || (image.IsCompressed() && image.Decompress() is not Error.Ok))
        {
            return new RigPicture(width: 0, height: 0, pixels: []);
        }

        image.Convert(format: Image.Format.Rgba8);
        return new RigPicture(width: image.GetWidth(), height: image.GetHeight(), pixels: image.GetData());
    }

    /// <summary>
    /// Gets the ends of what is drawn in each row of pixels of a region; the corners of the region when nothing is
    /// known.
    /// </summary>
    internal IEnumerable<(double x, double y)> Edges(Rect2 region)
    {
        (int left, int top) = (Whole(value: region.Position.X), Whole(value: region.Position.Y));
        (int right, int bottom) = (Whole(value: region.End.X), Whole(value: region.End.Y));
        if (_width == 0 || left < 0 || top < 0 || right > _width || bottom > _height)
        {
            return [(left, top), (right, top), (right, bottom), (left, bottom)];
        }

        var edges = new List<(double x, double y)>();
        for (int row = top; row < bottom; row++)
        {
            (int first, int last) = (right, left - 1);
            for (int column = left; column < right; column++)
            {
                if (_pixels[(((row * _width) + column) * 4) + 3] >= Seen)
                {
                    first = Math.Min(val1: first, val2: column);
                    last = column;
                }
            }

            if (last >= first)
            {
                edges.AddRange(collection: [(first, row), (last + 1, row), (first, row + 1), (last + 1, row + 1)]);
            }
        }

        return edges;
    }

    /// <summary>From this opacity on, of 255, a pixel counts as drawn.</summary>
    private const byte Seen = 128;

    private readonly int _width;
    private readonly int _height;
    private readonly byte[] _pixels;

    private RigPicture(int width, int height, byte[] pixels)
    {
        (_width, _height, _pixels) = (width, height, pixels);
    }

    private static int Whole(double value)
    {
        return (int)Math.Round(a: value);
    }
}

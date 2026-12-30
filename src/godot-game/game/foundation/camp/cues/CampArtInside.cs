using System;
using System.Collections.Generic;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// The dark inside of a hall, drawn behind its picture. The picture of a hall has no back wall: its door, its windows
/// and the holes that damage leaves are empty cells, so without this the player sees the hills and the trees through
/// them. An opening is every empty cell that the empty space around the picture does not reach from above or from a
/// side; the ground line closes the picture from below, so a door that is open down to the ground is an opening too.
/// Only openings are painted, so nothing shows outside the walls and the roof.
/// </summary>
internal static class CampArtInside
{
    /// <summary>The rows under the upper edge of an opening that are in the deepest shade.</summary>
    internal const int LintelRows = 2;

    /// <summary>The lowest rows of a doorway that the daylight from outside reaches.</summary>
    internal const int FloorRows = 3;

    /// <summary>The lowest height of an opening that is a doorway and so has a floor, in cells.</summary>
    internal const int DoorRows = 16;

    /// <summary>The shade right under the upper edge of an opening, as red, green and blue.</summary>
    internal const int Lintel = 0x0d0a09;

    /// <summary>The shade of the room behind an opening.</summary>
    internal const int Room = 0x15100e;

    /// <summary>The shade of the floor in a doorway.</summary>
    internal const int Floor = 0x211a15;

    /// <summary>
    /// Gets the openings of a picture, one flag for each cell from left to right and from top to bottom. A cell is
    /// solid where the picture has a visible pixel.
    /// </summary>
    internal static bool[] Openings(int width, int height, Func<int, int, bool> solid)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value: width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value: height);
        bool[] closed = new bool[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                closed[(y * width) + x] = solid(arg1: x, arg2: y);
            }
        }

        bool[] outside = new bool[closed.Length];
        var reached = new Stack<int>();
        for (int x = 0; x < width; x++)
        {
            Reach(cell: x, closed: closed, outside: outside, reached: reached);
        }

        for (int y = 0; y < height; y++)
        {
            Reach(cell: y * width, closed: closed, outside: outside, reached: reached);
            Reach(cell: (y * width) + width - 1, closed: closed, outside: outside, reached: reached);
        }

        while (reached.TryPop(result: out int cell))
        {
            int x = cell % width;
            Reach(cell: x > 0 ? cell - 1 : -1, closed: closed, outside: outside, reached: reached);
            Reach(cell: x < width - 1 ? cell + 1 : -1, closed: closed, outside: outside, reached: reached);
            Reach(cell: cell - width, closed: closed, outside: outside, reached: reached);
            Reach(cell: cell + width, closed: closed, outside: outside, reached: reached);
        }

        bool[] openings = new bool[closed.Length];
        for (int cell = 0; cell < openings.Length; cell++)
        {
            openings[cell] = !closed[cell] && !outside[cell];
        }

        return openings;
    }

    /// <summary>
    /// Gets the picture of the inside as four bytes for each cell: red, green, blue and how solid it is. An opening is
    /// solid and dark, every other cell is empty. The shade is deepest right under the upper edge of an opening, and
    /// the lowest rows of a doorway are a little lighter, like a floor that the daylight reaches.
    /// </summary>
    internal static byte[] Picture(int width, int height, Func<int, int, bool> solid)
    {
        bool[] openings = Openings(width: width, height: height, solid: solid);
        byte[] picture = new byte[openings.Length * 4];
        for (int x = 0; x < width; x++)
        {
            for (int top = 0; top < height; top++)
            {
                if (!openings[(top * width) + x])
                {
                    continue;
                }

                int end = top;
                while (end < height && openings[(end * width) + x])
                {
                    end++;
                }

                for (int y = top; y < end; y++)
                {
                    Paint(picture: picture, cell: (y * width) + x, shade: Shade(above: y - top, below: end - 1 - y,
                            rows: end - top));
                }

                top = end;
            }
        }

        return picture;
    }

    /// <summary>
    /// Gets the shade of a cell of an opening from its place in its column: how many cells of the opening are above
    /// it and below it, and how many cells the opening is high there.
    /// </summary>
    internal static int Shade(int above, int below, int rows)
    {
        return above < LintelRows ? Lintel : rows >= DoorRows && below < FloorRows ? Floor : Room;
    }

    /// <summary>Marks an empty cell that the outside reaches, once. A cell of -1 is beyond a side.</summary>
    private static void Reach(int cell, bool[] closed, bool[] outside, Stack<int> reached)
    {
        if (cell < 0 || cell >= closed.Length || closed[cell] || outside[cell])
        {
            return;
        }

        outside[cell] = true;
        reached.Push(item: cell);
    }

    private static void Paint(byte[] picture, int cell, int shade)
    {
        int at = cell * 4;
        picture[at] = (byte)(shade >> 16);
        picture[at + 1] = (byte)(shade >> 8);
        picture[at + 2] = (byte)shade;
        picture[at + 3] = byte.MaxValue;
    }
}

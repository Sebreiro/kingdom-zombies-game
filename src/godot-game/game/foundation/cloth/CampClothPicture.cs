using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>
/// The pictures of the cloths in the camp. One letter is one cell of the cloth and one pixel of the picture, at the 16
/// pixels per unit of the buildings, and a dot is no cloth. The colours are those of the building pictures.
/// </summary>
internal static class CampClothPicture
{
    /// <summary>The edge of a cell in units.</summary>
    internal const float Cell = 1 / 16f;

    /// <summary>The crown of the camp on red, with two tails.</summary>
    internal static readonly ImmutableArray<string> Flag =
    [
        "kccccccccccccccccccc",
        "kccccccccccccccccccc",
        "kccccyccccyccccyccc.",
        "kccccyyccyyyccyyccc.",
        "kccccyyyyyyyyyyycc..",
        "kccccygyyygyyygycc..",
        "kccccYYYYYYYYYYYcc..",
        "kcccccccccccccccccc.",
        "kcccccccccccccccccc.",
        "kccccccccccccccccccc",
        "kkkkkkkkkkkkkkkkkkkk",
        "kkkkkkkkkkkkkkkkkkkk",
    ];

    /// <summary>A linen sheet with two woven stripes.</summary>
    internal static readonly ImmutableArray<string> Sheet =
    [
        "pppppppppppppp",
        "pppppppppppppp",
        "pppppppppppppp",
        "qpppppppppppqp",
        "pppppppppppppp",
        "ppqppppppppppp",
        "pppppppppppppp",
        "pppppppppqpppp",
        "pppppppppppppp",
        "pqpppppppppppp",
        "uuuuuuuuuuuuuu",
        "pppppppppppppp",
        "uuuuuuuuuuuuuu",
        "qqqqqqqqqqqqqq",
    ];

    internal static readonly ImmutableArray<string> Shirt =
    [
        "..UUu..uUU..",
        ".UUUUuuUUUU.",
        "UUUUUUUUUUUU",
        "UUUUUUUUUUUU",
        "UUvUUUUUUvUU",
        "uuvUUUUUUvuu",
        "...UUUUUU...",
        "...UUUUUU...",
        "...UUUUUU...",
        "...uUUUUu...",
        "...uuuuuu...",
        "...vvvvvv...",
    ];

    internal static readonly ImmutableArray<string> Trousers =
    [
        "mmmmmmmm",
        "nnnnnnnn",
        "mmmmmmmm",
        "mmmmmmmm",
        "mmmnnmmm",
        "mmmnnmmm",
        "mmm..mmm",
        "mmm..mmm",
        "mmm..mmm",
        "mmm..mmm",
        "mmm..mmm",
        "mmm..mmm",
        "mmm..mmm",
        "nnn..nnn",
    ];

    internal static readonly ImmutableArray<string> Towel =
    [
        "CCCCCC",
        "pppppp",
        "CCCCCC",
        "CCCCCC",
        "CCCCCC",
        "CCCCCC",
        "CCCCCC",
        "pppppp",
        "CCCCCC",
        "cccccc",
    ];

    /// <summary>Gets the colour of every cell of a picture; a cell without cloth has none and gets 0.</summary>
    internal static ImmutableArray<uint> Colours(ImmutableArray<string> picture)
    {
        return [.. picture.SelectMany(selector: row => row.Select(selector: Colour))];
    }

    private static readonly Dictionary<char, uint> _colours = new()
    {
        ['k'] = 0x6e2a28,
        ['c'] = 0x96392f,
        ['C'] = 0xb85243,
        ['y'] = 0xd9b13b,
        ['Y'] = 0xa8812c,
        ['g'] = 0xffe7a3,
        ['p'] = 0xf0e8d6,
        ['q'] = 0xd9cfba,
        ['v'] = 0x2f4862,
        ['u'] = 0x44688a,
        ['U'] = 0x6690b0,
        ['m'] = 0x7d6951,
        ['n'] = 0x61554c,
    };

    private static uint Colour(char mark)
    {
        if (mark is '.')
        {
            return 0;
        }

        return _colours.TryGetValue(key: mark, value: out uint colour) ? colour
                : throw new InvalidDataException(message: "CLOTH_COLOUR " + mark);
    }
}

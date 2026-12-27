using System.Runtime.InteropServices;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>
/// A thread between two points of a sheet: its length at rest and the one or two cells it borders. A missing cell
/// is -1. A thread holds only as long as one of its cells is there.
/// </summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct ClothLink
{
    internal required int From { get; init; }
    internal required int To { get; init; }
    internal required float Rest { get; init; }
    internal required int Cell { get; init; }
    internal required int Other { get; init; }
}

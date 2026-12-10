using System.Runtime.InteropServices;

namespace KingdomZombies.Core.World;

[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct WorldRanges
{
    internal WorldRanges(int refugeUnits, int dangerUnits, int localUnits, int stashUnits)
    {
        RefugeUnits = refugeUnits;
        DangerUnits = dangerUnits;
        LocalUnits = localUnits;
        StashUnits = stashUnits;
    }

    internal int RefugeUnits { get; }
    internal int DangerUnits { get; }
    internal int LocalUnits { get; }
    internal int StashUnits { get; }
}

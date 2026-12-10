using System.Runtime.InteropServices;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Inventory;

[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct ExternalAccessTarget
{
    internal ExternalAccessTarget(WorldAccess kind, string id)
    {
        Kind = kind;
        Id = id;
    }

    internal WorldAccess Kind { get; }
    internal string Id { get; }
}

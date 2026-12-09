using System.Runtime.InteropServices;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Inventory;

[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct ExternalAccessTarget
{
    internal ExternalAccessTarget(RunWorld.Access kind, string id)
    {
        Kind = kind;
        Id = id;
    }

    internal RunWorld.Access Kind { get; }
    internal string Id { get; }
}

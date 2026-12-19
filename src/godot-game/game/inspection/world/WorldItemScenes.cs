using Godot;

namespace KingdomZombies.Inspection.World;

/// <summary>
/// The hub keeps these managed wrappers alive while individual item previews are replaced, and disposes them itself
/// when it leaves the tree, so they are not left to the garbage collector (docs/workflow/engine-defects.md).
/// </summary>
internal sealed class WorldItemScenes
{
    internal PackedScene? Weapons { get; set; }
    internal PackedScene? Wearables { get; set; }

    internal void Retire()
    {
        Weapons?.Dispose();
        Weapons = null;
        Wearables?.Dispose();
        Wearables = null;
    }
}

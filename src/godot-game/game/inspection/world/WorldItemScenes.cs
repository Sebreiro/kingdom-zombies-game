using Godot;

namespace KingdomZombies.Inspection.World;

/// <summary>The hub keeps these managed wrappers alive while individual item previews are replaced.</summary>
internal sealed class WorldItemScenes
{
    internal PackedScene? Weapons { get; set; }
    internal PackedScene? Wearables { get; set; }
}

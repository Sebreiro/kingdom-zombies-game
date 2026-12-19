using Godot;

namespace KingdomZombies.Inspection.World;

/// <summary>
/// The hub keeps these managed wrappers alive while individual item previews are replaced. Each is loaded once and
/// also held by HubResources, which disposes it when the last hub session ends (docs/workflow/engine-defects.md).
/// </summary>
internal sealed class WorldItemScenes
{
    internal PackedScene? Weapons { get; set; }
    internal PackedScene? Wearables { get; set; }
}

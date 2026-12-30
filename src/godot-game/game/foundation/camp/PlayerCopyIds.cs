using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// The keys of the texts of the menus, the controls, the HUD, the spectator card, the LAN screens and the inventory.
/// A catalog without one of them is refused at the start, and not in the middle of a run.
/// </summary>
internal static class PlayerCopyIds
{
    internal static readonly ImmutableArray<string> All =
    [
        "menu.sound.save-failed",
    ];
}

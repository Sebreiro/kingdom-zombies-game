using System.Collections.Immutable;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Holds everything a campaign view may read in one frame. A view reads nothing else, so its picture is a function of
/// state and time, and a guest who joins late sees the same as everybody.
/// </summary>
internal sealed record CampaignViewFrame
{
    /// <summary>Gets the newest public world. Sites and portals are drawn from it, at its own time.</summary>
    internal CampaignWorld World { get; init; } = new();

    /// <summary>Gets the drawn state of the characters, or null before the first one.</summary>
    internal EquipmentProjectionFrame? Equipment { get; init; }

    internal FoundationRunReadback? Readback { get; init; }

    /// <summary>
    /// Gets the time of <see cref="Equipment"/>, or of the public world before the first drawn state. A later time has
    /// not happened yet for a view that belongs to the characters.
    /// </summary>
    internal long Elapsed { get; init; }

    /// <summary>Gets the controlled living survivor, or null for a spectator.</summary>
    internal string? Survivor { get; init; }

    /// <summary>Gets the epoch of the control, or 0 for a spectator.</summary>
    internal long Generation { get; init; }

    /// <summary>Gets the player number of this computer, or 0 before the first roster.</summary>
    internal int Slot { get; init; }

    /// <summary>Gets whether the run lives in this process, alone or for guests.</summary>
    internal bool Hosting { get; init; }

    /// <summary>Gets whether the run is a LAN session, for the host and for a guest.</summary>
    internal bool Lan { get; init; }

    internal bool Spectator { get; init; }

    /// <summary>Gets whether the host answers.</summary>
    internal bool Connected { get; init; }

    /// <summary>Gets the X in the middle of the view, in subunits.</summary>
    internal double Camera { get; init; }

    internal float ViewportWidth { get; init; }

    /// <summary>Gets the size of the view in whole pixels, for the surfaces that keep a place in it.</summary>
    internal (int width, int height) View { get; init; } = (ViewPlaces.Width, ViewPlaces.Height);

    /// <summary>Gets the clock of this computer in milliseconds.</summary>
    internal long Now { get; init; }

    /// <summary>Gets what an interaction finds now, see <see cref="TargetChoice.Find"/>.</summary>
    internal ImmutableArray<(TargetKind kind, string id, int count)> Targets { get; init; } = [];

    /// <summary>Gets whether an interaction opens the list of targets, so nothing else may name its key.</summary>
    internal bool Several => Targets.Length > 1;

    internal bool MapOpen { get; init; }

    /// <summary>
    /// Gets whether the in-run menu, the inventory, the camp window or a site panel is open. The map does not count.
    /// </summary>
    internal bool PanelOpen { get; init; }

    /// <summary>
    /// Gets whether the prompt of a rally may show and take its key. A panel, the map and the victory card each hide
    /// it, for the host and for a guest alike; the card lies over the middle of its place.
    /// </summary>
    internal bool PromptFree => !PanelOpen && !MapOpen && !World.VictoryShown;
}

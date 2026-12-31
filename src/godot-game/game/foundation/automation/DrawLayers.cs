using System;
using System.Collections.Generic;

namespace KingdomZombies.Foundation.Automation;

/// <summary>Names what a picture of the game is judged by: the controls and the screens, and the sizes of a window.
/// The names are the paths of the nodes below the root of the scene.</summary>
internal static class DrawLayers
{
    /// <summary>Gets the controls that each record holds, also while they are hidden. Each of them is a node of the
    /// scene file, so it is always there.</summary>
    internal static IReadOnlyList<string> Controls { get; } = ["Menu/Title", "Menu/ProfileLabel",
        "Menu/NameLabel", "Menu/Start", "Menu/Host", "Menu/Load", "Menu/Join",
        "Menu/Settings", "Menu/Quit", "Menu/Profiles", "Menu/Name", "Menu/NewProfile", "Menu/Error",
        "Browser/Title", "Browser/ListHeading", "Browser/AddressLabel", "Browser/Refresh", "Browser/Address",
        "Browser/JoinAddress", "Browser/Footer/JoinSession",
        "Browser/Footer/Back", "Browser/Feedback", "Browser/Discovery", "Browser/Detail",
        "Browser/Summary", "Browser/Scroll", "Roster/Header", "Roster/Player1", "Roster/Player2", "Roster/Player3",
        "Roster/Player4", "Hint"];

    /// <summary>Gets the screens that a player can see without a run. The settings of the main menu are the card
    /// <c>RunMenu</c>.</summary>
    internal static IReadOnlyList<string> Start { get; } = ["Load", "Setup", "Joining", "RunMenu", "Notices",
        "Menu/Recovery"];

    /// <summary>Gets the screens that a player can see in a run. A guest at the stage <c>Ready</c> has a run already
    /// while <c>Joining</c> still covers it.</summary>
    internal static IReadOnlyList<string> Run { get; } = ["RunHud", "AlarmSign", "InventoryWorkspace", "SpectatorCard",
        "DamageTint", "ControlTransferred", "CampWindow", "SitePanel", "CampCues", "RunMenu", "CampaignMap", "MapStrip",
        "RallyPanel", "RallyNotice", "OutcomeCard", "TargetSelector", "DefeatScreen", "Joining", "Notices"];

    /// <summary>Gets the names of the areas that a judge needs although they are no text and no button.</summary>
    internal static IReadOnlySet<string> Areas { get; } = new HashSet<string>(comparer: StringComparer.Ordinal)
    {
        "ItemCells", "PlacementPreview", "DamageTint", "MapStrip", "CampaignMap", "Picture", "RallyPanel",
        "OutcomeCard", "TargetSelector", "DefeatScreen", "Surface",
    };

    /// <summary>Gets whether a picture may have this size.</summary>
    internal static bool Accepts(int width, int height)
    {
        return (width, height) is (1280, 720) or (1920, 1080);
    }
}

using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// The camp window's fixed header rules, which read no window state: the four tabs and their copy ids, and the places
/// of the tabs and Close camp in the top row. The Godot presenter draws what these rules place. The frames of the row,
/// the panel and its content come from <see cref="Inventory.InventoryScreenFrames"/>.
/// </summary>
internal static class CampWindowChrome
{
    internal const int Gap = 8;

    /// <summary>Gets the four tabs in their fixed order (D-01).</summary>
    internal static ImmutableArray<CampWindowTab> Tabs { get; } = [CampWindowTab.Stash, CampWindowTab.People,
        CampWindowTab.Food, CampWindowTab.Main];

    internal static string TabCopy(CampWindowTab tab)
    {
        return tab switch
        {
            CampWindowTab.Stash => "camp.tab.stash",
            CampWindowTab.People => "camp.tab.people",
            CampWindowTab.Food => "camp.tab.food",
            CampWindowTab.Main => "camp.tab.main",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(tab)),
        };
    }

    /// <summary>
    /// Places the four measured tabs from the left limit of the row, with 8 px gaps, and Close camp so that it ends at
    /// the right limit. The widths are the measured real sizes; nothing is hard-coded.
    /// </summary>
    internal static CampWindowHeader Layout(float left, float right, float closeWidth, ImmutableArray<float> tabWidths)
    {
        if (!Valid(value: left) || !Valid(value: right) || !Valid(value: closeWidth) || tabWidths.IsDefault
                || tabWidths.Length != Tabs.Length || !tabWidths.All(predicate: Valid))
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(tabWidths),
                    message: "CAMP_HEADER_WIDTH: four finite, non-negative widths are required.");
        }

        ImmutableArray<float>.Builder lefts = ImmutableArray.CreateBuilder<float>(initialCapacity: tabWidths.Length);
        float next = left;
        foreach (float width in tabWidths)
        {
            lefts.Add(item: next);
            next += width + Gap;
        }

        return new CampWindowHeader(closeLeft: right - closeWidth, tabLefts: lefts.MoveToImmutable());
    }

    internal static bool Valid(float value)
    {
        return float.IsFinite(f: value) && value >= 0;
    }
}

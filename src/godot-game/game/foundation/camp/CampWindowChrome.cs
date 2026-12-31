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
    /// the right limit. The widths are the measured real sizes; nothing is hard-coded. No tab passes
    /// <paramref name="tabRight"/>, where the meters of the HUD begin: tabs that are too wide together are cut.
    /// </summary>
    internal static CampWindowHeader Layout(float left, float tabRight, float right, float closeWidth,
            ImmutableArray<float> tabWidths)
    {
        if (!Valid(value: left) || !Valid(value: tabRight) || !Valid(value: right) || !Valid(value: closeWidth)
                || tabWidths.IsDefault || tabWidths.Length != Tabs.Length || !tabWidths.All(predicate: Valid))
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(tabWidths),
                    message: "CAMP_HEADER_WIDTH: four finite, non-negative widths are required.");
        }

        ImmutableArray<float> shared = Share(available: tabRight - left - ((tabWidths.Length - 1) * Gap),
                widths: tabWidths);
        ImmutableArray<float>.Builder lefts = ImmutableArray.CreateBuilder<float>(initialCapacity: shared.Length);
        float next = left;
        foreach (float width in shared)
        {
            lefts.Add(item: next);
            next += width + Gap;
        }

        return new CampWindowHeader(closeLeft: right - closeWidth, tabLefts: lefts.MoveToImmutable(),
                tabWidths: shared);
    }

    internal static bool Valid(float value)
    {
        return float.IsFinite(f: value) && value >= 0;
    }

    /// <summary>
    /// Shares the space between controls of a row. One that needs no more than its equal part keeps its width, and the
    /// wider ones share what is left in whole pixels. When all fit, each keeps its width.
    /// </summary>
    internal static ImmutableArray<float> Share(float available, ImmutableArray<float> widths)
    {
        float[] shared = [.. widths];
        float rest = Math.Max(val1: available, val2: 0);
        int open = shared.Length;
        foreach (int index in Enumerable.Range(start: 0, count: shared.Length)
                .OrderBy(keySelector: index => widths[index]))
        {
            float part = rest / open;
            shared[index] = widths[index] <= part ? widths[index] : MathF.Floor(x: part);
            rest -= shared[index];
            open--;
        }

        return [.. shared];
    }
}

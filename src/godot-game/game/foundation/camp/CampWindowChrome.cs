using System;
using System.Collections.Immutable;
using System.Linq;
using Rect = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction.Rect;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// The camp window's fixed layout rules, which read no window state: the four tabs and their copy ids, the header row
/// and tab strip placement, and the frames below the header row. The Godot presenter draws what these rules place.
/// </summary>
internal static class CampWindowChrome
{
    internal const int HeaderTop = 4;
    internal const int HeaderSlot = 40;
    internal const int HeaderRow = 48;
    internal const int Gap = 8;
    internal const int CarriedLeft = 336;
    internal const int Clearance = 16;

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

    /// <summary>Gets the camp Stash tab's bag window and item menu frame, from the header row to y 640.</summary>
    internal static Rect StashLimit(Rect bounds)
    {
        return new Rect(x: bounds.X, y: bounds.Y + HeaderRow, width: bounds.Width, height: bounds.Height - HeaderRow);
    }

    /// <summary>Gets the window-local content frame of the People, Food sales and Main building tabs.</summary>
    internal static Rect ContentFrame(Rect bounds)
    {
        return new Rect(x: 0, y: HeaderRow, width: bounds.Width, height: bounds.Height - HeaderRow);
    }

    /// <summary>
    /// Places Close camp right-aligned with an 8 px margin and the four measured tabs right-aligned 8 px before it,
    /// with 8 px gaps (UA-2). The widths are the measured real sizes; nothing is hard-coded.
    /// </summary>
    internal static CampWindowHeader Layout(float frameWidth, float closeWidth, ImmutableArray<float> tabWidths)
    {
        if (!Valid(value: frameWidth) || !Valid(value: closeWidth) || tabWidths.IsDefault
                || tabWidths.Length != Tabs.Length || !tabWidths.All(predicate: Valid))
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(tabWidths),
                    message: "CAMP_HEADER_WIDTH: four finite, non-negative widths are required.");
        }

        float closeLeft = frameWidth - Gap - closeWidth;
        float stripLeft = closeLeft - Gap - tabWidths.Sum() - (Tabs.Length - 1) * Gap;
        ImmutableArray<float>.Builder lefts = ImmutableArray.CreateBuilder<float>(initialCapacity: tabWidths.Length);
        float left = stripLeft;
        foreach (float width in tabWidths)
        {
            lefts.Add(item: left);
            left += width + Gap;
        }

        return new CampWindowHeader(closeLeft: closeLeft, stripLeft: stripLeft, tabLefts: lefts.MoveToImmutable());
    }

    /// <summary>Gets the right limit of the Carried storage heading: 16 px before the tab strip.</summary>
    internal static float CarriedLimit(float stripLeft)
    {
        return stripLeft - Clearance;
    }

    internal static bool Valid(float value)
    {
        return float.IsFinite(f: value) && value >= 0;
    }
}

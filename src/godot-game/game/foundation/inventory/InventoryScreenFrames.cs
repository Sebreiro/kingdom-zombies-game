using System;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Places every part of the full-screen inventory and camp window for one window size, in screen pixels and without the
/// engine. The parts form a block of at most <see cref="BlockLimit"/> px in the middle of the window: a top row, a
/// hazard line, the panels and a bottom row. A taller window makes the panels taller. A narrower one shrinks the
/// storage panels, but not the equipment panel or the parts of the rows. Two values are equal when they place
/// everything alike.
/// </summary>
internal sealed record InventoryScreenFrames
{
    /// <summary>The side of one storage cell, for drawing, drop hit tests and bag window sizes.</summary>
    internal const int Pitch = 44;
    internal const int TopRowTop = 16;
    internal const int TopRowHeight = 34;
    /// <summary>The top and height of a tape heading inside a panel.</summary>
    internal const int HeadingTop = 80;
    internal const int HeadingHeight = 24;

    internal InventoryScreenFrames(int width, int height, bool external)
    {
        Width = width;
        Height = height;
        External = external;
    }

    internal int Width { get; }
    internal int Height { get; }

    /// <summary>Gets whether the third panel is open, which makes the carried panel narrower.</summary>
    internal bool External { get; }

    internal InventoryModelRect TopRow => new(x: Left, y: TopRowTop, width: BlockWidth, height: TopRowHeight);

    /// <summary>Gets the row of the screen title, which ends where the meters of the HUD begin.</summary>
    internal InventoryModelRect ScreenTitle => new(x: Left, y: 21, width: 484, height: HeadingHeight);
    internal InventoryModelRect Health => new(x: Left + 492, y: TopRowTop, width: 144, height: TopRowHeight);
    internal InventoryModelRect Stamina => new(x: Left + 654, y: TopRowTop, width: 158, height: TopRowHeight);
    internal InventoryModelRect Load => new(x: Left + 830, y: TopRowTop, width: 248, height: TopRowHeight);

    /// <summary>Gets the most width of the button that closes the screen, right of the meters of the HUD.</summary>
    internal int CloseRoom => TopRow.X + TopRow.Width - Load.X - Load.Width - 8;
    internal InventoryModelRect HazardLine => new(x: Left, y: 56, width: BlockWidth, height: 6);

    internal InventoryModelRect Equipment => new(x: Left, y: PanelTop, width: EquipmentWidth, height: PanelHeight);
    internal InventoryModelRect Carried => new(x: Left + EquipmentWidth + PanelGap, y: PanelTop, width: CarriedWidth,
            height: PanelHeight);

    /// <summary>Gets the third panel, which is drawn only while <see cref="External"/> is set.</summary>
    internal InventoryModelRect Nearby => new(x: Carried.X + CarriedWidth + PanelGap, y: PanelTop, width: NearbyWidth,
            height: PanelHeight);

    /// <summary>Gets the place of the survivor between the two slot columns.</summary>
    internal InventoryModelRect Figure => new(x: Left + 112, y: 140, width: 148, height: 336);

    internal InventoryModelRect CarriedArea => new(x: Carried.X + Inset, y: AreaTop,
            width: CarriedWidth - (2 * Inset), height: Feedback.Y - RowGap - AreaTop);

    /// <summary>Gets the two lines for messages about the own inventory.</summary>
    internal InventoryModelRect Feedback => new(x: Carried.X + Inset, y: PanelBottom - 54,
            width: CarriedWidth - (2 * Inset), height: 46);

    internal InventoryModelRect BottomRow => new(x: Left, y: BottomTop, width: BlockWidth, height: QuickSize);
    internal InventoryModelRect QuickLabel => new(x: Left, y: BottomTop, width: 44, height: QuickSize);
    internal InventoryModelRect KeyHints => new(x: Left + 294, y: BottomTop + 12, width: 632, height: 22);

    /// <summary>
    /// Gets the field that takes a dragged item to drop it on the ground. It covers the key hints and leaves the sign
    /// of the camp alarm free.
    /// </summary>
    internal InventoryModelRect GroundField => new(x: Left + 294, y: BottomTop + 2, width: 632, height: 34);

    /// <summary>Gets the place below the key hints for the sign of the camp alarm, which has its own width.</summary>
    internal InventoryModelRect AlarmSign => new(x: Left + 294, y: BottomTop + 38, width: 632, height: 22);
    internal InventoryModelRect Clock => new(x: Left + 942, y: BottomTop + 10, width: 290, height: 24);

    /// <summary>Gets the area that bag windows and the item menu stay inside: all panels together.</summary>
    internal InventoryModelRect WindowLimit => new(x: Left, y: PanelTop, width: BlockWidth, height: PanelHeight);

    /// <summary>Gets the one panel of the People, Food sales and Main building tabs.</summary>
    internal InventoryModelRect CampPanel => WindowLimit;
    internal InventoryModelRect CampContent => new(x: Left, y: 112, width: BlockWidth,
            height: Math.Max(val1: 192, val2: Height - 240));

    /// <summary>Gets the heading row of a panel: the tape starts at its left end, the note ends at the right.</summary>
    internal static InventoryModelRect Heading(InventoryModelRect panel)
    {
        return new InventoryModelRect(x: panel.X + Inset, y: HeadingTop, width: panel.Width - (2 * Inset),
                height: HeadingHeight);
    }

    /// <summary>Gets an equipment slot by its id in <see cref="FoundationInventoryInteraction.Slots"/>.</summary>
    internal InventoryModelRect Slot(string slot)
    {
        const int First = 12;
        const int Second = 264;
        const int Narrow = 96;
        const int Wide = 170;
        (int x, int y, int width, int height) = slot switch
        {
            "headwear" => (First, 114, Narrow, 74),
            "face" => (First, 194, Narrow, 74),
            "torso-clothing" => (First, 274, Narrow, 96),
            "gloves" => (First, 376, Narrow, 74),
            "legs" => (First, 456, Narrow, 74),
            "body-armor" => (Second, 114, Narrow, 96),
            "backpack" => (Second, 216, Narrow, 96),
            "belt" => (Second, 318, Narrow, 64),
            "cloak" => (Second, 388, Narrow, 62),
            "boots" => (Second, 456, Narrow, 74),
            "left-hand" => (First, 538, Wide, 94),
            "right-hand" => (190, 538, Wide, 94),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(slot), actualValue: slot,
                    message: "INVENTORY_SLOT_FRAME"),
        };
        return new InventoryModelRect(x: Left + x, y: y, width: width, height: height);
    }

    /// <summary>
    /// Gets the scroll area of the third panel. It grows with the panel, but the stash grid stops at its ten rows, so
    /// its pager stays close to it.
    /// </summary>
    internal InventoryModelRect NearbyArea(bool stash)
    {
        const int Side = 12;
        const int StashSide = 10 * Pitch;
        int height = PanelBottom - 90 - AreaTop;
        return new InventoryModelRect(x: Nearby.X + Side, y: AreaTop, width: NearbyWidth - (2 * Side),
                height: stash ? Math.Min(val1: height, val2: StashSide) : height);
    }

    internal InventoryModelRect Pager(bool stash)
    {
        InventoryModelRect area = NearbyArea(stash: stash);
        return area with { Y = area.Y + area.Height + RowGap, Height = 32 };
    }

    internal InventoryModelRect NearbyFeedback(bool stash)
    {
        InventoryModelRect pager = Pager(stash: stash);
        return pager with { Y = pager.Y + pager.Height + 4, Height = 42 };
    }

    /// <summary>Gets a quick slot by its number from 1 to 4.</summary>
    internal InventoryModelRect QuickSlot(int number)
    {
        return new InventoryModelRect(x: Left + 52 + ((number - 1) * 56), y: BottomTop, width: QuickSize,
                height: QuickSize);
    }

    private const int BlockLimit = 1232;
    private const int Margin = 24;
    private const int PanelTop = 68;
    private const int PanelGap = 12;
    private const int AreaTop = 114;
    private const int RowGap = 6;
    private const int Inset = 16;
    private const int QuickSize = 50;
    private const int EquipmentWidth = 372;
    private const int CarriedLimit = 372;
    private const int NearbyLimit = 464;
    /// <summary>The storage panels never get narrower or lower than this, so no frame gets a negative size.</summary>
    private const int LeastPanel = 200;

    private int BlockWidth => Math.Clamp(value: Width - (2 * Margin), min: 320, max: BlockLimit);
    private int Left => Math.Max(val1: Margin, val2: (Width - BlockWidth) / 2);
    private int PanelHeight => Math.Max(val1: LeastPanel, val2: Height - 144);
    private int PanelBottom => PanelTop + PanelHeight;
    private int BottomTop => PanelBottom + 8;

    /// <summary>Gets the width both storage panels share beside the equipment panel.</summary>
    private int SharedWidth => BlockWidth - EquipmentWidth - (2 * PanelGap);
    private int CarriedWidth => External
            ? Math.Clamp(value: SharedWidth * CarriedLimit / (CarriedLimit + NearbyLimit), min: LeastPanel,
                    max: CarriedLimit)
            : Math.Max(val1: LeastPanel, val2: BlockWidth - EquipmentWidth - PanelGap);
    private int NearbyWidth => Math.Clamp(value: SharedWidth - CarriedWidth, min: LeastPanel, max: NearbyLimit);
}

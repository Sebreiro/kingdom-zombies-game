using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Places the victory card from the measured texts. The card grows downward with more lines and may get wider for long
/// texts. All places except <see cref="Frame"/> count from the upper left corner of the frame.
/// </summary>
internal sealed record OutcomeLayout
{
    /// <summary>The height of one line of text and of the title of the card.</summary>
    internal const int TextLine = 24;
    internal const int CardTitle = 32;

    /// <summary>The space between the edge of the card and its texts.</summary>
    internal const int CardPadding = 16;

    internal required InventoryModelRect Frame { get; init; }

    /// <summary>Gets the top of each text, the title first and the note last.</summary>
    internal required ImmutableArray<int> Tops { get; init; }

    internal required ImmutableArray<InventoryModelRect> Buttons { get; init; }

    /// <summary>
    /// Gets the width of the card for the widths of its unwrapped texts and buttons. The third text, the warning, has
    /// two lines in its normal place and asks for half its width.
    /// </summary>
    internal static int CardWidth(ImmutableArray<double> texts, ImmutableArray<double> buttons, bool spectator)
    {
        double widest = texts.Select(selector: (width, index) => index == WarningText ? width / 2 : width)
                .Append(element: (buttons.Max() * buttons.Length) + ((buttons.Length - 1) * ButtonGap)).Max();
        return Math.Clamp(value: (int)Math.Ceiling(a: widest) + (2 * CardPadding),
                min: spectator ? SpectatorWidth : PlayerWidth, max: WidestCard);
    }

    /// <summary>
    /// Gets the top of a card between the given edges: normally y 160, or 8 px below the hint, the transfer notice
    /// and, if the card reaches under it, the roster. An edge is null while its element does not show.
    /// </summary>
    internal static int CardTop(int right, double? hint, double? notice, (double left, double bottom)? roster)
    {
        double free = Math.Max(val1: hint ?? 0, val2: notice ?? 0);
        free = roster is { } list && right > list.left ? Math.Max(val1: free, val2: list.bottom) : free;
        return Math.Max(val1: NormalTop, val2: (int)Math.Ceiling(a: free) + Clearance);
    }

    /// <summary>
    /// Places the card for the line counts of its texts at a width. It is centred on the screen; for a spectator its
    /// left edge stays beside the spectator card.
    /// </summary>
    internal static OutcomeLayout Card(ImmutableArray<int> lines, ImmutableArray<double> buttons, int width, int top,
            bool spectator)
    {
        ImmutableArray<int>.Builder tops = ImmutableArray.CreateBuilder<int>(initialCapacity: lines.Length);
        int next = CardPadding;
        for (int index = 0; index < lines.Length; index++)
        {
            tops.Add(item: next);
            next += lines[index: index] * (index == 0 ? CardTitle : TextLine);
        }

        ImmutableArray<InventoryModelRect> row = Row(needs: buttons, left: CardPadding, top: next + BlockGap,
                width: width - (2 * CardPadding));
        return new OutcomeLayout
        {
            Frame = new InventoryModelRect(x: spectator ? SpectatorLeft : Middle - (width / 2), y: top, width: width,
                    height: row[^1].Y + ButtonHeight + CardPadding),
            Tops = tops.MoveToImmutable(),
            Buttons = row,
        };
    }

    private const int PlayerWidth = 432;
    private const int SpectatorWidth = 416;
    private const int WidestCard = 560;
    private const int SpectatorLeft = 512;
    private const int Middle = 640;
    private const int NormalTop = 160;
    private const int WarningText = 2;

    /// <summary>The space below the hint, the transfer notice and the roster.</summary>
    private const int Clearance = 8;
    private const int BlockGap = 8;
    private const int ButtonHeight = 48;
    private const int ButtonGap = 16;

    /// <summary>
    /// Places the buttons side by side at half the width each, also a single one. If one of them needs more, they
    /// stack at the full width.
    /// </summary>
    private static ImmutableArray<InventoryModelRect> Row(ImmutableArray<double> needs, int left, int top, int width)
    {
        int half = (width - ButtonGap) / 2;
        bool beside = needs.All(predicate: need => need <= half);
        return [.. needs.Select(selector: (_, index) => beside
                ? new InventoryModelRect(x: left + (index * (half + ButtonGap)), y: top, width: half,
                        height: ButtonHeight)
                : new InventoryModelRect(x: left, y: top + (index * (ButtonHeight + ButtonGap)), width: width,
                        height: ButtonHeight))];
    }
}

using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Places the victory card and the defeat screen from their measured texts. The card grows downward with more lines and
/// may get wider for long texts; the surface of the defeat keeps its width and its middle. All places except
/// <see cref="Frame"/> count from the upper left corner of the frame. A frame is the one in a view of 1280 to 720 px;
/// <see cref="ViewPlaces"/> moves it to its place in a view of another size.
/// </summary>
internal sealed record OutcomeLayout
{
    /// <summary>The draw layer of the card: over every panel, under the in-run menu and the defeat screen.</summary>
    internal const int CardLayer = 56;

    /// <summary>The height of one line of text below the title.</summary>
    internal const int TextLine = 24;

    /// <summary>The space between the edge of the card and its texts.</summary>
    internal const int CardPadding = 16;

    /// <summary>The width of the texts and the buttons on the defeat screen.</summary>
    internal const int DefeatInner = DefeatWidth - (2 * DefeatPadding);

    internal required InventoryModelRect Frame { get; init; }

    /// <summary>Gets the left edge of the texts.</summary>
    internal required int Left { get; init; }

    /// <summary>Gets the height of one line of the title.</summary>
    internal required int TitleLine { get; init; }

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
    /// and, if the card reaches under it, the roster. An edge is null while its element does not show. A card that
    /// would leave the view goes up again, because its buttons matter more. The hint gives way then.
    /// </summary>
    /// <param name="right">The right edge of the card.</param>
    /// <param name="hint">The lower edge of the hint.</param>
    /// <param name="notice">The lower edge of the notice of a transferred control.</param>
    /// <param name="roster">The left and the lower edge of the player list.</param>
    /// <param name="lowest">The lowest top with which the whole card stays in the view.</param>
    internal static int CardTop(int right, double? hint, double? notice, (double left, double bottom)? roster,
            int lowest = int.MaxValue)
    {
        double free = Math.Max(val1: hint ?? 0, val2: notice ?? 0);
        free = roster is { } list && right > list.left ? Math.Max(val1: free, val2: list.bottom) : free;
        return Math.Min(val1: lowest, val2: Math.Max(val1: NormalTop,
                val2: (int)Math.Ceiling(a: free) + Clearance));
    }

    /// <summary>
    /// Places the card for the line counts of its texts at a width. It is centred; for a spectator its left edge stays
    /// beside the spectator card.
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
                width: width - (2 * CardPadding), wide: false);
        return new OutcomeLayout
        {
            Left = CardPadding,
            TitleLine = CardTitle,
            Frame = new InventoryModelRect(x: ViewPlaces.CardLeft(width: width, view: (ViewPlaces.Width,
                    ViewPlaces.Height), spectator: spectator), y: top, width: width,
                    height: row[^1].Y + ButtonHeight + CardPadding),
            Tops = tops.MoveToImmutable(),
            Buttons = row,
        };
    }

    /// <summary>
    /// Places the defeat for the line counts of its texts: the title, the day, the given number of causes, and what
    /// follows them. A small gap stands below the title and below the causes.
    /// </summary>
    internal static OutcomeLayout Defeat(ImmutableArray<int> lines, int causes, ImmutableArray<double> buttons)
    {
        ImmutableArray<int>.Builder tops = ImmutableArray.CreateBuilder<int>(initialCapacity: lines.Length);
        int next = DefeatPadding;
        for (int index = 0; index < lines.Length; index++)
        {
            next += index == 1 || index == causes + 2 ? BlockGap : 0;
            tops.Add(item: next);
            next += lines[index: index] * (index == 0 ? DefeatTitle : TextLine);
        }

        ImmutableArray<InventoryModelRect> row = Row(needs: buttons, left: DefeatPadding, top: next + ButtonGap,
                width: DefeatInner, wide: true);
        int height = row[^1].Y + ButtonHeight + DefeatPadding;
        return new OutcomeLayout
        {
            Left = DefeatPadding,
            TitleLine = DefeatTitle,
            Frame = new InventoryModelRect(x: (ViewPlaces.Width - DefeatWidth) / 2, y: (ViewPlaces.Height - height) / 2,
                    width: DefeatWidth, height: height),
            Tops = tops.MoveToImmutable(),
            Buttons = row,
        };
    }

    private const int CardTitle = 32;
    private const int DefeatTitle = 40;
    private const int DefeatWidth = 592;
    private const int DefeatPadding = 24;
    private const int PlayerWidth = 432;
    private const int SpectatorWidth = 416;
    private const int WidestCard = 560;
    private const int NormalTop = 160;
    private const int WarningText = 2;

    /// <summary>The space below the hint, the transfer notice and the roster.</summary>
    private const int Clearance = 8;
    private const int BlockGap = 8;
    private const int ButtonHeight = 48;
    private const int ButtonGap = 16;

    /// <summary>The width of each of three buttons in one row.</summary>
    private const int ThirdWidth = 168;

    /// <summary>
    /// Places two buttons side by side at half the width each, and three at their own fixed width. If one of them needs
    /// more, they stack at the full width. With <paramref name="wide"/> a single button has the full width too.
    /// </summary>
    private static ImmutableArray<InventoryModelRect> Row(ImmutableArray<double> needs, int left, int top, int width,
            bool wide)
    {
        int share = needs.Length > 2 ? ThirdWidth : (width - ButtonGap) / 2;
        bool beside = needs.All(predicate: need => need <= share) && !(wide && needs.Length == 1);
        return [.. needs.Select(selector: (_, index) => beside
                ? new InventoryModelRect(x: left + (index * (share + ButtonGap)), y: top, width: share,
                        height: ButtonHeight)
                : new InventoryModelRect(x: left, y: top + (index * (ButtonHeight + ButtonGap)), width: width,
                        height: ButtonHeight))];
    }
}

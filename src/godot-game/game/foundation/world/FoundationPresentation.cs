using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>Selects presentation from accepted actor identity without introducing movement authority.</summary>
internal static class FoundationPresentation
{
    /// <summary>
    /// The band a Label with an empty style box draws (D-32): its top and bottom margins plus its visible lines and the
    /// spacing between them, capped at the rect height and placed at the label's vertical alignment as Godot's Label
    /// lays it out. Fill, and a label with no visible line, keep the whole rect. Returns the band's top and height.
    /// </summary>
    internal static (float Top, float Height) TextBand(float top, float height, PresentationTextAlignment alignment,
            int lines, float lineHeight, float lineSpacing, float marginTop, float marginBottom)
    {
        if (alignment is PresentationTextAlignment.Fill || lines <= 0) { return (top, height); }
        float band = Math.Min(val1: height,
                val2: marginTop + (lines * lineHeight) + ((lines - 1) * lineSpacing) + marginBottom);
        return alignment switch
        {
            PresentationTextAlignment.Center => (top + ((height - band) / 2), band),
            PresentationTextAlignment.Bottom => (top + height - band, band),
            _ => (top, band),
        };
    }

    /// <summary>
    /// Cuts an extent by every clipping ancestor's rect (D-32; a ScrollContainer among them), as Godot's
    /// Rect2.Intersection followed by HasArea: null once no area remains.
    /// </summary>
    internal static (float Left, float Top, float Right, float Bottom)? Clipped(
            (float Left, float Top, float Right, float Bottom) extent,
            IEnumerable<(float Left, float Top, float Right, float Bottom)> clips)
    {
        (float Left, float Top, float Right, float Bottom) result = extent;
        foreach ((float Left, float Top, float Right, float Bottom) clip in clips)
        {
            result = (Math.Max(val1: result.Left, val2: clip.Left), Math.Max(val1: result.Top, val2: clip.Top),
                    Math.Min(val1: result.Right, val2: clip.Right), Math.Min(val1: result.Bottom, val2: clip.Bottom));
        }

        return result.Right > result.Left && result.Bottom > result.Top ? result : null;
    }

    internal static float MarkerOffset(float actorScreenX, float markerWidth, float viewportWidth)
    {
        if (actorScreenX < 0 || actorScreenX > viewportWidth) { return -markerWidth / 2; }
        return Math.Clamp(value: actorScreenX - markerWidth / 2, min: 0,
                max: Math.Max(val1: 0, val2: viewportWidth - markerWidth)) - actorScreenX;
    }

    internal static FoundationParticipantState? Local(FoundationSnapshot snapshot, string bindingId)
    {
        return snapshot.Participants.FirstOrDefault(predicate: p => p.Ready
                && StringComparer.Ordinal.Equals(x: p.BindingId, y: bindingId));
    }

    /// <summary>
    /// Gets how far in subunits the drawn figure of a player is from the newest place of the actor, none without a
    /// figure. A guest draws a moving figure a little in the past, and the name belongs to the figure.
    /// </summary>
    internal static double Trail(EquipmentProjectionFrame? drawn, FoundationParticipantState participant)
    {
        return drawn?.Actors.FirstOrDefault(predicate: subject => StringComparer.Ordinal.Equals(x: subject.Binding,
                y: participant.BindingId)) is { } figure
                ? figure.At.x - drawn.Origin - participant.Actor.PositionSubunits : 0;
    }

    /// <summary>
    /// Gets whether a player has a label. Only a player that is ready and whose living survivor is drawn has one.
    /// </summary>
    internal static bool HasLabel(EquipmentProjectionFrame? drawn, FoundationParticipantState participant)
    {
        return participant.Ready && drawn is not null && drawn.Actors.Any(predicate: subject =>
                !subject.DiedAt.HasValue
                        && StringComparer.Ordinal.Equals(x: subject.Binding, y: participant.BindingId));
    }

    /// <summary>
    /// Gets the text of a label. A name that is too long for the line ends with an ellipsis, and the number of the
    /// player stays whole. When the words of the catalog alone are too long, the label has more lines, and the name
    /// may fill one of them.
    /// </summary>
    internal static string LabelText(FoundationCampCopy copy, FoundationParticipantState participant, bool own,
            Func<string, float> measure)
    {
        var slot = CampCopyArgument.Integer(name: "slot", value: participant.Slot);
        if (own) { return copy.Format(id: "campaign.map.you", arguments: [slot]); }
        string name = FoundationDisplay.Label(value: FoundationDisplay.Line(value: participant.Label));
        bool lines = measure(arg: Filled(part: Ellipsis)) > LabelTextWidth;
        if (Fits(part: name)) { return Filled(part: name); }
        int[] starts = StringInfo.ParseCombiningCharacters(str: name);
        (int kept, int over) = (0, starts.Length);
        while (over - kept > 1)
        {
            int middle = (kept + over) / 2;
            (kept, over) = Fits(part: Cut(letters: middle)) ? (middle, over) : (kept, middle);
        }

        return Filled(part: Cut(letters: kept));

        string Cut(int letters)
        {
            return name[..starts[letters]].TrimEnd() + Ellipsis;
        }

        string Filled(string part)
        {
            return copy.Format(id: "campaign.map.player", arguments:
                    [slot, CampCopyArgument.Label(name: "name", value: part)]);
        }

        bool Fits(string part)
        {
            return measure(arg: lines ? part : Filled(part: part)) <= LabelTextWidth;
        }
    }

    /// <summary>Gets the width of a label from the width of its text in one line.</summary>
    internal static float LabelWidth(float text)
    {
        return Math.Clamp(value: MathF.Ceiling(x: text) + (2 * LabelPadding), min: 96,
                max: LabelTextWidth + (2 * LabelPadding));
    }

    /// <summary>
    /// Gets how far the label of a player is lifted, so that it covers no label of a lower number. The boxes are the
    /// drawn ones, after the edge of the screen pushed them inward. Two labels above each other share the padding of
    /// 4 px.
    /// </summary>
    internal static float LabelOffset(IReadOnlyList<(int slot, float left, float width, float height)> boxes, int slot)
    {
        var placed = new List<(float left, float right, float bottom, float top)>();
        foreach ((int number, float left, float width, float height) in boxes.OrderBy(keySelector: box => box.slot))
        {
            float lift = 0;
            while (placed.FirstOrDefault(predicate: other => left < other.right && other.left < left + width
                    && lift < other.top && other.bottom < lift + height - SharedPadding) is { top: > 0 } below)
            {
                lift = below.top;
            }

            if (number == slot) { return lift; }
            placed.Add(item: (left, left + width, lift, lift + height - SharedPadding));
        }

        throw new ArgumentException(message: "The player has no label.", paramName: nameof(slot));
    }

    private const string Ellipsis = "…";
    private const float LabelTextWidth = 224;
    private const float LabelPadding = 8;
    private const float SharedPadding = 4;
}

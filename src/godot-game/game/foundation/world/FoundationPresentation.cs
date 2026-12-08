using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Foundation.World;

/// <summary>Selects presentation from accepted actor identity without introducing movement authority.</summary>
internal static class FoundationPresentation
{
    /// <summary>
    /// The band a Label with an empty style box draws (D-32): its top and bottom margins plus its visible lines and the
    /// spacing between them, capped at the rect height and placed at the label's vertical alignment as Godot's Label
    /// lays it out. Fill, and a label with no visible line, keep the whole rect. Returns the band's top and height.
    /// </summary>
    internal static (float Top, float Height) TextBand(float top, float height, TextAlignment alignment, int lines,
            float lineHeight, float lineSpacing, float marginTop, float marginBottom)
    {
        if (alignment is TextAlignment.Fill || lines <= 0) { return (top, height); }
        float band = Math.Min(val1: height,
                val2: marginTop + (lines * lineHeight) + ((lines - 1) * lineSpacing) + marginBottom);
        return alignment switch
        {
            TextAlignment.Center => (top + ((height - band) / 2), band),
            TextAlignment.Bottom => (top + height - band, band),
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

    internal static int LabelOffset(FoundationSnapshot snapshot, FoundationParticipantState participant)
    {
        var placed = new List<(long Position, int Level)>();
        foreach (FoundationParticipantState current in snapshot.Participants.Where(predicate: p => p.Ready)
                .OrderBy(keySelector: p => p.Slot))
        {
            int level = 0;
            while (placed.Any(predicate: previous => previous.Level == level
                    && Math.Abs(value: previous.Position - current.Actor.PositionSubunits) < 6000))
            {
                level++;
            }

            if (StringComparer.Ordinal.Equals(x: current.Actor.ActorId, y: participant.Actor.ActorId))
            {
                return level * 28;
            }

            placed.Add(item: (current.Actor.PositionSubunits, level));
        }

        throw new ArgumentException(message: "Marker actor is not a ready participant.",
                paramName: nameof(participant));
    }

    /// <summary>A Label's vertical alignment without the engine type (the observer maps VerticalAlignment).</summary>
    internal enum TextAlignment
    {
        Top,
        Center,
        Bottom,
        Fill,
    }
}

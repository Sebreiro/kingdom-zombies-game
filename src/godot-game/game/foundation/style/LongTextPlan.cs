using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Style;

/// <summary>
/// Where the buttons of a start screen go when a text is longer than the delivered one. As long as each text fits, each
/// place stays as it was drawn.
/// </summary>
internal static class LongTextPlan
{
    /// <summary>The space between two buttons of a row.</summary>
    internal const float Gap = 16;

    /// <summary>Gets whether each button has the width that its text needs on one line.</summary>
    internal static bool Fits(ImmutableArray<(float width, float needed)> buttons)
    {
        return buttons.All(predicate: button => button.needed <= button.width + Slack);
    }

    /// <summary>Shares the room from <paramref name="left"/> to <paramref name="right"/> between so many buttons, in
    /// equal parts with a gap between them.</summary>
    internal static ImmutableArray<(float left, float right)> Shares(int count, float left, float right)
    {
        float width = (right - left - (Gap * (count - 1))) / count;
        return [.. Enumerable.Range(start: 0, count: count).Select(selector: index =>
                (left + (index * (width + Gap)), left + (index * (width + Gap)) + width))];
    }

    /// <summary>Gets the left edge of a button at the right end of a row. It takes what its text needs from its
    /// neighbour, which keeps at least <paramref name="least"/>.</summary>
    internal static float Edge(float left, float right, float needed, float least)
    {
        return MathF.Max(x: MathF.Min(x: left, y: right - MathF.Ceiling(x: needed)), y: least + Gap);
    }

    private const float Slack = 0.5f;
}

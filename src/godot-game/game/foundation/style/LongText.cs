using System;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Style;

/// <summary>
/// Makes room for texts that are longer than the delivered ones on the start screens. A button wraps and grows in
/// height. Nothing changes while each text fits.
/// </summary>
internal static class LongText
{
    /// <summary>Gets whether each button is as wide as its text.</summary>
    internal static bool Fits(ImmutableArray<Button> buttons, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        return LongTextPlan.Fits(buttons: [.. buttons.Select(selector: button =>
                (button.OffsetRight - button.OffsetLeft, button.GetCombinedMinimumSize().X))]);
    }

    /// <summary>
    /// Shares the room of a row between its buttons when a text needs more than its button has. All of them get the
    /// height of the highest one, upward from their lower edge or downward from their upper edge. Gets how much higher
    /// the row is.
    /// </summary>
    internal static float Share(ImmutableArray<Button> row, float left, float right, bool upward,
            MainThreadGateway gateway)
    {
        gateway.RequireThread();
        if (Fits(buttons: row, gateway: gateway))
        {
            return 0;
        }

        ImmutableArray<(float left, float right)> places = LongTextPlan.Shares(count: row.Length, left: left,
                right: right);
        float before = row[0].OffsetBottom - row[0].OffsetTop;
        float height = MathF.Max(x: before, y: row.Zip(second: places, resultSelector: (button, place) =>
                Height(button: button, width: place.right - place.left)).Max());
        foreach ((Button button, (float start, float end)) in row.Zip(second: places))
        {
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            (button.OffsetLeft, button.OffsetRight) = (start, end);
            if (upward)
            {
                button.OffsetTop = button.OffsetBottom - height;
            }
            else
            {
                button.OffsetBottom = button.OffsetTop + height;
            }
        }

        return height - before;
    }

    /// <summary>Writes the text of a button that needs the most room, so that the button has room for all of them.
    /// </summary>
    internal static void WriteLongest(Button button, ImmutableArray<string> texts, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        button.Text = texts.MaxBy(keySelector: text =>
        {
            button.Text = text;
            return button.GetCombinedMinimumSize().X;
        });
    }

    /// <summary>Makes a button at the right end of its row as wide as its text. The control at its left gives the room
    /// and keeps at least <paramref name="least"/>, counted in the offsets of both.</summary>
    internal static void Widen(Button button, Control neighbour, float least, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        if (Fits(buttons: [button], gateway: gateway))
        {
            return;
        }

        button.OffsetLeft = LongTextPlan.Edge(left: button.OffsetLeft, right: button.OffsetRight,
                needed: button.GetCombinedMinimumSize().X, least: least);
        neighbour.OffsetRight = button.OffsetLeft - LongTextPlan.Gap;
    }

    /// <summary>Gets whether a text needs more room on one line than this.</summary>
    internal static bool Wider(Label label, float room, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        return label.GetThemeFont(name: "font").GetStringSize(text: label.Text,
                fontSize: label.GetThemeFontSize(name: "font_size")).X > room;
    }

    /// <summary>
    /// Cuts the text of a small button that keeps its width. The text gets nearly the whole button, so that a sign at
    /// its beginning stays in view.
    /// </summary>
    internal static void Shorten(Button button, float width, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        if (button.GetCombinedMinimumSize().X <= width)
        {
            return;
        }

        button.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        foreach (string name in new[] { "normal", "hover", "pressed", "disabled" })
        {
            var box = (StyleBox)button.GetThemeStylebox(name: name).Duplicate();
            (box.ContentMarginLeft, box.ContentMarginRight) = (SmallMargin, SmallMargin);
            button.AddThemeStyleboxOverride(name: name, stylebox: box);
        }
    }

    private const int SmallMargin = 4;

    /// <summary>Gets the height that a button needs when its text wraps in this width.</summary>
    private static float Height(Button button, float width)
    {
        Vector2 frame = button.GetThemeStylebox(name: "normal").GetMinimumSize();
        float text = button.GetThemeFont(name: "font").GetMultilineStringSize(text: button.Text,
                width: width - frame.X, fontSize: button.GetThemeFontSize(name: "font_size")).Y;
        return MathF.Ceiling(x: text + frame.Y);
    }
}

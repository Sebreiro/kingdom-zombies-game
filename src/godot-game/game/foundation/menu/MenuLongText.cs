using System;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Lays out the main menu for texts that are longer than the delivered ones. The column gets the width of the window,
/// the entries get a smaller font and wrap, and what stands below them moves down.
/// </summary>
internal static class MenuLongText
{
    /// <summary>Changes nothing while each text fits the place that the scene gives it.</summary>
    internal static void Arrange(Control menu, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        ImmutableArray<ImmutableArray<Button>> rows = [.. _rows.Select(selector: row => row.Select(selector: name =>
                menu.GetNode<Button>(path: name)).ToImmutableArray())];
        Button create = menu.GetNode<Button>(path: "NewProfile");
        Control recovery = menu.GetNode<Control>(path: "Recovery");
        ImmutableArray<Button> answers = [recovery.GetNode<Button>(path: "Load"),
            recovery.GetNode<Button>(path: "Dismiss")];
        if (LongText.Fits(buttons: [.. rows.SelectMany(selector: row => row), create, .. answers], gateway: gateway))
        {
            return;
        }

        foreach (string name in new[] { "Title", "ProfileLabel", "NameLabel", "Recovery", "Error" })
        {
            Control control = menu.GetNode<Control>(path: name);
            (control.OffsetLeft, control.OffsetRight) = (Left, Right);
        }

        Control field = menu.GetNode<Control>(path: "Name");
        field.OffsetLeft = Left;
        create.OffsetRight = Right;
        LongText.Widen(button: create, neighbour: field, least: 0, gateway: gateway);
        float push = 0;
        foreach (ImmutableArray<Button> row in rows)
        {
            foreach (Button button in row)
            {
                button.AddThemeFontSizeOverride(name: "font_size", fontSize: EntryFont);
                button.OffsetTop += push;
                button.OffsetBottom += push;
            }

            push += LongText.Share(row: row, left: Left, right: Right, upward: false, gateway: gateway);
        }

        const float Inner = 16;
        recovery.GetNode<Control>(path: "Text").OffsetRight = Right - Left - Inner;
        float grown = LongText.Share(row: answers, left: Inner, right: Right - Left - Inner, upward: false,
                gateway: gateway);
        recovery.GetNode<Control>(path: "Bar").OffsetBottom += grown;
        recovery.OffsetTop += push;
        recovery.OffsetBottom += push + grown;
        Control message = menu.GetNode<Control>(path: "Error");
        message.OffsetTop = MathF.Max(x: message.OffsetTop, y: recovery.OffsetBottom + Inner);
        message.OffsetBottom = MathF.Max(x: message.OffsetBottom, y: message.OffsetTop);
    }

    // The column of the menu begins 320 px right of the window, so these are 32 px from both edges.
    private const float Left = -288;
    private const float Right = 928;
    private const int EntryFont = 20;
    private static readonly string[][] _rows = [["Start", "Host"], ["Load", "Join"], ["Settings", "Quit"]];
}

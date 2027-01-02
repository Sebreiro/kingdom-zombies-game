using System;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Style;

/// <summary>
/// Cuts the texts of the camp and inventory panels with an ellipsis when a language needs more room than a row has.
/// The whole text is then the tooltip. A row that fits stays as it is.
/// </summary>
internal static class RowLimit
{
    /// <summary>Limits a button or label to a width. It keeps a tooltip that says more than its text.</summary>
    internal static void Apply(Control control, float width, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        Measure(control: control, gateway: gateway);
        if (control.GetCombinedMinimumSize().X <= width)
        {
            return;
        }

        control.Set(property: Overrun, value: (int)TextServer.OverrunBehavior.TrimEllipsis);
        control.Size = control.Size with { X = Math.Max(val1: width, val2: 0) };
        if (control.TooltipText.Length == 0)
        {
            control.TooltipText = control.Get(property: "text").AsString();
        }

        if (control is Label)
        {
            control.MouseFilter = Control.MouseFilterEnum.Pass;
        }
    }

    /// <summary>
    /// Writes the text of a control that can be cut, which then gets its width from <see cref="Apply"/>. The tooltip of
    /// the old text goes with it.
    /// </summary>
    internal static void Write(Control control, string text, float height, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        if (!StringComparer.Ordinal.Equals(x: control.Get(property: "text").AsString(), y: text))
        {
            control.Set(property: "text", value: text);
            control.TooltipText = "";
        }

        control.Size = new Vector2(x: 0, y: height);
    }

    /// <summary>Limits the buttons and labels of a row, so that all its controls fit in the room with a gap between
    /// them. What needs less than its part keeps its width.</summary>
    internal static void Share(Control[] controls, float room, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        Control[] texts = [.. controls.Where(predicate: control => control is Button or Label)];
        foreach (Control text in texts)
        {
            Measure(control: text, gateway: gateway);
        }

        ImmutableArray<float> widths = CampWindowChrome.Share(available: room - ((controls.Length - 1)
                * FoundationCampLayout.RowGap), widths: [.. controls.Select(selector: control =>
                        Math.Max(val1: control.Size.X, val2: control.GetCombinedMinimumSize().X))]);
        foreach ((Control control, float width) in controls.Zip(second: widths))
        {
            if (texts.Contains(value: control))
            {
                Apply(control: control, width: width, gateway: gateway);
            }
        }
    }

    /// <summary>The engine's name of the property that labels and buttons share.</summary>
    private const string Overrun = "text_overrun_behavior";

    /// <summary>Takes the ellipsis away. The engine does not measure a label again when only that changes.</summary>
    private static void Measure(Control control, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        control.Set(property: Overrun, value: (int)TextServer.OverrunBehavior.NoTrimming);
        control.UpdateMinimumSize();
    }
}

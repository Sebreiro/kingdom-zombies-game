using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Style;

/// <summary>
/// Gives a scroll area of the in-run menu the slim bar of the inventory: a dark track with a handle in the light brown
/// of the wood. The theme of that menu has only wide boxes for it, which look like an empty panel.
/// </summary>
internal static class StyleScroll
{
    internal static void Slim(ScrollContainer scroll, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        VScrollBar bar = scroll.GetVScrollBar();
        bar.FocusMode = Control.FocusModeEnum.None;
        foreach ((string part, Color fill) in new[] { ("scroll", StylePalette.EmptySlot),
            ("scroll_focus", StylePalette.EmptySlot), ("grabber", StylePalette.MenuHandle),
            ("grabber_highlight", StylePalette.StartAccent), ("grabber_pressed", StylePalette.StartAccent) })
        {
            bar.AddThemeStyleboxOverride(name: part, stylebox: new StyleBoxFlat
            {
                BgColor = fill,
                ContentMarginLeft = Half,
                ContentMarginRight = Half,
                ContentMarginTop = Half,
                ContentMarginBottom = Half,
            });
        }

        scroll.AddThemeConstantOverride(name: "scrollbar_h_separation", constant: Beside);
    }

    /// <summary>Half of the width of a bar. The engine takes the width from the margins of the track.</summary>
    private const int Half = 4;

    /// <summary>Between the rows and the bar.</summary>
    private const int Beside = 4;
}

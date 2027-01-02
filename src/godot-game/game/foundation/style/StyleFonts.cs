using Godot;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Style;

/// <summary>
/// Lets the run screens show letters that the packaged fonts lack, for example in the name of a player. The engine then
/// asks the fonts of the computer. The shared theme file keeps this off, because the pictures of the inspection hub
/// must be equal on every computer.
/// </summary>
internal static class StyleFonts
{
    /// <summary>
    /// Switches the fonts of the computer on for each packaged font of the theme. It does nothing while an inspection
    /// hub is open, and a second call changes nothing.
    /// </summary>
    internal static void Allow(MainThreadGateway gateway, Theme theme)
    {
        gateway.RequireThread();
        if (HubResources.IsOpen)
        {
            return;
        }

        Allow(font: theme.DefaultFont);
        Allow(font: theme.GetFont(name: "font", themeType: "Display"));
        Allow(font: theme.GetFont(name: "font", themeType: "Heading"));
    }

    /// <summary>
    /// The engine asks the computer only when the first font of a list allows it. A bold variation is no font of its
    /// own, so its base font gets the switch.
    /// </summary>
    private static void Allow(Font font)
    {
        Font first = font is FontVariation { BaseFont: { } origin } ? origin : font;
        if (first is FontFile file)
        {
            file.AllowSystemFallback = true;
        }

        foreach (Font next in first.Fallbacks)
        {
            if (next is FontFile packaged)
            {
                packaged.AllowSystemFallback = true;
            }
        }
    }
}

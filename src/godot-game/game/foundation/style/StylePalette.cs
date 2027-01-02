using Godot;

namespace KingdomZombies.Foundation.Style;

/// <summary>
/// The named colours of the "Last camp" style. Every screen takes its colours from here, so one change reaches all of
/// them. Item tints are not part of the style: the inventory owns them.
/// </summary>
internal static class StylePalette
{
    /// <summary>The dark layer over the world, in the middle of the screen.</summary>
    internal static readonly Color BackdropCentre = new(code: "#100d0b", alpha: 0.85f);
    /// <summary>The dark layer over the world, at the edges of the screen.</summary>
    internal static readonly Color BackdropEdge = new(code: "#0a0807", alpha: 0.97f);

    internal static readonly Color Panel = new(code: "#191613");
    internal static readonly Color PanelLine = new(code: "#4b3b2e");
    internal static readonly Color PanelFrame = new(code: "#5a4636");

    /// <summary>A storage cell.</summary>
    internal static readonly Color Cell = new(code: "#1d1a17");
    internal static readonly Color CellLine = new(code: "#332b24");
    /// <summary>An empty equipment slot, also a text field and the track of a meter.</summary>
    internal static readonly Color EmptySlot = new(code: "#110f0d");

    internal static readonly Color ItemEdge = new(code: "#5a4a3a");
    internal static readonly Color ItemName = new(code: "#d4c8b0");

    internal static readonly Color Text = new(code: "#e6dcc8");
    internal static readonly Color TextQuiet = new(code: "#a0927e");
    internal static readonly Color TextDisabled = new(code: "#7d7060");

    /// <summary>A text that warns: a limit is passed or a meter needs attention.</summary>
    internal static readonly Color WarningTint = new(code: "#ffb39e");

    /// <summary>A torn tape label and the text on it.</summary>
    internal static readonly Color Tape = new(code: "#c9b896");
    internal static readonly Color OnTape = new(code: "#1c150e");

    /// <summary>Hazard orange: active state, focus and the hazard line.</summary>
    internal static readonly Color Accent = new(code: "#d8792b");
    internal static readonly Color OnAccent = new(code: "#1a0f06");

    internal static readonly Color Health = new(code: "#a8301f");
    internal static readonly Color Stamina = new(code: "#c9a23c");
    internal static readonly Color Load = new(code: "#d8792b");

    /// <summary>Condition above 60%.</summary>
    internal static readonly Color Good = new(code: "#7f9a5c");
    /// <summary>Condition above 30%.</summary>
    internal static readonly Color Worn = new(code: "#c99a3a");
    /// <summary>Condition of 30% and below.</summary>
    internal static readonly Color Bad = new(code: "#b03a2a");

    /// <summary>The handle of a scroll bar in the in-run menu, lighter than its wood so it shows on the dark card.
    /// </summary>
    internal static readonly Color MenuHandle = new(code: "#a8764a");

    internal static readonly Color Button = new(code: "#241e19");
    internal static readonly Color ButtonHover = new(code: "#30271f");

    /// <summary>The ground of every start screen, also the text on its filled button.</summary>
    internal static readonly Color StartGround = new(code: "#18252b");
    internal static readonly Color StartCover = new(r: 0, g: 0, b: 0, a: 0.6f);
    internal static readonly Color StartText = new(code: "#f4f2e8");
    internal static readonly Color StartQuiet = new(code: "#b8bdb2");

    /// <summary>The focus ring, the filled button and the bar of a selected row on a start screen.</summary>
    internal static readonly Color StartAccent = new(code: "#f0c46a");
    internal static readonly Color StartAccentHover = new(code: "#f7d994");
    internal static readonly Color StartAccentPressed = new(code: "#d9ac52");

    internal static readonly Color StartRow = new(code: "#35433f");
    internal static readonly Color StartRowHover = new(code: "#44554f");
    internal static readonly Color StartRowSelected = new(code: "#252f2c");

    internal static readonly Color Rivet = new(code: "#4d3a2c");
    internal static readonly Color RivetLight = new(code: "#8a7460");
}

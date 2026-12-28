using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// The world cues' layout and palette: clamp box, sizes, gaps, glyph and colors (UA-7). The colors are those of
/// StylePalette, written as text because the cue rules do not use the engine.
/// </summary>
internal static class CampCueStyle
{
    /// <summary>
    /// The draw layer of the cues: just over the rally prompt, which can lie in their box, and under the aim of a bow
    /// (14), the HUD (15) and every panel.
    /// </summary>
    internal const int Layer = 13;

    internal const int GapPixels = 8;
    internal const int StackGapPixels = 4;
    internal const int ActorTopPixels = 152;
    internal const string WaitingGlyph = "o";
    internal const string Backplate = "#191613";
    internal const string Track = "#110F0D";
    internal const string Cream = "#E6DCC8";
    internal const string HealthFill = "#A8301F";
    internal const string Emphasis = "#FFB39E";

    /// <summary>Gets the clamp box every cue frame stays inside (UIC-11).</summary>
    internal static Rect Box { get; } = new(x: 24, y: 136, width: 1232, height: 504);

    /// <summary>Gets the work bar backplate size (UA-7).</summary>
    internal static (int Width, int Height) BarSize { get; } = (96, 40);

    /// <summary>Gets the waiting and interruption marker size (UA-7).</summary>
    internal static (int Width, int Height) MarkerSize { get; } = (96, 32);

    /// <summary>Gets the progress track inside a work bar.</summary>
    internal static (int Width, int Height) BarTrack { get; } = (80, 8);
}

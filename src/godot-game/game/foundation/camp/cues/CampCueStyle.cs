using Rect = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction.Rect;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>The world cues' layout and palette: clamp box, sizes, gaps, glyph and colors (UA-7).</summary>
internal static class CampCueStyle
{
    internal const int GapPixels = 8;
    internal const int StackGapPixels = 4;
    internal const int GroundScreenY = 540;
    internal const int ActorTopPixels = 112;
    internal const string WaitingGlyph = "o";
    internal const string Backplate = "#18252B";
    internal const string Track = "#35433F";
    internal const string Cream = "#F4F2E8";
    internal const string HealthFill = "#C86C64";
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

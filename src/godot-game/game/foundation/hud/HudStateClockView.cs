namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// The display-only camp clock: day, phase, difficulty stage, warning and text. It holds no remaining time (U-02).
/// </summary>
internal sealed record HudStateClockView
{
    internal HudStateClockView(int day, bool night, int stage, bool warning, string text)
    {
        Day = day;
        Night = night;
        Stage = stage;
        Warning = warning;
        Text = text;
    }

    internal int Day { get; }
    internal bool Night { get; }
    internal int Stage { get; }
    internal bool Warning { get; }
    internal string Text { get; }
}

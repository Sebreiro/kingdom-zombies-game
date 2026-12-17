namespace KingdomZombies.Foundation.Hud;

/// <summary>The display-only camp clock: day, phase, time left in the phase, warning and text.</summary>
internal sealed record HudStateClockView
{
    internal HudStateClockView(int day, bool night, long remainingMilliseconds, bool warning, string text)
    {
        Day = day;
        Night = night;
        RemainingMilliseconds = remainingMilliseconds;
        Warning = warning;
        Text = text;
    }

    internal int Day { get; }
    internal bool Night { get; }
    internal long RemainingMilliseconds { get; }
    internal bool Warning { get; }
    internal string Text { get; }
}

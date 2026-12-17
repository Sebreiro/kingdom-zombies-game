namespace KingdomZombies.Core.Camp.Clock;

/// <summary>One part (From, To] of a tick's interval that lies inside a single phase of one day.</summary>
internal sealed record ClockSegment
{
    internal ClockSegment(long from, long to, int day, bool night)
    {
        From = from;
        To = to;
        Day = day;
        Night = night;
    }

    internal long From { get; }
    internal long To { get; }
    internal int Day { get; }
    internal bool Night { get; }
}

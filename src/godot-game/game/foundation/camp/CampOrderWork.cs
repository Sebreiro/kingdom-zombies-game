namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the paid-work block: the order line, its bar fraction, workers and the waiting reason.</summary>
internal sealed record CampOrderWork
{
    internal CampOrderWork(string line, double? fraction, bool repair, string? workers, string? waiting)
    {
        Line = line;
        Fraction = fraction;
        Repair = repair;
        Workers = workers;
        Waiting = waiting;
    }

    internal string Line { get; init; }
    internal double? Fraction { get; init; }
    internal bool Repair { get; init; }
    internal string? Workers { get; init; }
    internal string? Waiting { get; init; }
}

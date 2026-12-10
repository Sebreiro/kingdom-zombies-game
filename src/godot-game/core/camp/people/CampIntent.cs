namespace KingdomZombies.Core.Camp.People;

internal sealed record CampIntent
{
    internal CampIntent(string survivorId, int direction)
    {
        SurvivorId = survivorId;
        Direction = direction;
    }

    internal string SurvivorId { get; }
    internal int Direction { get; }
}

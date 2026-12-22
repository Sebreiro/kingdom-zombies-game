namespace KingdomZombies.Foundation.Sound.Music;

/// <summary>What the music follows: whether a run is on, the time of day and the danger.</summary>
internal sealed record MusicMoment
{
    /// <summary>Gets the moment of the start menu.</summary>
    internal static MusicMoment Menu { get; } = new() { Running = false, Night = false, Danger = false };

    internal required bool Running { get; init; }
    internal required bool Night { get; init; }
    internal required bool Danger { get; init; }
}

namespace KingdomZombies.Foundation.Sound.Library;

/// <summary>One variant of a cue: the bytes of its stream in the bank.</summary>
internal sealed record SoundSample
{
    internal required string Id { get; init; }
    internal required int Offset { get; init; }
    internal required int Length { get; init; }

    /// <summary>Gets the length of the sound in seconds.</summary>
    internal required double Seconds { get; init; }
}

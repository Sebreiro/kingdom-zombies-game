namespace KingdomZombies.Foundation.Sound.Library;

/// <summary>One packaged sound file: what its bytes must be and how its samples are stored.</summary>
internal sealed record SoundFile
{
    internal required string Path { get; init; }
    internal required int Bytes { get; init; }
    internal required string Sha256 { get; init; }
    internal required int Rate { get; init; }
    internal required bool Stereo { get; init; }
}

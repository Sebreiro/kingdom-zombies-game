namespace KingdomZombies.Foundation.Sound.Library;

/// <summary>One endless piece of music or outdoor bed: its file, its stream and its loop points in samples.</summary>
internal sealed record SoundLoop
{
    internal required string Id { get; init; }
    internal required SoundFile File { get; init; }
    internal required int Offset { get; init; }
    internal required int Length { get; init; }
    internal required int Begin { get; init; }
    internal required int End { get; init; }

    /// <summary>Gets the linear volume from 0 to 1, before the volume buses.</summary>
    internal required double Gain { get; init; }
}

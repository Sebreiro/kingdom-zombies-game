using System.Collections.Generic;

namespace KingdomZombies.Foundation.Sound.Players;

/// <summary>What the generated sounds do now, for the diagnostics of a test run.</summary>
internal sealed record SoundObservation
{
    /// <summary>Gets the newest character sounds as <c>{cue}:{actor}</c>, oldest first.</summary>
    public required IReadOnlyList<string> Played { get; init; }

    /// <summary>Gets how many character sounds started since the run was entered.</summary>
    public required long Started { get; init; }

    /// <summary>Gets how many character sounds play now.</summary>
    public required int Voices { get; init; }

    /// <summary>Gets the wanted piece of music.</summary>
    public required string? Piece { get; init; }

    /// <summary>Gets the sounding pieces of music with their linear gains before the volume of the bus.</summary>
    public required IReadOnlyDictionary<string, double> Music { get; init; }

    /// <summary>Gets the sounding outdoor beds with their linear gains.</summary>
    public required IReadOnlyDictionary<string, double> Ambience { get; init; }

    /// <summary>Gets the milliseconds the sound files took to load.</summary>
    public required double LoadMilliseconds { get; init; }
}

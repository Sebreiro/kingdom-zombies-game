using System.Collections.Generic;

namespace KingdomZombies.Foundation.Sound.Library;

/// <summary>The generated sounds of the game: the effects bank with its cues, and the endless loops.</summary>
internal sealed record SoundCatalog
{
    internal required SoundFile Bank { get; init; }
    internal required IReadOnlyDictionary<string, SoundCue> Cues { get; init; }
    internal required IReadOnlyDictionary<string, SoundLoop> Music { get; init; }
    internal required IReadOnlyDictionary<string, SoundLoop> Ambience { get; init; }
}

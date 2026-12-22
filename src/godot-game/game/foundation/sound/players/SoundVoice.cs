using Godot;
using KingdomZombies.Foundation.Sound.Characters;

namespace KingdomZombies.Foundation.Sound.Players;

/// <summary>One place of the voice pool: its player node and the sound it plays now.</summary>
internal sealed class SoundVoice
{
    internal SoundVoice(AudioStreamPlayer2D player)
    {
        Player = player;
    }

    internal AudioStreamPlayer2D Player { get; }

    /// <summary>Gets or sets the sounding play, or null while the place is free.</summary>
    internal SoundPlay? Play { get; set; }

    /// <summary>Gets or sets where the sound is now, in world subunits.</summary>
    internal (double x, double y) At { get; set; }

    /// <summary>Gets or sets when the sample has ended, on the scene's clock.</summary>
    internal double End { get; set; }

    /// <summary>Gets or sets when the sound began to fade out; none while it plays on.</summary>
    internal double? FadeFrom { get; set; }
}

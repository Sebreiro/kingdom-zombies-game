using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>A portal row's art: its authored nodes while Active, otherwise its ruin sprite.</summary>
internal sealed record CampPortalArt
{
    internal CampPortalArt(ImmutableArray<string> nodes, CampArtSprite? ruin)
    {
        Nodes = nodes;
        Ruin = ruin;
    }

    internal ImmutableArray<string> Nodes { get; }
    internal CampArtSprite? Ruin { get; }
}

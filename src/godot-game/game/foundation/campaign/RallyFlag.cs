using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Hud;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Holds the place and the picture of the banner of one rally at one moment of the world.</summary>
internal sealed record RallyFlag
{
    /// <summary>How many pictures the loop of the cloth has.</summary>
    internal const int Pictures = 6;

    /// <summary>
    /// The layer of a banner: in front of every plant and every structure, behind the characters. The buildings and
    /// the archers of the camp share the layer, so the banners stand in the world between their two nodes.
    /// </summary>
    internal const int Layer = CampWorldLayer.Ground;

    internal string Id { get; init; } = "";

    /// <summary>Gets the place on the ground in screen pixels from the origin of the world.</summary>
    internal double X { get; init; }

    /// <summary>Gets the picture of the cloth, from zero.</summary>
    internal int Picture { get; init; }

    /// <summary>
    /// Gets one banner for each public rally. The state of the side plays no part, and the cloth follows the time of
    /// the world, so it stands still in a pause and looks the same for every player.
    /// </summary>
    internal static ImmutableArray<RallyFlag> Read(CampaignWorld world)
    {
        int picture = (int)(world.Elapsed * PicturesPerSecond / 1000 % Pictures);
        return [.. world.Rallies.Select(selector: row => new RallyFlag
        {
            Id = row.Id,
            X = (row.X - world.Origin) * FoundationSpectator.PixelsPerUnit / 1000,
            Picture = picture,
        })];
    }

    private const int PicturesPerSecond = 8;
}

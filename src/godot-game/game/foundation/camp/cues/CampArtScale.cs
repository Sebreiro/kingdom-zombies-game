using System;
using KingdomZombies.Foundation.Hud;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// The drawn scale of every camp part and wildlife species (specification 17.3): a factor that multiplies
/// <see cref="FoundationSpectator.AuthoredArtScale"/> so each object stands at real size next to the unchanged 2 u
/// survivor (an adult of about 1.75 m, so 1 u is about 0.875 m). Factor 1 keeps today's size; every factor stays at
/// or above 0.2 so nearest filtering never skips an art pixel at the world zoom.
/// </summary>
internal static class CampArtScale
{
    /// <summary>The main hall: its 36 to 38 art px door opening becomes about 2.0 m, a storey about 2.6 m.</summary>
    internal const double Hall = 0.5;

    /// <summary>The chest, crates and campfire: a chest knee to hip high, about 0.65 m tall and 0.73 m wide.</summary>
    internal const double Prop = 0.35;

    /// <summary>
    /// A camp archer: about 1.72 m, as tall as the survivor. Core's GuardGeometry.DrawnArcherScale releases its arrows
    /// from the bow at the same factor.
    /// </summary>
    internal const double Archer = 0.75;

    /// <summary>A cut stump: about 0.9 m tall and as wide as the trunk.</summary>
    internal const double Stump = 0.5;

    /// <summary>A berry bush: about 1.3 m tall.</summary>
    internal const double Bush = 0.625;

    /// <summary>A sitting rabbit: about 0.38 m with its ears.</summary>
    internal const double Rabbit = 0.25;

    /// <summary>A deer: about 2.1 m to the head and 2.5 m long.</summary>
    internal const double Deer = 0.625;

    /// <summary>
    /// Gets the factor of a drawn part: the hall facades, their tier 2 and 3 compositions and the main construction
    /// frames take <see cref="Hall"/>; the tier 1 compositions, crates, fire and chest take <see cref="Prop"/>;
    /// stumps, berry layers and guards take their own factor; walls, towers, markers, the scaffold, trees, the fruit
    /// tree, the portal and common sprites keep 1.
    /// </summary>
    internal static double Of(string pack, string key)
    {
        return pack switch
        {
            CampArtCatalog.MainBuildings => MainPart(key: key),
            CampArtCatalog.Defenses => Starts(key: key, prefix: "main-") ? Hall : 1,
            CampArtCatalog.Environment => key is "stump" or "stump-birch" ? Stump
                    : Starts(key: key, prefix: "berry-") ? Bush : 1,
            CampArtCatalog.Guards => Archer,
            _ => 1,
        };
    }

    /// <summary>Gets the factor of a wildlife species: a rabbit, a deer, or 1 for any other.</summary>
    internal static double Species(string species)
    {
        return species switch
        {
            "rabbit" => Rabbit,
            "deer" => Deer,
            _ => 1,
        };
    }

    /// <summary>Gets the world pixels drawn per art pixel at a factor.</summary>
    internal static double Pixels(double factor)
    {
        return FoundationSpectator.AuthoredArtScale * factor;
    }

    private static double MainPart(string key)
    {
        if (Starts(key: key, prefix: "wood") || Starts(key: key, prefix: "metal")
                || Starts(key: key, prefix: "tier-2-") || Starts(key: key, prefix: "tier-3-"))
        {
            return Hall;
        }

        return Starts(key: key, prefix: "tier-1-") || Starts(key: key, prefix: "boxes")
                || Starts(key: key, prefix: "fire") || Starts(key: key, prefix: "chest") ? Prop : 1;
    }

    private static bool Starts(string key, string prefix)
    {
        return key.StartsWith(value: prefix, comparisonType: StringComparison.Ordinal);
    }
}

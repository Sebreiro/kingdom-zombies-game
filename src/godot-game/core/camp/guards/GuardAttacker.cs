namespace KingdomZombies.Core.Camp.Guards;

/// <summary>
/// One remembered attack: a hostile survivor whose arrow or blow hit the Defense of a Tower or Main structure, at the
/// latest such hit. The defended structure of a slot is the structure that hosts it.
/// </summary>
internal sealed record GuardAttacker
{
    internal GuardAttacker(string structureId, string survivorId, decimal at)
    {
        StructureId = structureId;
        SurvivorId = survivorId;
        At = at;
    }

    /// <summary>Gets the attacked Tower or Main structure.</summary>
    internal string StructureId { get; }

    /// <summary>Gets the hostile survivor whose arrow or blow hit it.</summary>
    internal string SurvivorId { get; }

    /// <summary>Gets the time of the latest such hit.</summary>
    internal decimal At { get; }
}

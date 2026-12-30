namespace KingdomZombies.Core.Combat;

/// <summary>One melee hit that took health, or one kick, that now acts on the stance of the body that it hit.</summary>
internal readonly record struct Blow
{
    internal Blow(string targetId, string by, decimal force, bool heavy = false)
    {
        TargetId = targetId;
        By = by;
        Force = force;
        Heavy = heavy;
    }

    internal string TargetId { get; }

    /// <summary>Gets what hit, as in <see cref="BodyHit.By"/>.</summary>
    internal string By { get; }
    internal decimal Force { get; }

    /// <summary>Gets whether it is the heavy blow of a player.</summary>
    internal bool Heavy { get; }
}

namespace KingdomZombies.Core.Combat;

/// <summary>One melee hit that took health and now acts on the stance of the body that it hit.</summary>
internal readonly record struct Blow
{
    internal Blow(string targetId, string by, decimal force)
    {
        TargetId = targetId;
        By = by;
        Force = force;
    }

    internal string TargetId { get; }

    /// <summary>Gets what hit, as in <see cref="BodyHit.By"/>.</summary>
    internal string By { get; }
    internal decimal Force { get; }
}

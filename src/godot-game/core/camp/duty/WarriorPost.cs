namespace KingdomZombies.Core.Camp.Duty;

/// <summary>A guard's post: the guarded camp wall site ID (null for the main refuge) and its spot x.</summary>
internal sealed record WarriorPost
{
    /// <summary>Creates a post.</summary>
    internal WarriorPost(string? id, long x)
    {
        Id = id;
        X = x;
    }

    /// <summary>Gets the camp wall site ID, or null for the main refuge.</summary>
    internal string? Id { get; }

    /// <summary>Gets the spot's world x in subunits.</summary>
    internal long X { get; }
}

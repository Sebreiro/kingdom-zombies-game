namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds one configured job: its ID and its group, requirement and requirement-item copy rows. <see cref="Site"/>
/// is the site kind whose Works rows give the limit of the job. <see cref="Carry"/> is the copy row of the activity
/// line while a holder brings the goods of the job to the stash; <see cref="CarryActivity"/> is the activity of that
/// record on the wire and <see cref="CarryTarget"/> the target it must have, where null means any target.
/// </summary>
internal sealed record CampRosterRole
{
    internal CampRosterRole(string id, string group, string requirement, string? item)
    {
        Id = id;
        Group = group;
        Requirement = requirement;
        Item = item;
    }

    internal string Id { get; init; }
    internal string Group { get; init; }
    internal string Requirement { get; init; }
    internal string? Item { get; init; }
    internal string? Site { get; init; }
    internal string? Carry { get; init; }
    internal string? CarryActivity { get; init; }
    internal string? CarryTarget { get; init; }

    /// <summary>
    /// Says whether a record of a holder is the carry of the job: it has the carry activity and, when the job names
    /// a carry target, that target.
    /// </summary>
    internal bool Carries(string activity, string? target)
    {
        return Carry is not null && CampRosterReader.Same(left: activity, right: CarryActivity)
                && (CarryTarget is null || CampRosterReader.Same(left: target, right: CarryTarget));
    }
}

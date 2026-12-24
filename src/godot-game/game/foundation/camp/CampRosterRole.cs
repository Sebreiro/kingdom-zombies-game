using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds one configured job: its ID and its group, requirement and requirement-item copy rows. <see cref="Site"/>
/// is the site kind whose Works rows give the limit of the job. <see cref="Carry"/> is the copy row of the activity
/// line while a holder brings the goods of the job itself to the stash and <see cref="CarryActivity"/> is the
/// activity of that record on the wire. Both are null for a job without goods of its own.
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

    /// <summary>
    /// Gets the copy row for a holder that brings goods to the stash, or null for every other record. The goods of
    /// the job have their own row. For every job a Hauling record with the stash as target is the way home with
    /// goods, while a Hauling record with another target is the walk to the loot.
    /// </summary>
    internal string? CarryLine(string activity, string? target)
    {
        return Carry is not null && Reader.Same(left: activity, right: CarryActivity) ? Carry
                : Reader.Same(left: activity, right: "Hauling")
                        && Reader.Same(left: target, right: FoundationCampInteraction.StashTarget.id)
                        ? "camp.activity.delivering" : null;
    }
}

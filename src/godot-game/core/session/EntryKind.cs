namespace KingdomZombies.Core.Session;

/// <summary>Says which survivor a player got at the entry into a run, and why.</summary>
public enum EntryKind
{
    /// <summary>The survivor of the last visit.</summary>
    Returned,

    /// <summary>A free survivor, because the run knows no earlier one of this player.</summary>
    Assigned,

    /// <summary>Another survivor, because the one of the last visit is dead.</summary>
    AssignedDead,

    /// <summary>Another survivor, because somebody else controls the one of the last visit.</summary>
    AssignedTaken,

    /// <summary>None yet, because nobody was free. The player watches and gets the next free survivor.</summary>
    Waiting,
}

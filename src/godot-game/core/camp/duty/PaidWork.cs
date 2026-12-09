using KingdomZombies.Core.Camp.People;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>One paid task a worker can claim: target, work kind, ground x, accrual reach and rank.</summary>
internal sealed record PaidWork
{
    /// <summary>Creates a paid task.</summary>
    internal PaidWork(string targetId, RunCampPeople.ActivityKind kind, long x, long reachSubunits, int rank)
    {
        TargetId = targetId;
        Kind = kind;
        X = x;
        ReachSubunits = reachSubunits;
        Rank = rank;
    }

    /// <summary>Gets the structure or clearing ID.</summary>
    internal string TargetId { get; }

    /// <summary>Gets the work record kind (Building, Repairing or Clearing).</summary>
    internal RunCampPeople.ActivityKind Kind { get; }

    /// <summary>Gets the target's ground x in world subunits.</summary>
    internal long X { get; }

    /// <summary>Gets the inclusive accrual reach in subunits.</summary>
    internal long ReachSubunits { get; }

    /// <summary>Gets the DT-07 unassigned-priority index; lower ranks first.</summary>
    internal int Rank { get; }
}

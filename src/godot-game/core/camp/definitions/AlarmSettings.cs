using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// The rules of the camp bell: the calm time that ends the alarm, the range in which a zombie is a threat, and
/// the weapons and arrows that a civilian may borrow from the stash.
/// </summary>
internal sealed record AlarmSettings
{
    internal AlarmSettings(decimal calmMilliseconds, long threatRangeSubunits, ImmutableArray<string> borrowMelee,
            string borrowBow, int borrowedArrows)
    {
        CalmMilliseconds = calmMilliseconds;
        ThreatRangeSubunits = threatRangeSubunits;
        BorrowMelee = borrowMelee;
        BorrowBow = borrowBow;
        BorrowedArrows = borrowedArrows;
    }

    internal decimal CalmMilliseconds { get; }
    internal long ThreatRangeSubunits { get; }
    internal ImmutableArray<string> BorrowMelee { get; }
    internal string BorrowBow { get; }
    internal int BorrowedArrows { get; }
}

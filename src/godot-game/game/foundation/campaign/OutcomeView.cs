using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// What the victory card or the defeat screen shows, at most one of them. Two views with the same texts and buttons are
/// equal, so a surface draws itself again only when something changed.
/// </summary>
internal sealed record OutcomeView
{
    public bool Equals(OutcomeView? other)
    {
        return other is not null && (Card, Screen, Title, Note, Day, EarlierVictoryDay) == (other.Card, other.Screen,
                other.Title, other.Note, other.Day, other.EarlierVictoryDay)
                && Lines.SequenceEqual(second: other.Lines, comparer: StringComparer.Ordinal)
                && Causes.SequenceEqual(second: other.Causes, comparer: StringComparer.Ordinal)
                && Buttons.SequenceEqual(second: other.Buttons);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(value1: Card, value2: Screen, value3: Title, value4: Note, value5: Day,
                value6: EarlierVictoryDay, value7: Lines.Length, value8: Buttons.Length);
    }

    /// <summary>Gets whether the victory card shows.</summary>
    internal bool Card { get; init; }

    /// <summary>Gets whether the defeat screen shows.</summary>
    internal bool Screen { get; init; }

    internal string Title { get; init; } = "";

    /// <summary>Gets the texts below the title from the top, without the note.</summary>
    internal ImmutableArray<string> Lines { get; init; } = [];

    /// <summary>Gets what the choices mean for the others in a LAN session, or null alone.</summary>
    internal string? Note { get; init; }

    /// <summary>Gets the buttons in their order.</summary>
    internal ImmutableArray<OutcomeButton> Buttons { get; init; } = [];

    /// <summary>Gets the day of the shown victory or defeat, or null.</summary>
    internal int? Day { get; init; }

    /// <summary>Gets the names of the true causes of the defeat, the main building first.</summary>
    internal ImmutableArray<string> Causes { get; init; } = [];

    /// <summary>Gets the day of a victory before the defeat, or null.</summary>
    internal int? EarlierVictoryDay { get; init; }

    internal OutcomeReport Report => new()
    {
        Card = Card,
        Screen = Screen,
        Day = Day,
        Causes = Causes,
        EarlierVictoryDay = EarlierVictoryDay,
        MayContinue = Buttons.Contains(item: OutcomeButton.Continue),
    };
}

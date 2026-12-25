using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// One row of the public collection Works, joined to its Sites row (specification 17.9): what a building holds and
/// does. <see cref="CampWorksReader"/> makes it. A member that the wire sends as null is null here, except the two
/// lists, which are empty.
/// </summary>
internal sealed record CampWorksRow
{
    /// <summary>Gets the id of the building: <c>main</c> or the id of its site.</summary>
    internal required string Id { get; init; }

    /// <summary>Gets the kind of its Sites row: Main, Barracks, Sawmill or Workshop.</summary>
    internal required string Kind { get; init; }

    /// <summary>Gets the people inside now (main building, barracks, sawmill). It may be above Places.</summary>
    internal int? Inside { get; init; }

    /// <summary>Gets the places the building gives to the population limit (main building, barracks).</summary>
    internal int? Places { get; init; }

    /// <summary>Gets whether the alarm of the bell is on (main building).</summary>
    internal bool? Alarm { get; init; }

    /// <summary>
    /// Gets the survivors that hold the job of the building, wherever they are (sawmill, workshop). It may be above
    /// WorkerLimit after the building was lost.
    /// </summary>
    internal int? Workers { get; init; }

    /// <summary>
    /// Gets the most survivors with the job (sawmill, workshop); 0 while the building does not stand.
    /// </summary>
    internal int? WorkerLimit { get; init; }

    /// <summary>Gets whether production time counts at this moment (sawmill, workshop).</summary>
    internal bool? Working { get; init; }

    /// <summary>Gets the wood in the building's own store (sawmill, workshop).</summary>
    internal int? Wood { get; init; }

    /// <summary>Gets the size of that store; 0 while the building does not stand (sawmill, workshop).</summary>
    internal int? WoodLimit { get; init; }

    /// <summary>Gets the item ids of the queue, the product in work first (workshop); empty without item ids.</summary>
    internal ImmutableArray<string> Queue { get; init; } = [];

    /// <summary>
    /// Gets how often products left a queue in this run (workshop). A click on an entry sends the number back, so
    /// the host refuses it when the entry has moved.
    /// </summary>
    internal int? QueueMoves { get; init; }

    /// <summary>Gets the finished products that wait, counted in items (workshop); empty without item ids.</summary>
    internal ImmutableArray<(string DefinitionId, int Quantity)> Products { get; init; } = [];

    /// <summary>Gets the done part of the product in work in whole percent from 0 to 100 (workshop).</summary>
    internal int? Progress { get; init; }

    /// <summary>Gets the wood in the stash of the camp, where the master fetches it (workshop).</summary>
    internal int? StashWood { get; init; }

    /// <summary>
    /// Gets what stops the lumberjacks or the master, one of <see cref="CampWorksProtocol.Waitings"/>, or null
    /// (sawmill, workshop).
    /// </summary>
    internal string? Waiting { get; init; }
}

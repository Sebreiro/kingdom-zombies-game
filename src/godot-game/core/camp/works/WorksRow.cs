using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// One row of the public collection Works: what a building holds and does (specification 17.9). Every row has the
/// same fifteen members; a member that a kind of building does not use is null.
/// <para>
/// The id is set on every row. Inside, the number of people inside, is set on the rows of the main building, a
/// barracks and a sawmill. Places is set on the rows of the main building and a barracks. Alarm is set on the row
/// of the main building, by the bell. Workers, WorkerLimit, Working, Wood and WoodLimit are set on the rows of a
/// sawmill and a workshop, each by its building. Queue, QueueMoves, Products, Progress and StashWood are set on the
/// row of a workshop. Waiting is set on the rows of a sawmill and a workshop, and only while something stops the
/// people that work there.
/// </para>
/// </summary>
internal sealed record WorksRow
{
    /// <summary>Creates the row of the building with this id; every other member starts as null.</summary>
    internal WorksRow(string id)
    {
        Id = id;
    }

    /// <summary>Gets the id of the building: <c>main</c> or the id of its site.</summary>
    internal string Id { get; }

    /// <summary>Gets the number of people inside the building, or null for a building nobody goes into.</summary>
    internal int? Inside { get; init; }

    /// <summary>Gets the places of the building for people, or null for a building without places.</summary>
    internal int? Places { get; init; }

    /// <summary>Gets whether the alarm of the bell is active, or null on a row without a bell.</summary>
    internal bool? Alarm { get; init; }

    /// <summary>Gets the number of survivors that have the job of the building, or null.</summary>
    internal int? Workers { get; init; }

    /// <summary>Gets the highest number of survivors with the job of the building, or null.</summary>
    internal int? WorkerLimit { get; init; }

    /// <summary>Gets whether the building works at this moment, or null.</summary>
    internal bool? Working { get; init; }

    /// <summary>Gets the wood in the store of the building, or null.</summary>
    internal int? Wood { get; init; }

    /// <summary>Gets the wood that the store of the building holds at most, or null.</summary>
    internal int? WoodLimit { get; init; }

    /// <summary>Gets the ids of the products that wait to be made, first to last, or null.</summary>
    internal ImmutableArray<string>? Queue { get; init; }

    /// <summary>
    /// Gets how often products left a queue in this run, or null. A click on an entry sends it back, so the host
    /// knows whether the entry is still at its place.
    /// </summary>
    internal int? QueueMoves { get; init; }

    /// <summary>Gets the finished products that wait in the building, or null.</summary>
    internal ImmutableArray<(string DefinitionId, int Quantity)>? Products { get; init; }

    /// <summary>Gets how much of the first product of the queue is done, from 0 to 100 percent, or null.</summary>
    internal int? Progress { get; init; }

    /// <summary>
    /// Gets the wood that lies in the stash of the camp, where the workshop master fetches it, or null.
    /// </summary>
    internal int? StashWood { get; init; }

    /// <summary>Gets what stops the people that work in the building, or null.</summary>
    internal WorksWaiting? Waiting { get; init; }
}

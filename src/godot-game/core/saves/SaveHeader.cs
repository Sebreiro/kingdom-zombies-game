using System;

namespace KingdomZombies.Core.Saves;

/// <summary>
/// Holds the facts of a save that a list shows without opening the run. Whoever saves sets the required ones, the store
/// sets the number, and the container sets the rest.
/// </summary>
public sealed record SaveHeader
{
    /// <summary>The latest time that a save can have in Unix seconds: the last second of the year 9999.</summary>
    public const long LatestTime = 253_402_300_799;

    /// <summary>Gets the version of the game that wrote the save, as a text for the player.</summary>
    public required string Release { get; init; }

    /// <summary>Gets the ID of the run: 32 digits in small letters.</summary>
    public required string RunId { get; init; }

    /// <summary>Gets the name of the run as it was typed.</summary>
    public required string RunName { get; init; }

    /// <summary>Gets why the save was made.</summary>
    public required SaveKind Kind { get; init; }

    /// <summary>Gets the day of the run.</summary>
    public required int Day { get; init; }

    /// <summary>Gets whether it is night in the run.</summary>
    public required bool Night { get; init; }

    /// <summary>Gets whether the run is won.</summary>
    public required bool Victory { get; init; }

    /// <summary>Gets the time of the save in Unix seconds.</summary>
    public required long SavedAt { get; init; }

    /// <summary>
    /// Gets how long the run was played, in milliseconds. It is 0 in a save from before this field.
    /// </summary>
    public long Elapsed { get; init; }

    /// <summary>Gets the number of the save in its run. A later save has a higher number.</summary>
    public long Sequence { get; init; }

    /// <summary>Gets the number of the form of the file.</summary>
    public int Format { get; init; }

    /// <summary>Gets the number that a release raises when it can no longer read older saves.</summary>
    public int Compatibility { get; init; }

    /// <summary>Gets the packed size of the content in bytes.</summary>
    public int BodyLength { get; init; }

    /// <summary>Gets the size of the content in bytes after it is unpacked.</summary>
    public int BodyLimit { get; init; }

    /// <summary>Gets the check sum of the packed content: 64 digits in small letters.</summary>
    public string BodySha256 { get; init; } = "";

    /// <summary>
    /// Gets whether this save is further in its run than another one. Neither the number nor the clock of the computer
    /// tells that, because an older save can be loaded and played on. A save without the time of the run is judged by
    /// its day and its night alone.
    /// </summary>
    public bool IsFurtherThan(SaveHeader other)
    {
        ArgumentNullException.ThrowIfNull(argument: other);
        return (Day, Night, Elapsed).CompareTo(other: (other.Day, other.Night, other.Elapsed)) > 0;
    }
}

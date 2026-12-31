using System;
using System.Collections.Immutable;
using System.IO;
using System.Text.Json;
using static KingdomZombies.Core.Campaign.Definitions.CampaignFields;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Holds the values of the session file: the limits of a session, the autosaves, and what the host can choose for a
/// new run. The largest and the smallest values here are also those of the table <c>campaign-limits.json</c>, which
/// the tools use.
/// </summary>
public sealed record SessionSettings
{
    /// <summary>Gets the largest number of players in one run.</summary>
    public required int ParticipantLimit { get; init; }

    /// <summary>Gets the seconds without a message after which a connection counts as lost.</summary>
    public required int ConnectionLossSeconds { get; init; }

    /// <summary>Gets the seconds after which joining is given up.</summary>
    public required int JoinTimeoutSeconds { get; init; }

    /// <summary>Gets how many autosaves of one run are kept.</summary>
    public required int AutosavesPerRun { get; init; }

    /// <summary>Gets whether each dawn makes an autosave.</summary>
    public required bool SavesAtDawn { get; init; }

    /// <summary>Gets what the host can choose for a new run.</summary>
    public required HostSettings Host { get; init; }

    /// <summary>
    /// Reads the session file alone. A computer that only joins a run needs nothing else. A wrong file is refused with
    /// an <see cref="InvalidDataException"/> that names the file and the field. <paramref name="json"/> is null for a
    /// file that is missing.
    /// </summary>
    public static SessionSettings Parse(byte[]? json)
    {
        return Read(read: (_, _) => json);
    }

    internal static SessionSettings Read(Func<string, int, byte[]?> read)
    {
        return DefinitionReader.Read(path: RunDocuments.SessionPath, id: "DT-16", read: read, parse: ReadRoot);
    }

    private static SessionSettings ReadRoot(JsonElement root)
    {
        (int players, int loss, int join) = Section(parent: root, field: "session", read: session => (
                Whole(parent: session, field: "participantLimit", minimum: 1, maximum: 4),
                Whole(parent: session, field: "connectionLossSeconds", minimum: 3, maximum: 60),
                Whole(parent: session, field: "joinTimeoutSeconds", minimum: 5, maximum: 120)));
        (int kept, bool dawn) = Section(parent: root, field: "saves", read: saves => (
                Whole(parent: saves, field: "autosavesPerRun", minimum: 1, maximum: 100), ReadTriggers(saves: saves)));
        return new SessionSettings
        {
            ParticipantLimit = players,
            ConnectionLossSeconds = loss,
            JoinTimeoutSeconds = join,
            AutosavesPerRun = kept,
            SavesAtDawn = dawn,
            Host = Section(parent: root, field: "hostSettings", read: ReadHost),
        };
    }

    private static bool ReadTriggers(JsonElement saves)
    {
        const string Field = "autosaveTriggers";
        InvalidDataException refused = Refuse(parent: saves, field: Field, reason: "must be [\"dawn\"] or []",
                cause: FaultCause.Entries);
        if (Find(parent: saves, field: Field) is not { ValueKind: JsonValueKind.Array } triggers)
        {
            throw refused;
        }

        ImmutableArray<JsonElement> rows = [.. triggers.EnumerateArray()];
        return rows.IsEmpty ? false : rows.Length == 1 && Text(value: rows[0]) is "dawn" ? true : throw refused;
    }

    private static HostSettings ReadHost(JsonElement host)
    {
        return new HostSettings
        {
            StartNight = Count(host: host, field: "startNight"),
            DayMinutes = Minutes(host: host, field: "dayMinutes"),
            NightMinutes = Minutes(host: host, field: "nightMinutes"),
            StageDays = Count(host: host, field: "stageDays"),
            NightWaves = Count(host: host, field: "nightWavePercent"),
            RetaliationWaves = Count(host: host, field: "retaliationWavePercent"),
        };
    }

    private static HostRange Count(JsonElement host, string field)
    {
        return Range(host: host, field: field, read: (row, name) => Whole(parent: row, field: name, minimum: 1,
                maximum: 1000));
    }

    private static HostRange Minutes(JsonElement host, string field)
    {
        return Range(host: host, field: field, read: (row, name) => Exact(parent: row, field: name, minimum: 0.5m,
                maximum: 30));
    }

    private static HostRange Range(JsonElement host, string field, Func<JsonElement, string, decimal> read)
    {
        return Section(parent: host, field: field, read: row =>
        {
            decimal minimum = read(arg1: row, arg2: "minimum");
            decimal maximum = read(arg1: row, arg2: "maximum");
            if (minimum > maximum)
            {
                throw Refuse(parent: row, field: "minimum", reason: "must be at most the maximum",
                        cause: FaultCause.Relation(other: row.GetProperty(propertyName: "maximum")));
            }

            return new HostRange
            {
                Minimum = minimum,
                Maximum = maximum,
                Step = read(arg1: row, arg2: "step"),
            };
        });
    }
}

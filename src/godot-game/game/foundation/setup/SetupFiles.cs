using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Holds one read of the files of a new run: the checked set, or what was wrong together with every value of the screen
/// that can still be read. No wrong value is replaced by another one.
/// </summary>
internal sealed class SetupFiles
{
    /// <summary>Gets the checked files, or null when one of them is refused.</summary>
    internal RunDocuments? Documents { get; private init; }

    /// <summary>Gets why the files are refused, or null.</summary>
    internal Exception? Error { get; private init; }

    /// <summary>Gets the refused field, or null.</summary>
    internal DefinitionFault? Fault => DefinitionFault.Of(error: Error);

    /// <summary>Gets what the host can choose, or null when the session file is wrong.</summary>
    internal HostSettings? Ranges { get; private init; }

    /// <summary>
    /// Reads the files. The function gets a path and the largest size, and gives the same bytes when it is asked twice.
    /// </summary>
    internal static SetupFiles Of(Func<string, int, byte[]?> read)
    {
        try
        {
            var documents = RunDocuments.Read(read: read);
            return new SetupFiles(values: Values(own: RunSettings.From(documents: documents)))
            {
                Documents = documents,
                Ranges = documents.Session.Host,
            };
        }
        catch (Exception error)
        {
            return new SetupFiles(values: Rest(read: read, fault: DefinitionFault.Of(error: error)))
            {
                Error = error,
                Ranges = Host(read: read),
            };
        }
    }

    /// <summary>Holds the values that a run was started with. Its own files are already changed by them.</summary>
    internal static SetupFiles Of(SavedRun saved)
    {
        return new SetupFiles(values: Values(own: saved.Settings)) { Documents = saved.Documents };
    }

    /// <summary>Holds only the error of a save with a wrong rule file.</summary>
    internal static SetupFiles Of(InvalidDataException error)
    {
        return new SetupFiles(values: []) { Error = error };
    }

    /// <summary>Gets the value of a file in the unit of the screen, or null when it cannot be read.</summary>
    internal decimal? Own(RunSetting row)
    {
        return _values.TryGetValue(key: row, value: out decimal value) ? value : null;
    }

    private const int SecondsPerMinute = 60;
    private const string TimePath = "content/config/time.json";
    private const string StagesPath = "content/config/zombie-progression.json";
    private readonly Dictionary<RunSetting, decimal> _values;

    private SetupFiles(Dictionary<RunSetting, decimal> values)
    {
        _values = values;
    }

    private static Dictionary<RunSetting, decimal> Values(RunSettings own)
    {
        return new Dictionary<RunSetting, decimal>
        {
            [RunSetting.StartNight] = own.StartNight,
            [RunSetting.DayLength] = own.DaySeconds / SecondsPerMinute,
            [RunSetting.NightLength] = own.NightSeconds / SecondsPerMinute,
            [RunSetting.StageDays] = own.StageDays,
            [RunSetting.NightWaves] = own.NightWavePercent,
            [RunSetting.RetaliationWaves] = own.RetaliationPercent,
        };
    }

    /// <summary>Gets what is left of the values. A field that the check refused is not left.</summary>
    private static Dictionary<RunSetting, decimal> Rest(Func<string, int, byte[]?> read, DefinitionFault? fault)
    {
        var values = new Dictionary<RunSetting, decimal>();
        foreach ((RunSetting row, string field) in new[]
        {
            (RunSetting.StartNight, "firstScheduledNight"), (RunSetting.DayLength, "daylightSeconds"),
            (RunSetting.NightLength, "nightSeconds"), (RunSetting.StageDays, "escalationIntervalDays"),
        })
        {
            bool minutes = row is RunSetting.DayLength or RunSetting.NightLength;
            if (!Refused(fault: fault, path: TimePath, field: field) && Open(read: read, path: TimePath, look: root =>
                    Number(parent: root, field: field, whole: !minutes)) is { } value)
            {
                values[row] = minutes ? value / SecondsPerMinute : value;
            }
        }

        foreach ((RunSetting row, string field) in new[]
        {
            (RunSetting.NightWaves, "regularPerPortal"), (RunSetting.RetaliationWaves, "retaliationPerPortal"),
        })
        {
            if (!Refused(fault: fault, path: StagesPath, field: field) && Open(read: read, path: StagesPath,
                    look: root => root.GetProperty(propertyName: "stages").EnumerateArray().All(predicate: stage =>
                            Number(parent: stage, field: field, whole: true) is not null) ? 100 : (decimal?)null)
                    is { } value)
            {
                values[row] = value;
            }
        }

        return values;
    }

    private static bool Refused(DefinitionFault? fault, string path, string field)
    {
        return StringComparer.Ordinal.Equals(x: fault?.File, y: Path.GetFileName(path: path))
                && fault?.Field.Split(separator: '.').Contains(value: field, comparer: StringComparer.Ordinal)
                        == true;
    }

    /// <summary>Reads a value of a file that may be broken. Null means that it cannot be read.</summary>
    private static decimal? Open(Func<string, int, byte[]?> read, string path, Func<JsonElement, decimal?> look)
    {
        byte[]? bytes = read(arg1: path, arg2: RunDocuments.MaximumDocumentBytes);
        if (bytes is not { Length: > 0 and <= RunDocuments.MaximumDocumentBytes })
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(utf8Json: bytes,
                    options: new JsonDocumentOptions { MaxDepth = 16 });
            return look(arg: document.RootElement);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return null;
        }
    }

    private static decimal? Number(JsonElement parent, string field, bool whole)
    {
        JsonElement value = parent.GetProperty(propertyName: field);
        return value.ValueKind is JsonValueKind.Number && value.TryGetDecimal(value: out decimal number)
                && number > 0 && (!whole || value.TryGetInt32(value: out _)) ? number : null;
    }

    private static HostSettings? Host(Func<string, int, byte[]?> read)
    {
        try
        {
            return SessionSettings.Parse(json: read(arg1: RunDocuments.SessionPath,
                    arg2: RunDocuments.MaximumDocumentBytes) ?? []).Host;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }
}

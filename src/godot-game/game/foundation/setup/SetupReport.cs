using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Setup;

/// <summary>The state of the run settings screen in the frame record.</summary>
internal sealed record SetupReport
{
    internal SetupReport(SetupModel model)
    {
        SetupSide side = model.Side;
        Values = model.Rows.ToDictionary(keySelector: row => row.Setting.ToString(),
                elementSelector: row => row.Text, comparer: StringComparer.Ordinal);
        Name = model.Form.Name;
        Focused = model.Focus.ToString();
        Starting = model.Starting;
        Locked = model.Locked;
        CanStart = model.CanStart;
        Errors = [.. model.Errors.Select(selector: row => new SetupErrorReport
        {
            Row = row.field?.ToString() ?? "",
            File = row.fault.File,
            Field = row.fault.Field,
            Value = row.fault.Value,
            Reason = FaultText.ReasonId(reason: row.fault.Reason),
        })];
        Side = side.Error ? side.Lines : [];
    }

    /// <summary>Gets the content of the six fields by the name of their setting.</summary>
    [JsonInclude]
    internal Dictionary<string, string> Values { get; init; }

    /// <summary>Gets the name of the run as typed.</summary>
    [JsonInclude]
    internal string Name { get; init; }
    [JsonInclude]
    internal string Focused { get; init; }

    /// <summary>Gets whether Start was pressed and the run did not open yet.</summary>
    [JsonInclude]
    internal bool Starting { get; init; }

    /// <summary>Gets whether the values belong to a save.</summary>
    [JsonInclude]
    internal bool Locked { get; init; }
    [JsonInclude]
    internal bool CanStart { get; init; }

    /// <summary>Gets every wrong value from top to bottom, first that of a file.</summary>
    [JsonInclude]
    internal ImmutableArray<SetupErrorReport> Errors { get; init; }

    /// <summary>Gets the lines of the error that the panel shows, or none.</summary>
    [JsonInclude]
    internal ImmutableArray<string> Side { get; init; }
}

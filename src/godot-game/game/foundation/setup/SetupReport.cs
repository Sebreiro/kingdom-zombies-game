using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Setup;

/// <summary>The state of the run settings screen in the frame record.</summary>
internal sealed record SetupReport
{
    internal SetupReport(SetupModel model)
    {
        Values = model.Rows.ToDictionary(keySelector: row => row.Setting.ToString(),
                elementSelector: row => row.Text, comparer: StringComparer.Ordinal);
        Name = model.Form.Name;
        Focused = model.Focus.ToString();
        Starting = model.Starting;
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
}

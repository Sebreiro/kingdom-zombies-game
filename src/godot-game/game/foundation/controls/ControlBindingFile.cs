using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Foundation.Controls;

/// <summary>
/// Keeps the buttons of a local profile in <c>controls.json</c> beside its volumes, as two codes or null for each
/// action. Reading never fails: a missing, oversized, corrupt or newer file gives the shipped buttons, and an action
/// with a missing or invalid entry gets its own defaults. The result is always valid, whatever the file says. A file
/// from the time when one button attacked with both hands keeps that button for the right hand.
/// </summary>
internal sealed class ControlBindingFile
{
    internal const string FileName = "controls.json";
    internal const int Schema = 1;

    /// <summary><paramref name="shared"/> is the folder of the file that all profiles shared before.</summary>
    internal ControlBindingFile(string directory, Action<string, string>? publish = null, string? shared = null)
    {
        _file = new LocalSettingsFile(directory: directory, name: FileName, schema: Schema, publish: publish,
                shared: shared);
    }

    /// <summary>
    /// Reads the own buttons. The defaults take the place of what is missing; without them the shipped ones do.
    /// </summary>
    internal ControlBindings Read(ControlBindings? defaults = null)
    {
        return _file.Read(section: "bindings", read: section => Bindings(section: section, defaults: defaults),
                fallback: defaults ?? ControlBindings.Defaults);
    }

    /// <summary>Replaces the file. Returns false when the computer refuses it; the file then stays as it was.</summary>
    internal bool Write(ControlBindings bindings)
    {
        return _file.Write(content: new
        {
            schema = Schema,
            bindings = Codes(bindings: bindings),
        });
    }

    /// <summary>Gets the two codes of every action by its name, as the file and the diagnostics show them.</summary>
    internal static IReadOnlyDictionary<string, int?[]> Codes(ControlBindings bindings)
    {
        return ControlBindings.Actions.ToDictionary(keySelector: action => action.ToString(), elementSelector: action =>
                new[] { bindings.Of(action: action).Primary, bindings.Of(action: action).Secondary },
                comparer: StringComparer.Ordinal);
    }

    /// <summary>The name that the action of the right hand had while it was the only attack.</summary>
    private const string FormerRightHand = "Attack";

    private readonly LocalSettingsFile _file;

    private static ControlBindings Bindings(JsonElement section, ControlBindings? defaults)
    {
        var stored = new Dictionary<ControlAction, ControlBinding>();
        foreach (ControlAction action in ControlBindings.Actions)
        {
            if ((section.TryGetProperty(propertyName: action.ToString(), value: out JsonElement entry)
                    || (action is ControlAction.RightHand
                            && section.TryGetProperty(propertyName: FormerRightHand, value: out entry)))
                    && entry.ValueKind is JsonValueKind.Array && entry.GetArrayLength() == 2
                    && Valid(action: action, code: entry[0]) && Valid(action: action, code: entry[1]))
            {
                stored[action] = new ControlBinding(primary: Code(code: entry[0]), secondary: Code(code: entry[1]));
            }
        }

        return ControlBindings.Repair(stored: stored, defaults: defaults);
    }

    private static bool Valid(ControlAction action, JsonElement code)
    {
        return code.ValueKind is JsonValueKind.Null || (code.ValueKind is JsonValueKind.Number
                && code.TryGetInt32(value: out int value) && ControlBindings.Allowed(action: action, code: value));
    }

    private static int? Code(JsonElement code)
    {
        return code.ValueKind is JsonValueKind.Null ? null : code.GetInt32();
    }
}

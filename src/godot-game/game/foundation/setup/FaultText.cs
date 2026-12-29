using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Turns a refused value into the words that a host reads. It is the only place that knows the text of a reason.
/// </summary>
internal static class FaultText
{
    /// <summary>The field of a fault about the name of the run.</summary>
    internal const string NameField = "Name";

    /// <summary>The title of an error in a file. The host corrects the file and stays on the screen.</summary>
    internal const string FileTitle = "config.error.title";

    /// <summary>Gets file, field and reason in one line.</summary>
    internal static string Line(DefinitionFault fault, FoundationCampCopy copy)
    {
        string reason = Reason(fault: fault, copy: copy);
        if (fault.File.Length == 0 || fault.Field.Length == 0)
        {
            string place = fault.File.Length > 0 ? fault.File : Label(field: fault.Field, copy: copy);
            return place + ": " + reason;
        }

        return copy.Format(id: "config.error.line", arguments:
        [
            CampCopyArgument.Label(name: "file", value: fault.File),
            CampCopyArgument.Label(name: "field", value: Label(field: fault.Field, copy: copy)),
            CampCopyArgument.Label(name: "reason", value: reason),
        ]);
    }

    /// <summary>
    /// Gets the parts for the side panel under the title with this key. A part that the fault does not have is left
    /// out: the file of the run name, and the field of a whole file.
    /// </summary>
    internal static SetupSide Side(DefinitionFault fault, FoundationCampCopy copy, string title)
    {
        var pairs = new List<(string label, string value)>();
        if (fault.File.Length > 0)
        {
            pairs.Add(item: (copy.Text(id: "config.error.file"), fault.File));
        }

        if (fault.Field.Length > 0)
        {
            pairs.Add(item: (copy.Text(id: "config.error.field"), Label(field: fault.Field, copy: copy)));
        }

        if (fault.File.Length > 0 && fault.Field.Length > 0)
        {
            pairs.Add(item: (copy.Text(id: "config.error.value"), fault.Value
                    ?? copy.Text(id: "config.error.no-value")));
        }

        pairs.Add(item: (copy.Text(id: "config.error.reason"), Reason(fault: fault, copy: copy)));
        return new SetupSide
        {
            Title = title,
            Error = true,
            Pairs = [.. pairs],
            Sentences = title is FileTitle ? [copy.Text(id: "config.error.files-note")] : [],
        };
    }

    /// <summary>Gets the key of the text of a reason: its name in small letters with hyphens.</summary>
    internal static string ReasonId(DefinitionReason reason)
    {
        return "config.reason" + string.Concat(values: reason.ToString().Select(selector: (letter, at) =>
                char.IsUpper(c: letter) ? (at == 0 ? "." : "-") + char.ToLowerInvariant(c: letter)
                        : letter.ToString()));
    }

    private static string Reason(DefinitionFault fault, FoundationCampCopy copy)
    {
        CampCopyArgument[] arguments = fault.Reason switch
        {
            DefinitionReason.WholeRange or DefinitionReason.Range => [Number(name: "minimum", value: fault.Minimum),
                Number(name: "maximum", value: fault.Maximum)],
            DefinitionReason.LargeFile => [Number(name: "maximum", value: fault.Maximum)],
            DefinitionReason.Step => [Number(name: "step", value: fault.Step)],
            DefinitionReason.Relation => [Text(name: "field", value: fault.Other)],
            DefinitionReason.Fixed => [Text(name: "expected", value: fault.Other)],
            DefinitionReason.Scaled => [Text(name: "value", value: fault.Other),
                Number(name: "maximum", value: fault.Maximum)],
            _ => [],
        };
        return copy.Format(id: ReasonId(reason: fault.Reason), arguments: arguments);
    }

    private static CampCopyArgument Number(string name, decimal? value)
    {
        return Text(name: name, value: value?.ToString(format: "0.####", provider: CultureInfo.InvariantCulture));
    }

    private static CampCopyArgument Text(string name, string? value)
    {
        return CampCopyArgument.Label(name: name, value: value ?? "?");
    }

    /// <summary>Gets the word of the screen for a field of the screen, and the path of any other one.</summary>
    private static string Label(string field, FoundationCampCopy copy)
    {
        RunSetting[] rows = [.. SetupForm.Rows.Where(predicate: row => StringComparer.Ordinal.Equals(
                x: row.ToString(), y: field))];
        return field is NameField ? copy.Text(id: "run-settings.name") : rows is [var setting]
                ? copy.Text(id: "run-settings." + SetupRow.Id(setting: setting)) : field;
    }
}

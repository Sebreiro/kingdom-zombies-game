using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Setup;

/// <summary>What the panel beside the values shows: help, an error, or what the player loads.</summary>
internal sealed record SetupSide
{
    /// <summary>Gets the key of the title.</summary>
    internal required string Title { get; init; }

    /// <summary>Gets the lines that have a word before them.</summary>
    internal ImmutableArray<(string label, string value)> Pairs { get; init; } = [];

    /// <summary>Gets the sentences below.</summary>
    internal ImmutableArray<string> Sentences { get; init; } = [];

    /// <summary>Gets whether something is wrong.</summary>
    internal bool Error { get; init; }

    /// <summary>
    /// Gets whether the sentences say what failed. With the four parts of a wrong value the title says it, and the
    /// sentence below them only helps.
    /// </summary>
    internal bool Tells => Error && Pairs.IsEmpty;

    /// <summary>Gets every line below the title as one text.</summary>
    internal ImmutableArray<string> Lines
    {
        get
        {
            var lines = new List<string>();
            foreach ((string label, string value) in Pairs)
            {
                lines.Add(item: label + ": " + value);
            }

            return [.. lines, .. Sentences];
        }
    }

    /// <summary>
    /// Explains one field. The lengths name their step, and the waves name the zombies that come with the present
    /// percentage.
    /// </summary>
    internal static SetupSide Help(SetupFocus field, SetupForm form, FoundationCampCopy copy)
    {
        const string Id = "run-settings.help.";
        var side = new SetupSide { Title = "run-settings.help.title", Sentences = [copy.Text(id: Id + "name")] };
        if (!Enum.TryParse(value: field.ToString(), result: out RunSetting row))
        {
            return side;
        }

        string help = copy.Text(id: Id + SetupRow.Id(setting: row));
        if (row is RunSetting.DayLength or RunSetting.NightLength && form.Files.Ranges is { } ranges)
        {
            return side with
            {
                Sentences = [help, copy.Format(id: Id + "steps", arguments: [CampCopyArgument.Number(name: "step",
                        value: decimal.ToDouble(d: ranges.Of(setting: row).Step))])],
            };
        }

        return row is RunSetting.NightWaves or RunSetting.RetaliationWaves && form.Files.Documents is { } documents
                && form.Value(row: row) is { } percent ? side with
                {
                    Sentences = [help, copy.Format(id: Id + "counts", arguments: [CampCopyArgument.Label(
                            name: "value", value: string.Join(separator: ", ", values: RunSettings.Counts(
                                    documents: documents, wave: row, percent: percent).AsEnumerable().Select(
                                            selector: count => count.ToString(
                                                    provider: CultureInfo.InvariantCulture))))])],
                } : side with { Sentences = [help] };
    }
}

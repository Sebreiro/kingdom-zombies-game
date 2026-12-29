using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Holds what the host typed for a new run beside the values of the files. A row that nobody touched follows its file
/// with all its digits, also those that the screen does not show.
/// </summary>
internal sealed class SetupForm
{
    internal SetupForm(string name, RunDocuments documents)
    {
        Name = name;
        Documents = documents;
    }

    /// <summary>Gets the rows in the order of the screen.</summary>
    internal static ImmutableArray<RunSetting> Rows { get; } = [.. Enum.GetValues<RunSetting>()];

    /// <summary>Gets the name of the run as typed.</summary>
    internal string Name { get; private set; }

    /// <summary>Gets the files that the values come from.</summary>
    internal RunDocuments Documents { get; private set; }

    /// <summary>Gets the values of the run, or null while a field has no number.</summary>
    internal RunSettings? Settings
    {
        get
        {
            var own = RunSettings.From(documents: Documents);
            foreach (string text in _typed.Values)
            {
                if (Number(text: text) is null)
                {
                    return null;
                }
            }

            return new RunSettings
            {
                StartNight = Value(row: RunSetting.StartNight, own: own.StartNight),
                DaySeconds = Value(row: RunSetting.DayLength, own: own.DaySeconds, factor: SecondsPerMinute),
                NightSeconds = Value(row: RunSetting.NightLength, own: own.NightSeconds, factor: SecondsPerMinute),
                StageDays = Value(row: RunSetting.StageDays, own: own.StageDays),
                NightWavePercent = Value(row: RunSetting.NightWaves, own: own.NightWavePercent),
                RetaliationPercent = Value(row: RunSetting.RetaliationWaves, own: own.RetaliationPercent),
            };
        }
    }

    /// <summary>Gets the content of a field.</summary>
    internal string Text(RunSetting row)
    {
        return _typed.GetValueOrDefault(key: row) ?? Shown(row: row);
    }

    internal void Rename(string text)
    {
        Name = text;
    }

    /// <summary>Takes the content of a field.</summary>
    internal void Type(RunSetting row, string text)
    {
        if (StringComparer.Ordinal.Equals(x: text, y: Shown(row: row)))
        {
            _typed.Remove(key: row);
        }
        else
        {
            _typed[row] = text;
        }
    }

    private const int SecondsPerMinute = 60;
    private readonly Dictionary<RunSetting, string> _typed = [];

    private static decimal? Number(string text)
    {
        return decimal.TryParse(s: text.Replace(oldChar: ',', newChar: '.'), style: NumberStyles.AllowDecimalPoint,
                provider: CultureInfo.InvariantCulture, result: out decimal number) ? number : null;
    }

    private decimal Value(RunSetting row, decimal own, int factor = 1)
    {
        return _typed.TryGetValue(key: row, value: out string? text) && Number(text: text) is { } number
                ? number * factor : own;
    }

    /// <summary>Gets the value of the file as its field shows it: minutes have at most two decimals.</summary>
    private string Shown(RunSetting row)
    {
        var own = RunSettings.From(documents: Documents);
        decimal value = row switch
        {
            RunSetting.StartNight => own.StartNight,
            RunSetting.DayLength => own.DaySeconds / SecondsPerMinute,
            RunSetting.NightLength => own.NightSeconds / SecondsPerMinute,
            RunSetting.StageDays => own.StageDays,
            RunSetting.NightWaves => own.NightWavePercent,
            _ => own.RetaliationPercent,
        };
        return value.ToString(format: "0.##", provider: CultureInfo.InvariantCulture);
    }
}

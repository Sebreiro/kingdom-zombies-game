using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Holds what the host typed for a new run beside the values of the files. A row that nobody touched follows its file
/// with all its digits, also those that the screen does not show. A typed value is never corrected by itself.
/// </summary>
internal sealed class SetupForm
{
    /// <summary>The most characters of a name, counted as a player sees them.</summary>
    internal const int LongestName = 40;

    /// <summary>The most units of a name. One character can consist of many.</summary>
    internal const int LongestWire = 256;

    internal SetupForm(string name, SetupFiles files)
    {
        Name = name;
        Files = files;
        _faults = Judge();
    }

    /// <summary>Gets the rows in the order of the screen.</summary>
    internal static ImmutableArray<RunSetting> Rows { get; } = [.. Enum.GetValues<RunSetting>()];

    /// <summary>Gets the name of the run as typed.</summary>
    internal string Name { get; private set; }

    /// <summary>Gets the files that the values come from.</summary>
    internal SetupFiles Files { get; private set; }

    /// <summary>Gets whether something was typed that Reset takes back.</summary>
    internal bool Touched => _typed.Count > 0;

    /// <summary>Gets every wrong value from top to bottom, first the name.</summary>
    internal ImmutableArray<(SetupFocus field, DefinitionFault fault)> Faults => _faults;

    /// <summary>Gets the values of the run, or null while a value or a file is wrong.</summary>
    internal RunSettings? Settings => _faults.IsEmpty && Files.Documents is { } documents
            ? Compose(documents: documents, left: []) : null;

    /// <summary>
    /// Gets the name that a new run has at first. The name of a profile is shortened when the whole would be too long,
    /// and never inside a character. A catalog whose own words are too long gives a name that ends early.
    /// </summary>
    internal static string DefaultName(FoundationCampCopy copy, string profile)
    {
        const string Id = "run-settings.name.default";
        string rest = copy.Format(id: Id, arguments: [CampCopyArgument.Label(name: "name", value: "")]);
        string name = Cut(text: profile.Trim(), most: LongestName - Length(text: rest),
                wire: LongestWire - rest.Length);
        return Cut(text: copy.Format(id: Id, arguments: [CampCopyArgument.Label(name: "name", value: name)]),
                most: LongestName, wire: LongestWire).TrimEnd();
    }

    /// <summary>Counts the characters of a text as a player sees them.</summary>
    internal static int Length(string text)
    {
        return new StringInfo(value: text).LengthInTextElements;
    }

    /// <summary>Gets whether a row can be changed: its file and its range are readable.</summary>
    internal bool Enabled(RunSetting row)
    {
        return Files.Ranges is not null && Files.Own(row: row) is not null;
    }

    /// <summary>Gets the content of a field. It is empty while the value of the file cannot be read.</summary>
    internal string Text(RunSetting row)
    {
        return Files.Own(row: row) is { } own ? _typed.GetValueOrDefault(key: row) ?? Shown(value: own) : "";
    }

    /// <summary>Gets the value of the file for a row that was changed, or null for any other row.</summary>
    internal string? Changed(RunSetting row)
    {
        return _typed.ContainsKey(key: row) && Files.Own(row: row) is { } own ? Shown(value: own) : null;
    }

    /// <summary>Gets the value of a row in the unit of the screen, or null while it is no number.</summary>
    internal decimal? Value(RunSetting row)
    {
        return Files.Own(row: row) is not { } own ? null
                : _typed.TryGetValue(key: row, value: out string? text) ? Number(text: text) : own;
    }

    /// <summary>Gets the value as a field shows it: minutes have at most two decimals.</summary>
    internal static string Shown(decimal value)
    {
        return value.ToString(format: "0.##", provider: CultureInfo.InvariantCulture);
    }

    internal void Rename(string text)
    {
        Name = text;
        _faults = Judge();
    }

    /// <summary>
    /// Takes the content of a field. Only digits get in, and in the lengths one separator. A text that equals the value
    /// of the file counts as not touched.
    /// </summary>
    internal void Type(RunSetting row, string text)
    {
        if (!Enabled(row: row))
        {
            return;
        }

        bool minutes = row is RunSetting.DayLength or RunSetting.NightLength;
        int point = text.AsSpan().IndexOfAny(value0: '.', value1: ',');
        string clean = string.Concat(values: text.Where(predicate: (letter, at) => char.IsAsciiDigit(c: letter)
                || (minutes && at == point)).Take(count: LongestNumber));
        _typed.Remove(key: row);
        if (!StringComparer.Ordinal.Equals(x: clean, y: Text(row: row)))
        {
            _typed[row] = clean;
        }

        _faults = Judge();
    }

    /// <summary>
    /// Gets the next value on the grid of the steps and inside the range, or null at the end of the range. A field
    /// without a number goes on from the value of the file.
    /// </summary>
    internal decimal? Next(RunSetting row, bool up)
    {
        if (!Enabled(row: row) || Files.Ranges?.Of(setting: row) is not { } range
                || (Value(row: row) ?? Files.Own(row: row)) is not { } value
                || (up ? value >= range.Maximum : value <= range.Minimum))
        {
            return null;
        }

        decimal next = (up ? decimal.Floor(d: value / range.Step) + 1 : decimal.Ceiling(d: value / range.Step) - 1)
                * range.Step;
        return Math.Clamp(value: next, min: range.Minimum, max: range.Maximum);
    }

    /// <summary>Sets the six values back to the files. The name stays.</summary>
    internal void Reset()
    {
        _typed.Clear();
        _faults = Judge();
    }

    /// <summary>Takes a new read of the files. What the host changed stays.</summary>
    internal void Take(SetupFiles files)
    {
        Files = files;
        _faults = Judge();
    }

    private const int LongestNumber = 8;
    private const int SecondsPerMinute = 60;
    private readonly Dictionary<RunSetting, string> _typed = [];

    /// <summary>What is wrong with the present values. Judging reads all files again, so it is done once.</summary>
    private ImmutableArray<(SetupFocus field, DefinitionFault fault)> _faults;

    /// <summary>Gets the beginning of a text with at most so many characters and so many UTF-16 units.</summary>
    private static string Cut(string text, int most, int wire)
    {
        int[] cuts = [0, .. StringInfo.ParseCombiningCharacters(str: text).Skip(count: 1), text.Length];
        return text[..cuts.Take(count: Math.Max(val1: most, val2: 0) + 1).Last(predicate: cut =>
                cut <= Math.Max(val1: wire, val2: 0))];
    }

    private static decimal? Number(string text)
    {
        return decimal.TryParse(s: text.Replace(oldChar: ',', newChar: '.'), style: NumberStyles.AllowDecimalPoint,
                provider: CultureInfo.InvariantCulture, result: out decimal number) ? number : null;
    }

    /// <summary>
    /// Makes the values of the run. A row in <paramref name="left"/> counts with the value of its file, so the others
    /// can still be judged.
    /// </summary>
    private RunSettings Compose(RunDocuments documents, IReadOnlyCollection<RunSetting> left)
    {
        var own = RunSettings.From(documents: documents);
        decimal Of(RunSetting row, decimal file, int factor = 1)
        {
            return _typed.ContainsKey(key: row) && !left.Contains(value: row) && Value(row: row) is { } number
                    ? number * factor : file;
        }

        return new RunSettings
        {
            StartNight = Of(row: RunSetting.StartNight, file: own.StartNight),
            DaySeconds = Of(row: RunSetting.DayLength, file: own.DaySeconds, factor: SecondsPerMinute),
            NightSeconds = Of(row: RunSetting.NightLength, file: own.NightSeconds, factor: SecondsPerMinute),
            StageDays = Of(row: RunSetting.StageDays, file: own.StageDays),
            NightWavePercent = Of(row: RunSetting.NightWaves, file: own.NightWavePercent),
            RetaliationPercent = Of(row: RunSetting.RetaliationWaves, file: own.RetaliationPercent),
        };
    }

    /// <summary>
    /// Finds every wrong value. A row without a number is found here. Ranges, steps and what does not fit together are
    /// judged by the core, which names one row at a time.
    /// </summary>
    private ImmutableArray<(SetupFocus field, DefinitionFault fault)> Judge()
    {
        var found = new SortedDictionary<RunSetting, DefinitionFault>();
        foreach (RunSetting row in Rows.Where(predicate: row => Files.Own(row: row) is not null
                && Value(row: row) is null))
        {
            found[row] = SetupModel.NoNumber(row: row, text: Text(row: row));
        }

        while (Files.Documents is { } documents && Compose(documents: documents, left: found.Keys).Check(
                documents: documents) is { } wrong && found.TryAdd(key: wrong.setting, value: wrong.fault))
        {
        }

        IEnumerable<(SetupFocus, DefinitionFault)> rows = found.Select(selector: pair => (SetupModel.Field(
                row: pair.Key), pair.Value));
        return SetupModel.WrongName(name: Name) is { } name ? [(SetupFocus.Name, name), .. rows] : [.. rows];
    }
}

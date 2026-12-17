using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Reader = KingdomZombies.Foundation.Camp.CampCopyReader;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Renders one catalog row from its typed arguments: the placeholder values (integers, hundredths, text, countdowns),
/// the plural form and the single-pass substitution. It keeps no state; a wrong argument fails with its CAMP_COPY code
/// through <see cref="CampCopyReader"/>. <see cref="FoundationCampCopy"/> formats a row through it.
/// </summary>
internal static class CampCopyFormat
{
    internal static string Substitute(string template, Dictionary<string, string> values)
    {
        var output = new StringBuilder(capacity: template.Length);
        int index = 0;
        while (Reader.NextToken(text: template, start: index) is (int at, int length))
        {
            string value = values[template.Substring(startIndex: at + 1, length: length - 2)];
            _ = output.Append(value: template, startIndex: index, count: at - index).Append(value: value);
            index = at + length;
            if (value.EndsWith(value: '.') && index < template.Length && template[index] == '.')
            {
                index++;
            }
        }

        return output.Append(value: template, startIndex: index, count: template.Length - index).ToString();
    }

    internal static Dictionary<string, string> Render(string id, CampCopyRow row,
            ReadOnlySpan<CampCopyArgument> arguments)
    {
        var values = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        foreach (CampCopyArgument argument in arguments)
        {
            if (argument.Name is null || !row.Placeholders.TryGetValue(key: argument.Name, value: out string? type)
                    || values.ContainsKey(key: argument.Name))
            {
                throw Reader.Fail(code: "CAMP_COPY_ARGUMENT", detail: id + " " + argument.Name);
            }

            values.Add(key: argument.Name, value: Value(id: id, type: type, argument: argument));
        }

        foreach (string name in row.Placeholders.Keys)
        {
            if (!values.ContainsKey(key: name))
            {
                throw Reader.Fail(code: "CAMP_COPY_ARGUMENT", detail: id + " " + name);
            }
        }

        return values;
    }

    internal static int PluralIndex(string id, CampCopyRow row, ReadOnlySpan<CampCopyArgument> arguments)
    {
        if (row.Placeholders.TryGetValue(key: "count", value: out string? type)
                && StringComparer.Ordinal.Equals(x: type, y: "integer"))
        {
            foreach (CampCopyArgument argument in arguments)
            {
                if (StringComparer.Ordinal.Equals(x: argument.Name, y: "count"))
                {
                    return argument.Whole switch
                    {
                        0 => 0,
                        1 => 1,
                        _ => 2,
                    };
                }
            }
        }

        throw Reader.Fail(code: "CAMP_COPY_ARGUMENT", detail: id + " count");
    }

    private static readonly FrozenSet<string> _types = FrozenSet.Create(equalityComparer: StringComparer.Ordinal,
            source: ["integer", "nonnegative-number", "text", "countdown"]);

    private static string Value(string id, string type, CampCopyArgument argument)
    {
        string detail = id + " " + argument.Name;
        if (!_types.Contains(item: type))
        {
            throw Reader.Fail(code: "CAMP_COPY_TYPE", detail: detail);
        }

        if (!StringComparer.Ordinal.Equals(x: argument.Kind, y: type))
        {
            throw Reader.Fail(code: "CAMP_COPY_ARGUMENT", detail: detail);
        }

        return type switch
        {
            "integer" when argument.Whole >= 0 => argument.Whole.ToString(provider: CultureInfo.InvariantCulture),
            "nonnegative-number" => Hundredths(detail: detail, value: argument.Real),
            "text" when argument.Content is not null => argument.Content,
            "countdown" when argument.Whole >= 0 => Countdown(milliseconds: argument.Whole),
            _ => throw Reader.Fail(code: "CAMP_COPY_ARGUMENT", detail: detail),
        };
    }

    private static string Hundredths(string detail, double value)
    {
        if (!double.IsFinite(d: value) || value < 0)
        {
            throw Reader.Fail(code: "CAMP_COPY_ARGUMENT", detail: detail);
        }

        try
        {
            decimal shown = decimal.Truncate(d: (decimal)value * 100) / 100;
            return shown.ToString(format: "0.##", provider: CultureInfo.InvariantCulture);
        }
        catch (OverflowException error)
        {
            throw new InvalidDataException(message: "CAMP_COPY_ARGUMENT " + detail, innerException: error);
        }
    }

    private static string Countdown(long milliseconds)
    {
        long seconds = (milliseconds / 1000) + (milliseconds % 1000 == 0 ? 0 : 1);
        return (seconds / 60).ToString(provider: CultureInfo.InvariantCulture) + ":"
                + (seconds % 60).ToString(format: "00", provider: CultureInfo.InvariantCulture);
    }
}

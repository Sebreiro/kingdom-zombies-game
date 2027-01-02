using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Foundation.Fight;

/// <summary>Reads the members of one part of the block <c>blood</c> and names their full place in a refusal.</summary>
internal sealed class FightFields
{
    /// <summary><paramref name="place"/> is the path of the part inside the file, with dots.</summary>
    internal FightFields(ClientFields fields, JsonElement row, string place)
    {
        _fields = fields;
        _row = row;
        _place = place;
    }

    internal FightFields Part(string name)
    {
        return new FightFields(fields: _fields, row: _fields.Member(parent: _row, name: name, field: At(name: name),
                kind: JsonValueKind.Object), place: At(name: name));
    }

    internal double Number(string name, double lowest, double highest)
    {
        return _fields.Number(parent: _row, name: name, field: At(name: name), minimum: lowest, maximum: highest);
    }

    internal int Whole(string name, int lowest, int highest)
    {
        return _fields.Whole(parent: _row, name: name, field: At(name: name), minimum: lowest, maximum: highest);
    }

    internal double Share(string name)
    {
        return Number(name: name, lowest: 0, highest: 1);
    }

    /// <summary>Reads seconds and gives milliseconds.</summary>
    internal double Time(string name)
    {
        return Number(name: name, lowest: 0.001, highest: LongestSeconds) * 1000;
    }

    /// <summary>Reads red, green and blue, each from 0 to 1.</summary>
    internal FightColour Colour(string name)
    {
        JsonElement row = _fields.Member(parent: _row, name: name, field: At(name: name), kind: JsonValueKind.Array);
        double[] parts = [.. row.EnumerateArray().Select(selector: (part, at) => part.ValueKind is JsonValueKind.Number
                && part.GetDouble() is >= 0 and <= 1 and var value ? value : throw Refuse(name: FormattableString
                        .Invariant(formattable: $"{name}.{at}"), reason: "must be a number from 0 to 1"))];
        return parts is [var red, var green, var blue] ? new FightColour { Red = red, Green = green, Blue = blue }
                : throw Refuse(name: name, reason: "must have three numbers");
    }

    internal InvalidDataException Refuse(string name, string reason)
    {
        return _fields.Refuse(field: At(name: name), reason: reason);
    }

    private const double LongestSeconds = 600;
    private readonly ClientFields _fields;
    private readonly JsonElement _row;
    private readonly string _place;

    private string At(string name)
    {
        return _place + "." + name;
    }
}

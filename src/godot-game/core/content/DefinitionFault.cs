using System;
using System.Globalization;
using System.IO;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Says which value of a configuration file or of the run settings is refused: the file, the field, the value and the
/// reason. It is a plain value. An <see cref="InvalidDataException"/> of a reader carries it, and <see cref="Of"/>
/// finds it there. It holds the name of a file and never a folder.
/// </summary>
public sealed record DefinitionFault
{
    /// <summary>Makes a fault without numbers.</summary>
    public DefinitionFault(string file, string field, string? value, DefinitionReason reason)
    {
        File = file;
        Field = field;
        Value = value;
        Reason = reason;
    }

    /// <summary>Gets the name of the file without a folder. It is empty for a value that stands in no file.</summary>
    public string File { get; internal init; }

    /// <summary>
    /// Gets the path of the field in the file with dots. A row of a list has its index. It is empty for a whole file.
    /// </summary>
    public string Field
    {
        get;
        internal init => field = OneLine(text: value, most: LongestField);
    }

    /// <summary>
    /// Gets the refused value as one line of at most 64 characters, or null when the value is missing.
    /// </summary>
    public string? Value
    {
        get;
        internal init => field = value is null ? null : OneLine(text: value, most: LongestValue);
    }

    /// <summary>Gets the reason.</summary>
    public DefinitionReason Reason { get; internal init; }

    /// <summary>Gets the smallest value that is allowed, when the reason has one.</summary>
    public decimal? Minimum { get; internal init; }

    /// <summary>Gets the largest value that is allowed, when the reason has one.</summary>
    public decimal? Maximum { get; internal init; }

    /// <summary>Gets the step of the allowed values, when the reason has one.</summary>
    public decimal? Step { get; internal init; }

    /// <summary>
    /// Gets the other field of <see cref="DefinitionReason.Relation"/>, the expected value of
    /// <see cref="DefinitionReason.Fixed"/> or the number of <see cref="DefinitionReason.Scaled"/>.
    /// </summary>
    public string? Other { get; internal init; }

    /// <summary>Gets the first fault in an error or in the errors inside it, or null when none has one.</summary>
    public static DefinitionFault? Of(Exception? error)
    {
        for (Exception? next = error; next is not null; next = next.InnerException)
        {
            if (next is DefinitionCause { Fault: { } fault })
            {
                return fault;
            }
        }

        return null;
    }

    /// <summary>Makes an error for a fault that no reader of a file found. The error carries this fault.</summary>
    public InvalidDataException ToException()
    {
        return DefinitionCause.Carry(message: string.Create(provider: CultureInfo.InvariantCulture,
                handler: $"RUN_SETTING_INVALID {Field}: {Reason}"), fault: this, first: null);
    }

    private const int LongestField = 128;
    private const int LongestValue = 64;

    /// <summary>Cuts a text and takes its line breaks away, so it can never look like another line.</summary>
    private static string OneLine(string text, int most)
    {
        int length = Math.Min(val1: text.Length, val2: most);
        if (length < text.Length && char.IsHighSurrogate(c: text[length - 1]))
        {
            length--;
        }

        return string.Create(length: length, state: text, action: static (line, source) =>
        {
            for (int index = 0; index < line.Length; index++)
            {
                char letter = source[index];
                line[index] = char.IsControl(c: letter) || letter is '\u2028' or '\u2029' ? ' ' : letter;
            }
        });
    }
}

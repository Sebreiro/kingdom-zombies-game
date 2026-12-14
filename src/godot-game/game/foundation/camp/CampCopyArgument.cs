using System.Runtime.InteropServices;

namespace KingdomZombies.Foundation.Camp;

/// <summary>One typed format argument; each factory serves exactly one declared placeholder type.</summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct CampCopyArgument
{
    internal string Name { get; }
    internal string Kind { get; }
    internal long Whole { get; }
    internal double Real { get; }
    internal string? Content { get; }

    internal static CampCopyArgument Integer(string name, long value)
    {
        return new CampCopyArgument(name: name, kind: "integer", whole: value, real: 0, content: null);
    }

    internal static CampCopyArgument Number(string name, double value)
    {
        return new CampCopyArgument(name: name, kind: "nonnegative-number", whole: 0, real: value, content: null);
    }

    internal static CampCopyArgument Label(string name, string value)
    {
        return new CampCopyArgument(name: name, kind: "text", whole: 0, real: 0, content: value);
    }

    internal static CampCopyArgument Countdown(string name, long milliseconds)
    {
        return new CampCopyArgument(name: name, kind: "countdown", whole: milliseconds, real: 0, content: null);
    }

    private CampCopyArgument(string name, string kind, long whole, double real, string? content)
    {
        Name = name;
        Kind = kind;
        Whole = whole;
        Real = real;
        Content = content;
    }
}

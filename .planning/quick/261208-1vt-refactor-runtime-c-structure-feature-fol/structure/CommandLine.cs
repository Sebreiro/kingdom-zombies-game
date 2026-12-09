using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;

namespace QuickStructure;

/// <summary>Parsed `--name value` options and `--flag` switches of one run.</summary>
internal sealed class CommandLine
{
    private static readonly ImmutableHashSet<string> Flags = ["--list", "--no-fail", "--dry-run"];
    private static readonly ImmutableHashSet<string> Repeatable = ["--scope"];

    private readonly Dictionary<string, List<string>> _values = new(StringComparer.Ordinal);
    private readonly HashSet<string> _flags = new(StringComparer.Ordinal);

    private CommandLine(string mode)
    {
        Mode = mode;
    }

    /// <summary>Gets the mode word.</summary>
    public string Mode { get; }

    /// <summary>Parses the arguments after the mode; unknown or repeated options fail with STRUCTURE_USAGE.</summary>
    public static CommandLine Parse(IReadOnlyList<string> args, IReadOnlyCollection<string> allowed)
    {
        if (args.Count == 0)
        {
            throw new StructureException("STRUCTURE_USAGE missing mode");
        }

        CommandLine line = new(mode: args[0]);
        for (int index = 1; index < args.Count; index++)
        {
            string name = args[index];
            if (!allowed.Contains(name))
            {
                throw new StructureException("STRUCTURE_USAGE unknown option " + name + " for " + line.Mode);
            }

            if (Flags.Contains(name))
            {
                line._flags.Add(name);
                continue;
            }

            if (index + 1 >= args.Count)
            {
                throw new StructureException("STRUCTURE_USAGE " + name + " needs a value");
            }

            if (!line._values.TryGetValue(name, out List<string>? values))
            {
                values = [];
                line._values[name] = values;
            }
            else if (!Repeatable.Contains(name))
            {
                throw new StructureException("STRUCTURE_USAGE " + name + " given twice");
            }

            values.Add(args[++index]);
        }

        return line;
    }

    /// <summary>Is true when the switch was given.</summary>
    public bool Has(string flag)
    {
        return _flags.Contains(flag);
    }

    /// <summary>Gets the single value of an option, or null.</summary>
    public string? Value(string name)
    {
        return _values.TryGetValue(name, out List<string>? values) ? values[0] : null;
    }

    /// <summary>Gets the single value of a required option.</summary>
    public string Required(string name)
    {
        return Value(name: name) ?? throw new StructureException("STRUCTURE_USAGE " + Mode + " needs " + name);
    }

    /// <summary>Gets every value of a repeatable option.</summary>
    public ImmutableArray<string> Values(string name)
    {
        return _values.TryGetValue(name, out List<string>? values) ? [.. values] : [];
    }

    /// <summary>
    /// Normalizes a path argument to a checkout-relative path with `/` separators and no trailing slash. `dotnet.cjs`
    /// turns existing relative paths into absolute ones, so absolute paths under the root are made relative again.
    /// </summary>
    public static string Relative(string root, string path)
    {
        string normalized = (Path.IsPathRooted(path) ? Path.GetRelativePath(root, path) : path).Replace('\\', '/');
        while (normalized.StartsWith("./", StringComparison.Ordinal))
        {
            normalized = normalized[2..];
        }

        return normalized.TrimEnd('/');
    }

    /// <summary>Lists the given values, for usage errors.</summary>
    public override string ToString()
    {
        return Mode + " " + string.Join(" ", _values.Select(pair => pair.Key + "=" + string.Join(",", pair.Value)));
    }
}

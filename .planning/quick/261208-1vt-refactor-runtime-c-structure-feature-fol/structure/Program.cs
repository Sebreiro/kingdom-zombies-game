using System;
using System.Collections.Generic;

namespace QuickStructure;

/// <summary>Entry point of the structure tool; `structure.cjs` builds it and passes the project model.</summary>
internal static class Program
{
    private static readonly string[] CommonOptions = ["--root", "--projects", "--godot-sharp"];

    /// <summary>Runs one mode. Exit codes: 0 clean or applied, 1 findings or refusal, 2 usage or infrastructure.</summary>
    public static int Main(string[] args)
    {
        Console.Out.NewLine = "\n";
        Console.Error.NewLine = "\n";
        try
        {
            return Run(args: args);
        }
        catch (StructureException exception)
        {
            Console.Error.Write(exception.Message + "\n");
            return 2;
        }
    }

    private static int Run(string[] args)
    {
        string mode = args.Length == 0 ? "" : args[0];
        switch (mode)
        {
            case "self-check":
                CommandLine.Parse(args: args, allowed: ["--root"]);
                return SelfCheck.Run();
            case "measure":
                return MeasureCommand.Run(line: CommandLine.Parse(args: args,
                        allowed: [.. CommonOptions, "--scope", "--list", "--json", "--no-fail"]));
            case "promote":
                return PromoteCommand.Run(line: CommandLine.Parse(args: args,
                        allowed: [.. CommonOptions, "--type", "--name", "--folder", "--dry-run", "--json"]));
            default:
                throw new StructureException("STRUCTURE_USAGE mode must be self-check, measure or promote");
        }
    }

    /// <summary>Writes report lines with LF endings.</summary>
    public static void Print(IEnumerable<string> lines)
    {
        foreach (string line in lines)
        {
            Console.Out.Write(line + "\n");
        }
    }
}

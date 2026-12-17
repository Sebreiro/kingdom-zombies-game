using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace QuickStructure;

/// <summary>The `measure` mode: report lines, optional JSON, exit code.</summary>
internal static class MeasureCommand
{
    /// <summary>Runs `measure` on the evaluated checkout.</summary>
    public static int Run(CommandLine line)
    {
        string root = line.Required(name: "--root");
        RuntimeWorkspace workspace = RuntimeWorkspace.Load(root: root, projectsFile: line.Required(name: "--projects"),
                godotSharp: line.Required(name: "--godot-sharp"));
        List<string> scopes = [.. line.Values(name: "--scope").Select(scope => CommandLine.Relative(root: root, path: scope))];
        foreach (string scope in scopes.Where(scope => !File.Exists(Path.Combine(root, scope))
                && !Directory.Exists(Path.Combine(root, scope))))
        {
            throw new StructureException("STRUCTURE_SCOPE_MISSING " + scope);
        }

        MeasureReport report = Measure.Run(workspace: workspace, scopes: scopes);
        foreach (string text in Lines(report: report, list: line.Has(flag: "--list")))
        {
            Console.Out.Write(text + "\n");
        }

        string? json = line.Value(name: "--json");
        if (json is not null)
        {
            string file = Path.IsPathRooted(json) ? json : Path.Combine(root, json);
            Directory.CreateDirectory(Path.GetDirectoryName(file) ?? root);
            File.WriteAllText(file, Json(report: report), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }

        return report.Violations.IsEmpty || line.Has(flag: "--no-fail") ? 0 : 1;
    }

    /// <summary>The stdout lines of a report.</summary>
    public static IEnumerable<string> Lines(MeasureReport report, bool list)
    {
        string scope = report.Scope.IsEmpty ? "all" : string.Join(",", report.Scope);
        yield return "MEASURE scope " + scope + " files " + report.Files.Length + " types " + report.Types.Length;
        foreach (MeasureViolation violation in report.Violations)
        {
            yield return "VIOLATION " + violation.Rule + " " + (violation.Type ?? violation.Path) + " " + violation.Value
                    + " > " + violation.Limit + " " + string.Join(",", violation.Paths);
        }

        if (list)
        {
            foreach (MeasuredType type in report.Types)
            {
                yield return "TYPE " + type.Type + " " + type.Kind.Replace(' ', '-') + " "
                        + type.Accessibility.Replace(' ', '-') + " lines " + type.Lines + " methods " + type.Methods
                        + " fields " + type.Fields + " parts " + type.Parts.Length + " " + string.Join(",", type.Parts);
            }
        }

        yield return report.Violations.IsEmpty ? "MEASURE CLEAN" : "MEASURE FAIL " + report.Violations.Length;
    }

    /// <summary>The JSON document of a report.</summary>
    public static string Json(MeasureReport report)
    {
        Dictionary<string, object?> document = new()
        {
            ["scope"] = report.Scope.IsEmpty ? "all" : report.Scope.ToArray(),
            ["files"] = report.Files.Select(file => new Dictionary<string, object> { ["path"] = file.Path,
                ["lines"] = file.Lines }).ToArray(),
            ["types"] = report.Types.Select(type => new Dictionary<string, object>
            {
                ["type"] = type.Type,
                ["kind"] = type.Kind,
                ["accessibility"] = type.Accessibility,
                ["partial"] = type.Partial,
                ["nested"] = type.Nested,
                ["lines"] = type.Lines,
                ["methods"] = type.Methods,
                ["fields"] = type.Fields,
                ["parts"] = type.Parts.ToArray(),
            }).ToArray(),
            ["violations"] = report.Violations.Select(violation => new Dictionary<string, object?>
            {
                ["rule"] = violation.Rule,
                ["type"] = violation.Type,
                ["path"] = violation.Path,
                ["paths"] = violation.Paths.ToArray(),
                ["value"] = violation.Value,
                ["limit"] = violation.Limit,
            }).ToArray(),
            ["totals"] = report.Totals.ToDictionary(total => total.Rule, total => total.Count),
        };
        return JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true }) + "\n";
    }
}

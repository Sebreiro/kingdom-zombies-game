using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis.CSharp;

namespace QuickStructure;

/// <summary>In-memory fixture projects of the self-check.</summary>
internal static class Fixtures
{
    /// <summary>The Godot stub: GodotObject and Node only.</summary>
    public const string GodotStub =
            "namespace Godot\n{\n    public class GodotObject\n    {\n    }\n\n    public class Node : GodotObject\n"
            + "    {\n    }\n\n    [System.AttributeUsage(System.AttributeTargets.All)]\n"
            + "    public sealed class SignalAttribute : System.Attribute\n    {\n    }\n}\n";

    /// <summary>The fixture project's folder.</summary>
    public const string Folder = "src/fx";

    /// <summary>Builds a workspace with one runtime project `Fx` (folder src/fx, root namespace Fx).</summary>
    public static RuntimeWorkspace Workspace(bool godot, params (string Path, string Text)[] files)
    {
        Dictionary<string, string> texts = new(StringComparer.Ordinal);
        foreach ((string path, string text) in files)
        {
            texts[path] = text;
        }

        List<ProjectModel> projects = [Project(name: "Fx", folder: Folder, rootNamespace: "Fx",
                documents: files.Select(file => file.Path), runtime: true,
                references: godot ? ["GodotStub"] : [])];
        if (godot)
        {
            texts["src/godot/Stub.cs"] = GodotStub;
            projects.Add(Project(name: "GodotStub", folder: "src/godot", rootNamespace: "Godot",
                    documents: ["src/godot/Stub.cs"], runtime: false, references: []));
        }

        return RuntimeWorkspace.Create(projects: projects, texts: texts);
    }

    /// <summary>Builds a project model.</summary>
    public static ProjectModel Project(string name, string folder, string rootNamespace, IEnumerable<string> documents,
            bool runtime, IEnumerable<string> references)
    {
        return new ProjectModel
        {
            Name = name,
            Folder = folder,
            RootNamespace = rootNamespace,
            Runtime = runtime,
            Defines = [],
            LanguageVersion = LanguageVersion.CSharp14,
            InternalsVisibleTo = [],
            Documents = [.. documents],
            ProjectReferences = [.. references],
            References = [],
        };
    }

    /// <summary>Lines of `// filler` comments at an indentation, each ending with a newline.</summary>
    public static string Filler(int count, int indent)
    {
        StringBuilder text = new();
        for (int index = 0; index < count; index++)
        {
            text.Append(' ', indent).Append("// filler\n");
        }

        return text.ToString();
    }

    /// <summary>Joins lines with LF and a final newline.</summary>
    public static string Text(params string[] lines)
    {
        return string.Join("\n", lines) + "\n";
    }

    /// <summary>Describes violations as `RULE name value` rows, sorted.</summary>
    public static string Describe(IEnumerable<MeasureViolation> violations)
    {
        return string.Join(" | ", violations.Select(violation => violation.Rule + " "
                + (violation.Type ?? violation.Path) + " " + violation.Value).Order(StringComparer.Ordinal));
    }

    /// <summary>Finds a measured type by display name.</summary>
    public static MeasuredType? Type(MeasureReport report, string name)
    {
        return report.Types.FirstOrDefault(type => type.Type == name);
    }

    /// <summary>Compares two strings and describes the first difference.</summary>
    public static string? Expect(string what, string expected, string actual)
    {
        if (expected == actual)
        {
            return null;
        }

        int index = 0;
        while (index < expected.Length && index < actual.Length && expected[index] == actual[index])
        {
            index++;
        }

        string Around(string text)
        {
            return text.Substring(Math.Max(0, index - 40), Math.Min(text.Length - Math.Max(0, index - 40), 100))
                    .Replace("\n", "\\n");
        }

        return what + " differs at " + index + ": expected [" + Around(expected) + "] actual [" + Around(actual) + "]";
    }

    /// <summary>The empty scope list.</summary>
    public static ImmutableArray<string> All => [];
}

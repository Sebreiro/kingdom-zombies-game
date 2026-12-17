using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace QuickStructure;

/// <summary>
/// Word-bounded text matches of the old type chain without namespace (for example `RunCampDuty.Build`) in the
/// post-edit texts of src/godot-game and docs: comments, strings and non-C# files that symbol binding cannot see.
/// </summary>
internal static class Residue
{
    private static readonly HashSet<string> Extensions =
            new([".cs", ".cjs", ".json", ".md", ".csproj", ".props", ".targets"], StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> SkippedFolders =
            new(["bin", "obj", ".godot", "node_modules", ".local"], StringComparer.Ordinal);

    private static readonly string[] SkippedFiles =
    [
        "src/godot-game/tools/code-rules/EngineGeneratedSyntax.cs", "docs/code/engine-generated-spans.json",
        "docs/code/generated-callsite-adaptations.json",
    ];

    /// <summary>Scans the checkout with the change set laid over it; returns `path:line text` rows.</summary>
    public static List<string> Scan(string root, PromoteOutcome outcome)
    {
        Dictionary<string, string> overlay = new(StringComparer.Ordinal);
        foreach (PromoteEdit edit in outcome.Edits.Append(outcome.Created!))
        {
            overlay[edit.Path] = edit.Text;
        }

        HashSet<string> deleted = new(outcome.Deleted, StringComparer.Ordinal);
        string chain = Regex.Escape(outcome.OldChain).Replace("\\.", "[.+]", StringComparison.Ordinal);
        Regex pattern = new("(?<![A-Za-z0-9_])" + chain + "(?![A-Za-z0-9_])");
        HashSet<string> paths = new(StringComparer.Ordinal);
        foreach (string top in new[] { "src/godot-game", "docs" })
        {
            Collect(root: root, folder: top, paths: paths);
        }

        paths.UnionWith(overlay.Keys);
        List<string> rows = [];
        foreach (string path in paths.Where(path => !deleted.Contains(path) && Scanned(path: path))
                .Order(StringComparer.Ordinal))
        {
            string text = overlay.TryGetValue(path, out string? edited)
                    ? edited
                    : File.ReadAllText(Path.Combine(root, path));
            if (!pattern.IsMatch(text))
            {
                continue;
            }

            string[] lines = text.Split('\n');
            for (int index = 0; index < lines.Length; index++)
            {
                if (pattern.IsMatch(lines[index]))
                {
                    string shown = lines[index].Trim();
                    rows.Add(path + ":" + (index + 1) + " " + (shown.Length > 160 ? shown[..160] + "..." : shown));
                }
            }
        }

        return rows;
    }

    private static bool Scanned(string path)
    {
        return Extensions.Contains(Path.GetExtension(path))
                && !path.Split('/').Any(SkippedFolders.Contains)
                && Path.GetFileName(path) != "required-cases.json"
                && !SkippedFiles.Contains(path)
                && !path.StartsWith("docs/code/provenance/", StringComparison.Ordinal);
    }

    private static void Collect(string root, string folder, HashSet<string> paths)
    {
        string full = Path.Combine(root, folder);
        if (!Directory.Exists(full))
        {
            return;
        }

        foreach (string file in Directory.EnumerateFiles(full))
        {
            paths.Add(folder + "/" + Path.GetFileName(file));
        }

        foreach (string child in Directory.EnumerateDirectories(full))
        {
            string name = Path.GetFileName(child);
            if (!SkippedFolders.Contains(name))
            {
                Collect(root: root, folder: folder + "/" + name, paths: paths);
            }
        }
    }
}

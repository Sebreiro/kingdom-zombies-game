using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace QuickStructure;

/// <summary>The `promote` mode: report, residue scan, JSON and the all-or-nothing write.</summary>
internal static class PromoteCommand
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Runs `promote` on the evaluated checkout.</summary>
    public static int Run(CommandLine line)
    {
        string root = line.Required(name: "--root");
        RuntimeWorkspace workspace = RuntimeWorkspace.Load(root: root, projectsFile: line.Required(name: "--projects"),
                godotSharp: line.Required(name: "--godot-sharp"));
        string? folder = line.Value(name: "--folder");
        PromoteRequest request = new()
        {
            Type = line.Required(name: "--type"),
            Name = line.Required(name: "--name"),
            Folder = folder is null ? null : CommandLine.Relative(root: root, path: folder),
        };
        (int exit, List<string> lines, string json) = Execute(root: root, workspace: workspace, request: request,
                dryRun: line.Has(flag: "--dry-run"));
        Program.Print(lines: lines);
        string? jsonFile = line.Value(name: "--json");
        if (jsonFile is not null)
        {
            string file = Path.IsPathRooted(jsonFile) ? jsonFile : Path.Combine(root, jsonFile);
            Directory.CreateDirectory(Path.GetDirectoryName(file) ?? root);
            File.WriteAllText(file, json, Utf8);
        }

        return exit;
    }

    /// <summary>Computes, reports and (unless a dry run) writes one promotion under a root folder.</summary>
    public static (int Exit, List<string> Lines, string Json) Execute(string root, RuntimeWorkspace workspace,
            PromoteRequest request, bool dryRun)
    {
        PromoteOutcome outcome = Promote.Run(workspace: workspace, request: request,
                fileExists: path => File.Exists(Path.Combine(root, path)));
        if (outcome.FailCode is not null)
        {
            string failure = JsonSerializer.Serialize(new Dictionary<string, object?>
            {
                ["target"] = request.Type,
                ["failure"] = new Dictionary<string, string> { ["code"] = outcome.FailCode, ["detail"] = outcome.FailDetail },
                ["applied"] = false,
            }, new JsonSerializerOptions { WriteIndented = true }) + "\n";
            return (1, ["PROMOTE FAIL " + outcome.FailCode + " " + outcome.FailDetail], failure);
        }

        PromoteEdit created = outcome.Created!;
        List<string> lines = ["PROMOTE " + outcome.OldDisplay + " -> " + outcome.NewFullName + " " + created.Path,
            "CREATE " + created.Path + " references " + created.References + " qualified " + created.Qualified
                    + " usings -" + created.UsingsRemoved];
        lines.AddRange(outcome.Edits.Select(edit => "EDIT " + edit.Path + " references " + edit.References
                + " qualified " + edit.Qualified + " usings +" + edit.UsingsAdded + " -" + edit.UsingsRemoved));
        lines.AddRange(outcome.Deleted.Select(path => "DELETE " + path));
        lines.AddRange(outcome.Notices.Select(notice => "NOTICE " + notice));
        List<string> residue = Residue.Scan(root: root, outcome: outcome);
        lines.AddRange(residue.Select(row => "RESIDUE " + row));
        if (!dryRun)
        {
            Write(root: root, outcome: outcome);
        }

        lines.Add(dryRun ? "PROMOTE DRY-RUN" : "PROMOTE APPLIED");
        string json = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["target"] = outcome.OldDisplay,
            ["newType"] = outcome.NewFullName,
            ["created"] = new[] { created.Path },
            ["createdStats"] = new Dictionary<string, int>
            {
                ["references"] = created.References, ["qualified"] = created.Qualified,
                ["usingsRemoved"] = created.UsingsRemoved,
            },
            ["deleted"] = outcome.Deleted.ToArray(),
            ["edits"] = outcome.Edits.Select(edit => new Dictionary<string, object>
            {
                ["path"] = edit.Path, ["references"] = edit.References, ["qualified"] = edit.Qualified,
                ["usingsAdded"] = edit.UsingsAdded, ["usingsRemoved"] = edit.UsingsRemoved,
            }).ToArray(),
            ["notices"] = outcome.Notices.ToArray(),
            ["residue"] = residue.ToArray(),
            ["applied"] = !dryRun,
        }, new JsonSerializerOptions { WriteIndented = true }) + "\n";
        return (0, lines, json);
    }

    private static void Write(string root, PromoteOutcome outcome)
    {
        PromoteEdit created = outcome.Created!;
        string createdFile = Path.Combine(root, created.Path);
        if (File.Exists(createdFile))
        {
            throw new StructureException("STRUCTURE_WRITE_CONFLICT " + created.Path + " appeared before the write");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(createdFile) ?? root);
        File.WriteAllText(createdFile, created.Text, Utf8);
        foreach (PromoteEdit edit in outcome.Edits)
        {
            File.WriteAllText(Path.Combine(root, edit.Path), edit.Text, Utf8);
        }

        foreach (string path in outcome.Deleted)
        {
            File.Delete(Path.Combine(root, path));
        }
    }
}

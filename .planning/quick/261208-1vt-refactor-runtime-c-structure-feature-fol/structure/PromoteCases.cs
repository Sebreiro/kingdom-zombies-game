using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace QuickStructure;

/// <summary>Promote cases P1-P8 of the self-check, on in-memory fixture projects (P7 also on a temporary folder).</summary>
internal static class PromoteCases
{
    private static readonly string PartFile = Fixtures.Text(
            "namespace Fx.Camp;",
            "",
            "/// <summary>Holds parts.</summary>",
            "internal static partial class Holder",
            "{",
            "    /// <summary>The part.</summary>",
            "    internal static class Part",
            "    {",
            "        /// <summary>Makes an item.</summary>",
            "        internal static Item Make()",
            "        {",
            "            return new Item(v: Shared());",
            "        }",
            "",
            "        /// <summary>Shares a value.</summary>",
            "        internal static int Shared()",
            "        {",
            "            return 1;",
            "        }",
            "",
            "        /// <summary>An item.</summary>",
            "        internal sealed record Item",
            "        {",
            "            /// <summary>Creates an item.</summary>",
            "            internal Item(int v)",
            "            {",
            "                V = v;",
            "            }",
            "",
            "            /// <summary>Gets the value.</summary>",
            "            internal int V { get; }",
            "        }",
            "    }",
            "}");

    private static readonly string OtherFile = Fixtures.Text(
            "namespace Fx.Camp;",
            "",
            "internal static partial class Holder",
            "{",
            "    /// <summary>Another part.</summary>",
            "    internal static class Other",
            "    {",
            "        /// <summary>Calls the part.</summary>",
            "        internal static int Call()",
            "        {",
            "            return Part.Shared();",
            "        }",
            "    }",
            "}");

    private static readonly string ConsumerFile = Fixtures.Text(
            "using Fx.Camp;",
            "using ItemAlias = Fx.Camp.Holder.Part.Item;",
            "",
            "namespace Fx.Use;",
            "",
            "/// <summary>Uses <see cref=\"Holder.Part.Make\"/>.</summary>",
            "internal static class Consumer",
            "{",
            "    /// <summary>Gets an item.</summary>",
            "    internal static Holder.Part.Item Get()",
            "    {",
            "        return Holder.Part.Make();",
            "    }",
            "",
            "    /// <summary>Gets an aliased item.</summary>",
            "    internal static ItemAlias Again()",
            "    {",
            "        return Holder.Part.Make();",
            "    }",
            "}");

    private static readonly string PartDutyFile = Fixtures.Text(
            "namespace Fx.Camp;",
            "",
            "/// <summary>The part.</summary>",
            "internal static class PartDuty",
            "{",
            "    /// <summary>Makes an item.</summary>",
            "    internal static Item Make()",
            "    {",
            "        return new Item(v: Shared());",
            "    }",
            "",
            "    /// <summary>Shares a value.</summary>",
            "    internal static int Shared()",
            "    {",
            "        return 1;",
            "    }",
            "",
            "    /// <summary>An item.</summary>",
            "    internal sealed record Item",
            "    {",
            "        /// <summary>Creates an item.</summary>",
            "        internal Item(int v)",
            "        {",
            "            V = v;",
            "        }",
            "",
            "        /// <summary>Gets the value.</summary>",
            "        internal int V { get; }",
            "    }",
            "}");

    /// <summary>Gets the cases.</summary>
    public static IEnumerable<(string Name, Func<string?> Case)> All =>
    [
        ("P1", P1), ("P2", P2), ("P3", P3), ("P4", P4), ("P5", P5), ("P6", P6), ("P7", P7), ("P8", P8),
    ];

    private static (string Path, string Text)[] HolderFiles()
    {
        return
        [
            ("src/fx/camp/Holder.Part.cs", PartFile), ("src/fx/camp/Holder.Other.cs", OtherFile),
            ("src/fx/use/Consumer.cs", ConsumerFile),
        ];
    }

    private static PromoteOutcome Run(RuntimeWorkspace workspace, string type, string name, string? folder = null)
    {
        return Promote.Run(workspace: workspace, request: new PromoteRequest { Type = type, Name = name, Folder = folder },
                fileExists: _ => false);
    }

    private static (string Path, string Text)[] After((string Path, string Text)[] files, PromoteOutcome outcome)
    {
        Dictionary<string, string> texts = files.ToDictionary(file => file.Path, file => file.Text);
        foreach (PromoteEdit edit in outcome.Edits.Append(outcome.Created!))
        {
            texts[edit.Path] = edit.Text;
        }

        foreach (string path in outcome.Deleted)
        {
            texts.Remove(path);
        }

        return [.. texts.Select(pair => (pair.Key, pair.Value))];
    }

    private static string? Failed(PromoteOutcome outcome)
    {
        return outcome.FailCode is null ? null : "refused " + outcome.FailCode + " " + outcome.FailDetail;
    }

    private static string? Edit(PromoteOutcome outcome, string path, string expected)
    {
        PromoteEdit? edit = outcome.Edits.FirstOrDefault(item => item.Path == path);
        return edit is null
                ? "no edit of " + path + " in " + string.Join(",", outcome.Edits.Select(item => item.Path))
                : Fixtures.Expect(what: path, expected: expected, actual: edit.Text);
    }

    private static string? First(params Func<string?>[] checks)
    {
        return checks.Select(check => check()).FirstOrDefault(result => result is not null);
    }

    private static string? P1()
    {
        RuntimeWorkspace workspace = Fixtures.Workspace(godot: false, files: HolderFiles());
        PromoteOutcome outcome = Run(workspace: workspace, type: "Fx.Camp.Holder.Part", name: "PartDuty");
        return First(
                () => Failed(outcome: outcome),
                () => Fixtures.Expect(what: "created path", expected: "src/fx/camp/PartDuty.cs",
                        actual: outcome.Created!.Path),
                () => Fixtures.Expect(what: "new file", expected: PartDutyFile, actual: outcome.Created!.Text),
                () => Fixtures.Expect(what: "deleted", expected: "src/fx/camp/Holder.Part.cs",
                        actual: string.Join(",", outcome.Deleted)),
                () => Edit(outcome: outcome, path: "src/fx/camp/Holder.Other.cs",
                        expected: OtherFile.Replace("Part.Shared()", "PartDuty.Shared()", StringComparison.Ordinal)),
                () => Edit(outcome: outcome, path: "src/fx/use/Consumer.cs",
                        expected: ConsumerFile.Replace("Holder.Part", "PartDuty", StringComparison.Ordinal)
                                .Replace("Fx.Camp.PartDuty.Item", "Fx.Camp.PartDuty.Item", StringComparison.Ordinal)));
    }

    private static string? P2()
    {
        (string Path, string Text)[] files = HolderFiles();
        PromoteOutcome first = Run(workspace: Fixtures.Workspace(godot: false, files: files), type: "Fx.Camp.Holder.Part",
                name: "PartDuty");
        if (Failed(outcome: first) is { } failure)
        {
            return failure;
        }

        (string Path, string Text)[] middle = After(files: files, outcome: first);
        PromoteOutcome outcome = Run(workspace: Fixtures.Workspace(godot: false, files: middle),
                type: "Fx.Camp.PartDuty.Item", name: "PartItem");
        string duty = Fixtures.Text(
                "namespace Fx.Camp;",
                "",
                "/// <summary>The part.</summary>",
                "internal static class PartDuty",
                "{",
                "    /// <summary>Makes an item.</summary>",
                "    internal static PartItem Make()",
                "    {",
                "        return new PartItem(v: Shared());",
                "    }",
                "",
                "    /// <summary>Shares a value.</summary>",
                "    internal static int Shared()",
                "    {",
                "        return 1;",
                "    }",
                "}");
        string item = Fixtures.Text(
                "namespace Fx.Camp;",
                "",
                "/// <summary>An item.</summary>",
                "internal sealed record PartItem",
                "{",
                "    /// <summary>Creates an item.</summary>",
                "    internal PartItem(int v)",
                "    {",
                "        V = v;",
                "    }",
                "",
                "    /// <summary>Gets the value.</summary>",
                "    internal int V { get; }",
                "}");
        string consumer = ConsumerFile.Replace("Holder.Part.Item", "PartItem", StringComparison.Ordinal)
                .Replace("Fx.Camp.PartItem", "Fx.Camp.PartItem", StringComparison.Ordinal)
                .Replace("Holder.Part", "PartDuty", StringComparison.Ordinal);
        return First(
                () => Failed(outcome: outcome),
                () => Fixtures.Expect(what: "PartItem file", expected: item, actual: outcome.Created!.Text),
                () => Edit(outcome: outcome, path: "src/fx/camp/PartDuty.cs", expected: duty),
                () => Edit(outcome: outcome, path: "src/fx/use/Consumer.cs", expected: consumer),
                () => outcome.Deleted.IsEmpty ? null : "deleted " + string.Join(",", outcome.Deleted));
    }

    private static string? P3()
    {
        string owner = Fixtures.Text(
                "namespace Fx;",
                "",
                "/// <summary>Owns.</summary>",
                "internal sealed class Owner",
                "{",
                "    /// <summary>Helps.</summary>",
                "    internal static int Helper()",
                "    {",
                "        return 2;",
                "    }",
                "",
                "    /// <summary>A sibling.</summary>",
                "    internal sealed class Sibling",
                "    {",
                "    }",
                "",
                "    /// <summary>The inner type.</summary>",
                "    internal static class Inner",
                "    {",
                "        /// <summary>Runs.</summary>",
                "        internal static int Run()",
                "        {",
                "            Sibling? none = null;",
                "            return none is null ? Helper() : 0;",
                "        }",
                "    }",
                "}");
        string expected = Fixtures.Text(
                "namespace Fx;",
                "",
                "/// <summary>The inner type.</summary>",
                "internal static class OwnerInner",
                "{",
                "    /// <summary>Runs.</summary>",
                "    internal static int Run()",
                "    {",
                "        Owner.Sibling? none = null;",
                "        return none is null ? Owner.Helper() : 0;",
                "    }",
                "}");
        PromoteOutcome outcome = Run(workspace: Fixtures.Workspace(godot: false, files: ("src/fx/Owner.cs", owner)),
                type: "Fx.Owner.Inner", name: "OwnerInner");
        return First(
                () => Failed(outcome: outcome),
                () => Fixtures.Expect(what: "OwnerInner file", expected: expected, actual: outcome.Created!.Text),
                () => outcome.Created!.Qualified == 2 ? null : "qualified " + outcome.Created!.Qualified);
    }

    private static string? P4()
    {
        string main = Fixtures.Text(
                "namespace Fx;",
                "",
                "internal sealed class Lock",
                "{",
                "    private static int Secret()",
                "    {",
                "        return 1;",
                "    }",
                "",
                "    internal static class Key",
                "    {",
                "        internal static int Open()",
                "        {",
                "            return Secret();",
                "        }",
                "    }",
                "}",
                "",
                "internal sealed class Taken",
                "{",
                "}",
                "",
                "internal class Guard",
                "{",
                "    protected class Guarded",
                "    {",
                "    }",
                "}",
                "",
                "internal partial class Box",
                "{",
                "    internal partial class Split",
                "    {",
                "    }",
                "}");
        string other = Fixtures.Text(
                "namespace Fx;",
                "",
                "internal partial class Box",
                "{",
                "    internal partial class Split",
                "    {",
                "    }",
                "}");
        (string, string)[] files = [("src/fx/Main.cs", main), ("src/fx/Box.cs", other)];
        RuntimeWorkspace plain = Fixtures.Workspace(godot: false, files: files);
        RuntimeWorkspace godot = Fixtures.Workspace(godot: true, files: files);
        (string Expected, PromoteOutcome Outcome)[] cases =
        [
            ("PRIVATE_ACCESS", Run(workspace: plain, type: "Fx.Lock.Key", name: "LockKey")),
            ("NAME_TAKEN", Run(workspace: plain, type: "Fx.Lock.Key", name: "Taken")),
            ("GODOT_NAME", Run(workspace: godot, type: "Fx.Lock.Key", name: "Node")),
            ("PARTIAL", Run(workspace: plain, type: "Fx.Box.Split", name: "BoxSplit")),
            ("ACCESS", Run(workspace: plain, type: "Fx.Guard.Guarded", name: "GuardGuarded")),
        ];
        foreach ((string expected, PromoteOutcome outcome) in cases)
        {
            if (outcome.FailCode != expected || outcome.Created is not null || !outcome.Edits.IsEmpty)
            {
                return "expected " + expected + " got " + (outcome.FailCode ?? "a change set") + " " + outcome.FailDetail;
            }
        }

        return null;
    }

    private static string? P5()
    {
        string onlyPart = Fixtures.Text(
                "using Fx.Camp;",
                "",
                "namespace Fx.Use;",
                "",
                "/// <summary>Uses only the part.</summary>",
                "internal static class OnlyPart",
                "{",
                "    /// <summary>Gets a value.</summary>",
                "    internal static int Value()",
                "    {",
                "        return Holder.Part.Shared();",
                "    }",
                "}");
        string both = Fixtures.Text(
                "using Fx.Camp;",
                "",
                "namespace Fx.Use;",
                "",
                "/// <summary>Uses both parts.</summary>",
                "internal static class Both",
                "{",
                "    /// <summary>Gets a value.</summary>",
                "    internal static int Value()",
                "    {",
                "        return Holder.Part.Shared() + Holder.Other.Call();",
                "    }",
                "}");
        RuntimeWorkspace workspace = Fixtures.Workspace(godot: false,
                ("src/fx/camp/Holder.Part.cs", "using System.Linq;\n\n" + PartFile),
                ("src/fx/camp/Holder.Other.cs", OtherFile), ("src/fx/use/OnlyPart.cs", onlyPart),
                ("src/fx/use/Both.cs", both));
        PromoteOutcome outcome = Run(workspace: workspace, type: "Fx.Camp.Holder.Part", name: "PartDuty",
                folder: "src/fx/camp/duty");
        string created = PartDutyFile.Replace("namespace Fx.Camp;", "namespace Fx.Camp.Duty;", StringComparison.Ordinal);
        return First(
                () => Failed(outcome: outcome),
                () => Fixtures.Expect(what: "created path", expected: "src/fx/camp/duty/PartDuty.cs",
                        actual: outcome.Created!.Path),
                () => Fixtures.Expect(what: "new file without unused usings", expected: created,
                        actual: outcome.Created!.Text),
                () => Edit(outcome: outcome, path: "src/fx/use/OnlyPart.cs",
                        expected: onlyPart.Replace("using Fx.Camp;", "using Fx.Camp.Duty;", StringComparison.Ordinal)
                                .Replace("Holder.Part", "PartDuty", StringComparison.Ordinal)),
                () => Edit(outcome: outcome, path: "src/fx/use/Both.cs",
                        expected: both.Replace("using Fx.Camp;", "using Fx.Camp;\nusing Fx.Camp.Duty;",
                                StringComparison.Ordinal).Replace("Holder.Part", "PartDuty", StringComparison.Ordinal)),
                () => Edit(outcome: outcome, path: "src/fx/camp/Holder.Other.cs",
                        expected: "using Fx.Camp.Duty;\n\n"
                                + OtherFile.Replace("Part.Shared()", "PartDuty.Shared()", StringComparison.Ordinal)));
    }

    private static string? P6()
    {
        string text = Fixtures.Text(
                "namespace Fx;",
                "",
                "internal static class Quiet",
                "{",
                "    /// <summary>Loud.</summary>",
                "    public static class Loud",
                "    {",
                "    }",
                "}",
                "",
                "/// <summary>Open.</summary>",
                "public static class Open",
                "{",
                "    /// <summary>Shown.</summary>",
                "    public static class Shown",
                "    {",
                "    }",
                "}");
        RuntimeWorkspace workspace = Fixtures.Workspace(godot: false, ("src/fx/Open.cs", text));
        PromoteOutcome quiet = Run(workspace: workspace, type: "Fx.Quiet.Loud", name: "QuietLoud");
        PromoteOutcome open = Run(workspace: workspace, type: "Fx.Open.Shown", name: "OpenShown");
        return First(
                () => Failed(outcome: quiet),
                () => Failed(outcome: open),
                () => quiet.Created!.Text.Contains("\ninternal static class QuietLoud\n", StringComparison.Ordinal)
                        && !quiet.Notices.Any(notice => notice.StartsWith("PROMOTE_PUBLIC", StringComparison.Ordinal))
                        ? null
                        : "internal container: " + quiet.Created!.Text + string.Join("|", quiet.Notices),
                () => open.Created!.Text.Contains("\npublic static class OpenShown\n", StringComparison.Ordinal)
                        && open.Notices.Contains("PROMOTE_PUBLIC Fx.OpenShown")
                        ? null
                        : "public container: " + open.Created!.Text + string.Join("|", open.Notices));
    }

    private static string? P7()
    {
        string root = Path.Combine(Path.GetTempPath(), "quick-structure-p7-" + Guid.NewGuid().ToString("N"));
        try
        {
            (string Path, string Text)[] files = HolderFiles();
            foreach ((string path, string text) in files)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, path))!);
                File.WriteAllText(Path.Combine(root, path), text);
            }

            RuntimeWorkspace workspace = Fixtures.Workspace(godot: false, files: files);
            PromoteRequest request = new() { Type = "Fx.Camp.Holder.Part", Name = "PartDuty" };
            (int dryExit, List<string> dryLines, _) = PromoteCommand.Execute(root: root, workspace: workspace,
                    request: request, dryRun: true);
            bool untouched = files.All(file => File.ReadAllText(Path.Combine(root, file.Path)) == file.Text)
                    && !File.Exists(Path.Combine(root, "src/fx/camp/PartDuty.cs"));
            (int exit, List<string> lines, _) = PromoteCommand.Execute(root: root, workspace: workspace, request: request,
                    dryRun: false);
            bool written = File.ReadAllText(Path.Combine(root, "src/fx/camp/PartDuty.cs")) == PartDutyFile
                    && !File.Exists(Path.Combine(root, "src/fx/camp/Holder.Part.cs"));
            string Body(List<string> list)
            {
                return string.Join("\n", list.Take(list.Count - 1));
            }

            string broken = Fixtures.Text(
                    "namespace Fx;",
                    "",
                    "internal class Base",
                    "{",
                    "    protected static int P()",
                    "    {",
                    "        return 1;",
                    "    }",
                    "}",
                    "",
                    "internal sealed class Derived : Base",
                    "{",
                    "    internal static class Inner",
                    "    {",
                    "        internal static int Q()",
                    "        {",
                    "            return P();",
                    "        }",
                    "    }",
                    "}");
            PromoteOutcome unresolved = Run(workspace: Fixtures.Workspace(godot: false, ("src/fx/Derived.cs", broken)),
                    type: "Fx.Derived.Inner", name: "DerivedInner");
            return First(
                    () => dryExit == 0 && dryLines[^1] == "PROMOTE DRY-RUN" && untouched ? null
                            : "dry run wrote or failed: " + string.Join(" | ", dryLines),
                    () => exit == 0 && lines[^1] == "PROMOTE APPLIED" && written ? null
                            : "apply failed: " + string.Join(" | ", lines),
                    () => Fixtures.Expect(what: "dry-run change set", expected: Body(dryLines), actual: Body(lines)),
                    () => unresolved.FailCode == "UNRESOLVED" && unresolved.Created is null ? null
                            : "expected UNRESOLVED got " + (unresolved.FailCode ?? "a change set"));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    private static string? P8()
    {
        string statics = Fixtures.Text(
                "using Fx.Camp;",
                "using static Fx.Camp.Holder.Part;",
                "",
                "namespace Fx.Use;",
                "",
                "/// <summary>Uses statics.</summary>",
                "internal static class Statics",
                "{",
                "    /// <summary>Makes directly.</summary>",
                "    internal static Holder.Part.Item Direct()",
                "    {",
                "        return Make();",
                "    }",
                "",
                "    /// <summary>Names.</summary>",
                "    internal static string Names()",
                "    {",
                "        string item = nameof(Holder.Part.Item);",
                "        string part = nameof(Holder.Part);",
                "        return item + part;",
                "    }",
                "}");
        string container = Fixtures.Text(
                "using static Fx.Camp.Holder;",
                "",
                "namespace Fx.Use;",
                "",
                "/// <summary>Uses the container.</summary>",
                "internal static class Container",
                "{",
                "    /// <summary>Gets a value.</summary>",
                "    internal static int Value()",
                "    {",
                "        return Part.Shared();",
                "    }",
                "}");
        RuntimeWorkspace workspace = Fixtures.Workspace(godot: false, ("src/fx/camp/Holder.Part.cs", PartFile),
                ("src/fx/camp/Holder.Other.cs", OtherFile), ("src/fx/use/Statics.cs", statics),
                ("src/fx/use/Container.cs", container));
        PromoteOutcome outcome = Run(workspace: workspace, type: "Fx.Camp.Holder.Part", name: "PartDuty");
        string[] nameofs = [.. outcome.Notices.Where(notice => notice.StartsWith("PROMOTE_NAMEOF", StringComparison.Ordinal))];
        return First(
                () => Failed(outcome: outcome),
                () => Edit(outcome: outcome, path: "src/fx/use/Statics.cs",
                        expected: statics.Replace("using static Fx.Camp.Holder.Part;", "using static Fx.Camp.PartDuty;",
                                StringComparison.Ordinal).Replace("Holder.Part", "PartDuty", StringComparison.Ordinal)),
                () => Edit(outcome: outcome, path: "src/fx/use/Container.cs",
                        expected: container.Replace("using static Fx.Camp.Holder;", "using Fx.Camp;",
                                StringComparison.Ordinal).Replace("Part.Shared()", "PartDuty.Shared()",
                                StringComparison.Ordinal)),
                () => Fixtures.Expect(what: "nameof notices", expected: "PROMOTE_NAMEOF src/fx/use/Statics.cs:19",
                        actual: string.Join(" | ", nameofs)));
    }
}

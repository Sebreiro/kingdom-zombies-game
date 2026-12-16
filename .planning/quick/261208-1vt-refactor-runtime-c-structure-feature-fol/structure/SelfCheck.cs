using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace QuickStructure;

/// <summary>
/// In-memory cases of the counting definition (M1-M11) and of `promote` (P1-P8, in <see cref="PromoteCases"/>).
/// Each case returns null when it passes or a failure detail.
/// </summary>
internal static class SelfCheck
{
    /// <summary>Runs every case; prints SELF-CHECK PASS n or the first SELF-CHECK FAIL.</summary>
    public static int Run()
    {
        List<(string Name, Func<string?> Case)> cases =
        [
            ("M1", M1), ("M2", M2), ("M3", M3), ("M4", M4), ("M5", M5), ("M6", M6), ("M7", M7), ("M8", M8),
            ("M9", M9), ("M10", M10), ("M11", M11),
            .. PromoteCases.All,
        ];
        foreach ((string name, Func<string?> check) in cases)
        {
            string? failure;
            try
            {
                failure = check();
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                failure = exception.ToString();
            }

            if (failure is not null)
            {
                Console.Out.Write("SELF-CHECK FAIL " + name + ": " + failure + "\n");
                return 1;
            }
        }

        Console.Out.Write("SELF-CHECK PASS " + cases.Count + " (" + string.Join(" ", cases.Select(item => item.Name))
                + ")\n");
        return 0;
    }

    private static MeasureReport MeasureFiles(bool godot, params (string Path, string Text)[] files)
    {
        return Measure.Run(workspace: Fixtures.Workspace(godot: godot, files: files), scopes: Fixtures.All);
    }

    private static string FileOfNewlines(int newlines)
    {
        string head = "namespace Fx;\n\ninternal static class A\n{\n";
        string tail = "}\n";
        int used = 5;
        return head + Fixtures.Filler(count: newlines - used, indent: 4) + tail;
    }

    private static string? M1()
    {
        MeasureReport clean = MeasureFiles(godot: false, ("src/fx/A.cs", FileOfNewlines(newlines: 500)));
        MeasureReport over = MeasureFiles(godot: false, ("src/fx/A.cs", FileOfNewlines(newlines: 501)));
        string expected = "SIZE_FILE_LINES src/fx/A.cs 501";
        return clean.Files[0].Lines != 500 || !clean.Violations.IsEmpty
                ? "500 newlines: " + clean.Files[0].Lines + " " + Fixtures.Describe(clean.Violations)
                : Fixtures.Expect(what: "501 newlines", expected: expected, actual: Fixtures.Describe(over.Violations));
    }

    private static string BigType(int typeLines)
    {
        StringBuilder text = new("namespace Fx;\n\n");
        for (int index = 0; index < 12; index++)
        {
            text.Append(index == 0 ? "/// <summary>\n" : index == 11 ? "/// </summary>\n" : "/// documentation\n");
        }

        text.Append("[System.Obsolete(\"fixture\")]\ninternal sealed class Big\n{\n");
        text.Append("    private sealed class Inner\n    {\n").Append(Fixtures.Filler(count: 200, indent: 8));
        text.Append("    }\n");
        int used = 3 + 203 + 1;
        text.Append(Fixtures.Filler(count: typeLines - used, indent: 4)).Append("}\n");
        return text.ToString();
    }

    private static string? M2()
    {
        MeasureReport clean = MeasureFiles(godot: false, ("src/fx/Big.cs", BigType(typeLines: 500)));
        MeasureReport over = MeasureFiles(godot: false, ("src/fx/Big.cs", BigType(typeLines: 501)));
        MeasuredType? big = Fixtures.Type(report: clean, name: "Fx.Big");
        MeasuredType? inner = Fixtures.Type(report: clean, name: "Fx.Big+Inner");
        if (big?.Lines != 500 || inner?.Lines != 203)
        {
            return "lines Big " + big?.Lines + " Inner " + inner?.Lines;
        }

        string cleanTypes = Fixtures.Describe(clean.Violations.Where(item => item.Rule == "SIZE_TYPE_LINES"));
        string overTypes = Fixtures.Describe(over.Violations.Where(item => item.Rule == "SIZE_TYPE_LINES"));
        return cleanTypes.Length != 0
                ? "500 lines reported: " + cleanTypes
                : Fixtures.Expect(what: "501 lines", expected: "SIZE_TYPE_LINES Fx.Big 501", actual: overTypes);
    }

    private static string? M3()
    {
        string Part(string method)
        {
            return "namespace Fx;\n\ninternal static partial class Split\n{\n    internal static void " + method
                    + "()\n    {\n    }\n" + Fixtures.Filler(count: 254, indent: 4) + "}\n";
        }

        MeasureReport report = MeasureFiles(godot: false, ("src/fx/Split.A.cs", Part(method: "A")),
                ("src/fx/Split.B.cs", Part(method: "B")));
        return Fixtures.Expect(what: "partial parts", expected: "PARTIAL Fx.Split 2 | SIZE_TYPE_LINES Fx.Split 520",
                actual: Fixtures.Describe(report.Violations));
    }

    private static string Methods(int regular)
    {
        StringBuilder text = new("using System;\n\nnamespace Fx;\n\ninternal class Many : IDisposable\n{\n");
        text.Append("    static Many()\n    {\n    }\n\n");
        text.Append("    internal Many()\n    {\n    }\n\n");
        text.Append("    ~Many()\n    {\n    }\n\n");
        text.Append("    public event Action? Changed\n    {\n        add { }\n        remove { }\n    }\n\n");
        text.Append("    internal int Value { get; set; }\n\n");
        text.Append("    internal int this[int index] { get => index; set { } }\n\n");
        text.Append("    public static Many operator +(Many left, Many right) => left;\n\n");
        text.Append("    public static explicit operator int(Many value) => 0;\n\n");
        text.Append("    void IDisposable.Dispose()\n    {\n        int Local() => 1;\n");
        text.Append("        Func<int> lambda = () => Local();\n        lambda();\n    }\n\n");
        for (int index = 0; index < regular; index++)
        {
            text.Append("    internal void M").Append(index).Append("()\n    {\n    }\n\n");
        }

        text.Append("    private sealed class Nested\n    {\n        internal void N1()\n        {\n        }\n\n");
        text.Append("        internal void N2()\n        {\n        }\n    }\n}\n");
        return text.ToString();
    }

    private static string? M4()
    {
        MeasureReport clean = MeasureFiles(godot: false, ("src/fx/Many.cs", Methods(regular: 14)));
        MeasureReport over = MeasureFiles(godot: false, ("src/fx/Many.cs", Methods(regular: 15)));
        MeasuredType? many = Fixtures.Type(report: clean, name: "Fx.Many");
        return many?.Methods != 20 || !clean.Violations.IsEmpty
                ? "20 methods: " + many?.Methods + " " + Fixtures.Describe(clean.Violations)
                : Fixtures.Expect(what: "21 methods", expected: "SIZE_METHODS Fx.Many 21",
                        actual: Fixtures.Describe(over.Violations));
    }

    private static string? M5()
    {
        StringBuilder text = new("namespace Fx;\n\ninternal interface IWide\n{\n");
        for (int index = 0; index < 25; index++)
        {
            text.Append("    void M").Append(index).Append("();\n");
        }

        MeasureReport report = MeasureFiles(godot: false, ("src/fx/IWide.cs", text.Append("}\n").ToString()));
        return report.Violations.IsEmpty ? null : "interface: " + Fixtures.Describe(report.Violations);
    }

    private static string Fields(int extra)
    {
        StringBuilder text = new("using System;\n\nnamespace Fx;\n\ninternal sealed class Store\n{\n");
        text.Append("    private const int Constant = 1;\n    private static readonly int _shared = 1;\n");
        text.Append("    private readonly int _fixed;\n    private int _mutable;\n    private static int _count;\n");
        text.Append("    private volatile int _flag;\n    private int _a, _b;\n");
        for (int index = 0; index < extra; index++)
        {
            text.Append("    private int _f").Append(index).Append(";\n");
        }

        text.Append("    public event Action? Changed;\n\n    internal int Auto { get; set; }\n}\n");
        return text.ToString();
    }

    private static string? M6()
    {
        MeasureReport clean = MeasureFiles(godot: false, ("src/fx/Store.cs", Fields(extra: 9)));
        MeasureReport over = MeasureFiles(godot: false, ("src/fx/Store.cs", Fields(extra: 10)));
        MeasuredType? store = Fixtures.Type(report: clean, name: "Fx.Store");
        return store?.Fields != 15 || !clean.Violations.IsEmpty
                ? "15 fields: " + store?.Fields + " " + Fixtures.Describe(clean.Violations)
                : Fixtures.Expect(what: "16 fields", expected: "SIZE_FIELDS Fx.Store 16",
                        actual: Fixtures.Describe(over.Violations));
    }

    private static string? M7()
    {
        StringBuilder text = new("namespace Fx;\n\ninternal enum Wide\n{\n");
        for (int index = 0; index < 40; index++)
        {
            text.Append("    Member").Append(index).Append(",\n");
        }

        text.Append("}\n\ninternal sealed record Plain\n{\n    internal Plain(int value)\n    {\n        Value = value;\n");
        text.Append("    }\n\n    internal int Value { get; }\n}\n");
        MeasureReport report = MeasureFiles(godot: false, ("src/fx/Wide.cs", text.ToString()));
        MeasuredType? plain = Fixtures.Type(report: report, name: "Fx.Plain");
        MeasuredType? wide = Fixtures.Type(report: report, name: "Fx.Wide");
        return report.Violations.IsEmpty && plain?.Methods == 1 && wide?.Fields == 0 && wide.Methods == 0
                ? null
                : "enum and record: " + Fixtures.Describe(report.Violations) + " plain methods " + plain?.Methods;
    }

    private static string? M8()
    {
        MeasureReport plainProject = MeasureFiles(godot: false,
                ("src/fx/Lone.cs", "namespace Fx;\n\ninternal partial class Lone\n{\n}\n"));
        string godotText = Fixtures.Text(
                "namespace Fx;",
                "",
                "public partial class Scene : Godot.Node",
                "{",
                "}",
                "",
                "public partial class Holder",
                "{",
                "    private partial class View : Godot.Node",
                "    {",
                "    }",
                "}",
                "",
                "internal partial class Plain",
                "{",
                "}");
        MeasureReport godotProject = MeasureFiles(godot: true, ("src/fx/Scene.cs", godotText));
        return Fixtures.Expect(what: "partial", expected: "PARTIAL Fx.Lone 1 | PARTIAL Fx.Plain 1",
                actual: Fixtures.Describe([.. plainProject.Violations, .. godotProject.Violations]));
    }

    private static string? M9()
    {
        string text = Fixtures.Text(
                "namespace Fx;",
                "",
                "internal class Box",
                "{",
                "    internal class A",
                "    {",
                "    }",
                "",
                "    public enum B",
                "    {",
                "        X,",
                "    }",
                "",
                "    protected internal class C",
                "    {",
                "    }",
                "",
                "    private class D",
                "    {",
                "    }",
                "",
                "    class E",
                "    {",
                "    }",
                "",
                "    private delegate void F();",
                "",
                "    public delegate void G();",
                "}");
        MeasureReport report = MeasureFiles(godot: false, ("src/fx/Box.cs", text));
        return Fixtures.Expect(what: "nested",
                expected: "NESTED Fx.Box+A internal | NESTED Fx.Box+B public | NESTED Fx.Box+C protected internal"
                        + " | NESTED Fx.Box+G public",
                actual: Fixtures.Describe(report.Violations));
    }

    private static string? M10()
    {
        string huge = "namespace Fx;\n\ninternal partial class Gen\n{\n    internal class Open\n    {\n    }\n"
                + Fixtures.Filler(count: 600, indent: 4) + "}\n";
        MeasureReport report = MeasureFiles(godot: false, ("src/fx/X.g.cs", huge),
                ("src/fx/Gen.cs", "// <auto-generated/>\n" + huge.Replace("class Gen", "class Gen2")),
                ("src/fx/Kept.cs", "namespace Fx;\n\ninternal sealed class Kept\n{\n}\n"));
        string files = string.Join(",", report.Files.Select(file => file.Path));
        string types = string.Join(",", report.Types.Select(type => type.Type));
        return report.Violations.IsEmpty && files == "src/fx/Kept.cs" && types == "Fx.Kept"
                ? null
                : "generated: files " + files + " types " + types + " " + Fixtures.Describe(report.Violations);
    }

    private static string? M11()
    {
        string text = Fixtures.Text(
                "namespace Fx;",
                "",
                "internal sealed class SignalAttribute : System.Attribute",
                "{",
                "}",
                "",
                "public class Scene : Godot.Node",
                "{",
                "    [Godot.Signal]",
                "    public delegate void PulseEventHandler(int value);",
                "",
                "    [Godot.Signal]",
                "    internal delegate void HiddenEventHandler();",
                "",
                "    public delegate void PlainEventHandler();",
                "",
                "    [Fx.Signal]",
                "    public delegate void LookalikeEventHandler();",
                "",
                "    [Godot.Signal]",
                "    public class Marked",
                "    {",
                "    }",
                "}",
                "",
                "public class Plain",
                "{",
                "    [Godot.Signal]",
                "    public delegate void PulseEventHandler(int value);",
                "}",
                "",
                "public class Holder",
                "{",
                "    [Godot.Signal]",
                "    public delegate void PulseEventHandler(int value);",
                "",
                "    private class View : Godot.Node",
                "    {",
                "    }",
                "}");
        MeasureReport report = MeasureFiles(godot: true, ("src/fx/Signals.cs", text));
        return Fixtures.Expect(what: "signal",
                expected: "NESTED Fx.Holder+PulseEventHandler public | NESTED Fx.Plain+PulseEventHandler public"
                        + " | NESTED Fx.Scene+LookalikeEventHandler public | NESTED Fx.Scene+Marked public"
                        + " | NESTED Fx.Scene+PlainEventHandler public",
                actual: Fixtures.Describe(report.Violations));
    }
}

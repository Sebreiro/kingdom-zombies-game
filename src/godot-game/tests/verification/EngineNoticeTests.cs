using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Requires that the box of every notice fits in the notice slot of the real engine.</summary>
[Trait("Group", "engine")]
public sealed class EngineNoticeTests
{
    /// <summary>
    /// All 25 notices of the shipped catalog and of the longer test texts are at most as wide as the slot. A text that
    /// needs more room fills the width and the box grows by one row for each further line; a short one keeps the box
    /// of one line, which is as wide as its text.
    /// </summary>
    [Fact, Trait("Case", "engine.notices")]
    public void Show_LongestNotices_WrapInsideTheSlot()
    {
        string output = Measure();
        Box[] boxes = [.. output.Split(separator: '\n').Where(predicate: line => line.StartsWith(value: Marker,
                comparisonType: StringComparison.Ordinal)).Select(selector: line => Read(json: line[Marker.Length..]))];
        boxes.Length.ShouldBe(expected: 50, customMessage: output);
        foreach (Box box in boxes)
        {
            string name = $"{box.Catalog} {box.Id}: {box.Width} x {box.Height}, {box.Lines} lines";
            box.Width.ShouldBeLessThanOrEqualTo(expected: Slot, customMessage: name);
            if (box.Lines == 1)
            {
                box.Height.ShouldBe(expected: 36, customMessage: name);
            }
            else
            {
                box.Width.ShouldBe(expected: Slot, customMessage: name);
                box.Height.ShouldBeGreaterThan(expected: 20 * box.Lines, customMessage: name);
            }
        }

        boxes.Select(selector: box => box.Lines).Max().ShouldBeInRange(from: 4, to: 6);
        Box closer = boxes.First(predicate: box => box is { Catalog: "en", Id: "inventory.closer" });
        closer.Lines.ShouldBe(expected: 1);
        closer.Width.ShouldBeLessThan(expected: Slot - 100);
        ProofProtocol.Record(id: "engine.notices", diagnostic: "NOTICE_BOXES", location: "50 boxes of the engine");
    }

    private const string Marker = "ENGINE_NOTICE ";
    private const double Slot = 580;

    /// <summary>Builds the game and runs the notice scene without a window until it ends by itself.</summary>
    private static string Measure()
    {
        (int exit, string log) = ConfigurationTests.Dotnet("build", ConfigurationTests.Projects[2], "--no-restore",
                "-p:NuGetAudit=false");
        exit.ShouldBe(expected: 0, customMessage: log);
        string engine = Run(file: "node", arguments:
                ["-p", "require('./src/godot-game/tools/godot-engine.cjs').locate().console"]).Trim();
        return Run(file: engine, arguments:
        [
            "--headless", "--quit-after", "600", "--path", "src/godot-game/game", "--rendering-method",
            "gl_compatibility", "--scene", "res://proofs/NoticeProof.tscn",
        ]);
    }

    private static string Run(string file, string[] arguments)
    {
        var start = new ProcessStartInfo(fileName: file, arguments: arguments)
        {
            WorkingDirectory = ProofProtocol.Root,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using Process process = Process.Start(startInfo: start)
                ?? throw new InvalidOperationException(message: "NOTICE_START " + file);
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(milliseconds: 45_000))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            throw new TimeoutException(message: "NOTICE_TIMEOUT " + file);
        }

        string text = output.GetAwaiter().GetResult();
        process.ExitCode.ShouldBe(expected: 0, customMessage: text + error.GetAwaiter().GetResult());
        return text;
    }

    private static Box Read(string json)
    {
        using var document = JsonDocument.Parse(json: json);
        JsonElement root = document.RootElement;
        return new Box(catalog: root.GetProperty(propertyName: "catalog").GetString() ?? "",
                id: root.GetProperty(propertyName: "id").GetString() ?? "",
                width: root.GetProperty(propertyName: "width").GetDouble(),
                height: root.GetProperty(propertyName: "height").GetDouble(),
                lines: root.GetProperty(propertyName: "lines").GetInt32());
    }

    private sealed record Box
    {
        internal Box(string catalog, string id, double width, double height, int lines)
        {
            Catalog = catalog;
            Id = id;
            Width = width;
            Height = height;
            Lines = lines;
        }

        internal string Catalog { get; }
        internal string Id { get; }
        internal double Width { get; }
        internal double Height { get; }
        internal int Lines { get; }
    }
}

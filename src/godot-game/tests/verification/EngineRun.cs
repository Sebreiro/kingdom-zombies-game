using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace KingdomZombies.Verification.Tests;
/// <summary>Owns one bounded native process and preserves its unchanged nonce-tagged output.</summary>
internal sealed class EngineRun
{
    /// <summary>Gets the actual native process exit code.</summary>
    internal int Exit { get; private init; }
    /// <summary>Gets both unchanged native output streams.</summary>
    internal string Output { get; private init; } = "";
    /// <summary>Gets the actual native output artifact path.</summary>
    internal string Log { get; private init; } = "";
    /// <summary>Gets the distinct native-process nonce required by every surface record.</summary>
    internal string Nonce { get; private init; } = "";

    /// <summary>Starts the exact local pinned engine without loading its managed API in this test host.</summary>
    internal static EngineRun Start(string mode = "valid")
    {
        (int Exit, string Output) build = ConfigurationTests.Dotnet("build", ConfigurationTests.Projects[2],
                "--no-restore", "-p:NuGetAudit=false");
        if (build.Exit != 0)
        {
            throw new InvalidOperationException(message: "ENGINE_BUILD: " + build.Output);
        }

        string nonce = Guid.NewGuid().ToString(format: "D");
        var start = new ProcessStartInfo(fileName: _engine.Value)
        {
            WorkingDirectory = ProofProtocol.Root,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (string argument in new[] { "--headless", "--path", "src/godot-game/game", "--rendering-method",
                "gl_compatibility", "--scene", "res://proofs/ProofScene.tscn" })
        {
            start.ArgumentList.Add(item: argument);
        }

        start.Environment[key: "KZ_PROOF_NONCE"] = nonce;
        start.Environment[key: "KZ_PROOF_ENGINE_MODE"] = mode;
        using Process process = Process.Start(startInfo: start)
                ?? throw new InvalidOperationException(message: "ENGINE_START");
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(milliseconds: 45000))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            throw new TimeoutException(message: "ENGINE_TIMEOUT: 45 seconds");
        }

        string text = output.GetAwaiter().GetResult() + error.GetAwaiter().GetResult();
        string directory = Environment.GetEnvironmentVariable(variable: "KZ_PROOF_RESULT_DIRECTORY")
                ?? WorkspacePaths.TempFolder;
        string log = Path.Combine(path1: directory, path2: "engine-" + mode + "-" + nonce + ".log");
        File.WriteAllText(path: log, contents: text);
        return new() { Exit = process.ExitCode, Output = text, Nonce = nonce, Log = log };
    }

    /// <summary>Requires exactly one fresh engine assertion for the requested actual surface and cycle.</summary>
    internal bool Has(string surface, int cycle)
    {
        string[] lines = [..Output.Split(separator: '\n').Where(predicate: line => line.StartsWith(
                value: EngineEvidencePolicy.SurfaceMarker, comparisonType: StringComparison.Ordinal))];
        return lines.Count(predicate: line => Matches(line: line, surface: surface, cycle: cycle)) == 1;
    }

    private const string Setup = "; see docs/workflow/setup.md";

    // The console executable of the Godot that godot-engine.cjs would accept, located once per test run.
    private static readonly Lazy<string> _engine = new(valueFactory: LocateEngine);

    // Same order, path and version rules as src/godot-game/tools/godot-engine.cjs: KZ_GODOT (a fully qualified path of
    // an existing file), else godot on PATH; `--version` must print <engine>.stable.mono.official, optionally followed
    // by a dot and Godot's build id, which is not compared.
    private static string LocateEngine()
    {
        string? configured = Environment.GetEnvironmentVariable(variable: "KZ_GODOT");
        string file;
        if (!string.IsNullOrEmpty(value: configured))
        {
            file = Path.IsPathFullyQualified(path: configured) && File.Exists(path: configured) ? configured
                    : throw new InvalidOperationException(message: "GODOT_MISSING: KZ_GODOT must be the absolute path "
                            + "of an existing Godot executable: " + configured + Setup);
        }
        else
        {
            file = SearchPath() ?? throw new InvalidOperationException(message: "GODOT_MISSING: set KZ_GODOT to the "
                    + "Godot executable or put godot on PATH" + Setup);
        }

        string console = ConsoleOf(file: file);
        string line = VersionLine(console: console);
        string expected = PinnedEngine() + ".stable.mono.official";
        bool accepted = StringComparer.Ordinal.Equals(x: line, y: expected)
                || line.StartsWith(value: expected + ".", comparisonType: StringComparison.Ordinal);
        return accepted ? console : throw new InvalidOperationException(message: "GODOT_VERSION: " + console
                + " reports \"" + line + "\"; expected " + expected + Setup);
    }

    // Windows starts only a file with an executable extension, so an extensionless godot there is never a candidate.
    // A relative entry is skipped: it would name another file once Godot runs from another working directory.
    private static string? SearchPath()
    {
        string name = OperatingSystem.IsWindows() ? "godot.exe" : "godot";
        string entries = Environment.GetEnvironmentVariable(variable: "PATH") ?? "";
        return entries.Split(separator: Path.PathSeparator)
                .Select(selector: Unquote)
                .Where(predicate: folder => folder.Length > 0 && Path.IsPathFullyQualified(path: folder))
                .Select(selector: folder => Path.Combine(path1: folder, path2: name))
                .FirstOrDefault(predicate: File.Exists);
    }

    // One balanced pair of quotes around a PATH entry is removed, as godot-engine.cjs does.
    private static string Unquote(string entry)
    {
        string folder = entry.Trim();
        return folder.Length >= 2 && folder[0] == '"' && folder[^1] == '"' ? folder[1..^1] : folder;
    }

    // Windows Godot ships a GUI executable X.exe and a console executable X_console.exe beside it; the console one
    // keeps the output on the redirected streams.
    private static string ConsoleOf(string file)
    {
        if (!OperatingSystem.IsWindows()
                || !file.EndsWith(value: ".exe", comparisonType: StringComparison.OrdinalIgnoreCase)
                || file.EndsWith(value: "_console.exe", comparisonType: StringComparison.OrdinalIgnoreCase))
        {
            return file;
        }

        string console = file[..^4] + "_console.exe";
        return File.Exists(path: console) ? console : file;
    }

    private static string VersionLine(string console)
    {
        var start = new ProcessStartInfo(fileName: console)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add(item: "--headless");
        start.ArgumentList.Add(item: "--version");
        using Process process = StartVersion(start: start, console: console);
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(milliseconds: 30000))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            throw new TimeoutException(message: "GODOT_VERSION: " + console + " exceeded 30 seconds" + Setup);
        }

        string text = output.GetAwaiter().GetResult().Trim();
        string errors = error.GetAwaiter().GetResult().Trim();
        string exit = process.ExitCode.ToString(provider: CultureInfo.InvariantCulture);
        string printed = (text.Length > 0 ? text : errors).Split(separator: '\n')[0].Trim();
        return process.ExitCode == 0 ? text.Split(separator: '\n')[0].Trim() : throw new InvalidOperationException(
                message: "GODOT_VERSION: " + console + " exited with " + exit + " and printed \"" + printed + "\""
                        + Setup);
    }

    // Like godot-engine.cjs, a file that cannot be started at all (missing, or not an executable) is GODOT_MISSING.
    private static Process StartVersion(ProcessStartInfo start, string console)
    {
        try
        {
            return Process.Start(startInfo: start) ?? throw new InvalidOperationException(message: "GODOT_MISSING: "
                    + console + " cannot start" + Setup);
        }
        catch (Win32Exception error)
        {
            throw new InvalidOperationException(message: "GODOT_MISSING: " + console + " cannot start ("
                    + error.Message + ")" + Setup, innerException: error);
        }
    }

    private static string PinnedEngine()
    {
        using var toolchain = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(
                path1: ProofProtocol.Root, path2: "src/godot-game/tools/verification/toolchain.json")));
        return toolchain.RootElement.GetProperty(propertyName: "engine").GetString() ?? "";
    }

    private bool Matches(string line, string surface, int cycle)
    {
        using var json = JsonDocument.Parse(json: line[EngineEvidencePolicy.SurfaceMarker.Length..]);
        JsonElement row = json.RootElement;
        return StringComparer.Ordinal.Equals(x: row.GetProperty(propertyName: "nonce").GetString(), y: Nonce)
                && StringComparer.Ordinal.Equals(x: row.GetProperty(propertyName: "surface").GetString(), y: surface)
                && row.GetProperty(propertyName: "cycle").GetInt32() == cycle;
    }
}

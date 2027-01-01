using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;
/// <summary>Creates isolated runner inputs and explicit child controls without mutating approved repository
/// inputs.</summary>
[Trait("Group", "control")]
public sealed class RunnerProcessFixture : IDisposable
{
    /// <summary>Binds the child fixture to the current proof root and requested mutation mode.</summary>
    public RunnerProcessFixture()
    {
        Root = ProofProtocol.Root;
        Mode = Environment.GetEnvironmentVariable(variable: "KZ_PROOF_MUTATION") ?? "pass";
    }

    /// <summary>Gets the checkout or isolated fixture directory used as the child working directory.</summary>
    public string Root { get; }
    /// <summary>Gets the deliberate child mutation selected for this fixture.</summary>
    public string Mode { get; }

    /// <summary>Copies an isolated runner and prebuilt test assembly for the requested mutation.</summary>
    public static RunnerProcessFixture Create(string mode)
    {
        return new(mode: mode);
    }

    /// <summary>Starts the fixture coordinator with this fixture mutation and the supplied selection
    /// arguments.</summary>
    public Process Start(params string[] args)
    {
        return StartMode(mode: Mode, args: args);
    }

    /// <summary>Starts a coordinator with an explicit mutation, redirected output and no visible console. Only the
    /// timeout mutation gets a short child limit; every other one gets a limit that a slow process start cannot
    /// reach.</summary>
    public Process StartMode(string mode, params string[] args)
    {
        var start = new ProcessStartInfo(fileName: Environment.GetEnvironmentVariable(variable: "KZ_PROOF_NODE")
                ?? "node")
        {
            WorkingDirectory = Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add(item: Path.Combine(path1: Root, path2: "src/godot-game/tools", path3:
                "verification", path4: "check.cjs"));
        foreach (string arg in args.Length == 0 ? SelectionFor(mode: mode) : args)
        {
            start.ArgumentList.Add(item: arg);
        }

        string limit = mode is "timeout" ? "12000" : "20000";
        foreach (string arg in new[] { "--timeout-ms", limit, "--inputs", string.Join(separator: ",", values:
                [
                    "src/godot-game/tools/verification",
                    "src/godot-game/tests/verification/bin/Debug/net10.0",
                    "src/godot-game/global.json",
                    "approved.cs",
                    "approved.md"
                ]) })
        {
            start.ArgumentList.Add(item: arg);
        }

        start.Environment["KZ_PROOF_MUTATION"] = mode;
        return Process.Start(startInfo: start) ?? throw new InvalidOperationException(
                message: "Fixture coordinator did not start");
    }

    /// <summary>Runs the fixture coordinator and returns its exit status and combined captured output.</summary>
    public (int Exit, string Output) Run(params string[] args)
    {
        using Process child = Start(args: args);
        return Finish(child: child);
    }

    /// <summary>Collects coordinator output within 30 seconds, killing its entire process tree on timeout.</summary>
    public static (int Exit, string Output) Finish(Process child)
    {
        Task<string> output = child.StandardOutput.ReadToEndAsync();
        Task<string> error = child.StandardError.ReadToEndAsync();
        if (!child.WaitForExit(milliseconds: 30000))
        {
            child.Kill(entireProcessTree: true);
            child.WaitForExit();
            throw new TimeoutException(message: "Controlled coordinator exceeded 30 seconds");
        }

        return (child.ExitCode, output.GetAwaiter().GetResult() + error.GetAwaiter().GetResult());
    }

    /// <summary>Reads the newest summary published by this isolated fixture.</summary>
    public JsonNode Summary()
    {
        string[] reports = Directory.GetFiles(path: Path.Combine(path1: Root, path2: WorkspacePaths.VerificationRuns),
                searchPattern: "summary.json", searchOption: SearchOption.AllDirectories);
        return (JsonNode.Parse(json: File.ReadAllText(path: reports.OrderBy(keySelector: File
                .GetLastWriteTimeUtc).Last())) ?? throw new System.InvalidOperationException(
                        message: "Required proof value is null"));
    }

    /// <summary>Computes an uppercase SHA-256 fingerprint of the specified file bytes.</summary>
    public static string Hash(string file)
    {
        return Convert.ToHexString(inArray: SHA256.HashData(source: File.ReadAllBytes(path: file)));
    }

    /// <summary>Preserves isolated diagnostic artifacts for inspection; child cleanup is owned by bounded
    /// execution.</summary>
    public void Dispose()
    {
    }

    /// <summary>Executes the selected explicit process-failure control and mutates evidence only in the
    /// isolated fixture.</summary>
    [Fact(Explicit = true), Trait("Case", "fixture.pass")]
    public void Run_ExplicitChild_EmitsSelectedResult()
    {
        string mode = Environment.GetEnvironmentVariable(variable: "KZ_PROOF_MUTATION") ?? "pass";
        ExerciseProcessFailure(mode: mode);
        (2 + 2).ShouldBe(expected: 4);
        ProofProtocol.Record(id: "fixture.pass");
        MutateEvidence(mode: mode);
    }

    /// <summary>Provides the intentional explicit skip that proves the parent rejects skipped required cases.</summary>
    [Fact(Explicit = true, Skip = "Intentional isolated skip control"), Trait("Case", "fixture.skip")]
    public void Run_ExplicitSkipped_IsRejectedByParent()
    {
    }

    // Only selected inside isolated negative-control workspaces, never as a passing obligation.
    /// <summary>Provides an explicitly selected failing assertion for the isolated failure-reporting control.</summary>
    [Fact(Explicit = true), Trait("Case", "fixture.assertion")]
    public void Assert_DeliberateFailure_ReportsExpectedAssertion()
    {
        (2 + 2).ShouldBe(expected: 5, customMessage: "INTENDED_ASSERTION_FAILURE at RunnerProcessFixture.cs");
    }

    /// <summary>Signals actual descendant startup, then waits for the parent timeout cleanup control.</summary>
    [Fact(Explicit = true), Trait("Case", "fixture.descendant")]
    public void Run_Descendant_WaitsForCleanup()
    {
        File.WriteAllText(path: Path.Combine(path1: ProofProtocol.Root, path2: "descendant.ready"),
                contents: Environment.ProcessId.ToString(provider: System.Globalization.CultureInfo.InvariantCulture));
        Thread.Sleep(millisecondsTimeout: Timeout.Infinite);
    }

    private RunnerProcessFixture(string mode)
    {
        Mode = mode;
        string parent = Environment.GetEnvironmentVariable(variable: "KZ_PROOF_RESULT_DIRECTORY")
                ?? WorkspacePaths.TempFolder;
        Root = Path.GetFullPath(path: Path.Combine(path1: parent, path2: "fixture-" + Guid.NewGuid()));
        CopyFixtureInputs(mode: mode);
    }

    private static string[] SelectionFor(string mode)
    {
        return ["--case", mode switch { "skip" => "fixture.skip", "zero" => "fixture.zero", _ => "fixture.pass" }];
    }

    private void CopyFixtureInputs(string mode)
    {
        Directory.CreateDirectory(path: Path.Combine(path1: Root, path2: "src/godot-game/tools", path3:
                "verification"));
        foreach (string? file in new[]
        {
            "check.cjs",
            "bootstrap.cjs",
            "toolchain.json"
        }

        )
        {
            File.Copy(sourceFileName: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/tools",
                    path3: "verification",
                    path4: file), destFileName: Path.Combine(path1: Root, path2: "src/godot-game/tools", path3:
                            "verification",
                            path4: file));
        }

        Directory.CreateDirectory(path: Path.Combine(path1: Root, path2: "src/godot-game"));
        foreach (string tool in new[] { "dotnet.cjs", "workspace-paths.cjs" })
        {
            File.Copy(sourceFileName: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/tools",
                    path3: tool), destFileName: Path.Combine(path1: Root, path2: "src/godot-game/tools", path3: tool));
        }


        File.Copy(sourceFileName: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/global.json"),
                destFileName: Path.Combine(path1: Root, path2: "src/godot-game/global.json"));
        string assemblies = Path.Combine(path1: Root, path2: "src/godot-game/tests/verification/bin/Debug/net10.0");
        Directory.CreateDirectory(path: assemblies);
        if (!StringComparer.Ordinal.Equals(x: mode, y: "missing-executable"))
        {
            foreach (string file in Directory.GetFiles(path: AppContext.BaseDirectory))
            {
                File.Copy(sourceFileName: file, destFileName: Path.Combine(path1: assemblies,
                        path2: Path.GetFileName(path: file)));
            }
        }

        File.WriteAllText(path: Path.Combine(path1: Root, path2: "approved.cs"),
                contents: "// Approved isolated fixture source\n");
        File.WriteAllText(path: Path.Combine(path1: Root, path2: "approved.md"),
                contents: "Approved isolated fixture document.\n");
    }

    // xUnit makes the folder of this assembly the current one. Windows starts no process from a folder with a path of
    // more than 258 characters, and a checkout with a long name makes this one longer. So the descendant starts from
    // the root of the fixture.
    private static void ExerciseProcessFailure(string mode)
    {
        File.WriteAllText(path: Path.Combine(path1: ProofProtocol.Root, path2: "child.pid"),
                contents: Environment.ProcessId.ToString(provider: System.Globalization.CultureInfo.InvariantCulture));
        if (StringComparer.Ordinal.Equals(x: mode, y: "concurrent"))
        {
            Thread.Sleep(millisecondsTimeout: 5000);
        }

        if (StringComparer.Ordinal.Equals(x: mode, y: "assertion"))
        {
            (2 + 2).ShouldBe(expected: 5, customMessage: "INTENDED_ASSERTION_FAILURE at RunnerProcessFixture."
                    + "Run_ExplicitChild_EmitsSelectedResult");
        }

        if (StringComparer.Ordinal.Equals(x: mode, y: "crash"))
        {
            Environment.Exit(exitCode: 71);
        }

        if (mode is "hold" or "timeout")
        {
            if (StringComparer.Ordinal.Equals(x: mode, y: "timeout"))
            {
                var descendant = new ProcessStartInfo(fileName: "dotnet")
                {
                    WorkingDirectory = ProofProtocol.Root,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                descendant.ArgumentList.Add(item: Assembly.GetExecutingAssembly().Location);
                descendant.ArgumentList.Add(item: "--filter-method");
                descendant.ArgumentList.Add(item: "KingdomZombies.Verification.Tests.RunnerProcessFixture."
                        + "Run_Descendant_WaitsForCleanup");
                descendant.ArgumentList.Add(item: "--no-ansi");
                descendant.ArgumentList.Add(item: "--progress");
                descendant.ArgumentList.Add(item: "off");
                descendant.ArgumentList.Add(item: "--explicit");
                descendant.ArgumentList.Add(item: "on");
                using Process process = (Process.Start(startInfo: descendant)
                        ?? throw new System.InvalidOperationException(message: "Required proof value is null"));
                File.WriteAllText(path: Path.Combine(path1: ProofProtocol.Root, path2: "descendant.pid"),
                        contents: process.Id.ToString(provider: System.Globalization.CultureInfo.InvariantCulture));
                string ready = Path.Combine(path1: ProofProtocol.Root, path2: "descendant.ready");
                var watch = Stopwatch.StartNew();
                while (!File.Exists(path: ready) && watch.ElapsedMilliseconds < 5000)
                {
                    Thread.Sleep(millisecondsTimeout: 10);
                }

                File.Exists(path: ready).ShouldBeTrue(customMessage: "descendant must actually execute before timeout");
            }

            Thread.Sleep(millisecondsTimeout: Timeout.Infinite);
        }
    }

    private static void MutateEvidence(string mode)
    {
        string directory = (Environment.GetEnvironmentVariable(variable: "KZ_PROOF_RESULT_DIRECTORY")
                ?? throw new System.InvalidOperationException(message: "Required proof value is null"));
        string file = Path.Combine(path1: directory, path2: "fixture.pass.proof.json");
        JsonNode result = (JsonNode.Parse(json: File.ReadAllText(path: file))
                ?? throw new System.InvalidOperationException(message: "Required proof value is null"));
        if (StringComparer.Ordinal.Equals(x: mode, y: "deleted-result"))
        {
            File.Delete(path: file);
        }

        if (StringComparer.Ordinal.Equals(x: mode, y: "deleted-log"))
        {
            File.Delete(path: Path.Combine(path1: directory, path2: "fixture.pass.subject.log"));
        }

        if (StringComparer.Ordinal.Equals(x: mode, y: "duplicate"))
        {
            File.Copy(sourceFileName: file, destFileName: Path.Combine(path1: directory,
                    path2: "duplicate.proof.json"));
        }

        if (StringComparer.Ordinal.Equals(x: mode, y: "nonce"))
        {
            result["nonce"] = "prior-run";
            File.WriteAllText(path: file, contents: result.ToJsonString());
        }

        if (StringComparer.Ordinal.Equals(x: mode, y: "stale"))
        {
            File.WriteAllText(path: file, contents: File.ReadAllText(path: Path.Combine(path1: ProofProtocol
                    .Root, path2: "prior.proof.json")));
        }

        if (StringComparer.Ordinal.Equals(x: mode, y: "source"))
        {
            File.AppendAllText(path: Path.Combine(path1: ProofProtocol.Root, path2: "approved.cs"),
                    contents: "// unauthorized change\n");
        }

        if (StringComparer.Ordinal.Equals(x: mode, y: "document"))
        {
            File.AppendAllText(path: Path.Combine(path1: ProofProtocol.Root, path2: "approved.md"),
                    contents: "Unauthorized change.\n");
        }
    }
}

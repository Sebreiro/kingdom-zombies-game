using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace KingdomZombies.Verification.Tests;
/// <summary>Writes per-case evidence carrying the current invocation identities and runs bounded Node
/// controls.</summary>
public static class ProofProtocol
{
    /// <summary>Gets the explicit proof checkout root, falling back to the current working directory.</summary>
    public static string Root => Environment.GetEnvironmentVariable(variable: "KZ_PROOF_ROOT") ?? Directory
            .GetCurrentDirectory();

    /// <summary>Writes the case log and nonce-bound proof result when a result directory is configured.</summary>
    public static void Record(string id, string diagnostic = "ASSERTION_PASSED", string location = "C# assertion",
            IReadOnlyList<string>? artifacts = null)
    {
        string? directory = Environment.GetEnvironmentVariable(variable: "KZ_PROOF_RESULT_DIRECTORY");
        if (directory is null)
        {
            return;
        }

        string log = Path.Combine(path1: directory, path2: id + ".subject.log");
        File.WriteAllText(path: log, contents: diagnostic + ": " + location + Environment.NewLine);
        var result = new
        {
            id,
            nonce = Environment.GetEnvironmentVariable(variable: "KZ_PROOF_NONCE"),
            input = Environment.GetEnvironmentVariable(variable: "KZ_PROOF_INPUT"),
            tool = Environment.GetEnvironmentVariable(variable: "KZ_PROOF_TOOL"),
            platform = Environment.GetEnvironmentVariable(variable: "KZ_PROOF_PLATFORM"),
            status = "pass",
            diagnostic,
            location,
            prerequisites = new[]
            {
                "build",
                "discovery",
                "execution"
            },
            evidence = new[] { log }.Concat(second: artifacts ?? []).Select(selector: path => Path.GetFileName(
                    path: path))
                    .ToArray(),
        };
        File.WriteAllText(path: Path.Combine(path1: directory, path2: id + ".proof.json"),
                contents: JsonSerializer.Serialize(value: result));
    }

    /// <summary>Runs a Node script with captured output and a five-second deadline, killing its process tree
    /// on timeout.</summary>
    public static (int Exit, string Output) Node(string script, string? workingDirectory = null)
    {
        var start = new ProcessStartInfo(fileName: Environment.GetEnvironmentVariable(variable: "KZ_PROOF_NODE")
                ?? "node")
        {
            WorkingDirectory = workingDirectory ?? Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add(item: "-e");
        start.ArgumentList.Add(item: script);
        using Process process = Process.Start(startInfo: DotnetLaunch.Configure(start: start)) ?? throw new
                InvalidOperationException(
                        message: "Node failed to start");
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(milliseconds: 5000))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            throw new TimeoutException(message: "Controlled Node child exceeded 5 seconds");
        }

        return (process.ExitCode, output.GetAwaiter().GetResult() + error.GetAwaiter().GetResult());
    }
}

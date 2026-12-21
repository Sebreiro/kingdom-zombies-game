using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace KingdomZombies.Verification.Tests;
/// <summary>Runs bounded child processes with the isolated workspace environment.</summary>
internal static class ChildProcess
{
    /// <summary>Runs a bounded SDK or inventory query in an explicit root.</summary>
    internal static (int Exit, string Output) RunAt(string root, string[] arguments, string executable = "dotnet")
    {
        var start = new ProcessStartInfo(fileName: executable)
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (string name in start.Environment.Keys.ToArray())
        {
            if (name.StartsWith(value: "MSBUILD", comparisonType: StringComparison.OrdinalIgnoreCase)
                    || name.StartsWith(value: "COR_", comparisonType: StringComparison.OrdinalIgnoreCase)
                    || name.StartsWith(value: "CORECLR_", comparisonType: StringComparison.OrdinalIgnoreCase))
            {
                start.Environment.Remove(key: name);
            }
        }

        WorkspacePaths.Isolate(start: start);
        start.Environment[key: "MSBUILDDISABLENODEREUSE"] = "1";
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(item: argument);
        }

        using Process child = Process.Start(startInfo: DotnetLaunch.Configure(start: start))
                ?? throw new InvalidOperationException(message: "CHILD_PROCESS: child failed to start");
        Task<string> output = child.StandardOutput.ReadToEndAsync();
        Task<string> error = child.StandardError.ReadToEndAsync();
        if (!child.WaitForExit(milliseconds: 60000))
        {
            child.Kill(entireProcessTree: true);
            child.WaitForExit();
            throw new TimeoutException(message: "CHILD_PROCESS: child exceeded 60 seconds");
        }

        string text = output.GetAwaiter().GetResult() + error.GetAwaiter().GetResult();
        string logs = WorkspacePaths.TempFolder;
        Directory.CreateDirectory(path: logs);
        File.WriteAllText(path: Path.Combine(path1: logs, path2: "child-" + Guid.NewGuid().ToString(format: "N")
                + ".log"), contents: text);
        return (child.ExitCode, text);
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KingdomZombies.Verification.Tests;
/// <summary>Discovers tracked and newly authored repository files.</summary>
internal static class RepositoryFiles
{
    /// <summary>Unions tracked and newly authored files, with a scoped isolated-fixture fallback.</summary>
    internal static IEnumerable<string> Discover(string root, string pattern)
    {
        if (Directory.Exists(path: Path.Combine(path1: root, path2: ".git"))
                || File.Exists(path: Path.Combine(path1: root, path2: ".git")))
        {
            (int Exit, string Output) tracked = ChildProcess.RunAt(root: root, executable: "git",
                    arguments: ["ls-files", "--cached", "--others", "--exclude-standard", "--", pattern]);
            if (tracked.Exit != 0)
            {
                throw new InvalidDataException(message: "REPOSITORY_FILES: inventory " + tracked.Output);
            }

            return tracked.Output.Split(separator: '\n', options: StringSplitOptions.RemoveEmptyEntries)
                    .Select(selector: path => path.TrimEnd(trimChar: '\r'));
        }

        return Directory.EnumerateFiles(path: root, searchPattern: pattern,
                searchOption: SearchOption.AllDirectories)
                .Select(selector: path => Relative(root: root, path: path)).Where(predicate: path => !path.Split(
                        separator: '/').Any(predicate: part => part is "obj" or "bin" or ".godot" or ".phase1"
                                or ".local" or ".codex" or ".agents" or ".git"));
    }

    private static string Relative(string root, string path)
    {
        return Path.GetRelativePath(relativeTo: root, path: path).Replace(oldChar: '\\', newChar: '/');
    }
}

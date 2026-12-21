using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KingdomZombies.Verification.Tests;
/// <summary>
/// Finds runtime source files by project and type or file name in any subfolder, so moving a runtime file into a
/// feature folder changes no verification test. Results are checkout-relative with <c>/</c> separators and sorted
/// ordinally; Godot's <c>.godot</c> folder and the <c>bin</c> and <c>obj</c> build folders are never searched.
/// </summary>
internal static class RuntimeSources
{
    /// <summary>Lists every file of the project whose name up to its first dot is the type name (MA0048).</summary>
    internal static IReadOnlyList<string> Declaring(string project, string typeName, string? root = null)
    {
        string[] files = [.. Files(project: project, folder: "", root: root).Where(predicate: file =>
                StringComparer.Ordinal.Equals(x: TypeOf(file: file), y: typeName))];
        return files.Length > 0 ? files
                : throw new InvalidDataException(message: "RUNTIME_TYPE_UNKNOWN " + project + " " + typeName);
    }

    /// <summary>Returns the one file of the project with exactly this name, wherever it lies.</summary>
    internal static string File(string project, string fileName, string? root = null)
    {
        string[] files = [.. Files(project: project, folder: "", root: root).Where(predicate: file =>
                StringComparer.Ordinal.Equals(x: Path.GetFileName(path: file), y: fileName))];
        return files.Length switch
        {
            0 => throw new InvalidDataException(message: "RUNTIME_FILE_UNKNOWN " + project + " " + fileName),
            1 => files[0],
            _ => throw new InvalidDataException(message: "RUNTIME_FILE_AMBIGUOUS " + project + " " + fileName + ": "
                    + string.Join(separator: ", ", value: files)),
        };
    }

    /// <summary>Lists every C# file under a project folder, all subfolders included; an empty folder means the
    /// whole project.</summary>
    internal static IReadOnlyList<string> Files(string project, string folder, string? root = null)
    {
        if (!_projects.Contains(value: project, comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "RUNTIME_PROJECT_UNKNOWN " + project);
        }

        string checkout = root ?? ProofProtocol.Root;
        string start = Path.Combine(path1: checkout, path2: "src/godot-game", path3: project, path4: folder);
        if (!Directory.Exists(path: start))
        {
            throw new InvalidDataException(message: "RUNTIME_FOLDER_UNKNOWN " + project + " " + folder);
        }

        var files = new List<string>();
        Collect(directory: start, files: files);
        return [.. files.Select(selector: file => Path.GetRelativePath(relativeTo: checkout, path: file).Replace(
                oldChar: '\\', newChar: '/')).Order(comparer: StringComparer.Ordinal)];
    }

    private static readonly string[] _projects = ["core", "game", "multiplayer-abstractions"];
    private static readonly string[] _skipped = [".godot", "bin", "obj"];

    private static void Collect(string directory, List<string> files)
    {
        files.AddRange(collection: Directory.EnumerateFiles(path: directory).Where(predicate: file =>
                file.EndsWith(value: ".cs", comparisonType: StringComparison.Ordinal)));
        foreach (string child in Directory.EnumerateDirectories(path: directory).Where(predicate: child =>
                !_skipped.Contains(value: Path.GetFileName(path: child), comparer: StringComparer.Ordinal)))
        {
            Collect(directory: child, files: files);
        }
    }

    private static string TypeOf(string file)
    {
        string name = Path.GetFileName(path: file);
        int dot = name.IndexOf(value: '.', comparisonType: StringComparison.Ordinal);
        return dot < 0 ? name : name[..dot];
    }
}

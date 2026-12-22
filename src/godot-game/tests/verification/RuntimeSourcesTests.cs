using System;
using System.IO;
using System.Linq;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;
/// <summary>
/// Proves the path-free runtime source lookup on a temporary tree: files are found in any subfolder, every part of
/// a type is returned, build output is skipped and unknown or ambiguous names fail loudly instead of reading nothing.
/// </summary>
[Trait("Tier", "1")]
public sealed class RuntimeSourcesTests
{
    /// <summary>A type is found in a subfolder with every part file, and only files named by that type.</summary>
    [Fact]
    public void Declaring_SubfolderParts_ReturnsEveryPartSorted()
    {
        WithTree(check: root =>
        {
            RuntimeSources.Declaring(project: "core", typeName: "Duty", root: root).ShouldBe(expected:
                    ["src/godot-game/core/camp/Duty.Hunt.cs", "src/godot-game/core/camp/duty/Duty.cs"]);
            RuntimeSources.Declaring(project: "core", typeName: "Plain", root: root).ShouldBe(
                    expected: ["src/godot-game/core/Plain.cs"]);
            RuntimeSources.Declaring(project: "multiplayer-abstractions", typeName: "Port", root: root).ShouldBe(
                    expected: ["src/godot-game/multiplayer-abstractions/Port.cs"]);
        });
    }

    /// <summary>A type with no file, or only files in skipped build folders, is unknown.</summary>
    [Fact]
    public void Declaring_UnknownOrSkippedType_Throws()
    {
        WithTree(check: root =>
        {
            Should.Throw<InvalidDataException>(actual: () => RuntimeSources.Declaring(project: "core",
                    typeName: "Missing", root: root)).Message.ShouldBe(expected: "RUNTIME_TYPE_UNKNOWN core Missing");
            Should.Throw<InvalidDataException>(actual: () => RuntimeSources.Declaring(project: "core",
                    typeName: "Built", root: root)).Message.ShouldBe(expected: "RUNTIME_TYPE_UNKNOWN core Built");
            Should.Throw<InvalidDataException>(actual: () => RuntimeSources.Declaring(project: "game",
                    typeName: "Duty", root: root)).Message.ShouldBe(expected: "RUNTIME_TYPE_UNKNOWN game Duty");
        });
    }

    /// <summary>An exact file name is found in any subfolder; unknown and repeated names fail.</summary>
    [Fact]
    public void File_ExactName_FindsOneFileOrThrows()
    {
        WithTree(check: root =>
        {
            RuntimeSources.File(project: "core", fileName: "Duty.Hunt.cs", root: root).ShouldBe(
                    expected: "src/godot-game/core/camp/Duty.Hunt.cs");
            RuntimeSources.File(project: "game", fileName: "Scene.cs", root: root).ShouldBe(
                    expected: "src/godot-game/game/foundation/Scene.cs");
            Should.Throw<InvalidDataException>(actual: () => RuntimeSources.File(project: "core",
                    fileName: "duty.cs", root: root)).Message.ShouldBe(expected: "RUNTIME_FILE_UNKNOWN core duty.cs");
            Should.Throw<InvalidDataException>(actual: () => RuntimeSources.File(project: "core",
                    fileName: "Built.cs", root: root)).Message.ShouldBe(expected: "RUNTIME_FILE_UNKNOWN core Built.cs");
            Should.Throw<InvalidDataException>(actual: () => RuntimeSources.File(project: "core",
                    fileName: "Twin.cs", root: root)).Message.ShouldBe(expected: "RUNTIME_FILE_AMBIGUOUS core Twin.cs: "
                            + "src/godot-game/core/left/Twin.cs, src/godot-game/core/right/Twin.cs");
        });
    }

    /// <summary>A folder scan includes every subfolder and skips build output and non-C# files.</summary>
    [Fact]
    public void Files_Folder_IncludesSubfoldersAndSkipsBuildOutput()
    {
        WithTree(check: root =>
        {
            RuntimeSources.Files(project: "core", folder: "camp", root: root).ShouldBe(expected:
                    ["src/godot-game/core/camp/Duty.Hunt.cs", "src/godot-game/core/camp/duty/Duty.cs"]);
            RuntimeSources.Files(project: "core", folder: "", root: root).ShouldBe(expected:
                    ["src/godot-game/core/Plain.cs", "src/godot-game/core/camp/Duty.Hunt.cs",
                        "src/godot-game/core/camp/duty/Duty.cs", "src/godot-game/core/left/Twin.cs",
                        "src/godot-game/core/right/Twin.cs"]);
            RuntimeSources.Files(project: "game", folder: "", root: root).ShouldBe(
                    expected: ["src/godot-game/game/foundation/Scene.cs"]);
            Should.Throw<InvalidDataException>(actual: () => RuntimeSources.Files(project: "core", folder: "absent",
                    root: root)).Message.ShouldBe(expected: "RUNTIME_FOLDER_UNKNOWN core absent");
            Should.Throw<InvalidDataException>(actual: () => RuntimeSources.Files(project: "tools", folder: "",
                    root: root)).Message.ShouldBe(expected: "RUNTIME_PROJECT_UNKNOWN tools");
        });
    }

    /// <summary>The checkout's own scene root resolves, and no game scan reaches Godot's generated folder.</summary>
    [Fact]
    public void Files_Checkout_ResolvesSceneRootWithoutGeneratedFolder()
    {
        RuntimeSources.File(project: "game", fileName: "InspectionRoot.cs").ShouldBe(
                expected: "src/godot-game/game/inspection/InspectionRoot.cs");
        string[] files = [.. RuntimeSources.Files(project: "game", folder: "")];
        files.ShouldNotBeEmpty();
        files.ShouldAllBe(elementPredicate: file => file.StartsWith(value: "src/godot-game/game/",
                comparisonType: StringComparison.Ordinal) && !file.Contains(value: "/.godot/",
                        comparisonType: StringComparison.Ordinal) && file.EndsWith(value: ".cs",
                                comparisonType: StringComparison.Ordinal));
        files.ShouldBe(expected: files.Order(comparer: StringComparer.Ordinal));
    }

    private static void WithTree(Action<string> check)
    {
        string root = WorkspacePaths.Temp(purpose: "runtime-sources-" + Guid.NewGuid().ToString(format: "N"));
        string[] files = ["src/godot-game/core/Plain.cs", "src/godot-game/core/PlainNotes.txt",
            "src/godot-game/core/camp/Duty.Hunt.cs", "src/godot-game/core/camp/duty/Duty.cs",
            "src/godot-game/core/camp/DutyRoster.cs.txt", "src/godot-game/core/left/Twin.cs",
            "src/godot-game/core/right/Twin.cs", "src/godot-game/core/bin/Built.cs",
            "src/godot-game/core/obj/Debug/Built.cs", "src/godot-game/core/camp/.godot/Built.cs",
            "src/godot-game/game/foundation/Scene.cs", "src/godot-game/game/.godot/mono/Duty.cs",
            "src/godot-game/multiplayer-abstractions/Port.cs", "src/godot-game/tools/Duty.cs"];
        try
        {
            foreach (string file in files)
            {
                string path = Path.Combine(path1: root, path2: file);
                _ = Directory.CreateDirectory(path: Path.GetDirectoryName(path: path)
                        ?? throw new InvalidDataException(message: file));
                File.WriteAllText(path: path, contents: "// " + file + "\n");
            }

            check(obj: root);
        }
        finally
        {
            Directory.Delete(path: root, recursive: true);
        }
    }
}

using System.Diagnostics;
using System.IO;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;
/// <summary>Proves the environment <see cref="WorkspacePaths.Isolate"/> hands to a child process.</summary>
[Trait("Tier", "1")]
public sealed class WorkspacePathsTests
{
    /// <summary>
    /// A child that gets this checkout's CLI home never lets the .NET first run add that home's tools folder to the
    /// user <c>PATH</c> or create a development certificate, even when the parent environment asks for both.
    /// </summary>
    [Fact]
    public void Isolate_ParentAllowsFirstRunChanges_TurnsThemOff()
    {
        var start = new ProcessStartInfo(fileName: "dotnet");
        start.Environment[key: "DOTNET_ADD_GLOBAL_TOOLS_TO_PATH"] = "1";
        start.Environment[key: "DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "true";
        start.Environment[key: "DOTNET_NOLOGO"] = "0";

        WorkspacePaths.Isolate(start: start);

        start.Environment[key: "DOTNET_CLI_HOME"].ShouldBe(expected: Path.Combine(path1: ProofProtocol.Root,
                path2: ".local", path3: "temp", path4: "cli-home"));
        start.Environment[key: "DOTNET_ADD_GLOBAL_TOOLS_TO_PATH"].ShouldBe(expected: "0");
        start.Environment[key: "DOTNET_GENERATE_ASPNET_CERTIFICATE"].ShouldBe(expected: "false");
        start.Environment[key: "DOTNET_NOLOGO"].ShouldBe(expected: "1");
    }
}

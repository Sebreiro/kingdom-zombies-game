using System.IO;
using Godot;
#if DEBUG
using KingdomZombies.Foundation.Automation;
#endif

namespace KingdomZombies.Foundation;

/// <summary>Names the places of this computer that the game uses. A debug build lets a test choose its own.</summary>
internal static class RootPlaces
{
    /// <summary>Gets the folder of everything the game keeps on this computer: the profiles and the settings.</summary>
    internal static string ProfileDirectory()
    {
        string directory = Path.Combine(path1: OS.GetUserDataDir(), path2: "profiles");
#if DEBUG
        directory = System.Environment.GetEnvironmentVariable(variable: "KZ_PROFILE_ROOT") ?? directory;
#endif
        return directory;
    }

    /// <summary>Gets the port a host listens on.</summary>
    internal static int Port()
    {
#if DEBUG
        return FoundationAutomation.Port(fallback: 47778);
#else
        return 47778;
#endif
    }
}

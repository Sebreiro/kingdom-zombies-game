using System;
using System.IO;
using Godot;
#if DEBUG
using KingdomZombies.Foundation.Automation;
#endif
using KingdomZombies.Foundation.Network;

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

    /// <summary>Gets the folder of the saves of all runs. It need not be there yet.</summary>
    internal static string SaveDirectory()
    {
        string directory = OS.GetUserDataDir();
#if DEBUG
        directory = System.Environment.GetEnvironmentVariable(variable: "KZ_PROFILE_ROOT") ?? directory;
#endif
        return Path.Combine(path1: directory, path2: "saves");
    }

    /// <summary>
    /// Gets the release of this game, which every save names. A project without one is a mistake of the build.
    /// </summary>
    internal static string Release()
    {
        string release = ProjectSettings.GetSetting(name: "application/config/version").AsString();
        return release.Length > 0 ? release : throw new InvalidOperationException(message: "GAME_RELEASE_MISSING");
    }

    /// <summary>
    /// Gets the time of the last change of a file in Unix seconds, or 0 when it cannot be read. It touches no node, so
    /// a worker may call it.
    /// </summary>
    internal static long Modified(string path)
    {
        return (long)Godot.FileAccess.GetModifiedTime(file: path);
    }

    /// <summary>
    /// Writes Unix seconds as the local time, for example 2026-12-28 14:05. The shift of today is used for every time,
    /// because the engine knows no other one.
    /// </summary>
    internal static string LocalTime(long seconds)
    {
        long shift = Time.GetTimeZoneFromSystem()["bias"].AsInt64() * 60;
        return Time.GetDatetimeStringFromUnixTime(unixTimeVal: seconds + shift, useSpace: true)[..^3];
    }

    /// <summary>Gets the port a host listens on.</summary>
    internal static int Port()
    {
#if DEBUG
        return FoundationAutomation.Port(fallback: FoundationEndpoint.DefaultPort);
#else
        return FoundationEndpoint.DefaultPort;
#endif
    }
}

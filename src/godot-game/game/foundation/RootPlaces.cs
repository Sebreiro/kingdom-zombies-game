using System;
using System.IO;
using Godot;
#if DEBUG
using KingdomZombies.Foundation.Automation;
#endif
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Setup;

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
    /// Reads which game this player runs. Without a readable list of the content it is null, and the log names the
    /// cause: a run alone still works, but nobody can host or join.
    /// </summary>
    internal static PeerVersion? OwnVersion()
    {
        try
        {
            byte[] index = Godot.FileAccess.GetFileAsBytes(path: ContentIdentity.IndexPath);
            var own = new PeerVersion
            {
                Protocol = FoundationProtocol.Version,
                Release = Release(),
                Content = ContentIdentity.Of(packIndex: index),
            };
            return own.Valid ? own : throw new InvalidDataException(message: "GAME_RELEASE_FORM");
        }
        catch (Exception error) when (error is InvalidDataException or InvalidOperationException)
        {
            GD.Print(what: "No LAN sessions: " + error.Message);
            return null;
        }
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
    /// Writes Unix seconds as the local time of that moment, for example 2026-12-28 14:05.
    /// </summary>
    internal static string LocalTime(long seconds)
    {
        long shift = LocalClock.Shift(seconds: seconds, zone: TimeZoneInfo.Local);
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

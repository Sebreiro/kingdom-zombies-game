#if DEBUG
using System;
using System.IO;
using System.Threading;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// Lets a driver stop a save in its middle, so that it can kill the game there. The driver puts the name of a stop into
/// <c>save.hold</c>, waits for <c>save.held</c>, and lets the save go on with <c>save.go</c>. It writes each file under
/// another name and renames it, so nobody reads half a file. A release build has none of this.
/// </summary>
internal sealed class SaveHold
{
    /// <summary>
    /// Uses this folder for the talk with the driver. Without an answer a save goes on after about
    /// <paramref name="longest"/>: the wait counts its looks and reads no clock.
    /// </summary>
    internal SaveHold(string directory, TimeSpan longest)
    {
        _request = Path.Combine(path1: directory, path2: "save.hold");
        _answer = Path.Combine(path1: directory, path2: "save.held");
        _release = Path.Combine(path1: directory, path2: "save.go");
        _looks = (int)(longest.TotalMilliseconds / LookMilliseconds) + 1;
    }

    /// <summary>Gets the stop for the folder of a test run, or null when the game does not run in one.</summary>
    internal static Action<string>? Open()
    {
        return FoundationObservationScope.Directory() is { } directory ? new SaveHold(directory: directory,
                longest: TimeSpan.FromSeconds(seconds: 60)).At : null;
    }

    /// <summary>Waits here when the driver asks for this stop. Only the worker of a save calls it.</summary>
    internal void At(string point)
    {
        if (!File.Exists(path: _request) || !StringComparer.Ordinal.Equals(x: File.ReadAllText(
                path: _request).Trim(), y: point))
        {
            return;
        }

        File.Delete(path: _request);
        File.Delete(path: _release);
        string draft = _answer + ".new";
        File.WriteAllText(path: draft, contents: point);
        File.Move(sourceFileName: draft, destFileName: _answer, overwrite: true);
        for (int look = 0; look < _looks && !File.Exists(path: _release); look++)
        {
            _ = _never.Wait(millisecondsTimeout: LookMilliseconds);
        }

        File.Delete(path: _answer);
        File.Delete(path: _release);
    }

    private const int LookMilliseconds = 20;
    private static readonly ManualResetEventSlim _never = new(initialState: false);
    private readonly string _request;
    private readonly string _answer;
    private readonly string _release;
    private readonly int _looks;
}
#endif

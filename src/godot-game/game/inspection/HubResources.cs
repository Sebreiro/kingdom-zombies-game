using System;
using System.Collections.Generic;

namespace KingdomZombies.Inspection;

/// <summary>
/// Keeps the managed wrapper of every resource an inspection hub session loads reachable until that session ends.
/// A reachable wrapper is never finalized while Godot hands its cached native resource to a later selection. This is
/// the workaround for the item preview managed handle failure in docs/workflow/engine-defects.md. When the last
/// session ends it disposes the wrappers itself, on the main thread, then collects and waits for the finalizers of
/// everything the hub left to the garbage collector. A texture whose last reference a finalizer releases later,
/// while the engine shuts down, is reported as leaked when the process exits (the hub exit texture leak on the same
/// page). Outside a hub session it retains nothing.
/// </summary>
internal static class HubResources
{
    /// <summary>Gets whether a hub session is open. The run screens then keep to the packaged fonts.</summary>
    internal static bool IsOpen => _sessions > 0;

    /// <summary>Starts retention for one hub session.</summary>
    internal static void Open()
    {
        _sessions++;
    }

    /// <summary>
    /// Ends one hub session. Ending the last open session disposes and releases every wrapper, then runs a blocking
    /// collection and waits for the finalizers.
    /// </summary>
    internal static void Close()
    {
        if (_sessions == 0)
        {
            return;
        }

        _sessions--;
        if (_sessions == 0)
        {
            foreach (object resource in _held)
            {
                (resource as IDisposable)?.Dispose();
            }

            _held.Clear();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    /// <summary>Returns the loaded resource unchanged and retains it while a hub session is open.</summary>
    internal static T? Keep<T>(T? resource)
            where T : class
    {
        if (resource is not null && _sessions > 0)
        {
            _held.Add(item: resource);
        }

        return resource;
    }

    private static readonly HashSet<object> _held = new(comparer: ReferenceEqualityComparer.Instance);
    private static int _sessions;
}

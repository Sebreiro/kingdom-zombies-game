using System;
using System.Collections.Generic;

namespace KingdomZombies.Inspection;

/// <summary>
/// Keeps the managed wrapper of every resource an inspection hub session loads reachable until that session ends.
/// A reachable wrapper is never finalized while Godot hands its cached native resource to a later selection. This is
/// the workaround for the item preview managed handle failure in docs/workflow/engine-defects.md. When the last
/// session ends it disposes the wrappers itself, on the main thread. A wrapper left to the garbage collector frees
/// its texture from the finalizer thread, and a texture freed there after the last drawn frame is reported as leaked
/// when the process exits (the hub exit texture leak on the same page). Outside a hub session it retains nothing.
/// </summary>
internal static class HubResources
{
    /// <summary>Starts retention for one hub session.</summary>
    internal static void Open()
    {
        _sessions++;
    }

    /// <summary>Ends one hub session; ending the last open session disposes and releases every wrapper.</summary>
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

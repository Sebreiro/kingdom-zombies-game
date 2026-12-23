using System;
using Godot;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>Owns the screen of a lost run, the node <c>DefeatScreen</c>.</summary>
internal sealed class DefeatScreen : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
    }

    internal DefeatScreen(SurfaceContext context)
    {
        _context = context;
    }

    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
    }

    /// <summary>Takes a raw event before the panels; true ends the event.</summary>
    internal bool Route(InputEvent input)
    {
        _context.Gateway.RequireThread();
        return false;
    }

    internal void Reset()
    {
        _context.Gateway.RequireThread();
    }

    private readonly SurfaceContext _context;
}

using System;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>Owns the minimap at the bottom edge, the node <c>MapStrip</c>.</summary>
internal sealed class MapStrip : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
    }

    internal MapStrip(SurfaceContext context)
    {
        _context = context;
    }

    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
    }

    internal void Reset()
    {
        _context.Gateway.RequireThread();
    }

    private readonly SurfaceContext _context;
}

using System;
using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>Owns the pictures of the portals in the world.</summary>
internal sealed class PortalView : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
    }

    internal PortalView(SurfaceContext context)
    {
        _context = context;
    }

    /// <summary>Gets one row for each drawn portal.</summary>
    internal ImmutableArray<PortalReport> Report { get; } = [];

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

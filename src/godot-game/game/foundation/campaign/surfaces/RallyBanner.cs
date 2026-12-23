using System;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>Owns the banners of the rally points in the world.</summary>
internal sealed class RallyBanner : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
    }

    internal RallyBanner(SurfaceContext context)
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

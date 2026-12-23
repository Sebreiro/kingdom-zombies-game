using System;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>Owns the sky behind the world.</summary>
internal sealed class BackdropView : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
    }

    internal BackdropView(SurfaceContext context)
    {
        _context = context;
    }

    /// <summary>Gets the body in the sky.</summary>
    internal SkyReport Report { get; } = new();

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

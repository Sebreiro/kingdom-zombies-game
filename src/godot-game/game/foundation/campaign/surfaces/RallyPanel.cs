using System;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>Owns the prompt of the rally point, the node <c>RallyPanel</c>.</summary>
internal sealed class RallyPanel : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
    }

    internal RallyPanel(SurfaceContext context)
    {
        _context = context;
    }

    /// <summary>Gets the prompt that shows, or null.</summary>
    internal RallyReport? Report { get; }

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

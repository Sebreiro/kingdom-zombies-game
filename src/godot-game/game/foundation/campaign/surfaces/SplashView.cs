using System;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>Owns the pictures of spit, splashes, bursts and stains in the world.</summary>
internal sealed class SplashView : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
    }

    internal SplashView(SurfaceContext context)
    {
        _context = context;
    }

    /// <summary>Gets how many effects are drawn.</summary>
    internal EffectReport Report { get; } = new();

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

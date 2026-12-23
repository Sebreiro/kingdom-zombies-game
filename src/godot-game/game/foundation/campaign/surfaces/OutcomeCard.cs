using System;
using Godot;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>Owns the victory card, the node <c>OutcomeCard</c>.</summary>
internal sealed class OutcomeCard : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
    }

    internal OutcomeCard(SurfaceContext context)
    {
        _context = context;
    }

    /// <summary>Gets the shown outcome, for the card and for the defeat screen.</summary>
    internal OutcomeReport Report { get; } = new();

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

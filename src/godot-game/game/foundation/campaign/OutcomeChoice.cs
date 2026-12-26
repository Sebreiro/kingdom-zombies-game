using System;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Carries out what a player chose at the end of a run. A new run waits until the old session is closed: a host stays
/// for a moment so its guests can confirm the end, and until then it holds the port.
/// </summary>
internal sealed class OutcomeChoice
{
    /// <summary>Takes the two ways out.</summary>
    /// <param name="leave">Leaves the present run and shows the menu.</param>
    /// <param name="start">Starts a new run, as a host or alone.</param>
    internal OutcomeChoice(Action leave, Action<bool> start)
    {
        _leave = leave;
        _start = start;
    }

    /// <summary>
    /// Gets whether a chosen new run waits for the old session to close. The start menu shows in that time, and one of
    /// its buttons lies where New run was, so no click and no key may reach it.
    /// </summary>
    internal bool Waits => _next.HasValue;

    /// <summary>
    /// Gets whether the leave question comes first. A victory ends no play, so leaving asks as usual. After a defeat
    /// there is nothing left to lose.
    /// </summary>
    internal static bool AsksFirst(CampaignRequest request, bool defeated)
    {
        return request is CampaignRequest.MainMenu && !defeated;
    }

    /// <summary>
    /// Runs once per frame. Both requests leave at once. A new run starts in the first later frame in which the old
    /// session is closed, in the same mode. It never starts after the player began something else.
    /// </summary>
    /// <param name="request">What the screen asked for in this frame.</param>
    /// <param name="hosting">Whether the present run is a LAN session of this player.</param>
    /// <param name="closed">Whether no old session is still closing.</param>
    /// <param name="busy">Whether a session exists or the join screen shows.</param>
    internal void Step(CampaignRequest request, bool hosting, bool closed, bool busy)
    {
        if (request is not CampaignRequest.None)
        {
            _next = request is CampaignRequest.NewRun ? hosting : null;
            _leave();
        }
        else if (busy)
        {
            _next = null;
        }
        else if (closed && _next is { } host)
        {
            _next = null;
            _start(obj: host);
        }
    }

    private readonly Action _leave;
    private readonly Action<bool> _start;

    /// <summary>The mode of the run that waits to start, or null.</summary>
    private bool? _next;
}

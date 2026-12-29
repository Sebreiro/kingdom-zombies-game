using System;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Carries out what a player chose at the end of a run. A new run and the list of the saves wait until the old session
/// is closed: a host stays for a moment so its guests can confirm the end, and until then it holds the port.
/// </summary>
internal sealed class OutcomeChoice
{
    /// <summary>Takes the three ways out.</summary>
    /// <param name="leave">Leaves the present run and shows the menu.</param>
    /// <param name="start">Starts a new run, as a host or alone.</param>
    /// <param name="load">Opens the Load screen.</param>
    internal OutcomeChoice(Action leave, Action<bool> start, Action load)
    {
        _leave = leave;
        _start = start;
        _load = load;
    }

    /// <summary>
    /// Gets whether the choice waits for the old session to close. The start menu shows in that time, and some of its
    /// buttons lie where those of the defeat were, so no click and no key may reach them.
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
    /// Runs once per frame. Every request leaves at once. A new run in the same mode or the Load screen follows in the
    /// first later frame in which the old session is closed, and never after the player began something else.
    /// </summary>
    /// <param name="request">What the screen asked for in this frame.</param>
    /// <param name="hosting">Whether the present run is a LAN session of this player.</param>
    /// <param name="closed">Whether no old session is still closing.</param>
    /// <param name="busy">Whether a session exists or another start screen shows.</param>
    internal void Step(CampaignRequest request, bool hosting, bool closed, bool busy)
    {
        if (request is not CampaignRequest.None)
        {
            _next = request is CampaignRequest.MainMenu ? null : (request, hosting);
            _leave();
        }
        else if (busy)
        {
            _next = null;
        }
        else if (closed && _next is { } next)
        {
            _next = null;
            if (next.request is CampaignRequest.LoadSave)
            {
                _load();
            }
            else
            {
                _start(obj: next.hosting);
            }
        }
    }

    private readonly Action _leave;
    private readonly Action<bool> _start;
    private readonly Action _load;

    /// <summary>What waits, with the mode of the lost run, or null.</summary>
    private (CampaignRequest request, bool hosting)? _next;
}

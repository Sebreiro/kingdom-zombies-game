using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Holds what the prompt of the rally offers now, and gives the command that E sends.</summary>
internal sealed class RallyPrompt
{
    internal RallyPrompt(FoundationCampCopy copy)
    {
        _copy = copy;
    }

    /// <summary>Follows the offer of one frame, or null away from a rally.</summary>
    internal void Observe(RallyOfferView? offer, long now)
    {
        _offer = offer;
    }

    /// <summary>Gets the shown prompt, or null away from a rally.</summary>
    internal RallyView? Show(long now)
    {
        return _offer is { } offer ? RallyText.View(copy: _copy, offer: offer) : null;
    }

    /// <summary>Gets the shown command, or null when E can do nothing.</summary>
    internal CampWindowTerms? Press(long now)
    {
        return Show(now: now)?.CanPress == true ? _offer?.Terms() : null;
    }

    private readonly FoundationCampCopy _copy;
    private RallyOfferView? _offer;
}

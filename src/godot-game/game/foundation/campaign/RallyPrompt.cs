using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Holds what the prompt of the rally offers now, and gives the command that E sends.</summary>
internal sealed class RallyPrompt
{
    /// <summary>Gets the shown offer, or null away from a rally.</summary>
    internal RallyOfferView? Offer { get; private set; }

    /// <summary>Follows the offer of one frame.</summary>
    internal void Observe(RallyOfferView? offer, long now)
    {
        Offer = offer;
    }

    /// <summary>Gets the shown command, or null when E can do nothing.</summary>
    internal CampWindowTerms? Press(long now)
    {
        return Offer is { CanSend: true } offer ? offer.Terms() : null;
    }
}

using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// What the main menu offers about a run that did not end normally. The day is called SavedDay, because the record of a
/// guest may not name a fact of the campaign.
/// </summary>
internal sealed record RecoveryObservation
{
    /// <summary>Gets the name of the run.</summary>
    [JsonInclude]
    internal required string Run { get; init; }

    /// <summary>Gets the day of the save that is offered.</summary>
    [JsonInclude]
    internal required int SavedDay { get; init; }

    /// <summary>Gets the number of this save.</summary>
    [JsonInclude]
    internal required long Sequence { get; init; }

    /// <summary>Gets whether the run was hosted.</summary>
    [JsonInclude]
    internal required bool Hosted { get; init; }

    internal static RecoveryObservation? Of(RecoveryOffer? offer)
    {
        return offer is null ? null : new RecoveryObservation
        {
            Run = offer.Run,
            SavedDay = offer.Day,
            Sequence = offer.Entry.Sequence,
            Hosted = offer.Hosted,
        };
    }
}

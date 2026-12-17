using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds every text and enabled flag of the Food sales tab for one committed camp view.</summary>
internal sealed record CampQuoteView
{
    internal required string Heading { get; init; }
    internal required string StashMoney { get; init; }
    internal required ImmutableArray<CampQuoteFoodRow> Rows { get; init; }
    internal required string SellHeading { get; init; }
    internal required string InStash { get; init; }
    internal required string QuantityCaption { get; init; }
    internal required string QuantityText { get; init; }
    internal required bool FieldEnabled { get; init; }
    internal required CampQuoteStepper Decrease { get; init; }
    internal required CampQuoteStepper Increase { get; init; }
    internal required CampQuoteStepper Max { get; init; }
    internal required string UnitPrice { get; init; }
    internal required string Proceeds { get; init; }
    internal required string After { get; init; }
    internal required string Sell { get; init; }
    internal required bool SellEnabled { get; init; }
    internal required string Note { get; init; }
    internal required string? EmptyHeading { get; init; }
    internal required string? EmptyBody { get; init; }
    internal required string? Feedback { get; init; }
    internal required string? FeedbackId { get; init; }
}

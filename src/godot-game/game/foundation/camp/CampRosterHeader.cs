namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds the fixed D-09 header row (the recruit button, people and places, carried money) and its reason line.
/// </summary>
internal sealed record CampRosterHeader
{
    internal required string Recruit { get; init; }
    internal required bool RecruitEnabled { get; init; }
    internal required int Price { get; init; }
    internal required string Population { get; init; }
    internal required string Money { get; init; }
    internal required string Reason { get; init; }
    internal required string ReasonId { get; init; }
    internal required string? ResultId { get; init; }
}

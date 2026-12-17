namespace KingdomZombies.Core.Camp.People;

internal sealed class CampPeopleData
{
    public required long NextRecruitOrdinal { get; init; }
    public required CampActivityData[] Activities { get; init; }
    public required CampIntentData[] Intents { get; init; }
    public required CampReservationData[] Reservations { get; init; }
    public required string[] JobChanges { get; init; }
}

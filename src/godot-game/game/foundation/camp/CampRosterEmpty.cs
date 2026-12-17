namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the detail's empty state: nothing selected, or the selected survivor left the camp.</summary>
internal sealed record CampRosterEmpty
{
    internal CampRosterEmpty(string heading, string body)
    {
        Heading = heading;
        Body = body;
    }

    internal string Heading { get; init; }
    internal string Body { get; init; }
}

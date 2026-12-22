namespace KingdomZombies.Core.Campaign.Outcome;

/// <summary>The victory and the defeat of a run, each with its instant and its day.</summary>
internal sealed record CampaignOutcome
{
    public required long? VictoryAt { get; init; }
    public required int? VictoryDay { get; init; }

    /// <summary>The host chose to play on after the victory.</summary>
    public required bool Dismissed { get; init; }

    public required long? DefeatAt { get; init; }
    public required int? DefeatDay { get; init; }

    /// <summary>A cause of the defeat: the main building fell.</summary>
    public required bool MainDestroyed { get; init; }

    /// <summary>A cause of the defeat: nobody was left.</summary>
    public required bool NoSurvivors { get; init; }

    /// <summary>Gets the outcome of a run that is still open.</summary>
    internal static CampaignOutcome Open { get; } = new()
    {
        VictoryAt = null,
        VictoryDay = null,
        Dismissed = false,
        DefeatAt = null,
        DefeatDay = null,
        MainDestroyed = false,
        NoSurvivors = false,
    };
}

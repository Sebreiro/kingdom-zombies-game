using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Decides what a player sees at the end of a run: the victory card or the defeat screen, with its texts and the
/// buttons of the role. All of it comes from the published outcome, so everybody sees the same, also after a restore.
/// </summary>
internal static class OutcomeState
{
    internal static OutcomeView Of(CampaignViewFrame frame, FoundationCampCopy copy)
    {
        return frame.World is { VictoryShown: true, Outcome: { } victory }
                ? Victory(outcome: victory, frame: frame, copy: copy) : new OutcomeView();
    }

    /// <summary>Gets the text ID of a button.</summary>
    internal static string TextId(OutcomeButton button)
    {
        return button switch
        {
            OutcomeButton.Continue => "outcome.continue",
            OutcomeButton.NewRun => "outcome.new",
            _ => "outcome.main-menu",
        };
    }

    /// <summary>The card warns about living zombies, because play goes on around it. A guest cannot close it.</summary>
    private static OutcomeView Victory(OutcomeRow outcome, CampaignViewFrame frame, FoundationCampCopy copy)
    {
        return new OutcomeView
        {
            Card = true,
            Title = copy.Text(id: "campaign.victory.title"),
            Lines = [Dated(copy: copy, id: "campaign.victory.day", day: outcome.VictoryDay),
                copy.Text(id: "outcome.victory")],
            Note = !frame.Lan ? null : copy.Text(id: frame.Hosting ? "campaign.victory.host-note"
                    : "campaign.victory.guest-note"),
            Buttons = frame.Hosting ? [OutcomeButton.Continue, OutcomeButton.MainMenu] : [OutcomeButton.MainMenu],
            Day = outcome.VictoryDay,
        };
    }

    private static string Dated(FoundationCampCopy copy, string id, int? day)
    {
        return copy.Format(id: id, arguments: CampCopyArgument.Integer(name: "day", value: day ?? 0));
    }
}

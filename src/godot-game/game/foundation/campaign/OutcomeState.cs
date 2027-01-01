using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Decides what a player sees at the end of a run: the victory card or the defeat screen, with its texts and the
/// buttons of the role. All of it comes from the published outcome, so everybody sees the same, also after a restore.
/// </summary>
internal static class OutcomeState
{
    /// <summary>
    /// Gets the view of a frame. A defeat takes the place of the card, also when both are recorded. A frame without an
    /// end of the run gives an empty view.
    /// </summary>
    internal static OutcomeView Of(CampaignViewFrame frame, FoundationCampCopy copy)
    {
        return frame.World switch
        {
            { Defeated: true, Outcome: { } defeat } => Defeat(outcome: defeat, frame: frame, copy: copy),
            { VictoryShown: true, Outcome: { } victory } => Victory(outcome: victory, frame: frame, copy: copy),
            _ => new OutcomeView(),
        };
    }

    /// <summary>
    /// Follows the wait of the defeat screen. This client keeps the time at which it first saw the defeat; its buttons
    /// open 500 ms later, and not while a save is still <paramref name="held"/> by the disk. In the frame that opens
    /// them the first one gets the focus. A later world starts no new wait; only an empty start value does.
    /// </summary>
    internal static (long? seen, bool open, bool focus) Guard((long? seen, bool open) before, bool screen, long now,
            bool held)
    {
        long? seen = before.seen ?? (screen ? now : null);
        bool open = before.open || (!held && now - seen >= GuardTime);
        return (seen, open, open && !before.open);
    }

    /// <summary>
    /// Gets what a press asks the scene root for. A button that the view does not have, a closed guard and Continue,
    /// which goes to the host instead, ask for nothing.
    /// </summary>
    internal static CampaignRequest Request(OutcomeView view, OutcomeButton button, bool open)
    {
        return !open || !view.Buttons.Contains(item: button) ? CampaignRequest.None : button switch
        {
            OutcomeButton.MainMenu => CampaignRequest.MainMenu,
            OutcomeButton.NewRun => CampaignRequest.NewRun,
            OutcomeButton.LoadSave => CampaignRequest.LoadSave,
            _ => CampaignRequest.None,
        };
    }

    /// <summary>
    /// Gets the day of the defeat in the present world, or null while the run is not lost. Without a world the day
    /// stays: a guest loses the world together with its host.
    /// </summary>
    internal static int? DefeatDay(FoundationRunReadback? readback, int? before)
    {
        return readback?.World is not { } root ? before : root.ValueKind is JsonValueKind.Object
                && root.TryGetProperty(propertyName: "Outcome", value: out JsonElement outcome)
                && outcome.ValueKind is JsonValueKind.Object
                && outcome.TryGetProperty(propertyName: "DefeatDay", value: out JsonElement day)
                && day.ValueKind is JsonValueKind.Number && day.TryGetInt32(value: out int number) ? number : null;
    }

    /// <summary>
    /// Gets the menu text for a session that ended by itself. After a defeat a host that left first or was lost gives
    /// the day on which the camp fell; every other end keeps its <paramref name="usual"/> text. A host that ends the
    /// session says so. When it only fell silent, nobody knows whether it ended anything, and the text claims nothing.
    /// </summary>
    internal static string Farewell(SessionRefusal refusal, int? defeatDay, FoundationCampCopy copy, string usual)
    {
        string? id = refusal.Reason switch
        {
            SessionReason.HostEnded => "campaign.defeat.host-left",
            SessionReason.HostLost => "campaign.defeat.session-over",
            _ => null,
        };
        return defeatDay is null || id is null ? usual : Dated(copy: copy, id: id, day: defeatDay);
    }

    /// <summary>
    /// Gets whether a session that ended by itself broke off. A host that ends it, and every end after a defeat, is how
    /// a run may end, so the menu tells it without the colour of an error.
    /// </summary>
    internal static bool Breaks(SessionRefusal refusal, int? defeatDay)
    {
        return defeatDay is null && refusal.Reason is not SessionReason.HostEnded;
    }

    /// <summary>Gets the text ID of a button.</summary>
    internal static string TextId(OutcomeButton button)
    {
        return button switch
        {
            OutcomeButton.Continue => "outcome.continue",
            OutcomeButton.NewRun => "outcome.new",
            OutcomeButton.LoadSave => "outcome.load",
            _ => "outcome.main-menu",
        };
    }

    /// <summary>How long the buttons of the defeat screen wait.</summary>
    private const long GuardTime = 500;

    /// <summary>The screen names each true cause and an earlier victory. Only the owner of the run can go on.</summary>
    private static OutcomeView Defeat(OutcomeRow outcome, CampaignViewFrame frame, FoundationCampCopy copy)
    {
        (bool real, string name, string text)[] causes =
        [
            .. new[]
            {
                (real: outcome.MainDestroyed, name: "MainDestroyed", text: "campaign.defeat.main"),
                (real: outcome.NoSurvivors, name: "NoSurvivors", text: "campaign.defeat.survivors"),
            }.Where(predicate: cause => cause.real),
        ];
        ImmutableArray<string> earlier = outcome.VictoryAt is null ? [] : [Dated(copy: copy,
                id: "campaign.defeat.earlier-victory", day: outcome.VictoryDay)];
        ImmutableArray<string> next = frame.Hosting ? [copy.Text(id: "campaign.defeat.next")] : [];
        return new OutcomeView
        {
            Screen = true,
            Title = copy.Text(id: "campaign.defeat.title"),
            Lines = [Dated(copy: copy, id: "campaign.defeat.day", day: outcome.DefeatDay),
                .. causes.Select(selector: cause => copy.Text(id: cause.text)), .. earlier, .. next],
            Note = !frame.Lan ? null : copy.Text(id: frame.Hosting ? "campaign.defeat.host-note"
                    : "campaign.defeat.guest-note"),
            Buttons = frame.Hosting ? [OutcomeButton.NewRun, OutcomeButton.LoadSave, OutcomeButton.MainMenu]
                    : [OutcomeButton.MainMenu],
            Day = outcome.DefeatDay,
            Causes = [.. causes.Select(selector: cause => cause.name)],
            EarlierVictoryDay = outcome.VictoryAt is null ? null : outcome.VictoryDay,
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

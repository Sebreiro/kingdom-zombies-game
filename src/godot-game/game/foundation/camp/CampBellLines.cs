using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using Reader = KingdomZombies.Foundation.Camp.CampOrderReader;
using Sites = KingdomZombies.Foundation.Camp.FoundationCampSites;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Words the bell of the main building (specification 17.9, Bell): the button, the line under it and the terms of a
/// ring. The alarm shows for every player as long as the host says that it is on, whoever rang and whenever the player
/// came. The button is off while a ring would do nothing, and when the main building is destroyed.
/// </summary>
internal static class CampBellLines
{
    /// <summary>Gets every TXT-01 row this class formats (D-23).</summary>
    internal static ImmutableArray<string> CopyIds { get; } =
    [
        "camp.bell.ring", "camp.bell.on", "camp.pending.bell", "camp.bell.state.calm", "camp.bell.state.alarm",
        "camp.bell.state.destroyed", "camp.access.main", "camp.error.unavailable",
    ];

    /// <summary>
    /// Gets the alarm flag of the main building, or null when the world does not say it: without a world or without
    /// the Works row of the main building.
    /// </summary>
    internal static bool? Alarm(JsonElement? world)
    {
        return world is { } known ? CampWorksReader.Read(world: known, items: null)
                .FirstOrDefault(predicate: row => row.Alarm is not null)?.Alarm : null;
    }

    /// <summary>
    /// Builds the bell from the world, the action rows of the camp scope, the request in flight and the last result of
    /// the tab. An accepted ring counts as an alarm until its notice ends, because the world can show the flag a
    /// moment later. A ring that came while the alarm was on is accepted too
    /// (<see cref="CampWindowOutcome.Accepted"/>).
    /// </summary>
    internal static CampBellView Build(FoundationCampCopy copy, JsonElement? world,
            ImmutableArray<CampOrderOffer>? rows, CampWindowSubmission? inFlight, CampWindowOutcome? result)
    {
        if (Ring(submission: inFlight))
        {
            return Off(copy: copy, text: "camp.pending.bell", state: "camp.bell.state.calm", quiet: true);
        }

        string? status = CampActionRows.Status(rows: rows, kind: CampActionRows.BellKind,
                target: world is { } known ? Sites.MainId(world: known) : null);
        CampWindowOutcome? answer = Ring(submission: result?.Submission) ? result : null;
        if (Alarm(world: world) is true || status is "AlarmActive" || answer is { Accepted: true })
        {
            return Off(copy: copy, text: "camp.bell.on", state: "camp.bell.state.alarm", quiet: false);
        }

        string? refusal = answer?.Status switch
        {
            null => null,
            "OutOfReach" => "camp.access.main",
            "Destroyed" => "camp.bell.state.destroyed",
            _ => "camp.error.unavailable",
        };
        bool ready = status is "Accepted" && inFlight is null;
        string state = status is "Destroyed" ? "camp.bell.state.destroyed"
                : refusal ?? (status is null ? "camp.access.main" : "camp.bell.state.calm");
        return Off(copy: copy, text: "camp.bell.ring", state: state,
                quiet: Reader.Same(left: state, right: "camp.bell.state.calm")) with
        {
            Enabled = ready,
            Terms = ready ? Terms() : null,
        };
    }

    private static CampBellView Off(FoundationCampCopy copy, string text, string state, bool quiet)
    {
        return new CampBellView
        {
            Text = copy.Text(id: text),
            Enabled = false,
            State = copy.Text(id: state),
            Quiet = quiet,
            Terms = null,
        };
    }

    private static bool Ring(CampWindowSubmission? submission)
    {
        return Reader.Same(left: submission?.Terms.Kind, right: CampActionRows.BellKind);
    }

    /// <summary>
    /// Gets the terms of a ring: an empty request. The subject is no site, so no order line takes the answer for its
    /// own.
    /// </summary>
    private static CampWindowTerms Terms()
    {
        return new CampWindowTerms(kind: CampActionRows.BellKind,
                request: JsonSerializer.SerializeToElement(value: new { }), subject: CampActionRows.BellKind,
                quantity: 1, price: 0);
    }
}

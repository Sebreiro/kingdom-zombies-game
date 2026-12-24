using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Camp.Actions;

/// <summary>
/// Holds the actions of the works section of the camp and their eligibility rows. Today that is the bell of the
/// main building; the order of the workshop is added here.
/// </summary>
internal static class CampWorkActions
{
    /// <summary>
    /// Rings the bell of the main building (specification 17.9, Bell). The request must be an object without
    /// members, or the answer is InvalidAction. The actor must stand at the main building, or the answer is
    /// OutOfReach; the place is read from the host state and nothing in the request names it. A ring during an
    /// alarm answers AlarmActive and changes nothing. An accepted ring costs nothing: it starts the alarm at the
    /// time of the run, with the quiet time running from that moment unless a hostile is near the camp, keeps in
    /// the borrower list only the survivors that still carry a thing they owe the stash, and writes the event
    /// AlarmRung with the main building as its subject.
    /// </summary>
    internal static PreparedCampAction Bell(RunPublication current, RunSurvivor actor, JsonElement request)
    {
        if (request.ValueKind != JsonValueKind.Object || request.EnumerateObject().Any())
        {
            return new PreparedCampAction(status: CampActionStatus.InvalidAction, candidate: null);
        }

        CampActionStatus status = BellStatus(root: current, actor: actor);
        if (status != CampActionStatus.Accepted)
        {
            return new PreparedCampAction(status: status, candidate: null);
        }

        long now = current.ElapsedMilliseconds;
        bool near = AlarmWatch.Threatened(world: current.World, definitions: current.Definitions);
        CampWorksState works = current.Camp.Works
                .WithBorrowers(borrowers: AlarmReturn.Carriers(camp: current.Camp, population: current.Population,
                        inventory: current.Inventory, definitions: current.Definitions))
                .WithAlarm(alarm: new CampAlarm(rungAt: now, quietSince: near ? null : now));
        RunCamp camp = current.Camp.WithWorks(works: works).WithEvent(kind: CampEventKind.AlarmRung, at: now,
                subject: RunCampSites.MainId);
        return new PreparedCampAction(status: CampActionStatus.Accepted, candidate: new CampCandidate(camp: camp));
    }

    /// <summary>
    /// Lists the eligibility rows of the works actions for the actor: one row for the bell, with the main building
    /// as its target, no price and the status that a ring would get now.
    /// </summary>
    internal static ImmutableArray<CampActionEligibility> WorkEligibility(RunPublication root, RunSurvivor actor)
    {
        return
        [
            new CampActionEligibility(kind: "camp-bell", targetId: RunCampSites.MainId, price: null,
                    status: BellStatus(root: root, actor: actor)),
        ];
    }

    /// <summary>
    /// Gives the status of a ring by the actor: OutOfReach away from the main building, AlarmActive while an alarm
    /// is active, else Accepted. The action and its row both ask this rule, so they cannot differ.
    /// </summary>
    private static CampActionStatus BellStatus(RunPublication root, RunSurvivor actor)
    {
        if (!CampEconomyActions.AtMainBuilding(root: root, survivor: actor))
        {
            return CampActionStatus.OutOfReach;
        }

        return root.Camp.Works.Alarm is not null ? CampActionStatus.AlarmActive : CampActionStatus.Accepted;
    }
}

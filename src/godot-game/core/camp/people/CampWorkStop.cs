namespace KingdomZombies.Core.Camp.People;

/// <summary>
/// The one place that ends the running work of a survivor (specification 17.9, Job change anywhere). A job change
/// calls it in the commit that sets the new job, and nightfall will call it for the night shelter.
/// <para>
/// Work that ends: gathering, hunting, hauling, building, repairing, clearing, guarding, waiting for equipment,
/// collecting equipment and restocking arrows. Every kind that is not named here is kept. An idle survivor has no
/// work. A survivor that walks to the stash with goods or old gear, or puts them down there, is on the right way
/// already. A survivor that eats or fetches food is served by upkeep, and one that defends by the safety rules,
/// whatever its job is.
/// </para>
/// <para>
/// Nothing is lost when work ends. The cargo stays on the record, so the goods go to the stash on foot through the
/// job change flow of the role duty. Every reservation of the survivor is released and its walking intent is
/// removed, so no pile, corpse or item stays claimed by nobody. The order, the plant, the animal, the pile and the
/// store keep their progress, and another survivor can take the target in the next step. No item is moved here.
/// </para>
/// <para>
/// A flight from danger and a retreat at nightfall end only when the job the survivor has from now on is no
/// civilian job: the safety rules that end these two records act for civilian jobs only, so a new guard would
/// walk home for ever and never guard.
/// </para>
/// </summary>
internal static class CampWorkStop
{
    /// <summary>
    /// Ends the running work of the survivor and returns the people state with the record Idle (no target, stage
    /// 0, no reason, the same cargo and decision time), the reservations of the survivor released and its intent
    /// removed. <paramref name="civilian"/> says whether the job the survivor has from now on is a civilian job.
    /// The same instance comes back when nothing ends: the survivor has no record, or the kind of its record is
    /// kept. A survivor without a record gets none.
    /// </summary>
    internal static CampPeopleState End(CampPeopleState state, string survivorId, bool civilian)
    {
        CampActivity? running = state.ActivityOf(survivorId: survivorId);
        if (running is null || !Ends(kind: running.Kind, civilian: civilian))
        {
            return state;
        }

        var idle = new CampActivity(survivorId: survivorId, kind: CampActivityKind.Idle, targetId: null, stage: 0,
                reason: null, cargo: running.Cargo, decidedAt: running.DecidedAt);
        return state.Release(survivorId: survivorId).WithActivity(activity: idle)
                .WithIntent(survivorId: survivorId, direction: 0);
    }

    /// <summary>
    /// Is true for a kind that ends. The first group is work that always ends. The second group is the two safety
    /// walks that end only for a job that is no civilian job. A new kind is one more line with its name in the
    /// group it belongs to; a kind without a line is kept.
    /// </summary>
    private static bool Ends(CampActivityKind kind, bool civilian)
    {
        return kind switch
        {
            CampActivityKind.Gathering
                    or CampActivityKind.Hunting
                    or CampActivityKind.Hauling
                    or CampActivityKind.Building
                    or CampActivityKind.Repairing
                    or CampActivityKind.Clearing
                    or CampActivityKind.Guarding
                    or CampActivityKind.WaitingForEquipment
                    or CampActivityKind.CollectingEquipment
                    or CampActivityKind.RestockingArrows => true,
            CampActivityKind.Fleeing
                    or CampActivityKind.Retreating => !civilian,
            _ => false,
        };
    }
}

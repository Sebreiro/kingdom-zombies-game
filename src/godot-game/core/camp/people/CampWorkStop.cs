using KingdomZombies.Core.Camp.Duty;

namespace KingdomZombies.Core.Camp.People;

/// <summary>
/// The one place that ends the running work of a survivor (specification 17.9, Job change anywhere). It has four
/// callers: a job change calls it in the commit that sets the new job, the shelter duty calls it at night for a
/// survivor that goes to sleep, AlarmDuty calls it when the bell calls a survivor from its work, and the return
/// pass of the bell calls it when a borrower starts to bring its weapon back.
/// <para>
/// Work that ends: gathering, hunting, delivering, hauling, building, repairing, clearing, sawing, crafting,
/// foraging, guarding, waiting for equipment, collecting equipment and restocking arrows. Every kind that is not
/// named here is kept. An idle survivor has no work. A survivor that walks to the stash with old gear, or puts it
/// down there, is on the right way already. The delivery of a gatherer, a hunter or a lumberjack belongs to that
/// job, so it ends with the rest: the goods go to the stash all the same, and no lumberjack seems to carry wood
/// while it carries the food of its old job. A survivor that eats or fetches food is served by upkeep,
/// and one that defends by the safety rules, whatever its job is.
/// </para>
/// <para>
/// Nothing is lost when work ends. The cargo stays on the record, so the goods go to the stash on foot through the
/// job change flow of the role duty. Only the load of a walk that makes room leaves the record, because it is no goods:
/// the survivor keeps it as its own things. Every reservation of the survivor is released and its walking intent is
/// removed, so no pile, corpse or item stays claimed by nobody. The order, the plant, the animal, the pile and the
/// store keep their progress, and another survivor can take the target in the next step. No item is moved here.
/// </para>
/// <para>
/// The sawmill: a lumberjack holds no reservation. Its place in the sawmill is its Sawing record, so the end of the
/// record frees the place. The store of the sawmill is in the works section and is not touched here. Wood that the
/// lumberjack carries stays as cargo and goes to the stash first, then the axe.
/// </para>
/// <para>
/// The workshop: a Crafting record holds no reservation, and the bench names no survivor, so nothing is released
/// there. The wood on the bench, the queue, the work and the finished products wait for the next master. Wood that
/// the master carries stays as cargo of the Idle record and goes to the stash: through the role duty after a job
/// change, through the shelter duty at night, and through the haul duty after the bell.
/// </para>
/// <para>
/// Foraging: a forager holds no reservation. Its trip is a row of the works section, which is not touched here: the
/// search pass drops it in the next step, before any time is counted, and the time searched is lost. A find that the
/// forager carries stays as cargo of the Idle record and goes to the stash first.
/// </para>
/// <para>
/// A flight from danger and a retreat at nightfall end only when the job the survivor has from now on is no
/// civilian job: a guard fights, and no rule sends it home at nightfall. A new guard that cannot fight
/// because of the goods in its hand begins its flight again at its next decision
/// (<see cref="HandGoods.Flees"/>), and the safety rules end it.
/// </para>
/// <para>
/// The night shelter: the walk to a building (a Sheltering record at stage 0) ends at a job change, whatever the
/// new job is, so that the goods and the old gear go to the stash before sleep. The sleep (stage 1) never ends
/// here. The shelter duty owns a Sheltering record: a sleeper with a new job that is no guard job sleeps on, and a
/// sleeper with a new guard job is no longer held and gets an Idle record at the next step. A guard is never inside,
/// so the inside rule of the buildings puts it outside at the publication of the job change already.
/// </para>
/// <para>
/// The bell: a Mustering record is a kept kind that belongs to AlarmDuty, like a Defending record to the safety
/// rules. A job change to any job, a guard job too, never ends it: the survivor defends until the alarm ends, and
/// the end of the alarm makes every Mustering record Idle.
/// </para>
/// </summary>
internal static class CampWorkStop
{
    /// <summary>
    /// Ends the running work of the survivor and returns the people state with the record Idle (no target, stage
    /// 0, no reason, the same decision time and cargo, or no cargo after a <see cref="RoomWalk"/>), the
    /// reservations of the survivor released and its intent removed. <paramref name="civilian"/> says whether the
    /// job the survivor has from now on is a civilian job. The same instance comes
    /// back when nothing ends: the survivor has no record, or the kind of its record is kept. A survivor without a
    /// record gets none. A Sheltering record ends at stage 0, the walk to a building, and is kept at stage 1.
    /// </summary>
    internal static CampPeopleState End(CampPeopleState state, string survivorId, bool civilian)
    {
        CampActivity? running = state.ActivityOf(survivorId: survivorId);
        if (running is null || !(Ends(kind: running.Kind, civilian: civilian)
                || running.Kind == CampActivityKind.Sheltering && running.Stage == 0))
        {
            return state;
        }

        var idle = new CampActivity(survivorId: survivorId, kind: CampActivityKind.Idle, targetId: null, stage: 0,
                reason: null, cargo: RoomWalk.Is(activity: running) ? [] : running.Cargo,
                decidedAt: running.DecidedAt);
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
                    or CampActivityKind.Delivering
                    or CampActivityKind.Hauling
                    or CampActivityKind.Building
                    or CampActivityKind.Repairing
                    or CampActivityKind.Clearing
                    or CampActivityKind.Sawing
                    or CampActivityKind.Crafting
                    or CampActivityKind.Foraging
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

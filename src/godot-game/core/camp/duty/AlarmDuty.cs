using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The bell duty (specification 17.9, Bell). While the alarm is active it owns every survivor that no player
/// controls and whose job is no guard job, and a survivor that answered the bell and then got a guard job: one
/// with a Mustering record, or with a Defending record at stage <see cref="Answered"/>. Only this duty writes these
/// two, so a guard that got its job before the bell is never taken for one. It decides on every step, also on a step
/// of no length, and it takes the place of the overrides and of the duties of the jobs, so such a survivor does not
/// flee and nightfall does not send it inside.
/// <para>
/// It writes three records. Mustering: on the way to the stash to borrow a weapon when the target is the stash,
/// else at or on the way to the guard post, with the wall as the target or none for the main building. Defending:
/// a hostile is within the danger range. Eating, through the food rule of upkeep: the survivor is hungry, carries
/// food and is not in danger. Without an alarm it writes only the Idle record that ends a Mustering record that
/// was left over. Every record keeps the cargo of the record before it: goods stay on the survivor during the
/// alarm and go to the stash after it.
/// </para>
/// <para>
/// A survivor fights with the strongest weapon it has: first the own one comes into its hand
/// (<see cref="AlarmBorrow.Draw"/>), and only something stronger is borrowed.
/// </para>
/// <para>
/// A survivor with goods in a hand and no weapon of its own in the other one does not fight. It flees from a near
/// hostile by the safety rules, else it brings the goods to the stash (<see cref="HandGoods.Away"/>), and with empty
/// hands it answers the bell.
/// </para>
/// <para>
/// It never strikes and never applies damage. The strike of a Defending survivor is the one of the action phase,
/// and its approach is the one of the role duty. It never writes <see cref="RunSurvivor.InsideId"/>: a sleeper
/// leaves its building because its record changes, and the inside rule follows at the publication of that step.
/// </para>
/// </summary>
internal static class AlarmDuty
{
    /// <summary>
    /// The stage of a Defending record that this duty wrote: its survivor answered the bell. The safety rules write
    /// stage 0. The end of the alarm takes it back to 0.
    /// </summary>
    internal const int Answered = 1;

    /// <summary>
    /// Decides the survivor during an alarm. Null means that the survivor is not owned and the policy goes on as
    /// before; a bundle is the finished decision of this step. The rules, in order: running work ends with its
    /// reservations released and its cargo kept; a stronger weapon of its own comes from the carried storage into a
    /// hand, also in danger; in danger the survivor defends; hungry with food on it and out of danger it eats; not
    /// yet listed as a borrower and with a better weapon free in the stash it walks to the stash and takes it there,
    /// once; else it stands at a guard post (<see cref="Post"/>). Before all of them comes the survivor that cannot
    /// fight because of the goods in its hand: null for its flight, else its meal or its way to the stash.
    /// </summary>
    internal static CampBundle? Decide(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        CampBundle bundle = context.Candidate;
        if (!Owned(bundle: bundle, definitions: context.Interval.Definitions, survivor: survivor,
                activity: activity))
        {
            return activity.Kind == CampActivityKind.Mustering ? Written(bundle: bundle,
                    record: Record(activity: activity, kind: CampActivityKind.Idle, targetId: null, reason: null),
                    direction: 0) : null;
        }

        if (!HandGoods.Fights(inventory: bundle.Inventory, definitions: context.Interval.Definitions,
                survivorId: survivor.Id, activity: activity))
        {
            return (RunCampSafety.Threatened(world: bundle.World, survivor: survivor) ? null
                    : Eat(context: context, survivor: survivor, activity: activity))
                    ?? HandGoods.Away(context: context, survivor: survivor, activity: activity);
        }

        bundle = Called(bundle: bundle, survivor: survivor, activity: activity);
        CampActivity current = bundle.Camp.People.ActivityOf(survivorId: survivor.Id) ?? activity;
        bundle = Drawn(context: context with { Candidate = bundle }, survivor: survivor, activity: current);
        if (Defend(bundle: bundle, survivor: survivor, activity: current) is { } defended)
        {
            return defended;
        }

        if (Eat(context: context with { Candidate = bundle }, survivor: survivor, activity: current) is { } fed)
        {
            return fed;
        }

        (bundle, bool walking) = Borrow(context: context with { Candidate = bundle }, survivor: survivor,
                activity: current);
        return walking ? bundle : Post(context: context with { Candidate = bundle }, survivor: survivor,
                activity: current);
    }

    /// <summary>
    /// Is true while the alarm is active for a survivor with a civilian job, with a Mustering record, or with a
    /// Defending record at stage <see cref="Answered"/>. The last two keep a survivor that answered the bell and then
    /// got a guard job: the alarm goes on for it until it ends. A guard that defends by the safety rules is not owned,
    /// also when it became a guard shortly before the bell.
    /// </summary>
    private static bool Owned(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor,
            CampActivity activity)
    {
        return bundle.Camp.Works.Alarm is not null
                && (RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role)
                        || activity.Kind == CampActivityKind.Mustering
                        || activity is { Kind: CampActivityKind.Defending, Stage: Answered });
    }

    /// <summary>
    /// Puts the strongest weapon that the survivor carries into its hand; the same bundle when it holds it already.
    /// Nothing is borrowed, so the survivor is not listed and owes nothing. A weapon that cannot come into the hand is
    /// tried again only when something changed (<see cref="CampTrials"/>).
    /// </summary>
    private static CampBundle Drawn(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        CampBundle bundle = context.Candidate;
        RunInventory Draw()
        {
            return AlarmBorrow.Draw(inventory: bundle.Inventory, definitions: context.Interval.Definitions,
                    population: bundle.Population, survivor: survivor,
                    cargo: RunCampSupplies.Cargo(activity: activity));
        }

        return context.Interval.Trials.Ask(context: context, survivor: survivor, activity: activity,
                question: "draw a weapon", trial: () => !ReferenceEquals(objA: Draw(), objB: bundle.Inventory))
                ? bundle.WithInventory(inventory: Draw()) : bundle;
    }

    /// <summary>
    /// Ends the running work of a survivor that the bell calls: the record becomes Idle with its cargo, and every
    /// reservation of the survivor is released, also one of a kind that the work stop keeps. A Mustering or
    /// Defending record is left as it is. The same bundle comes back when nothing changes.
    /// </summary>
    private static CampBundle Called(CampBundle bundle, RunSurvivor survivor, CampActivity activity)
    {
        if (activity.Kind is CampActivityKind.Mustering or CampActivityKind.Defending)
        {
            return bundle;
        }

        return WithPeople(bundle: bundle, people: CampWorkStop.End(state: bundle.Camp.People,
                survivorId: survivor.Id, civilian: true).Release(survivorId: survivor.Id));
    }

    /// <summary>
    /// Gives the Defending record of a survivor with a hostile within its danger range: the target is the nearest
    /// living hostile, the reason is danger, and there is no walk here, because the role duty writes the approach
    /// in the action phase. Null when no hostile is that near.
    /// </summary>
    private static CampBundle? Defend(CampBundle bundle, RunSurvivor survivor, CampActivity activity)
    {
        return RunCampSafety.Threatened(world: bundle.World, survivor: survivor)
                ? Written(bundle: bundle, record: Record(activity: activity, kind: CampActivityKind.Defending,
                        targetId: RunCampPolicy.NearestHostile(bundle: bundle, survivor: survivor)?.Id,
                        reason: CampInterruption.Danger), direction: 0)
                : null;
    }

    /// <summary>
    /// Gives the Eating record of a hungry survivor that carries food, through the food rule of upkeep. Every
    /// other answer of that rule is ignored: there is no trip for food during an alarm, and a fed survivor goes
    /// on to the next rule in the same step.
    /// </summary>
    private static CampBundle? Eat(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        return UpkeepDuty.NecessaryFood(context: context, survivor: survivor, activity: activity) is
        {
            Activity.Kind: CampActivityKind.Eating,
        } outcome
                ? RunCampPolicy.Apply(context: context, survivor: survivor, outcome: outcome)
                : null;
    }

    /// <summary>
    /// Runs the borrowing of a survivor that is not listed yet and for which the stash has a better weapon, or the
    /// arrows that its own bow lacks. Away from the stash it gives the Mustering record with the stash as its target
    /// and the walk of a stash trip, and the flag says that the decision is finished. When the walk is not permitted
    /// or the way is blocked, it gives the bundle as it is, so that nobody stands and waits. At the stash it takes
    /// the weapon and lists the survivor, whether the take worked or not, so that nobody takes two weapons or comes
    /// twice; then the survivor goes on to its post.
    /// </summary>
    private static (CampBundle bundle, bool walking) Borrow(CampPolicyContext context, RunSurvivor survivor,
            CampActivity activity)
    {
        CampBundle bundle = context.Candidate;
        RunDefinitions definitions = context.Interval.Definitions;
        ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
        ImmutableArray<string> listed = bundle.Camp.Works.Borrowers;
        if (listed.Contains(item: survivor.Id, equalityComparer: StringComparer.Ordinal)
                || bundle.Inventory.Find(itemId: context.Interval.Trials.Ask(context: context, survivor: survivor,
                        activity: activity, question: "borrow a weapon", trial: () => AlarmBorrow.Choose(
                                inventory: bundle.Inventory, definitions: definitions,
                                population: bundle.Population, survivor: survivor, cargo: cargo)?.Id ?? -1))
                        is not { } weapon)
        {
            return (bundle, false);
        }

        if (!RunCampSupplies.AtStash(world: bundle.World, survivor: survivor))
        {
            int direction = ToStash(context: context, survivor: survivor);
            return direction == 0 ? (bundle, false) : (Written(bundle: bundle, record: Record(activity: activity,
                    kind: CampActivityKind.Mustering, targetId: RunWorld.StashId, reason: null),
                    direction: direction), true);
        }

        RunInventory? taken = AlarmBorrow.Take(inventory: bundle.Inventory, definitions: definitions,
                population: bundle.Population, survivor: survivor, weapon: weapon, cargo: cargo);
        CampBundle borrowed = bundle.WithCamp(camp: bundle.Camp.WithWorks(works: bundle.Camp.Works.WithBorrowers(
                borrowers: [.. listed.Add(item: survivor.Id).Order(comparer: StringComparer.Ordinal)])));
        return (taken is null ? borrowed : borrowed.WithInventory(inventory: taken), false);
    }

    /// <summary>
    /// Gives the walking direction to the stash, or 0 when the walk is not permitted, the way is blocked or the
    /// survivor is within the reach of a stash trip.
    /// </summary>
    private static int ToStash(CampPolicyContext context, RunSurvivor survivor)
    {
        CampBundle bundle = context.Candidate;
        long stash = RunCampSupplies.StashX(world: bundle.World);
        return RunCampSafety.Permit(camp: bundle.Camp, world: bundle.World,
                fromX: RunCampSafety.ContactX(world: bundle.World, survivor: survivor), toX: stash) is null
                ? RunCampPolicy.Walk(context: context, survivor: survivor, targetX: stash,
                        reachSubunits: RunCampSupplies.TripReach(world: bundle.World))
                : 0;
    }

    /// <summary>
    /// Gives the Mustering record at a guard post: of the posts of both sides the one nearest to the nearest living
    /// hostile on explored ground, or nearest to the survivor when there is none, with the walk of a guard to it. So
    /// the bell does not show where hidden hostiles are. The left post wins a tie. The walk is not asked from the
    /// permit rule, like the walk of a guard.
    /// </summary>
    private static CampBundle Post(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        CampBundle bundle = context.Candidate;
        decimal x = context.Board.NearestKnown(context: context, survivor: survivor)
                ?? RunCampSafety.ContactX(world: bundle.World, survivor: survivor);
        WarriorPost left = RoleDuty.GuardPost(sites: bundle.Camp.Sites, world: bundle.World, side: SiteSide.Left);
        WarriorPost right = RoleDuty.GuardPost(sites: bundle.Camp.Sites, world: bundle.World, side: SiteSide.Right);
        WarriorPost post = Math.Abs(value: left.X - x) <= Math.Abs(value: right.X - x) ? left : right;
        return Written(bundle: bundle, record: Record(activity: activity, kind: CampActivityKind.Mustering,
                targetId: post.Id, reason: null), direction: RunCampPolicy.Walk(context: context, survivor: survivor,
                        targetX: post.X,
                        reachSubunits: bundle.World.Settings.LocalUnits * RunWorld.SubunitsPerUnit));
    }

    /// <summary>
    /// Gives a record of the kind that keeps the cargo and the decision time of the record it takes the place of, so
    /// that a record that does not change stays the same value. A Defending record gets the stage
    /// <see cref="Answered"/>, every other one stage 0.
    /// </summary>
    private static CampActivity Record(CampActivity activity, CampActivityKind kind, string? targetId,
            CampInterruption? reason)
    {
        return new CampActivity(survivorId: activity.SurvivorId, kind: kind, targetId: targetId,
                stage: kind == CampActivityKind.Defending ? Answered : 0, reason: reason,
                cargo: activity.Cargo, decidedAt: activity.DecidedAt);
    }

    /// <summary>Writes the record and the walk of its survivor; the same bundle when nothing changes.</summary>
    private static CampBundle Written(CampBundle bundle, CampActivity record, int direction)
    {
        return WithPeople(bundle: bundle, people: bundle.Camp.People.WithActivity(activity: record)
                .WithIntent(survivorId: record.SurvivorId, direction: direction));
    }

    private static CampBundle WithPeople(CampBundle bundle, CampPeopleState people)
    {
        RunCamp camp = bundle.Camp.WithPeople(people: people);
        return ReferenceEquals(objA: camp, objB: bundle.Camp) ? bundle : bundle.WithCamp(camp: camp);
    }
}

using System.Collections.Generic;
using System.Threading;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Accepts the postures a player holds on one <see cref="FoundationSession"/> under its lock: the drawn bow, the
/// raised shield, the open bag and the side a held movement looks at.
/// </summary>
internal sealed class SessionPostures
{
    internal SessionPostures(FoundationSession owner)
    {
        _owner = owner;
    }

    /// <summary>
    /// Starts a draw, moves its aim or lets the string down. Repeating a request changes nothing. A request that is
    /// not newer than the last attack is stale, so it cannot draw the bow again after its release.
    /// </summary>
    internal CombatStatus Draw(ItemActionController controller, long sequence, bool drawn, CombatAim? aim)
    {
        lock (Gate)
        {
            RunPublication current = _owner.Publication;
            if (_owner.Commands.CurrentControl(current: current, controller: controller) is not { } lease)
            {
                return CombatStatus.AccessLost;
            }

            RunSurvivor survivor = current.Population.ForLease(lease: lease);
            if (sequence <= 0 || _owner.AttackRequests.TryGetValue(key: (survivor.Id, lease.Generation),
                    value: out (long sequence, CombatStatus status) attack) && sequence <= attack.sequence)
            {
                return CombatStatus.StaleRequest;
            }

            if (!drawn)
            {
                return Publish(current: current, before: survivor, after: survivor with { Draw = null })
                        ? CombatStatus.Accepted : CombatStatus.Rejected;
            }

            if (aim is null)
            {
                return CombatStatus.InvalidAim;
            }

            (CombatStatus status, RunSurvivor? pulled) = RunBowDraw.Pull(current: current, survivor: survivor,
                    aim: aim);
            if (pulled is null)
            {
                return status;
            }

            Look(lease: lease, side: pulled.Facing);
            return Publish(current: current, before: survivor, after: pulled) ? status : CombatStatus.Rejected;
        }
    }

    /// <summary>
    /// Raises or lowers the shield of one hand of the controlled survivor; lowering without a hand lowers both.
    /// Repeating a request changes nothing. <see cref="RunShields.Hold"/> names the answers.
    /// </summary>
    internal CombatStatus Guard(ItemActionController controller, long sequence, CombatHand? hand, bool raised)
    {
        lock (Gate)
        {
            RunPublication current = _owner.Publication;
            if (_owner.Commands.CurrentControl(current: current, controller: controller) is not { } lease)
            {
                return CombatStatus.AccessLost;
            }

            if (sequence <= 0)
            {
                return CombatStatus.StaleRequest;
            }

            RunSurvivor survivor = current.Population.ForLease(lease: lease);
            (CombatStatus status, RunSurvivor? held) = RunShields.Hold(current: current, survivor: survivor,
                    hand: hand, raised: raised);
            return held is null || Publish(current: current, before: survivor, after: held) ? status
                    : CombatStatus.Rejected;
        }
    }

    /// <summary>Opens or closes the bag of the controlled survivor; false when the control is gone.</summary>
    internal bool Bag(ItemActionController controller, bool open)
    {
        lock (Gate)
        {
            RunPublication current = _owner.Publication;
            if (_owner.Commands.CurrentControl(current: current, controller: controller) is not { } lease)
            {
                return false;
            }

            RunSurvivor survivor = current.Population.ForLease(lease: lease);
            return Publish(current: current, before: survivor, after: RunPosture.WithBag(survivor: survivor,
                    open: open, now: current.ElapsedMilliseconds));
        }
    }

    /// <summary>Lets a survivor reach out for the target of an accepted interaction.</summary>
    internal void Reach(string survivorId)
    {
        lock (Gate)
        {
            RunPublication current = _owner.Publication;
            if (!Open)
            {
                return;
            }

            RunPopulation reaching = RunPosture.Reach(population: current.Population, survivorId: survivorId,
                    now: current.ElapsedMilliseconds);
            if (!ReferenceEquals(objA: reaching, objB: current.Population))
            {
                _ = _owner.Revisions.TryPublish(participants: current.Snapshot.Participants, population: reaching);
            }
        }
    }

    /// <summary>
    /// Lets the string down, lowers the shields and closes the bag of a binding that cannot answer now. After the end
    /// of the run it changes nothing.
    /// </summary>
    internal void Rest(string bindingId)
    {
        lock (Gate)
        {
            RunPublication current = _owner.Publication;
            if (Open && current.Population.FindLivingControl(bindingId: bindingId) is { } lease)
            {
                RunSurvivor survivor = current.Population.ForLease(lease: lease);
                RunSurvivor closed = RunPosture.WithBag(survivor: survivor, open: false,
                        now: current.ElapsedMilliseconds);
                _ = Publish(current: current, before: survivor, after: closed with
                {
                    Draw = null,
                    LeftShieldUp = false,
                    RightShieldUp = false,
                });
            }
        }
    }

    /// <summary>
    /// Turns the look of a held movement to the side of an attack or a draw, so the next step does not turn the
    /// survivor away again before the player's own look arrives. A movement without a look keeps none.
    /// </summary>
    internal void Look(ControlLease lease, int side)
    {
        if (Intents.TryGetValue(key: lease.BindingId, value: out (long generation, FoundationHeldIntent intent) held)
                && held.generation == lease.Generation && held.intent.Look == -side)
        {
            Intents[lease.BindingId] = (held.generation, new FoundationHeldIntent(sequence: held.intent.Sequence,
                    direction: held.intent.Direction, sprint: held.intent.Sprint, look: side));
        }
    }

    private readonly FoundationSession _owner;
    private Lock Gate => _owner.Gate;
    private Dictionary<string, (long generation, FoundationHeldIntent intent)> Intents => _owner.Intents;

    /// <summary>Is true while the session is active and the run has not ended.</summary>
    private bool Open => _owner.Active && !_owner.Publication.Campaign.Ended;

    private bool Publish(RunPublication current, RunSurvivor before, RunSurvivor after)
    {
        return after == before || _owner.Revisions.TryPublish(participants: current.Snapshot.Participants,
                population: current.Population.Replace(previous: before, current: after));
    }
}

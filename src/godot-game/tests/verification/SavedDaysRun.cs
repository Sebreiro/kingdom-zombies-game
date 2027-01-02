using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Plays three days with a host and three guests by one fixed script. All IDs, times and places of the script are fixed
/// values, so two plays without a caller are equal. The caller gets the run at each sample and may give another one
/// back.
/// </summary>
internal sealed class SavedDaysRun
{
    internal SavedDaysRun(Func<FoundationSession, bool, FoundationSession>? sample)
    {
        _sample = sample;
        _session = RallyOrderTests.Muster(fighters:
        [
            .. RallyOrderTests.Mixed(first: 7, melee: 12, archers: 14, x: -9000),
            .. RallyOrderTests.Mixed(first: 33, melee: 4, archers: 4, x: 9000, side: SiteSide.Right),
        ]);
        ZombieRetreatTests.SetClock(session: _session, at: Dusk - 1000);
        CampRecruitTests.Assign(session: _session, role: "worker", ids: ["survivor-05", "survivor-06"]);
        _ = SurvivorsMeleeTests.Equip(session: _session, id: CampEquipmentTests.Hammer, slot: "left-hand",
                owner: "survivor-05");
        _ = SurvivorsMeleeTests.Equip(session: _session, id: CampEquipmentTests.Hammer, slot: "left-hand",
                owner: "survivor-06");
        _whole = Root.Campaign.Portals[0].Health;
        foreach (string player in new[] { First, Second, Third })
        {
            Join(player: player);
        }
    }

    /// <summary>Plays from one second before the first dusk to the third dawn, and gives the last run.</summary>
    internal FoundationSession Play()
    {
        FirstNight();
        SecondDay();
        SecondNight();
        ThirdDay();
        ThirdNight();
        return _session;
    }

    private const string Host = "host";
    private const string First = "guest-one";
    private const string Second = "guest-two";
    private const string Third = "guest-three";
    private const long Half = 300_000;
    private const long End = Dusk + 1_800_000 + Half;
    private const long Pause = 45_000;
    private const long Dusk = RegularWaveTests.Dusk;
    private readonly Func<FoundationSession, bool, FoundationSession>? _sample;
    private readonly SortedDictionary<string, string> _bindings = new(comparer: StringComparer.Ordinal)
    {
        [Host] = "local",
    };
    private readonly decimal _whole;
    private FoundationSession _session;
    private int _joins;
    private int _deaths;
    private long _sequence;
    private long _calmFrom;

    private RunPublication Root => CampRolesTests.Root(session: _session);
    private long Now => Root.ElapsedMilliseconds;

    /// <summary>A guest and the host strike. Another guest dies and gets another survivor.</summary>
    private void FirstNight()
    {
        RunTo(at: Dusk + 20_000);
        foreach (string player in new[] { First, Host })
        {
            Command(action: () => _session.Attack(controller: Control(player: player), sequence: ++_sequence).Status
                    .ShouldBe(expected: CombatStatus.Accepted));
        }

        RunTo(at: Dusk + 45_000);
        Fall(player: Second);
        RunTo(at: Dusk + Half);
    }

    /// <summary>
    /// A guest pays for a squad. The portal answers, and the guest calls the squad back. The host orders a wall, a
    /// guest loots a body, and one guest leaves. The defenders hold the squad beside the portal for a long time on its
    /// way back, so the portal gets its health back first: it must still stand on the third day.
    /// </summary>
    private void SecondDay()
    {
        const long Dawn = Dusk + Half;
        RunTo(at: Dawn + 20_000);
        Rally(player: First, send: true);
        while (Root.Campaign.Waves.All(predicate: wave => wave.Kind != WaveKind.Defense))
        {
            Now.ShouldBeLessThan(expected: Dawn + 240_000, customMessage: "The portal gave no answer.");
            RunTo(at: Now + 5000);
        }

        PortalBarrierTests.Hurt(session: _session, portalId: "left.portal.1", health: _whole);
        Rally(player: First, send: false);
        RunTo(at: Dawn + 250_000);
        Order();
        RunTo(at: Dawn + 270_000);
        Loot(player: First);
        RunTo(at: Dawn + 300_000);
        Command(action: () => _session.RemoveParticipant(bindingId: _bindings[key: Third]).ShouldBeTrue());
        _bindings.Remove(key: Third).ShouldBeTrue();
        RunTo(at: Dusk + 900_000);
    }

    /// <summary>The host dies and gets another survivor. The guest who left comes back.</summary>
    private void SecondNight()
    {
        const long Night = Dusk + 900_000;
        RunTo(at: Night + 30_000);
        Fall(player: Host);
        RunTo(at: Night + 60_000);
        Command(action: () => Join(player: Third));
        RunTo(at: Night + Half);
    }

    /// <summary>
    /// A survivor without a player destroys a portal, and the nearest portal of each side answers. Then a second squad
    /// goes out to a portal that is whole again, and one of its people dies on the way.
    /// </summary>
    private void ThirdDay()
    {
        const long Dawn = Dusk + 900_000 + Half;
        RunTo(at: Dawn + 30_000);
        string[] squad = [.. Root.Campaign.Orders.SelectMany(selector: order => order.Members)];
        string striker = _session.Population.Candidates().Last(predicate: row => row.Role is "melee-warrior"
                && !squad.Contains(value: row.Id, comparer: StringComparer.Ordinal)).Id;
        Command(action: () => CampVictoryTests.Destroy(session: _session, portal: "right.portal.1", id: striker));
        RunTo(at: Dusk + 1_800_000 - 35_000);
        PortalBarrierTests.Hurt(session: _session, portalId: "left.portal.1", health: _whole);
        Rally(player: First, send: true);
        RunTo(at: Dusk + 1_800_000 - 20_000);
        string member = Root.Campaign.Orders.ShouldHaveSingleItem().Members[^1];
        Command(action: () => Kill(victims: member));
        RunTo(at: Dusk + 1_800_000);
        Root.Campaign.Orders.ShouldHaveSingleItem().Phase.ShouldBe(expected: AssaultPhase.Outbound);
    }

    /// <summary>
    /// The night wave reaches the camp. Just before the dawn everybody without a player dies, and the host too. Nobody
    /// is free then, so the host waits for a survivor over the dawn. One late zombie is still far away and turns back.
    /// </summary>
    private void ThirdNight()
    {
        RunTo(at: End - 8000);
        Command(action: () => Kill(victims: [.. _session.Population.Candidates()
                .Select(selector: row => row.Id)]));
        Fall(player: Host);
        Root.Succession.Waiting.ShouldHaveSingleItem().BindingId.ShouldBe(expected: "local");
        _ = ZombieArchetypeTests.Zombie(session: _session, archetype: "brute", x: CampOrderTests.Relative(
                session: _session, x: -90_000));
        RunTo(at: End);
    }

    /// <summary>
    /// Steps to this time and samples every 45 s, one second before each dusk and dawn and right at it. The steps are
    /// short near a dusk or a dawn and after a command. Whoever died asks for another survivor.
    /// </summary>
    private void RunTo(long at)
    {
        while (Now < at)
        {
            _session.Ended.ShouldBeFalse(customMessage: "The camp fell.");
            long now = Now;
            long day = now / 900_000 * 900_000;
            long turn = now < day + 600_000 ? day + 600_000 : day + 900_000;
            bool near = turn - now <= 10_000 || now - day < 10_000
                    || now >= day + 600_000 && now < day + 610_000;
            long next = new[] { now + (near || now < _calmFrom ? 1000 : 5000), at, turn, turn - 1000,
                ((now / Pause) + 1) * Pause }.Where(predicate: time => time > now).Min();
            _session.Step(elapsedMilliseconds: next - now);
            if (next == turn || next == turn - 1000 || next % Pause == 0)
            {
                Sample(turn: next == turn);
            }

            Rise();
        }
    }

    private void Command(Action action)
    {
        action();
        _calmFrom = Now + 20_000;
        Sample(turn: false);
    }

    private void Sample(bool turn)
    {
        FoundationSession next = _sample?.Invoke(arg1: _session, arg2: turn) ?? _session;
        if (ReferenceEquals(objA: next, objB: _session))
        {
            return;
        }

        _session = next;
        if (Now >= End)
        {
            return;
        }

        foreach (string player in _bindings.Keys.Where(predicate: name => name is not Host).ToArray())
        {
            Join(player: player);
        }
    }

    /// <summary>
    /// Lets a guest in, always with the first free survivor. A run gives a player its own survivor back or draws one,
    /// so the script makes the run remember the wanted one before. Else the third night kills the host too early.
    /// </summary>
    private void Join(string player)
    {
        _joins++;
        string binding = FormattableString.Invariant(formattable: $"{player}.{_joins}");
        _bindings[key: player] = binding;
        if (_session.Population.Candidates().FirstOrDefault() is { } free)
        {
            _session.Persistence.Links = _session.Persistence.Links.With(player: player, survivor: free.Id);
        }

        _session.AddParticipant(bindingId: binding, playerId: player, actorId: binding + ".actor", label: player)
                .ShouldBeTrue();
        _session.MarkReady(bindingId: binding).ShouldBeTrue();
    }

    private ItemActionController Control(string player)
    {
        string binding = _bindings[key: player];
        return new ItemActionController(sessionId: "combat", bindingId: binding,
                generation: _session.Population.FindLease(bindingId: binding).ShouldNotBeNull().Generation);
    }

    private string Survivor(string player)
    {
        return _session.Population.FindLivingControl(bindingId: _bindings[key: player]).ShouldNotBeNull().SurvivorId;
    }

    /// <summary>
    /// Lets a stand-in kill each of these survivors by a real strike, far behind the portals and each at its own place.
    /// </summary>
    private void Kill(params string[] victims)
    {
        long first = -150_000 - (_deaths * 3000);
        _deaths += victims.Length;
        CampSafetyTests.Seed(session: _session, edit: root =>
        {
            for (int index = 0; index < victims.Length; index++)
            {
                CampSafetyTests.Move(root: root, id: victims[index], x: first - (index * 3000));
                CampReservesTests.DropWalk(root: root, survivorId: victims[index]);
            }
        });
        for (int index = 0; index < victims.Length; index++)
        {
            string victim = victims[index];
            _session.TryUpdateVitals(survivorId: victim, health: 1, stamina: 100).ShouldBeTrue();
            SurvivorsMeleeTests.Enemy(session: _session, id: "enemy-" + victim, x: first - (index * 3000) + 500);
            _session.AttackUncontrolled(survivorId: "enemy-" + victim, sequence: 1).Hits.ShouldHaveSingleItem()
                    .Lethal.ShouldBeTrue();
        }
    }

    /// <summary>A player dies and waits until it may ask for another survivor.</summary>
    private void Fall(string player)
    {
        Command(action: () => Kill(victims: Survivor(player: player)));
        RunTo(at: Now + (long)_session.Definitions.RespawnDelay);
    }

    /// <summary>Each dead player asks for another survivor as soon as it may.</summary>
    private void Rise()
    {
        foreach (string binding in _bindings.Values.ToArray())
        {
            if (_session.ReadSuccession(bindingId: binding) is not { Status: SuccessionStatus.Ready } death)
            {
                continue;
            }

            Command(action: () => _session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat",
                    bindingId: binding, deathGeneration: death.DeathGeneration.GetValueOrDefault(),
                    sequence: ++_sequence)]).Single().Status.ShouldBeOneOf(expected: [SuccessionStatus.Assigned,
                        SuccessionStatus.Waiting]));
        }
    }

    /// <summary>A guest goes to the left rally and pays for a squad, or calls the present one back.</summary>
    private void Rally(string player, bool send)
    {
        RallyOffer offer = RallyOrderTests.Offer(session: _session);
        CampReservesTests.Place(session: _session, survivorId: Survivor(player: player), x: CampOrderTests.Relative(
                session: _session, x: offer.X));
        ItemActionController control = Control(player: player);
        _sequence++;
        if (send)
        {
            _ = CampRecruitTests.Fund(session: _session, amount: offer.Price, owner: Survivor(player: player), x: 1);
            Command(action: () => RallyOrderTests.Send(session: _session, sequence: _sequence, price: offer.Price,
                    target: offer.Next, controller: control).status.ShouldBe(expected: CampActionStatus.Accepted));
            return;
        }

        Command(action: () => RallyOrderTests.Recall(session: _session, sequence: _sequence,
                order: offer.Order.ShouldNotBeNull().Id, controller: control).status.ShouldBe(
                        expected: CampActionStatus.Accepted));
    }

    /// <summary>The host orders the first wall of the left side.</summary>
    private void Order()
    {
        CampReservesTests.Place(session: _session, survivorId: Survivor(player: Host), x: CampOrderTests.Relative(
                session: _session, x: -25_000));
        _ = CampRecruitTests.Fund(session: _session, amount: 20, owner: Survivor(player: Host), x: 1);
        Command(action: () => CampOrderTests.Build(session: _session, sequence: ++_sequence, site: "left.wall.1",
                price: 20, controller: Control(player: Host)).status.ShouldBe(expected: CampActionStatus.Accepted));
    }

    /// <summary>A guest opens the body of a dead survivor, takes one thing and goes back to the camp.</summary>
    private void Loot(string player)
    {
        string own = Survivor(player: player);
        string[] dressed = [.. Root.Inventory.Items.Select(selector: row => row.Location).OfType<CorpseEquipment>()
                .Select(selector: row => row.CorpseId)];
        WorldAnchor body = Root.World.Anchors.First(predicate: row => dressed.Contains(value: row.Id,
                comparer: StringComparer.Ordinal));
        CampReservesTests.Place(session: _session, survivorId: own, x: CampOrderTests.Relative(session: _session,
                x: body.Contact.X));
        ItemActionOutcome open = _session.ItemActions.Submit(controller: Control(player: player),
                sequence: ++_sequence, request: new SelectTargetRequest(target: new ExternalAccessTarget(
                        kind: WorldAccess.Corpse, id: body.Id)));
        open.Status.ShouldBe(expected: ItemActionStatus.Ready);
        ItemActionView view = open.View.ShouldNotBeNull();
        InventoryItem taken = view.External.First(predicate: row => row.Location is CorpseEquipment);
        Command(action: () => _session.ItemActions.Submit(controller: Control(player: player),
                sequence: ++_sequence, request: new QuickTransferRequest(expected: _session.Inventory.PathTo(
                        itemId: taken.Id).ShouldNotBeNull(), token: view.Selection.ShouldNotBeNull().Token,
                        direction: QuickTransferDirection.Withdraw)).Status.ShouldBe(
                                expected: ItemActionStatus.Applied));
        CampReservesTests.Place(session: _session, survivorId: own, x: CampOrderTests.Relative(session: _session,
                x: -9000));
    }
}

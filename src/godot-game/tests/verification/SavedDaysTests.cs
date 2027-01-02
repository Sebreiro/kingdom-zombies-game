using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that every state of three hard days can be saved and opened.</summary>
[Trait("Tier", "1")]
public sealed class SavedDaysTests
{
    /// <summary>
    /// A host and three guests play three days with waves, squads, deaths, work and loot. Each sample is saved and
    /// opened by the host, and each third one also by a guest. At each dusk and dawn the play goes on with the opened
    /// run. Nothing is ever refused, and each state of the list was there.
    /// </summary>
    [Fact]
    public void SavedDays_ThreeDaysWithGuests_EveryStateOpens()
    {
        var missing = new HashSet<string>(collection: _states, comparer: StringComparer.Ordinal);
        var members = new HashSet<string>(comparer: StringComparer.Ordinal);
        int samples = 0;
        int guests = 0;
        FoundationSession last = Play(sample: (run, turn) =>
        {
            missing.ExceptWith(other: States(root: CampRolesTests.Root(session: run), members: members));
            byte[] body = SavedRunTests.Body(session: run);
            var saved = SavedRun.FromBody(json: body);
            saved.ToBody().ShouldBe(expected: body);
            FoundationSession opened = Open(saved: saved, player: "host");
            if (samples % 3 == 0 && run.Snapshot.Participants.Length > 1)
            {
                guests++;
                string player = run.Snapshot.Participants[1 + (guests % (run.Snapshot.Participants.Length - 1))].Actor
                        .PlayerId;
                Open(saved: saved, player: player).Step(elapsedMilliseconds: 1000);
            }

            samples++;
            (turn ? Open(saved: saved, player: "host") : opened).Step(elapsedMilliseconds: 1000);
            return turn ? opened : run;
        });
        missing.ShouldBeEmpty(customMessage: string.Join(separator: ", ", values: missing));
        samples.ShouldBeGreaterThanOrEqualTo(expected: 60);
        guests.ShouldBeGreaterThanOrEqualTo(expected: 20);
        last.Ended.ShouldBeFalse();
        last.LocalWorld.elapsedMilliseconds.ShouldBe(expected: 3_600_000);
    }

    /// <summary>
    /// Plays the three days and gives the run at the last dawn. The caller gets the run at each sample, with true right
    /// after a dusk or a dawn, and the play goes on with the run that it gives back.
    /// </summary>
    internal static FoundationSession Play(Func<FoundationSession, bool, FoundationSession>? sample = null)
    {
        return new SavedDaysRun(sample: sample).Play();
    }

    private static readonly string[] _states =
    [
        "squad out", "squad back", "zombie attack", "zombie retreat", "wave Defense", "wave Retaliation",
        "wave Regular", "missile", "player waits", "guest dead", "host dead", "member dead", "corpse with goods",
        "paid work", "guest plays", "guest left",
    ];

    private static FoundationSession Open(SavedRun saved, string player)
    {
        return RunResume.Open(saved: saved, sessionId: "combat", playerId: player, actorId: player + ".opened",
                label: player);
    }

    /// <summary>Names each state of the list that the run has now.</summary>
    private static IEnumerable<string> States(RunPublication root, HashSet<string> members)
    {
        members.UnionWith(other: root.Campaign.Orders.SelectMany(selector: order => order.Members));
        string[] dead = [.. root.Snapshot.Participants.Where(predicate: row => root.Population.FindLivingControl(
                bindingId: row.BindingId) is null).Select(selector: row => row.BindingId)];
        bool waits = !root.Succession.Waiting.IsEmpty;
        bool alone = root.Snapshot.Participants.Length is > 1 and < 4;
        return
        [
            .. root.Campaign.Orders.Select(selector: order => order.Phase == AssaultPhase.Outbound
                    ? "squad out" : "squad back"),
            .. root.Campaign.Zombies.Where(predicate: row => Living(root: root, id: row.Id)).Select(selector: row =>
                    row.Mode == ZombieMode.Attack ? "zombie attack" : "zombie retreat"),
            .. root.Campaign.Waves.Select(selector: wave => "wave " + wave.Kind),
            .. root.Combat.Arrows.Select(selector: _ => "missile"),
            .. dead.Select(selector: binding => binding is "local" ? "host dead" : "guest dead"),
            .. members.Where(predicate: id => !Living(root: root, id: id)).Select(selector: _ => "member dead"),
            .. root.World.Anchors.Where(predicate: row => row.Kind == WorldAccess.Corpse && root.Inventory.HasLoot(
                    id: row.Id)).Select(selector: _ => "corpse with goods"),
            .. root.Camp.Sites.Structures.Where(predicate: row => row.Order is { WorkDone: > 0 }).Select(
                    selector: _ => "paid work"),
            .. root.Population.Leases.Where(predicate: row => row.BindingId is not "local").Select(
                    selector: _ => "guest plays"),
            waits ? "player waits" : "",
            alone ? "guest left" : "",
        ];
    }

    private static bool Living(RunPublication root, string id)
    {
        return root.Population.Survivors.Any(predicate: row => row.Health > 0
                && StringComparer.Ordinal.Equals(x: row.Id, y: id));
    }
}

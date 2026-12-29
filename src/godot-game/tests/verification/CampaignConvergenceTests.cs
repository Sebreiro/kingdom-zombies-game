using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a host and three guests share one campaign, that every start is repeatable, and that names never decide
/// who is who. The rows of the audit are read as text, like the drivers of the game read them.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampaignConvergenceTests
{
    /// <summary>
    /// A host and three guests see the same campaign after each kind of event: a send, a night wave, a recall, a
    /// destroyed portal, the victory, Continue and a defeat.
    /// </summary>
    [Fact]
    public void FourPeers_WholeCampaign_Converge()
    {
        var table = new Table(mode: "camp-siege", run: _squad.Value);
        Converge(table: table);
        FoundationCoordinator guest = table.Guests[0];
        _ = CampRecruitTests.Fund(session: table.Run, amount: 25, owner: Survivor(run: table.Run,
                binding: guest.BindingId));
        Order(table: table, guest: guest, kind: "camp-assault", request: Send);
        Rally(world: Converge(table: table)).ShouldBe(expected: ("Out", "assault.left.1", 8, 0));

        table.Run.Step(elapsedMilliseconds: 1000);
        CampaignWorld night = Converge(table: table);
        (night.Night, night.Stage).ShouldBe(expected: (true, 0));
        Audit(run: table.Run).GetProperty(propertyName: "Waves").GetArrayLength().ShouldBe(expected: 2);
        for (int second = 0; second < 9; second++)
        {
            table.Run.Step(elapsedMilliseconds: 1000);
        }

        Order(table: table, guest: guest, kind: "camp-recall", request: Recall);
        Rally(world: Converge(table: table)).ShouldBe(expected: ("Returning", "assault.left.1", 0, 8));

        Hit(run: table.Run, damage: 10_000);
        CampaignWorld fallen = Converge(table: table);
        fallen.Portals.Select(selector: portal => (portal.Id, portal.Health == 0)).ShouldBe(expected:
                [("left.portal.1", false), (Last, true)]);
        fallen.Outcome.ShouldBeNull();

        var end = new Table(mode: "camp-last-portal");
        Hit(run: end.Run, damage: 10_000);
        CampaignWorld won = Converge(table: end);
        (won.VictoryShown, won.Defeated).ShouldBe(expected: (true, false));
        end.Host.DismissVictory().ShouldBeTrue();
        CampaignWorld closed = Converge(table: end);
        (closed.VictoryShown, closed.Outcome.ShouldNotBeNull().Dismissed).ShouldBe(expected: (false, true));
        CampDefeatTests.Batter(session: end.Run, health: 0);
        CampaignWorld lost = Converge(table: end);
        (lost.Defeated, lost.Outcome.ShouldNotBeNull().MainDestroyed).ShouldBe(expected: (true, true));
        lost.Outcome.VictoryAt.ShouldNotBeNull();
    }

    /// <summary>
    /// Four players act in one run. One sends a squad while three strike, then all walk, and then one calls the squad
    /// back while three strike. The restored run has all four with their survivors, the squad on its way back and the
    /// receipts: it answers each repeated command without doing it again and goes on like the first run.
    /// </summary>
    [Fact]
    public void Phase08_E158_SeveralPlayersAndReceipts_Restore()
    {
        FoundationSession run = Squad();
        (string binding, string player)[] players = [("local", "host"), .. Enumerable.Range(start: 2, count: 3)
                .Select(selector: number => ("seat-" + number, "player-" + number))];
        foreach ((string binding, string player) in players[1..])
        {
            SurvivorsDeathTests.Remember(session: run, player: player);
            run.AddParticipant(bindingId: binding, playerId: player, actorId: "actor-" + player, label: "Guest")
                    .ShouldBeTrue();
            run.MarkReady(bindingId: binding).ShouldBeTrue();
        }

        string payer = Survivor(run: run, binding: players[1].binding);
        CampReservesTests.Place(session: run, survivorId: payer, x: CampOrderTests.Relative(session: run, x: -9000));
        _ = CampRecruitTests.Fund(session: run, amount: 25, owner: payer);
        (string, bool)[] Act(FoundationSession session, string kind, JsonElement request, long sequence)
        {
            return [.. players.Select(selector: row => Dispatch(run: session, player: row, kind: row == players[1]
                    ? kind : "attack", request: row == players[1] ? request : _strike, sequence: sequence))];
        }

        (string, bool)[] done = [.. Enumerable.Repeat(element: ("Accepted", false), count: 4)];
        Act(session: run, kind: "camp-assault", request: Send, sequence: 1).ShouldBe(expected: done);
        CampPaymentTests.Carried(session: run, survivorId: payer).ShouldBe(expected: 0);
        for (int second = 0; second < 10; second++)
        {
            run.Step(elapsedMilliseconds: 1000);
        }

        Act(session: run, kind: "camp-recall", request: Recall, sequence: 2).ShouldBe(expected: done);
        foreach ((string binding, string player) in players)
        {
            Walk(run: run, binding: binding, player: player).ShouldBeTrue();
        }

        run.Step(elapsedMilliseconds: 100);
        byte[] captured = run.CaptureRunSnapshot();
        FoundationSession restored = Load(data: captured);
        restored.Snapshot.Participants.Select(selector: row => row.Actor.PlayerId).ShouldBe(expected:
                players.Select(selector: row => row.player));
        restored.Population.Leases.ShouldBe(expected: run.Population.Leases);
        Audit(run: restored).GetProperty(propertyName: "Orders").EnumerateArray().ShouldHaveSingleItem()
                .GetProperty(propertyName: "Phase").GetString().ShouldBe(expected: "Returning");
        Act(session: restored, kind: "camp-recall", request: Recall, sequence: 2).ShouldBe(
                expected: Enumerable.Repeat(element: ("Accepted", true), count: 4));
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        CampCoherenceTests.LockStep(first: run, second: restored, steps: [1, 98, 250, 1000]);
    }

    /// <summary>
    /// Every start mode of the camp gives its own run with its own secret, twice the same, whatever started in between.
    /// The list here and the list of the game are equal, so a new mode needs a row. A name that only looks like a mode
    /// is none.
    /// </summary>
    [Fact]
    public void Phase08_E159_EachStartMode_HasItsOwnRun()
    {
        string source = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/core/combat/RunCombatFixture.cs"));
        int start = source.IndexOf(value: "bool IsCamp(", comparisonType: StringComparison.Ordinal);
        string rule = source[start..source.IndexOf(value: ';', startIndex: start)].Replace(
                oldValue: "CampJobsFixture.Mode", newValue: '"' + CampJobsFixture.Mode + '"',
                comparisonType: StringComparison.Ordinal);
        rule.Split(separator: '"').Where(predicate: (_, index) => index % 2 == 1).ShouldBe(expected: _modes);
        var runs = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        List<string> secrets = [];
        foreach (string mode in _modes)
        {
            RunCombatFixture.IsCamp(mode: mode).ShouldBeTrue(customMessage: mode);
            FoundationSession run = Start(mode: mode);
            run.FixtureMode.ShouldBe(expected: mode);
            runs.Add(key: mode, value: Encoding.UTF8.GetString(bytes: run.CaptureRunSnapshot()));
            secrets.Add(item: Secret(text: Audit(run: run).GetRawText()));
        }

        foreach (string mode in _modes)
        {
            Encoding.UTF8.GetString(bytes: Start(mode: mode).CaptureRunSnapshot()).ShouldBe(
                    expected: runs[key: mode]);
        }

        secrets.ShouldBeUnique(comparer: StringComparer.Ordinal);
        foreach (string name in new[] { "camp-new", "Camp", "camp ", "c\u0430mp", "camp\u2010siege", "" })
        {
            RunCombatFixture.IsCamp(mode: name).ShouldBeFalse();
            Should.Throw<InvalidDataException>(actual: () => RunCombatFixture.Create(mode: name, sessionId: "scenario",
                    playerId: "host", actorId: "actor", definitions: _definitions.Value));
        }
    }

    /// <summary>
    /// A run in which nothing happened still gives a whole row: every member is there, lists are empty and not
    /// missing, and an end that did not come is null. A run without a camp gives the same members. A closed run gives
    /// no row at all, so nobody takes missing evidence for a quiet run.
    /// </summary>
    [Fact]
    public void Phase08_E160_NothingHappened_IsStillARow()
    {
        string[]? names = null;
        foreach (FoundationSession run in _modes.Select(selector: Start).Append(
                element: SurvivorsMeleeTests.Start()))
        {
            run.Step(elapsedMilliseconds: 0);
            JsonElement row = Audit(run: run);
            string[] members = [.. row.EnumerateObject().Select(selector: member => member.Name)];
            names ??= members;
            members.ShouldBe(expected: names);
            foreach (string list in new[] { "Waves", "Zombies", "PortalHits", "Orders" })
            {
                row.GetProperty(propertyName: list).GetRawText().ShouldBe(expected: "[]", customMessage: list);
            }

            row.GetProperty(propertyName: "Outcome").GetRawText().ShouldBe(expected: "{\"VictoryAt\":null,"
                    + "\"VictoryDay\":null,\"Dismissed\":false,\"DefeatAt\":null,\"DefeatDay\":null,"
                    + "\"MainDestroyed\":false,\"NoSurvivors\":false}");
            run.Close();
            run.ReadCampaignAudit().ShouldBeNull();
        }

        names.ShouldNotBeNull().Length.ShouldBe(expected: 18);
    }

    /// <summary>
    /// Held-out: labels are free text. Four players have the same name, a name in another script, or one name in two
    /// forms of Unicode. They stay four players with four survivors, only the player who sends the squad pays, and no
    /// ID has a part of a name. The campaign and its audit rows are the same as with four plain names.
    /// </summary>
    [Fact]
    public void Phase08_E161_EqualAndForeignNames_NeverMixIdentities()
    {
        const string Composed = "Zo\u00eb";
        const string Decomposed = "Zoe\u0308";
        string[][] sets =
        [
            ["Quinn", "Wyatt", "Zack", "Yvonne"], [Composed, Composed, Composed, Composed],
            ["\u0417\u043e\u044f", "\u0417\u043e\u044f", "\u0417\u043e\u044f", "\u0417\u043e\u044f"],
            [Composed, Decomposed, Composed, Decomposed],
        ];
        string[]? plain = null;
        foreach (string[] labels in sets)
        {
            var table = new Table(mode: "camp-siege", run: _squad.Value, labels: labels);
            Converge(table: table);
            FoundationCoordinator[] peers = [table.Host, .. table.Guests];
            foreach (FoundationCoordinator peer in peers)
            {
                peer.Snapshot.ShouldNotBeNull().Participants.Select(selector: row => row.Label).ShouldBe(
                        expected: labels);
            }

            string[] survivors = [.. peers.Select(selector: peer => Survivor(run: table.Run, binding: peer.BindingId))];
            foreach (string survivor in survivors)
            {
                _ = CampRecruitTests.Fund(session: table.Run, amount: 25, owner: survivor);
            }

            Dictionary<string, long> money = Money(run: table.Run);
            Order(table: table, guest: table.Guests[0], kind: "camp-assault", request: Send);
            Dictionary<string, long> after = Money(run: table.Run);
            money.Where(predicate: row => after[key: row.Key] != row.Value).Select(selector: row => (row.Key,
                    row.Value - after[key: row.Key])).ShouldBe(expected: [(survivors[1], 25)]);
            Converge(table: table);
            Hit(run: table.Run, damage: 1);
            table.Run.Step(elapsedMilliseconds: 2500);
            Converge(table: table);

            JsonElement audit = Audit(run: table.Run);
            JsonElement order = audit.GetProperty(propertyName: "Orders").EnumerateArray().ShouldHaveSingleItem();
            order.GetProperty(propertyName: "Payer").GetString().ShouldBe(expected: survivors[1]);
            string[] members = [.. order.GetProperty(propertyName: "Members").EnumerateArray().Select(
                    selector: row => row.GetString().ShouldNotBeNull())];
            members.Length.ShouldBe(expected: 8);
            members.Concat(second: survivors).ShouldBeUnique(comparer: StringComparer.Ordinal);
            FoundationParticipantState[] seats = [.. table.Run.Snapshot.Participants];
            string[] ids = [.. survivors, .. members, .. seats.SelectMany(selector: row => new[] { row.BindingId,
                row.Actor.PlayerId, row.Actor.ActorId })];
            ids.ShouldAllBe(elementPredicate: id => id.All(predicate: letter => letter < 128));
            seats.SelectMany(selector: row => new[] { row.BindingId, row.Actor.PlayerId, row.Actor.ActorId })
                    .ShouldBeUnique(comparer: StringComparer.Ordinal);

            string[] evidence = [audit.GetRawText(), World(run: table.Run, bindings: [.. seats.Select(
                    selector: row => row.BindingId)])];
            labels.Where(predicate: label => ids.Concat(second: evidence).Any(predicate: text => text.Contains(
                    value: label, comparisonType: StringComparison.OrdinalIgnoreCase))).ShouldBeEmpty();
            plain ??= evidence;
            evidence.ShouldBe(expected: plain);
        }
    }

    /// <summary>
    /// The audit rows of a run have an order: the time and the numbers of waves, zombies and orders never go back,
    /// also when the run is restored in the middle, and every list is sorted by its IDs.
    /// </summary>
    [Fact]
    public void Phase08_E162_AuditRows_HaveAnOrder()
    {
        FoundationSession run = Load(data: _squad.Value);
        string payer = Survivor(run: run, binding: "local");
        CampReservesTests.Place(session: run, survivorId: payer, x: CampOrderTests.Relative(session: run, x: -9000));
        _ = CampRecruitTests.Fund(session: run, amount: 25, owner: payer);
        PortalBarrierTests.Hurt(session: run, portalId: Last, health: 50);
        List<(long elapsed, long trigger, long zombie, long order)> rows = [];
        for (int step = 0; step < 12; step++)
        {
            if (step == 0)
            {
                Audit(run: run).GetProperty(propertyName: "LastOrder").GetInt64().ShouldBe(expected: 0);
                Dispatch(run: run, player: ("local", "host"), kind: "camp-assault", request: Send, sequence: 1)
                        .ShouldBe(expected: ("Accepted", false));
            }
            else if (step == 3)
            {
                Hit(run: run, damage: 100);
            }
            else if (step == 7)
            {
                string before = Audit(run: run).GetRawText();
                run = Load(data: run.CaptureRunSnapshot());
                Audit(run: run).GetRawText().ShouldBe(expected: before);
            }

            JsonElement row = Audit(run: run);
            rows.Add(item: (Number(row: row, name: "Elapsed"), Number(row: row, name: "NextTrigger"),
                    Number(row: row, name: "LastZombie"), Number(row: row, name: "LastOrder")));
            foreach (string list in new[] { "Waves", "Zombies", "Portals", "Orders" })
            {
                string[] ids = [.. row.GetProperty(propertyName: list).EnumerateArray().Select(selector: item =>
                        item.GetProperty(propertyName: "Id").GetString().ShouldNotBeNull())];
                string[] sorted = [.. ids.Distinct(comparer: StringComparer.Ordinal).Order(
                        comparer: StringComparer.Ordinal)];
                ids.ShouldBe(expected: sorted, customMessage: list);
            }

            long[] triggers = [.. row.GetProperty(propertyName: "Waves").EnumerateArray().Select(selector: wave =>
                    Number(row: wave, name: "Trigger"))];
            triggers.ShouldBeUnique();
            long next = rows[^1].trigger;
            triggers.ShouldAllBe(elementPredicate: trigger => trigger < next);
            run.Step(elapsedMilliseconds: step switch
            {
                0 or 1 => 400,
                < 10 => 1000,
                _ => 15_000,
            });
        }

        for (int index = 1; index < rows.Count; index++)
        {
            rows[index].elapsed.ShouldBeGreaterThan(expected: rows[index - 1].elapsed);
            rows[index].trigger.ShouldBeGreaterThanOrEqualTo(expected: rows[index - 1].trigger);
            rows[index].zombie.ShouldBeGreaterThanOrEqualTo(expected: rows[index - 1].zombie);
            rows[index].order.ShouldBeGreaterThanOrEqualTo(expected: rows[index - 1].order);
        }

        (rows[^1].trigger, rows[^1].order).ShouldBe(expected: (5, 1));
        rows[^1].zombie.ShouldBeGreaterThan(expected: rows[7].zombie);
    }

    /// <summary>
    /// The same start with the same steps gives the same rows, letter by letter, also in a session with another ID. The
    /// secret is in every row. A start mode has one fixed secret, and an ordinary run has the one that its host drew. A
    /// driver request that is sent twice has one effect, and reading a row twice changes nothing.
    /// </summary>
    [Fact]
    public void Phase08_E163_RepeatedScenario_GivesEqualRows()
    {
        string[] first = [.. Scenario(run: Start(mode: "camp-siege"))];
        Scenario(run: Start(mode: "camp-siege")).ShouldBe(expected: first);
        Scenario(run: Start(mode: "camp-siege", id: "another")).ShouldBe(expected: first);
        Scenario(run: Start(mode: "camp-siege"), twice: true).ShouldBe(expected: first);
        string secret = first.Select(selector: Secret).Distinct(
                comparer: StringComparer.Ordinal).ShouldHaveSingleItem();
        string[] others = [.. new[]
        {
            Start(mode: "camp-last-portal"), Ordinary(id: "scenario"), Ordinary(id: "another"),
        }.Select(selector: run => Secret(text: Audit(run: run).GetRawText()))];
        others.Append(element: secret).ShouldBeUnique(comparer: StringComparer.Ordinal);
        Secret(text: Audit(run: Ordinary(id: "another")).GetRawText()).ShouldBe(expected: others[2]);
    }

    /// <summary>
    /// Two hosts with three guests each play at the same time. Each guest has the truth of its own host and nothing of
    /// the other one: the secrets, the waves and the end are its own. A guest gets no word about the secret, the
    /// waves or a portal that nobody has seen, and only the owner of a run can read its audit.
    /// </summary>
    [Fact]
    public void Phase08_E164_HostsAndPeers_KeepOneTruthEach()
    {
        Table[] tables = [new Table(mode: "camp-siege", run: _squad.Value), new Table(mode: "camp-last-portal")];
        foreach (int round in Enumerable.Range(start: 1, count: 3))
        {
            foreach ((Table table, int index) in tables.Select(selector: (table, index) => (table, index)))
            {
                Hit(run: table.Run, damage: 100 + index, sequence: round);
                table.Run.Step(elapsedMilliseconds: 1000 - (500 * index));
                Converge(table: table);
            }
        }

        decimal[] health = new decimal[2];
        int[] unseen = new int[2];
        foreach ((Table table, int index) in tables.Select(selector: (table, index) => (table, index)))
        {
            RunPublication root = Root(run: table.Run);
            root.Campaign.Waves.ShouldNotBeEmpty();
            string[] hidden = [.. root.Campaign.Portals.Where(predicate: portal => !Seen(root: root, portal: portal))
                    .Select(selector: portal => portal.Id)];
            string[] secrets = ["\"Secret\"", "\"Waves\"", "\"NextTrigger\"", "\"LastDefenseAt\"", "\"wave.", .. hidden,
                .. tables.Select(selector: other => Root(run: other.Run).Campaign.Secret)];
            table.Host.ReadCampaignAudit().ShouldNotBeNull();
            foreach (FoundationCoordinator guest in table.Guests)
            {
                guest.ReadCampaignAudit().ShouldBeNull();
            }

            string sent = table.History.ToString();
            secrets.Where(predicate: secret => sent.Contains(value: secret,
                    comparisonType: StringComparison.OrdinalIgnoreCase)).ShouldBeEmpty();
            health[index] = root.Campaign.Portals.Single(predicate: portal => portal.Id is Last).Health;
            unseen[index] = hidden.Length;
            sent.Contains(value: Last, comparisonType: StringComparison.Ordinal).ShouldBe(expected: index == 0);
        }

        health.ShouldBe(expected: [2200, 2197]);
        unseen.ShouldBe(expected: [4, 6]);

        tables.Select(selector: table => Root(run: table.Run).Campaign.Secret).ShouldBeUnique(
                comparer: StringComparer.Ordinal);
        Hit(run: tables[1].Run, damage: 10_000, sequence: 4);
        tables.Select(selector: table => Converge(table: table).VictoryShown).ShouldBe(expected: [false, true]);
    }

    private const string Last = CampVictoryTests.Last;

    /// <summary>The start modes of the camp. Each one needs a place here.</summary>
    private static readonly string[] _modes =
    [
        "camp", "camp-breach", "camp-portal", "camp-works", "camp-last-portal", "camp-siege",
        CampJobsFixture.Mode,
    ];

    private static readonly JsonElement _strike = JsonSerializer.SerializeToElement(value: new
    {
        AimX = (double?)null,
        AimY = (double?)null,
    });

    private static readonly Lazy<RunDefinitions> _definitions = new(valueFactory: () => RunDefinitions.Load(
            read: SurvivorsLoadTests.Resource));

    /// <summary>
    /// The bytes of a run 1 s before the first night wave, with places for four players and a ready squad of eight at
    /// the left rally.
    /// </summary>
    private static readonly Lazy<byte[]> _squad = new(valueFactory: () => Squad().CaptureRunSnapshot());

    private static JsonElement Send => JsonSerializer.SerializeToElement(value: new
    {
        Rally = "left.rally",
        Price = 25,
        Target = "left.portal.1",
    });

    private static JsonElement Recall => JsonSerializer.SerializeToElement(value: new
    {
        Rally = "left.rally",
        Order = "assault.left.1",
    });

    private static RunPublication Root(FoundationSession run)
    {
        return CampSeamTests.Root(session: run);
    }

    private static FoundationSession Start(string mode)
    {
        return Start(mode: mode, id: "scenario");
    }

    private static FoundationSession Start(string mode, string id)
    {
        return CampCombatFixture.CreateCamp(mode: mode, sessionId: id, playerId: "host", actorId: "actor",
                definitions: _definitions.Value);
    }

    /// <summary>Gives a run as a player starts it, without a start mode.</summary>
    private static FoundationSession Ordinary(string id)
    {
        return new FoundationSession(sessionId: id, playerId: "host", actorId: "actor", secret: id,
                world: RunWorld.Foundation, definitions: _definitions.Value, authoredCamp: true);
    }

    private static FoundationSession Load(byte[] data)
    {
        FoundationSession session = Start(mode: "camp-siege");
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return session;
    }

    private static FoundationSession Squad()
    {
        FoundationSession run = RallyOrderTests.Muster(fighters: RallyOrderTests.Mixed(first: 5, melee: 4, archers: 4,
                x: -9000));
        ZombieRetreatTests.SetClock(session: run, at: RegularWaveTests.Dusk - 1000);
        return run;
    }

    private static JsonElement Audit(FoundationSession run)
    {
        return run.ReadCampaignAudit().ShouldNotBeNull();
    }

    private static long Number(JsonElement row, string name)
    {
        return row.GetProperty(propertyName: name).GetInt64();
    }

    private static string Text(long number)
    {
        return FormattableString.Invariant(formattable: $"{number}");
    }

    private static string Secret(string text)
    {
        using var document = JsonDocument.Parse(json: text);
        return document.RootElement.GetProperty(propertyName: "Secret").GetString().ShouldNotBeNull();
    }

    /// <summary>Finds the survivor of a player.</summary>
    private static string Survivor(FoundationSession run, string binding)
    {
        return run.Population.FindLease(bindingId: binding).ShouldNotBeNull().SurvivorId;
    }

    private static Dictionary<string, long> Money(FoundationSession run)
    {
        return run.Population.Survivors.Where(predicate: row => !row.Hostile).ToDictionary(keySelector: row => row.Id,
                elementSelector: row => CampPaymentTests.Carried(session: run, survivorId: row.Id),
                comparer: StringComparer.Ordinal);
    }

    private static (string status, bool replayed) Dispatch(FoundationSession run,
            (string binding, string player) player, string kind, JsonElement request, long sequence)
    {
        long epoch = run.Population.FindLease(bindingId: player.binding).ShouldNotBeNull().Generation;
        (string status, bool replayed, _) = run.DispatchRunAction(identity: (run.Snapshot.SessionId, player.binding,
                player.player), key: (Survivor(run: run, binding: player.binding), epoch, sequence), kind: kind,
                request: request);
        return (status, replayed);
    }

    private static bool Walk(FoundationSession run, string binding, string player)
    {
        string actor = run.Snapshot.Participants.Single(predicate: row => CampOrderTests.Same(left: row.BindingId,
                right: binding)).Actor.ActorId;
        return run.TryAccept(command: new FoundationMovementCommand(sessionId: run.Snapshot.SessionId, playerId: player,
                actorId: actor, direction: 1, bindingId: binding, sequence: 1), trustedBinding: binding,
                trustedPlayer: player, trustedActor: actor);
    }

    /// <summary>Hits the first right portal with the request of the test driver.</summary>
    private static void Hit(FoundationSession run, decimal damage, long sequence = 1, bool replayed = false)
    {
        Dispatch(run: run, player: ("local", "host"), kind: "fixture-portal-attack",
                request: JsonSerializer.SerializeToElement(value: new { Target = Last, Damage = damage }),
                sequence: sequence).ShouldBe(expected: ("Accepted", replayed));
    }

    /// <summary>
    /// Plays the first night with a hit and a destruction at its start, and gives an audit row after every step. It can
    /// send the hit twice and read each row twice.
    /// </summary>
    private static IEnumerable<string> Scenario(FoundationSession run, bool twice = false)
    {
        ZombieRetreatTests.SetClock(session: run, at: RegularWaveTests.Dusk - 3000);
        PortalBarrierTests.Hurt(session: run, portalId: Last, health: 50);
        for (int step = 0; step < 12; step++)
        {
            if (step == 1)
            {
                Hit(run: run, damage: 100);
                if (twice)
                {
                    Hit(run: run, damage: 100, replayed: true);
                }
            }

            run.Step(elapsedMilliseconds: step < 10 ? 1000 : 15_000);
            if (twice)
            {
                byte[] before = run.CaptureRunSnapshot();
                _ = Audit(run: run);
                run.CaptureRunSnapshot().ShouldBe(expected: before);
            }

            yield return Audit(run: run).GetRawText();
        }
    }

    /// <summary>
    /// Lets a guest go to the left rally, submit a command and get its answer. The host decides.
    /// </summary>
    private static void Order(Table table, FoundationCoordinator guest, string kind, JsonElement request)
    {
        string survivor = Survivor(run: table.Run, binding: guest.BindingId);
        CampReservesTests.Place(session: table.Run, survivorId: survivor, x: CampOrderTests.Relative(
                session: table.Run, x: -9000));
        table.Sync();
        (long sequence, _) = guest.SubmitRunAction(kind: kind, request: request).ShouldNotBeNull();
        table.Sync();
        guest.RunActionFeedback.ShouldBe(expected: (sequence, kind, "Accepted", false));
    }

    /// <summary>
    /// Brings every guest to the revision of the host and compares the whole public world, letter by letter. Then it
    /// compares what a view reads from it with the state of the host: the day, the ground, the portals, the zombies
    /// and the end. A portal that nobody has seen and a zombie on dark ground have no row.
    /// </summary>
    private static CampaignWorld Converge(Table table)
    {
        table.Sync();
        RunPublication root = Root(run: table.Run);
        JsonElement world = table.Run.ReadRunPublic().ShouldNotBeNull().world;
        CampaignWorld own = Read(peer: table.Host);
        own.Exists.ShouldBeTrue();
        foreach (FoundationCoordinator guest in table.Guests)
        {
            JsonElement copy = guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull();
            string text = copy.GetRawText();
            text.ShouldBe(expected: world.GetRawText());
            CampaignWorld read = Read(peer: guest);
            copy.GetProperty(propertyName: "Clock").GetProperty(propertyName: "Day").GetInt32().ShouldBe(
                    expected: root.Camp.Clock.Day);
            (read.Night, read.Stage).ShouldBe(expected: (root.Camp.Clock.Night, own.Stage));
            read.Explored.ShouldNotBeNull().Select(selector: span => ((long)span.from, (long)span.to)).ShouldBe(
                    expected: root.Campaign.Explored.Select(selector: span => (span.From, span.To)));
            read.Portals.Select(selector: row => (row.Id, (decimal)row.Health, row.DestroyedAt)).ShouldBe(
                    expected: root.Campaign.Portals.Where(predicate: portal => Seen(root: root, portal: portal))
                            .Select(selector: portal => (portal.Id, portal.Health, portal.DestroyedAt)));
            foreach (RunSurvivor row in root.Campaign.Zombies.Select(selector: record =>
                    root.Population.Survivors.Single(predicate: row => CampOrderTests.Same(left: row.Id,
                            right: record.Id))).Where(predicate: row => row.Health > 0))
            {
                text.Contains(value: "\"" + row.Id + "\"", comparisonType: StringComparison.Ordinal).ShouldBe(
                        expected: CampaignProjections.Visible(root: root, x: RunCombat.Contact(world: root.World,
                                survivor: row).x), customMessage: row.Id);
            }

            read.Rallies.ShouldBe(expected: own.Rallies);
            CampaignOutcome end = root.Campaign.Outcome;
            (read.Outcome is null).ShouldBe(expected: end == CampaignOutcome.Open);
            OutcomeRow shown = read.Outcome ?? new OutcomeRow();
            (shown.VictoryAt, shown.Dismissed, shown.DefeatAt, shown.MainDestroyed, shown.NoSurvivors).ShouldBe(
                    expected: (end.VictoryAt, end.Dismissed, end.DefeatAt, end.MainDestroyed, end.NoSurvivors));
        }

        return own;
    }

    private static bool Seen(RunPublication root, CampaignPortal portal)
    {
        long x = root.Definitions.Campaign.Portals.Profiles[key: portal.Id].X;
        return root.Campaign.Explored.Any(predicate: span => span.From <= x && x <= span.To);
    }

    private static CampaignWorld Read(FoundationCoordinator peer)
    {
        return CampaignWorld.Read(readback: peer.ReadRunRender(), binding: peer.BindingId);
    }

    private static (string state, string? order, int gone, int returning) Rally(CampaignWorld world)
    {
        RallyRow left = world.Rallies.Single(predicate: row => row.Side is nameof(SiteSide.Left));
        return (left.State, left.Order, left.Out, left.OnTheWay);
    }

    /// <summary>Gives the public world with the random IDs of the connections replaced by their seat.</summary>
    private static string World(FoundationSession run, string[] bindings)
    {
        string text = run.ReadRunPublic().ShouldNotBeNull().world.GetRawText();
        for (int seat = 0; seat < bindings.Length; seat++)
        {
            text = text.Replace(oldValue: bindings[seat], newValue: "seat-" + Text(number: seat),
                    comparisonType: StringComparison.Ordinal);
        }

        return text;
    }

    /// <summary>
    /// A host and three guests in memory. Each player has its own label, and every packet goes through the protocol.
    /// </summary>
    private sealed class Table
    {
        internal Table(string mode, byte[]? run = null, string[]? labels = null)
        {
            labels ??= ["Host", "Guest", "Guest", "Guest"];
            Host = new FoundationCoordinator(playerId: "host", label: labels[0], connection: _port,
                    nowMilliseconds: () => 0);
            Host.Start(host: true, read: SurvivorsLoadTests.Resource, fixture: mode);
            if (run is not null)
            {
                Run.TryRestoreRunSnapshot(data: run, error: out string? error).ShouldBeTrue(customMessage: error);
            }

            _ports = [.. labels[1..].Select(selector: _ => new FoundationHarnessConnection())];
            Guests = [.. labels[1..].Select(selector: (label, index) => new FoundationCoordinator(
                    playerId: "player-" + Text(number: index + 2), label: label, connection: _ports[index],
                    nowMilliseconds: () => 0))];
            foreach (FoundationCoordinator guest in Guests)
            {
                SurvivorsDeathTests.Remember(session: Run, player: guest.PlayerId);
                guest.Join(address: "test-local", port: 24680);
                for (int pulse = 0; pulse < 3 && !guest.Ready; pulse++)
                {
                    Sync();
                }

                guest.Ready.ShouldBeTrue();
            }
        }

        internal FoundationCoordinator Host { get; }
        internal ImmutableArray<FoundationCoordinator> Guests { get; }

        /// <summary>Gets everything that the host sent.</summary>
        internal StringBuilder History { get; } = new();

        internal FoundationSession Run => SurvivorsPublicationTests.Session(coordinator: Host);

        /// <summary>
        /// Delivers every packet in both directions, without a step of the run, until each guest that joined has the
        /// revision of the host.
        /// </summary>
        internal void Sync()
        {
            for (int pass = 0; pass < 40; pass++)
            {
                for (int index = 0; index < Guests.Length; index++)
                {
                    Guests[index].Update(elapsedMilliseconds: 0);
                    foreach ((int _, byte[] data, bool _) in _ports[index].WireSent)
                    {
                        _port.Raw(sender: index + 2, payload: data);
                    }

                    _ports[index].WireSent.Clear();
                }

                Host.PendingPublication = true;
                Host.Update(elapsedMilliseconds: 0);
                foreach ((int peer, byte[] data, bool _) in _port.WireSent)
                {
                    _ports[peer - 2].Raw(sender: 1, payload: data);
                    _ = History.Append(value: Encoding.UTF8.GetString(bytes: data)).Append(value: '\n');
                }

                _port.WireSent.Clear();
                foreach (FoundationCoordinator guest in Guests)
                {
                    guest.Update(elapsedMilliseconds: 0);
                }

                if (Guests.All(predicate: Current))
                {
                    return;
                }
            }

            throw new InvalidOperationException(message: "The guests did not get the newest revision.");
        }

        private readonly FoundationHarnessConnection _port = new();
        private readonly ImmutableArray<FoundationHarnessConnection> _ports;

        /// <summary>Is true for a guest that has not joined yet and for one with the newest revision.</summary>
        private bool Current(FoundationCoordinator guest)
        {
            return !guest.Ready || (guest.ReadRunRender() is { World: not null } read
                    && read.Roster.Revision == Run.Snapshot.Revision);
        }
    }
}

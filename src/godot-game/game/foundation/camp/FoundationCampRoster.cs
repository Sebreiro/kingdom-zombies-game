using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Session;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Wording = KingdomZombies.Foundation.Camp.CampRosterWording;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Owns the People tab state and rules (B-12) and the D-09 recruit header (B-15): the selected row of the job list,
/// the selected survivor and the highlights, the header, the hint of the people list and the camp-recruit and
/// camp-role terms. The camp view is read by <see cref="CampRosterReader"/>, worded by
/// <see cref="CampRosterWording"/> and made into the job list by <see cref="CampJobBoard"/>. Nothing here enters the
/// host root, the protocol or the snapshot; the Godot presenter only places what <see cref="Build"/> says.
/// </summary>
internal sealed class FoundationCampRoster
{
    internal const string ControlledGroup = "controlled";
    internal const string Unemployed = "unassigned";
    internal const string RecruitKind = "camp-recruit";
    internal const string RoleKind = "camp-role";
    internal const long HighlightMilliseconds = 2000;
    internal const long RecruitWaitMilliseconds = 10_000;

    /// <summary>
    /// How long the job list waits for the world to show an accepted job change. The host refuses a press on an old
    /// picture anyway, so the end of the wait costs nobody money.
    /// </summary>
    internal const long ChangeWaitMilliseconds = 10_000;

    /// <summary>
    /// Gets the configured jobs in authored order with their copy rows (UA-10: the player word is job).
    /// </summary>
    internal static ImmutableArray<CampRosterRole> Roles { get; } =
    [
        new CampRosterRole(id: "unassigned", item: null),
        new CampRosterRole(id: "gatherer", item: null),
        new CampRosterRole(id: "hunter", item: "camp.people.requirement-item.bow"),
        new CampRosterRole(id: "melee-warrior", item: "camp.people.requirement-item.melee"),
        new CampRosterRole(id: "warrior-archer", item: "camp.people.requirement-item.bow"),
        new CampRosterRole(id: "worker", item: "camp.people.requirement-item.hammer"),
        new CampRosterRole(id: "lumberjack", item: "camp.people.requirement-item.axe")
        { Site = "Sawmill", Carry = "camp.activity.carrying-wood", CarryActivity = "Delivering" },
        new CampRosterRole(id: "workshop-master", item: null) { Site = "Workshop" },
    ];

    /// <summary>Gets every TXT-01 row the roster formats (D-23).</summary>
    internal static ImmutableArray<string> CopyIds { get; } =
    [
        "camp.people.recruit", "camp.people.population", "camp.people.money", "camp.people.recruit-note",
        "camp.people.recruit-blocked.population", "camp.people.recruit-blocked.money",
        "camp.people.job-blocked.controlled", "camp.people.plus-blocked.full", "camp.money.need",
        "camp.people.requirement-item.bow", "camp.people.requirement-item.melee",
        "camp.people.requirement-item.hammer", "camp.people.requirement-item.axe",
        "camp.people.name-suffix", "camp.role.gatherer", "camp.role.hunter",
        "camp.role.melee-warrior", "camp.role.warrior-archer", "camp.role.worker", "camp.role.lumberjack",
        "camp.role.workshop-master", "camp.activity.sleeping", "camp.activity.staying-inside", "camp.activity.alarm",
        "camp.activity.sawing",
        "camp.activity.crafting", "camp.activity.foraging", "camp.activity.carrying-wood", "camp.activity.idle",
        "camp.activity.returning", "camp.activity.depositing", "camp.activity.waiting-equipment",
        "camp.activity.collecting-equipment", "camp.activity.restocking-food", "camp.activity.restocking-arrows",
        "camp.activity.eating", "camp.activity.gathering", "camp.activity.hunting", "camp.activity.delivering",
        "camp.activity.hauling", "camp.activity.building", "camp.activity.repairing", "camp.activity.clearing",
        "camp.activity.guarding", "camp.activity.fleeing", "camp.activity.defending", "camp.activity.retreating",
        "camp.guard.refuge", "camp.site.name", "camp.structure.main", "camp.structure.wall", "camp.structure.tower",
        "camp.structure.clearing", "camp.structure.barracks", "camp.structure.sawmill", "camp.structure.workshop",
        "camp.cue.building", "camp.side.left", "camp.side.right", "camp.pending.recruiting", "camp.pending.job",
        "camp.pending.opening", "camp.success.recruit", "camp.success.job", "camp.error.not-completed",
        "camp.error.unavailable", "camp.action.recruit", "camp.action.job", "camp.access.survivor",
        "camp.access.main", "camp.survivor.name", "item.IT-08.name", "item.IT-09.name", "item.IT-10.name",
        "item.IT-28.name", "camp.people.job-count", "camp.people.job-count-limit", "camp.people.job-note",
        "camp.people.job-note.tool", "camp.people.job-note.wait", "camp.people.unemployed", "camp.people.players",
        "camp.people.unemployed-note", "camp.people.players-note", "camp.people.plus-blocked.building",
        "camp.people.plus-blocked.nobody", "camp.people.plus-blocked.money", "camp.people.job-plus",
        "camp.people.job-minus", "camp.people.list-empty", "camp.people.person-controlled", "camp.people.job-changed",
        "camp.people.pick-hint.plus", "camp.people.pick.plus", "camp.people.pick-hint.minus",
        "camp.people.pick.minus", "camp.people.job-refused", "camp.activity.no-room", "camp.activity.no-way",
    ];

    /// <summary>Gets the ID of the selected row of the job list: a job, or the row of the players.</summary>
    internal string Row { get; private set; } = Unemployed;

    /// <summary>Gets the selected survivor ID; selection is by identity, never by label (E154).</summary>
    internal string? Selected { get; private set; }

    internal void Select(string id)
    {
        Selected = id;
    }

    /// <summary>
    /// Selects a row of the job list and forgets the selected survivor. An ID that is no row changes nothing.
    /// </summary>
    internal void SelectRow(string id)
    {
        if (!Reader.Same(left: id, right: ControlledGroup)
                && !Roles.Any(predicate: role => Reader.Same(left: role.Id, right: id)))
        {
            return;
        }

        Row = id;
        Selected = null;
    }

    internal void Reset()
    {
        Row = Unemployed;
        Selected = null;
        _watermark = null;
        _seen.Clear();
        _labels = [];
    }

    /// <summary>
    /// Builds the People view from one readback: the D-09 header from the camp scope of the epoch and the status
    /// scope's carried money (B-10), the job list, and the hint of its people list. A missing count, tool
    /// list, money or camp-recruit row throws CAMP_ROSTER_SCOPE (UIC-09). A survivor stays selected only while the list
    /// of the selected row shows it: one who left the row or the camp is not selected any more, also when it comes
    /// back. So a selection that nobody can see never decides who the next plus or minus takes (U-27).
    /// </summary>
    /// <param name="copy">The game texts.</param>
    /// <param name="readback">The camp and the world of now.</param>
    /// <param name="epoch">The control epoch whose camp scope counts.</param>
    /// <param name="survivor">The survivor of the acting player.</param>
    /// <param name="result">The answer that the People tab still shows, or null.</param>
    /// <param name="inFlight">The request that waits for its answer, or null.</param>
    /// <param name="now">The time of the window in milliseconds.</param>
    /// <param name="changed">The last accepted job change (<see cref="CampWindowRequests.Accepted"/>); without one the
    /// shown answer counts.</param>
    internal CampRosterView Build(FoundationCampCopy copy, FoundationRunReadback readback, long epoch, string survivor,
            CampWindowOutcome? result, CampWindowSubmission? inFlight, long now, CampWindowOutcome? changed = null)
    {
        JsonElement world = readback.World ?? throw Reader.Fail(code: "CAMP_ROSTER_SCOPE", detail: "World");
        CampRosterScope scope = Reader.ReadScope(readback: readback, epoch: epoch, survivor: survivor);
        ImmutableArray<CampRosterPerson> people = Reader.People(world: world);
        ImmutableArray<string> labels = Wording.Labels(copy: copy, people: [.. people.Select(selector: person =>
                (person.Id, copy.SurvivorName(ordinal: person.Ordinal)))]);
        if (!people.Any(predicate: person => Reader.Same(left: person.Id, right: Selected)
                && CampJobBoard.Lists(row: Row, person: person)))
        {
            Selected = null;
        }

        _labels = _labels.SetItems(items: people.Select(selector: (person, index) =>
                KeyValuePair.Create(key: person.Id, value: labels[index])));
        Highlight(world: world, now: now);
        CampWindowOutcome? last = changed ?? result;
        var context = new CampRosterContext(copy: copy, scope: scope, world: world, result: result, inFlight: inFlight)
        {
            Changed = last is { Accepted: true } && now - last.At < ChangeWaitMilliseconds ? last : null,
        };
        var board = CampJobBoard.Build(context: context, people: people, labels: _labels, row: Row, person: Selected,
                highlighted: _seen.Where(predicate: pair => now < pair.Value + HighlightMilliseconds)
                        .Select(selector: pair => pair.Key).ToHashSet(comparer: StringComparer.Ordinal));
        CampRosterHeader header = Head(context: context, board: board, survivor: survivor, now: now);
        return new CampRosterView
        {
            Survivor = survivor,
            Header = header,
            Board = board,
            PickHint = Pick(copy: copy, board: board),
            FeedbackId = header.ResultId,
        };
    }

    /// <summary>
    /// Builds the camp-recruit terms from exactly the visible price, or null while the recruit button is disabled.
    /// </summary>
    internal static CampWindowTerms? Recruit(CampRosterView view)
    {
        if (!view.Header.RecruitEnabled)
        {
            return null;
        }

        return new CampWindowTerms(kind: RecruitKind, request: JsonSerializer.SerializeToElement(value: new
        {
            Price = view.Header.Price,
        }), subject: view.Survivor, quantity: 1, price: view.Header.Price);
    }

    /// <summary>
    /// Builds the camp-role terms of one press on plus or minus of a job row, or null while that button is off: plus
    /// gives the job to the survivor the row picked, minus makes the picked holder unemployed. Both use exactly the
    /// quoted price and name the job the survivor has in this view, so the host can refuse an old picture.
    /// </summary>
    internal static CampWindowTerms? Job(CampRosterView view, string row, bool plus)
    {
        if (view.Board.Rows.FirstOrDefault(predicate: item => Reader.Same(left: item.Id, right: row)) is not { } line
                || !(plus ? line.PlusEnabled : line.MinusEnabled)
                || (plus ? line.Plus : line.Minus) is not { } survivor)
        {
            return null;
        }

        string role = plus ? line.Id : Unemployed;
        int price = plus ? line.PlusPrice : line.MinusPrice;
        return new CampWindowTerms(kind: RoleKind, request: JsonSerializer.SerializeToElement(value: new
        {
            Survivor = survivor,
            From = plus ? Unemployed : line.Id,
            Role = role,
            Price = price,
        }), subject: survivor + "/" + role, quantity: 1, price: price);
    }

    /// <summary>
    /// Gives the line above the people list that says what a selected person does: the row of the unemployed gives the
    /// next job, every job row gives up a holder. Null for the players, who are never taken, and for an empty list.
    /// </summary>
    internal static string? Pick(FoundationCampCopy copy, CampJobBoard board)
    {
        if (board.People.IsEmpty || Reader.Same(left: board.Selected, right: ControlledGroup))
        {
            return null;
        }

        bool plus = Reader.Same(left: board.Selected, right: Unemployed);
        return board.People.FirstOrDefault(predicate: person => person.Selected) is { } picked
                ? copy.Format(id: plus ? "camp.people.pick.plus" : "camp.people.pick.minus",
                        arguments: [CampCopyArgument.Label(name: "name", value: picked.Label)])
                : copy.Text(id: plus ? "camp.people.pick-hint.plus" : "camp.people.pick-hint.minus");
    }

    private readonly Dictionary<string, long> _seen = new(comparer: StringComparer.Ordinal);
    /// <summary>
    /// The label of every survivor seen since the last reset. The label of one who left stays, so the answer to a job
    /// change can still name it.
    /// </summary>
    private ImmutableDictionary<string, string> _labels = [];
    private long? _watermark;

    /// <summary>
    /// Highlights each recruit committed after the first observation for 2 s from when it is first seen (UA-8);
    /// older events never highlight, and the selection never changes.
    /// </summary>
    private void Highlight(JsonElement world, long now)
    {
        ImmutableArray<CampRosterEvent> events = Reader.Events(world: world);
        long last = events.Select(selector: item => item.Id).DefaultIfEmpty(defaultValue: 0).Max();
        if (_watermark is { } mark)
        {
            foreach (CampRosterEvent recruited in events.Where(predicate: item => item.Id > mark
                    && Reader.Same(left: item.Kind, right: "Recruited")))
            {
                _ = _seen.TryAdd(key: recruited.Subject, value: now);
            }
        }

        _watermark = Math.Max(val1: _watermark ?? 0, val2: last);
    }

    /// <summary>
    /// Builds the fixed D-09 header: the recruit button with its row price (or the pending label), people and places,
    /// carried money and the reason line: the recruit result or the answer to the last job change first, then the
    /// blocking rule or the eligible note, but only when the answer does not say the same already.
    /// </summary>
    private CampRosterHeader Head(CampRosterContext context, CampJobBoard board, string survivor, long now)
    {
        FoundationCampCopy copy = context.Copy;
        CampRosterScope scope = context.Scope;
        (string? result, string? resultId) = RecruitResult(context: context, survivor: survivor, now: now);
        (string status, string statusId) = Wording.RecruitStatus(context: context, status: scope.Recruit.status);
        string? answer = Wording.Join(result, board.Result);
        bool said = answer?.Contains(value: Wording.Clause(reason: status),
                comparisonType: StringComparison.Ordinal) ?? false;
        bool pending = context.InFlight is { Terms.Kind: RecruitKind };
        return new CampRosterHeader
        {
            Recruit = pending ? copy.Text(id: "camp.pending.recruiting") : copy.Format(id: "camp.people.recruit",
                    arguments: [CampCopyArgument.Integer(name: "price", value: scope.Recruit.price)]),
            RecruitEnabled = Reader.Same(left: scope.Recruit.status, right: "Accepted") && context.InFlight is null,
            Price = scope.Recruit.price,
            Population = copy.Format(id: "camp.people.population",
                    arguments: [CampCopyArgument.Integer(name: "population", value: scope.Population),
                        CampCopyArgument.Integer(name: "places", value: scope.PopulationCap)]),
            Money = copy.Format(id: "camp.people.money", arguments: [CampCopyArgument.Integer(name: "money",
                    value: scope.Money)]),
            Reason = Wording.Join(answer, said ? null : status) ?? status,
            ReasonId = resultId ?? board.ResultId ?? statusId,
            ResultId = resultId ?? board.ResultId,
        };
    }

    /// <summary>
    /// Gives the recruit result line: the rejection with its current reason, the success naming the recruit once the
    /// public world shows the Recruited and Payment pair, or the recruiting line while it is still unnamed.
    /// </summary>
    private (string? text, string? id) RecruitResult(CampRosterContext context, string survivor, long now)
    {
        if (context.Result is not { Submission.Terms.Kind: RecruitKind } outcome)
        {
            return (null, null);
        }

        FoundationCampCopy copy = context.Copy;
        if (!outcome.Accepted)
        {
            return (Wording.NotCompleted(copy: copy, action: "camp.action.recruit",
                    reason: Wording.RecruitStatus(context: context, status: outcome.Status).text),
                    "camp.error.not-completed");
        }

        string? recruit = Reader.RecruitOf(world: context.World, payer: survivor,
                watermark: outcome.Submission.Watermark);
        if (recruit is not null && _labels.TryGetValue(key: recruit, value: out string? name))
        {
            return (copy.Format(id: "camp.success.recruit",
                    arguments: [CampCopyArgument.Label(name: "name", value: name)]), "camp.success.recruit");
        }

        return now - outcome.At < RecruitWaitMilliseconds
                ? (copy.Text(id: "camp.pending.recruiting"), "camp.pending.recruiting") : (null, null);
    }
}

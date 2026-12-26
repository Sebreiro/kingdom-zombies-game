using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;
using Wording = KingdomZombies.Foundation.Camp.CampRosterWording;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds the job list of the People tab for one readback (specification 17.9, People tab): the row of the unemployed,
/// one row for every job in the order of <see cref="FoundationCampRoster.Roles"/>, the row of the players, the people
/// of the selected row and the answer to the last job change. It keeps no state and decides no rule: prices, limits
/// and reasons come from the rows of the host.
/// <para>
/// Who is taken: among the people whose host row says Accepted the selected person first, then a person who waits
/// for a tool, then an idle one, then everybody else, and last one who is out with a squad, each in the order of the
/// list. Where a person stands is no part of it. A person that a player controls is in the row of the players and is
/// never taken.
/// </para>
/// </summary>
internal sealed record CampJobBoard
{
    internal required ImmutableArray<CampJobRow> Rows { get; init; }

    /// <summary>Gets the ID of the selected row.</summary>
    internal required string Selected { get; init; }

    /// <summary>Gets the heading of the people list: the name of the selected row and the length of its list.</summary>
    internal required string Heading { get; init; }

    /// <summary>Gets the people of the selected row in list order.</summary>
    internal required ImmutableArray<CampRosterRow> People { get; init; }

    /// <summary>Gets why the people list is empty, or null while it has people.</summary>
    internal required string? Empty { get; init; }

    /// <summary>Gets the answer to the last job change, or null.</summary>
    internal required string? Result { get; init; }

    internal required string? ResultId { get; init; }

    /// <summary>Builds the job list from one readback.</summary>
    /// <param name="context">The copy, the camp scope, the world and the request state of this readback.</param>
    /// <param name="people">The public People rows.</param>
    /// <param name="labels">The label of every survivor seen since the last reset, by ID.</param>
    /// <param name="row">The ID of the selected row; an ID that is no row counts as the unemployed.</param>
    /// <param name="person">The ID of the selected person, who stands in the list of the selected row, or null.</param>
    /// <param name="highlighted">The IDs whose recruit highlight still runs.</param>
    internal static CampJobBoard Build(CampRosterContext context, ImmutableArray<CampRosterPerson> people,
            IReadOnlyDictionary<string, string> labels, string row, string? person, IReadOnlySet<string> highlighted)
    {
        var camp = new Inputs
        {
            Context = context,
            People = people.Sort(comparison: (left, right) => Wording.Order(left: (labels[left.Id], left.Id),
                    right: (labels[right.Id], right.Id))),
            Labels = labels,
            Works = CampWorksReader.Read(world: context.World, items: null),
            Person = person,
            Moving = Moving(context: context, people: people),
        };
        ImmutableArray<Job> jobs = [.. Roster.Roles.Where(predicate: role =>
                !Reader.Same(left: role.Id, right: Roster.Unemployed)).Select(selector: role =>
                        Read(camp: camp, role: role))];
        string selected = Reader.Same(left: row, right: Roster.ControlledGroup)
                || jobs.Any(predicate: job => Reader.Same(left: job.Role.Id, right: row)) ? row : Roster.Unemployed;
        ImmutableArray<CampRosterPerson> listed = camp.Listed(row: selected);
        (string? result, string? resultId) = Answer(camp: camp, jobs: jobs);
        return new CampJobBoard
        {
            Rows =
            [
                Plain(camp: camp, id: Roster.Unemployed, selected: selected),
                .. jobs.Select(selector: job => Row(job: job, selected: selected)),
                Plain(camp: camp, id: Roster.ControlledGroup, selected: selected),
            ],
            Selected = selected,
            Heading = Wording.RowTitle(copy: context.Copy, id: selected, count: listed.Length, limit: null),
            People = [.. listed.Select(selector: item => new CampRosterRow(id: item.Id, label: labels[item.Id],
                    activity: Activity(camp: camp, person: item),
                    selected: Reader.Same(left: item.Id, right: person),
                    highlighted: highlighted.Contains(item: item.Id)))],
            Empty = !listed.IsEmpty ? null : jobs.FirstOrDefault(predicate: job =>
                    Reader.Same(left: job.Role.Id, right: selected)) is { } empty ? Nobody(job: empty).text
                    : PlainNote(copy: context.Copy, id: selected, empty: true).text,
            Result = result,
            ResultId = resultId,
        };
    }

    /// <summary>
    /// Tells whether the list of a row shows a person: the players, or the holders of a job that no player controls.
    /// </summary>
    internal static bool Lists(string row, CampRosterPerson person)
    {
        return Reader.Same(left: row, right: Roster.ControlledGroup) ? person.ControllerSlot is not null
                : person.ControllerSlot is null && Reader.Same(left: person.Role, right: row);
    }

    /// <summary>
    /// Gets the job change that the world does not show yet: the one in flight, or the last accepted one. On a guest
    /// the answer comes before the world, so without this a second quick press would name the same survivor again.
    /// <para>
    /// An accepted change ends here when the survivor has the new job, when a JobAssigned event of the survivor after
    /// the request says that a later change won, when the survivor is gone, and by
    /// <see cref="FoundationCampRoster.ChangeWaitMilliseconds"/>. So nothing can lock the list for ever.
    /// </para>
    /// </summary>
    private static (string survivor, string role)? Moving(CampRosterContext context,
            ImmutableArray<CampRosterPerson> people)
    {
        if (context.InFlight is { } sent)
        {
            return Target(terms: sent.Terms);
        }

        return context.Changed is { } outcome && Target(terms: outcome.Submission.Terms) is { } change
                && people.Any(predicate: person => Reader.Same(left: person.Id, right: change.survivor)
                        && !Reader.Same(left: person.Role, right: change.role))
                && !Reader.Events(world: context.World).Any(predicate: item => item.Id > outcome.Submission.Watermark
                        && Reader.Same(left: item.Kind, right: "JobAssigned")
                        && Reader.Same(left: item.Subject, right: change.survivor)) ? change : null;
    }

    /// <summary>Reads the survivor and the job of a job change, or null for every other request.</summary>
    private static (string survivor, string role)? Target(CampWindowTerms terms)
    {
        return Reader.Same(left: terms.Kind, right: Roster.RoleKind)
                && terms.Subject.Split(separator: '/') is [{ } survivor, { } role] ? (survivor, role) : null;
    }

    /// <summary>Reads what the list says about one job: its holders, its limit, its price and both picks.</summary>
    private static Job Read(Inputs camp, CampRosterRole role)
    {
        ImmutableArray<CampRosterPerson> holders = [.. camp.People.Where(predicate: person =>
                Reader.Same(left: person.Role, right: role.Id))];
        ImmutableArray<CampRosterPerson> listed = camp.Listed(row: role.Id);
        long[] limits = role.Site is null ? [] : [.. camp.Works.Where(predicate: row =>
                Reader.Same(left: row.Kind, right: role.Site)).Select(selector: row => (long?)row.WorkerLimit)
                .OfType<long>()];
        int? limit = limits.Length == 0 ? null : (int)Math.Min(val1: limits.Sum(), val2: int.MaxValue);
        ImmutableArray<(int price, string status)> outside = [.. camp.People.Where(predicate: person =>
                !Reader.Same(left: person.Role, right: role.Id)).Select(selector: person =>
                        camp.Quote(survivor: person.Id, role: role.Id)).OfType<(int price, string status)>()];
        (string id, int price)? plus = Pick(camp: camp, people: camp.Listed(row: Roster.Unemployed), role: role.Id);
        return new Job
        {
            Camp = camp,
            Role = role,
            Holders = holders,
            Listed = listed,
            Count = limit is null ? listed.Length : holders.Length,
            Limit = limit,
            Full = outside.Any(predicate: quote => Reader.Same(left: quote.status, right: "JobFull"))
                    || limit is { } most && holders.Length >= most,
            Short = outside.Where(predicate: quote => Reader.Same(left: quote.status, right: "InsufficientMoney"))
                    .Select(selector: quote => (int?)quote.price).FirstOrDefault(),
            Price = plus?.price ?? outside.Concat(second: holders.Select(selector: person =>
                    camp.Quote(survivor: person.Id, role: role.Id)).OfType<(int price, string status)>())
                    .Select(selector: quote => (int?)quote.price).FirstOrDefault(),
            Plus = plus,
            Minus = Pick(camp: camp, people: listed, role: Roster.Unemployed),
        };
    }

    /// <summary>
    /// Picks the survivor of one press among the people whose host row for the new job says Accepted: the selected
    /// person, else the first one with the least to lose, in list order.
    /// </summary>
    private static (string id, int price)? Pick(Inputs camp, ImmutableArray<CampRosterPerson> people, string role)
    {
        return people.OrderBy(keySelector: person => Reader.Same(left: person.Id, right: camp.Person) ? 0
                : person.Activity switch
                {
                    "WaitingForEquipment" => 1,
                    "Idle" => 2,
                    "Assaulting" or "AssaultReturning" => 4,
                    _ => 3,
                }).Select(selector: person => (person.Id, quote: camp.Quote(survivor: person.Id, role: role)))
                .Where(predicate: item => item.quote is { status: "Accepted" })
                .Select(selector: item => ((string id, int price)?)(item.Id, item.quote?.price ?? 0))
                .FirstOrDefault();
    }

    private static CampJobRow Row(Job job, string selected)
    {
        FoundationCampCopy copy = job.Camp.Context.Copy;
        (string id, string text)? pending = job.Camp.Pending;
        (string id, string text, bool own)? plusBlock = PlusBlock(job: job);
        (string id, string text)? minusBlock = MinusBlock(job: job);
        (string id, string text) plus = pending ?? (plusBlock is { } block ? (block.id, block.text)
                : ("camp.people.job-plus", copy.Text(id: "camp.people.job-plus")));
        (string id, string text)? terms = job.Price is { } price
                ? Wording.PriceLine(context: job.Camp.Context, role: job.Role, price: price) : null;
        (string id, string text) note = pending is { } answer && job.Changing ? answer
                : plusBlock is { own: true } reason ? (reason.id, reason.text) : terms ?? plus;
        return new CampJobRow
        {
            Id = job.Role.Id,
            Title = Wording.RowTitle(copy: copy, id: job.Role.Id, count: job.Count, limit: job.Limit),
            Note = note.text,
            NoteId = note.id,
            Terms = terms?.text,
            Count = job.Count,
            Limit = job.Limit,
            Selected = Reader.Same(left: job.Role.Id, right: selected),
            Buttons = true,
            PlusEnabled = pending is null && plusBlock is null,
            MinusEnabled = pending is null && minusBlock is null,
            PlusHint = plus.text,
            MinusHint = (pending ?? minusBlock)?.text ?? copy.Text(id: "camp.people.job-minus"),
            Plus = job.Plus?.id,
            Minus = job.Minus?.id,
            PlusPrice = job.Plus?.price ?? 0,
            MinusPrice = job.Minus?.price ?? 0,
        };
    }

    /// <summary>Builds the row of the unemployed or of the players, which have no buttons.</summary>
    private static CampJobRow Plain(Inputs camp, string id, string selected)
    {
        FoundationCampCopy copy = camp.Context.Copy;
        int count = camp.Listed(row: id).Length;
        (string noteId, string note) = PlainNote(copy: copy, id: id, empty: count == 0);
        return new CampJobRow
        {
            Id = id,
            Title = Wording.RowTitle(copy: copy, id: id, count: count, limit: null),
            Note = note,
            NoteId = noteId,
            Terms = null,
            Count = count,
            Limit = null,
            Selected = Reader.Same(left: id, right: selected),
            Buttons = false,
            PlusEnabled = false,
            MinusEnabled = false,
            PlusHint = null,
            MinusHint = null,
            Plus = null,
            Minus = null,
            PlusPrice = 0,
            MinusPrice = 0,
        };
    }

    private static (string id, string text) PlainNote(FoundationCampCopy copy, string id, bool empty)
    {
        string note = Reader.Same(left: id, right: Roster.ControlledGroup) ? "camp.people.players-note"
                : empty ? "camp.people.plus-blocked.nobody" : "camp.people.unemployed-note";
        return (note, copy.Text(id: note));
    }

    /// <summary>
    /// Gives the first reason that turns plus off, a pending answer left aside, or null. A reason about the job
    /// itself (own) takes the second line of the row; every other one leaves the price line there (U-15).
    /// </summary>
    private static (string id, string text, bool own)? PlusBlock(Job job)
    {
        CampRosterContext context = job.Camp.Context;
        FoundationCampCopy copy = context.Copy;
        if (job.Full)
        {
            (string id, string text) = FullLine(job: job);
            return (id, text, true);
        }

        if (job.Camp.Listed(row: Roster.Unemployed).IsEmpty)
        {
            return ("camp.people.plus-blocked.nobody", copy.Text(id: "camp.people.plus-blocked.nobody"), false);
        }

        if (job.Short is { } price)
        {
            return ("camp.people.plus-blocked.money", copy.Format(id: "camp.people.plus-blocked.money", arguments:
                    [CampCopyArgument.Integer(name: "price", value: price),
                        CampCopyArgument.Integer(name: "money", value: context.Scope.Money)]), true);
        }

        if (job.Plus is null)
        {
            (string id, string text) = Closed(camp: job.Camp, people: job.Camp.Listed(row: Roster.Unemployed),
                    role: job.Role.Id);
            return (id, text, false);
        }

        return null;
    }

    /// <summary>Gives the first reason that turns minus off, a pending answer left aside, or null.</summary>
    private static (string id, string text)? MinusBlock(Job job)
    {
        if (job.Listed.IsEmpty)
        {
            return Nobody(job: job);
        }

        return job.Minus is null ? Closed(camp: job.Camp, people: job.Listed, role: Roster.Unemployed) : null;
    }

    /// <summary>Says why a job has nobody to take: a player controls every holder, or nobody has the job.</summary>
    private static (string id, string text) Nobody(Job job)
    {
        FoundationCampCopy copy = job.Camp.Context.Copy;
        return job.Holders.Select(selector: person => person.ControllerSlot).FirstOrDefault(predicate: slot =>
                slot is not null) is { } player ? ("camp.people.job-blocked.controlled",
                        copy.Format(id: "camp.people.job-blocked.controlled",
                                arguments: [CampCopyArgument.Integer(name: "slot", value: player)]))
                : ("camp.people.list-empty", copy.Text(id: "camp.people.list-empty"));
    }

    /// <summary>
    /// Says why the host accepts none of the people: their rows are not here yet, or it names a reason that this
    /// list has no words for.
    /// </summary>
    private static (string id, string text) Closed(Inputs camp, ImmutableArray<CampRosterPerson> people, string role)
    {
        string id = people.All(predicate: person => camp.Quote(survivor: person.Id, role: role) is null)
                ? "camp.pending.opening" : "camp.error.unavailable";
        return (id, camp.Context.Copy.Text(id: id));
    }

    /// <summary>
    /// Words a job that takes nobody more. It needs its building when the limit is 0, and also when it belongs to a
    /// building whose limit is not known: the camp has no such building then. Else it is full. This is the one place
    /// that formats the reason of the building, for the row, the hint and a refused answer.
    /// </summary>
    private static (string id, string text) FullLine(Job job)
    {
        FoundationCampCopy copy = job.Camp.Context.Copy;
        bool missing = job.Role.Site is not null && job.Limit is null or 0;
        return ("camp.people.plus-blocked." + (missing ? "building" : "full"), missing ? copy.Format(
                id: "camp.people.plus-blocked.building", arguments: [CampCopyArgument.Label(name: "structure",
                        value: Wording.Structure(copy: copy, kind: job.Role.Site))])
                : copy.Text(id: "camp.people.plus-blocked.full"));
    }

    /// <summary>Words the second line of a person: the job and the player, or the activity.</summary>
    private static string Activity(Inputs camp, CampRosterPerson person)
    {
        CampRosterContext context = camp.Context;
        return person.ControllerSlot is { } slot ? context.Copy.Format(id: "camp.people.person-controlled", arguments:
                [CampCopyArgument.Label(name: "role", value: Wording.RowName(copy: context.Copy, id: person.Role)),
                    CampCopyArgument.Integer(name: "slot", value: slot)])
                : Wording.Activity(copy: context.Copy, person: person, world: context.World, works: camp.Works);
    }

    /// <summary>
    /// Words the answer to the last job change: who has which job now, because the list picks who moves, or why the
    /// host refused it.
    /// </summary>
    private static (string? text, string? id) Answer(Inputs camp, ImmutableArray<Job> jobs)
    {
        CampRosterContext context = camp.Context;
        FoundationCampCopy copy = context.Copy;
        if (context.Result is not { } outcome || Target(terms: outcome.Submission.Terms) is not { } change)
        {
            return (null, null);
        }

        string? label = camp.Labels.GetValueOrDefault(key: change.survivor);
        if (outcome.Accepted)
        {
            return label is null ? (null, null) : (copy.Format(id: "camp.success.job", arguments:
                    [CampCopyArgument.Label(name: "name", value: label),
                        CampCopyArgument.Label(name: "role", value: Wording.RowName(copy: copy, id: change.role))]),
                    "camp.success.job");
        }

        Job? full = Reader.Same(left: outcome.Status, right: "JobFull") ? jobs.FirstOrDefault(predicate: job =>
                Reader.Same(left: job.Role.Id, right: change.role)) : null;
        string? reason = label is null ? null : Refusal(camp: camp, outcome: outcome,
                survivor: (change.survivor, label), full: full);
        return (Wording.NotCompleted(copy: copy, action: "camp.action.job",
                reason: reason ?? copy.Text(id: "camp.error.unavailable")), "camp.error.not-completed");
    }

    /// <summary>Words why the host refused a job change, or null for a status without words.</summary>
    private static string? Refusal(Inputs camp, CampWindowOutcome outcome, (string id, string label) survivor,
            Job? full)
    {
        if (camp.People.FirstOrDefault(predicate: item => Reader.Same(left: item.Id, right: survivor.id))
                is not { } person)
        {
            return camp.Context.Copy.Format(id: "camp.access.survivor",
                    arguments: [CampCopyArgument.Label(name: "name", value: survivor.label)]);
        }

        return full is not null ? FullLine(job: full).text : Wording.JobStatus(context: camp.Context, person: person,
                label: survivor.label, status: outcome.Status, price: (int)outcome.Submission.Terms.Price);
    }

    /// <summary>Holds what every row reads.</summary>
    private sealed record Inputs
    {
        internal required CampRosterContext Context { get; init; }

        /// <summary>Gets everybody in list order.</summary>
        internal required ImmutableArray<CampRosterPerson> People { get; init; }

        internal required IReadOnlyDictionary<string, string> Labels { get; init; }
        internal required ImmutableArray<CampWorksRow> Works { get; init; }
        internal required string? Person { get; init; }

        /// <summary>Gets the job change that the world does not show yet, or null.</summary>
        internal required (string survivor, string role)? Moving { get; init; }

        /// <summary>Gets the line that turns every button off while an answer or its world is on the way.</summary>
        internal (string id, string text)? Pending
        {
            get
            {
                string? id = Context.InFlight is { } sent && Reader.Same(left: sent.Terms.Kind,
                        right: Roster.RecruitKind) ? "camp.pending.recruiting"
                        : Context.InFlight is not null || Moving is not null ? "camp.pending.job" : null;
                return id is null ? null : (id, Context.Copy.Text(id: id));
            }
        }

        /// <summary>Lists the people of a row in list order.</summary>
        internal ImmutableArray<CampRosterPerson> Listed(string row)
        {
            return [.. People.Where(predicate: person => Lists(row: row, person: person))];
        }

        /// <summary>Gets the price and the status the host quotes for a survivor and a job.</summary>
        internal (int price, string status)? Quote(string survivor, string role)
        {
            return Context.Scope.Roles.TryGetValue(key: (survivor, role), value: out (int price, string status) quote)
                    ? quote : null;
        }
    }

    /// <summary>Holds what one job row says.</summary>
    private sealed record Job
    {
        internal required Inputs Camp { get; init; }
        internal required CampRosterRole Role { get; init; }

        /// <summary>Gets everybody with the job, also the ones that a player controls.</summary>
        internal required ImmutableArray<CampRosterPerson> Holders { get; init; }

        internal required ImmutableArray<CampRosterPerson> Listed { get; init; }
        internal required int Count { get; init; }
        internal required int? Limit { get; init; }

        /// <summary>Gets whether the job takes nobody more.</summary>
        internal required bool Full { get; init; }

        /// <summary>Gets the price that the acting player cannot pay, or null.</summary>
        internal required int? Short { get; init; }

        internal required int? Price { get; init; }
        internal required (string id, int price)? Plus { get; init; }
        internal required (string id, int price)? Minus { get; init; }

        /// <summary>
        /// Gets whether the change on its way changes this row: it gives the job, or it takes it from a holder.
        /// </summary>
        internal bool Changing => Camp.Moving is { } change
                && (Reader.Same(left: change.role, right: Role.Id)
                        || Reader.Same(left: change.role, right: Roster.Unemployed)
                                && Holders.Any(predicate: person =>
                                        Reader.Same(left: person.Id, right: change.survivor)));
    }
}

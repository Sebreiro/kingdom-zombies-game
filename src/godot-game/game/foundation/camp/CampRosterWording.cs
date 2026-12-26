using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Words the People tab (B-12): survivor labels with their suffix and order, activity and site labels, and the
/// status and failure texts of the recruit and job actions. It keeps no state and reads the camp view only through
/// <see cref="CampRosterReader"/>.
/// </summary>
internal static class CampRosterWording
{
    /// <summary>
    /// Labels names in input order: only ordinally identical names get the ` · {n}` suffix, numbered 1..n in ordinal
    /// survivor-ID order. Names are never normalized (AC-46).
    /// </summary>
    internal static ImmutableArray<string> Labels(FoundationCampCopy copy,
            ImmutableArray<(string Id, string Name)> people)
    {
        string[] labels = new string[people.Length];
        foreach (IGrouping<string, int> same in Enumerable.Range(start: 0, count: people.Length).GroupBy(
                keySelector: index => people[index].Name, comparer: StringComparer.Ordinal))
        {
            int[] indexes = [.. same.OrderBy(keySelector: index => people[index].Id, comparer: StringComparer.Ordinal)];
            for (int rank = 0; rank < indexes.Length; rank++)
            {
                labels[indexes[rank]] = indexes.Length == 1 ? same.Key : copy.Format(id: "camp.people.name-suffix",
                        arguments: [CampCopyArgument.Label(name: "name", value: same.Key),
                            CampCopyArgument.Integer(name: "suffix", value: rank + 1)]);
            }
        }

        return [.. labels];
    }

    /// <summary>
    /// Orders rows by displayed name, then by ordinal survivor ID (UA-8). A name is read with its numbers, so
    /// Survivor 2 stands before Survivor 10; names that this reading cannot tell apart keep the invariant culture
    /// order of the whole name.
    /// </summary>
    internal static int Order((string Label, string Id) left, (string Label, string Id) right)
    {
        int byRuns = Runs(left: left.Label, right: right.Label);
        int byName = byRuns != 0 ? byRuns : StringComparer.InvariantCulture.Compare(x: left.Label, y: right.Label);
        return byName != 0 ? byName : StringComparer.Ordinal.Compare(x: left.Id, y: right.Id);
    }

    /// <summary>
    /// Gets the current activity text of a survivor that no player controls: the carry line of its job
    /// (<see cref="CampRosterRole.Carry"/> for goods of the job itself) while its record brings goods to the stash,
    /// the line of <see cref="CampWaitLines.Stuck"/> while it stands at its work and cannot go on, otherwise the
    /// camp.activity row of its committed kind with its food, site or post. An unresolvable target fails closed
    /// (CAMP_ROSTER_TARGET). Fleeing, Defending and Retreating keep the committed interruption visible (D-17). During
    /// the alarm of the bell a Defending survivor defends the camp, like the ones that muster. Only a hostile
    /// near the door keeps a Sheltering survivor inside by day and a Sawing one at night, so the line names the
    /// danger. The caller reads the <paramref name="works"/> of the world once for all people
    /// (<see cref="CampWorksReader"/>).
    /// </summary>
    internal static string Activity(FoundationCampCopy copy, CampRosterPerson person, JsonElement world,
            ImmutableArray<CampWorksRow> works)
    {
        CampRosterRole? job = FoundationCampRoster.Roles.FirstOrDefault(predicate: role =>
                Reader.Same(left: role.Id, right: person.Role));
        if (job?.CarryLine(activity: person.Activity, target: person.TargetId) is { } carry)
        {
            return copy.Text(id: carry);
        }

        if (CampWaitLines.Stuck(works: works, person: person, site: job?.Site) is { } stuck)
        {
            return copy.Text(id: stuck);
        }

        return person.Activity switch
        {
            "Gathering" => copy.Format(id: "camp.activity.gathering", arguments: [CampCopyArgument.Label(name: "food",
                    value: Gathered(copy: copy, world: world, target: person.TargetId))]),
            "Building" or "Repairing" => copy.Format(id: Reader.Activities[person.Activity],
                    arguments: [CampCopyArgument.Label(name: "site", value: SiteLabel(copy: copy, world: world,
                            siteId: person.TargetId ?? throw Reader.Fail(code: "CAMP_ROSTER_TARGET",
                                    detail: person.Id)))]),
            "Guarding" => copy.Format(id: "camp.activity.guarding", arguments: [CampCopyArgument.Label(name: "post",
                    value: Post(copy: copy, world: world, target: person.TargetId))]),
            "Defending" when works.Any(predicate: row => row.Alarm is true) => copy.Text(id: "camp.activity.alarm"),
            "Sheltering" or "Sawing" when CampBuildingLines.Night(world: world) == person.Activity is "Sawing" =>
                    copy.Text(id: "camp.activity.staying-inside"),
            _ => copy.Text(id: Reader.Activities[person.Activity]),
        };
    }

    /// <summary>
    /// Gets a site's title. The main building is its plain word, and so is a barracks, a sawmill or a workshop while
    /// the camp has one site of that kind. A site of a kind without words reads as a building. Every other site is
    /// `{structure} {number} ({side})` with the number ranked by distance (|X| ascending, then ordinal ID) within its
    /// kind and side. An unknown site or side fails closed (CAMP_ROSTER_TARGET). 07-24 reuses it for site titles.
    /// </summary>
    internal static string SiteLabel(FoundationCampCopy copy, JsonElement world, string siteId)
    {
        ImmutableArray<CampRosterSite> sites = Reader.Sites(world: world);
        CampRosterSite site = sites.FirstOrDefault(predicate: item => Reader.Same(left: item.Id, right: siteId))
                ?? throw Reader.Fail(code: "CAMP_ROSTER_TARGET", detail: siteId);
        bool several = sites.Count(predicate: item => Reader.Same(left: item.Kind, right: site.Kind)) > 1;
        string structure = Structure(copy: copy, kind: site.Kind);
        bool numbered = site.Kind is "Wall" or "Tower" or "Clearing"
                || several && site.Kind is "Barracks" or "Sawmill" or "Workshop";
        if (!numbered)
        {
            return structure;
        }

        string side = site.Side switch
        {
            "Left" => "camp.side.left",
            "Right" => "camp.side.right",
            _ => throw Reader.Fail(code: "CAMP_ROSTER_TARGET", detail: siteId),
        };
        int number = 1 + sites.Where(predicate: item => Reader.Same(left: item.Kind, right: site.Kind)
                && Reader.Same(left: item.Side, right: site.Side)).OrderBy(keySelector: item => Math.Abs(value: item.X))
                .ThenBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal).ToList().IndexOf(item: site);
        return copy.Format(id: "camp.site.name", arguments: [CampCopyArgument.Label(name: "structure",
                value: structure), CampCopyArgument.Integer(name: "number", value: number),
            CampCopyArgument.Label(name: "side", value: copy.Text(id: side))]);
    }

    /// <summary>Names a kind of building. A missing kind and a kind without words read as a building.</summary>
    internal static string Structure(FoundationCampCopy copy, string? kind)
    {
        return copy.Text(id: kind switch
        {
            "Main" => "camp.structure.main",
            "Wall" => "camp.structure.wall",
            "Tower" => "camp.structure.tower",
            "Clearing" => "camp.structure.clearing",
            "Barracks" => "camp.structure.barracks",
            "Sawmill" => "camp.structure.sawmill",
            "Workshop" => "camp.structure.workshop",
            _ => "camp.cue.building",
        });
    }

    /// <summary>Names a job. A survivor without a job has the name of its row (<see cref="RowName"/>).</summary>
    internal static string RoleName(FoundationCampCopy copy, string role)
    {
        return copy.Text(id: "camp.role." + role);
    }

    /// <summary>
    /// Names a row of the job list. The list names a job everywhere by its row, also in the line of a player and in
    /// an answer, so a survivor without a job always reads as the row of the unemployed does.
    /// </summary>
    internal static string RowName(FoundationCampCopy copy, string id)
    {
        if (Reader.Same(left: id, right: FoundationCampRoster.Unemployed))
        {
            return copy.Text(id: "camp.people.unemployed");
        }

        return Reader.Same(left: id, right: FoundationCampRoster.ControlledGroup)
                ? copy.Text(id: "camp.people.players") : RoleName(copy: copy, role: id);
    }

    /// <summary>Words the first line of a job row and the heading of its people: name, count and known limit.</summary>
    internal static string RowTitle(FoundationCampCopy copy, string id, int count, int? limit)
    {
        var name = CampCopyArgument.Label(name: "role", value: RowName(copy: copy, id: id));
        var number = CampCopyArgument.Integer(name: "count", value: count);
        return limit is { } most ? copy.Format(id: "camp.people.job-count-limit", arguments:
                [name, number, CampCopyArgument.Integer(name: "limit", value: most)])
                : copy.Format(id: "camp.people.job-count", arguments: [name, number]);
    }

    /// <summary>
    /// Words the price line of a job: the price, with the needed tool and its number in the stash when the job has a
    /// tool and the number is known. One stash item can count for two jobs, so the line promises nothing.
    /// </summary>
    internal static (string id, string text) PriceLine(CampRosterContext context, CampRosterRole role, int price)
    {
        FoundationCampCopy copy = context.Copy;
        var cost = CampCopyArgument.Integer(name: "price", value: price);
        if (role.Item is not { } item || !context.Scope.Tools.TryGetValue(key: role.Id, value: out long stock))
        {
            return ("camp.people.job-note", copy.Format(id: "camp.people.job-note", arguments: [cost]));
        }

        var tool = CampCopyArgument.Label(name: "requirement", value: copy.Text(id: item));
        return stock > 0 ? ("camp.people.job-note.tool", copy.Format(id: "camp.people.job-note.tool", arguments:
                [cost, tool, CampCopyArgument.Integer(name: "stock", value: stock)]))
                : ("camp.people.job-note.wait", copy.Format(id: "camp.people.job-note.wait",
                        arguments: [cost, tool]));
    }

    /// <summary>
    /// Gives the recruit reason for a host status: a blocking rule, the main building out of reach, the eligible
    /// note or unavailable.
    /// </summary>
    internal static (string text, string id) RecruitStatus(CampRosterContext context, string status)
    {
        FoundationCampCopy copy = context.Copy;
        CampRosterScope scope = context.Scope;
        return status switch
        {
            "Accepted" => (copy.Text(id: "camp.people.recruit-note"), "camp.people.recruit-note"),
            "PopulationLimit" => (copy.Format(id: "camp.people.recruit-blocked.population", arguments:
                    [CampCopyArgument.Integer(name: "population", value: scope.Population),
                        CampCopyArgument.Integer(name: "places", value: scope.PopulationCap)]),
                    "camp.people.recruit-blocked.population"),
            "InsufficientMoney" => (copy.Format(id: "camp.people.recruit-blocked.money", arguments:
                    [CampCopyArgument.Integer(name: "price", value: scope.Recruit.price),
                        CampCopyArgument.Integer(name: "money", value: scope.Money)]),
                        "camp.people.recruit-blocked.money"),
            "OutOfReach" => (copy.Text(id: "camp.access.main"), "camp.access.main"),
            _ => (copy.Text(id: "camp.error.unavailable"), "camp.error.unavailable"),
        };
    }

    /// <summary>
    /// Gives a job reason for a host status about one survivor, or null for Accepted. A full job
    /// and a job whose building does not stand have one status and read as a full job here;
    /// <see cref="CampJobBoard"/> tells them apart. A survivor that no player controls any more has no player to name.
    /// </summary>
    internal static string? JobStatus(CampRosterContext context, CampRosterPerson person, string label,
            string status, int price)
    {
        FoundationCampCopy copy = context.Copy;
        return status switch
        {
            "Accepted" => null,
            "NotEligible" => copy.Format(id: "camp.people.job-refused",
                    arguments: [CampCopyArgument.Label(name: "name", value: label)]),
            "Controlled" when person.ControllerSlot is { } slot => copy.Format(
                    id: "camp.people.job-blocked.controlled",
                    arguments: [CampCopyArgument.Integer(name: "slot", value: slot)]),
            "SurvivorGone" => copy.Format(id: "camp.access.survivor",
                    arguments: [CampCopyArgument.Label(name: "name", value: label)]),
            "JobFull" => copy.Text(id: "camp.people.plus-blocked.full"),
            "JobChanged" => copy.Format(id: "camp.people.job-changed",
                    arguments: [CampCopyArgument.Label(name: "name", value: label)]),
            "OutOfReach" => copy.Text(id: "camp.access.main"),
            "InsufficientMoney" => copy.Format(id: "camp.money.need", arguments:
                    [CampCopyArgument.Integer(name: "price", value: price),
                        CampCopyArgument.Integer(name: "money", value: context.Scope.Money)]),
            _ => copy.Text(id: "camp.error.unavailable"),
        };
    }

    internal static string NotCompleted(FoundationCampCopy copy, string action, string reason)
    {
        return copy.Format(id: "camp.error.not-completed", arguments: [CampCopyArgument.Label(name: "action",
                value: copy.Text(id: action)), CampCopyArgument.Label(name: "reason", value: Clause(reason: reason))]);
    }

    /// <summary>Drops one trailing ASCII full stop, so a reason inside a sentence keeps a single one (UA-12).</summary>
    internal static string Clause(string reason)
    {
        return reason.EndsWith(value: '.') ? reason[..^1] : reason;
    }

    internal static string? Join(params ReadOnlySpan<string?> lines)
    {
        var present = new List<string>();
        foreach (string? line in lines)
        {
            if (line is not null)
            {
                present.Add(item: line);
            }
        }

        return present.Count == 0 ? null : string.Join(separator: "\n", values: present);
    }

    private static readonly ImmutableArray<string> _foods = ["IT-08", "IT-09", "IT-10", "IT-28"];

    /// <summary>
    /// Compares two names run by run. A run is a row of ASCII digits or a row of other characters. A digit run stands
    /// before a text run, two digit runs compare by their number and two text runs by the invariant culture. The
    /// first difference decides, and the name that ends first stands first.
    /// </summary>
    private static int Runs(string left, string right)
    {
        int start = 0;
        int other = 0;
        while (start < left.Length && other < right.Length)
        {
            int end = RunEnd(text: left, start: start);
            int otherEnd = RunEnd(text: right, start: other);
            bool digits = char.IsAsciiDigit(c: left[start]);
            bool otherDigits = char.IsAsciiDigit(c: right[other]);
            int order = digits != otherDigits ? otherDigits.CompareTo(value: digits)
                    : digits ? Numbers(left: left[start..end], right: right[other..otherEnd])
                            : StringComparer.InvariantCulture.Compare(x: left[start..end], y: right[other..otherEnd]);
            if (order != 0)
            {
                return order;
            }

            start = end;
            other = otherEnd;
        }

        return (left.Length - start).CompareTo(value: right.Length - other);
    }

    private static int RunEnd(string text, int start)
    {
        bool digits = char.IsAsciiDigit(c: text[start]);
        int end = start + 1;
        while (end < text.Length && char.IsAsciiDigit(c: text[end]) == digits)
        {
            end++;
        }

        return end;
    }

    /// <summary>Compares two digit runs by their number without parsing them: leading zeros do not count.</summary>
    private static int Numbers(string left, string right)
    {
        string first = left.TrimStart(trimChar: '0');
        string second = right.TrimStart(trimChar: '0');
        return first.Length != second.Length ? first.Length.CompareTo(value: second.Length)
                : string.CompareOrdinal(strA: first, strB: second);
    }

    /// <summary>Names the food of a Gathering target: a Plants row's food, or a sale food ID itself.</summary>
    private static string Gathered(FoundationCampCopy copy, JsonElement world, string? target)
    {
        if (target is null)
        {
            throw Reader.Fail(code: "CAMP_ROSTER_TARGET", detail: "Gathering");
        }

        string? food = _foods.Contains(value: target, comparer: StringComparer.Ordinal) ? target
                : Reader.Collection(world: world, name: "Plants")
                        .Where(predicate: row => Reader.Same(left: Reader.Text(row: row, name: "Id"), right: target))
                        .Select(selector: row => Reader.Text(row: row, name: "Food")).FirstOrDefault();
        return food is not null && _foods.Contains(value: food, comparer: StringComparer.Ordinal)
                ? copy.Text(id: "item." + food + ".name")
                : throw Reader.Fail(code: "CAMP_ROSTER_TARGET", detail: target);
    }

    /// <summary>
    /// Names a guard post: the main refuge for no target or a Main site, otherwise the wall's site label.
    /// </summary>
    private static string Post(FoundationCampCopy copy, JsonElement world, string? target)
    {
        if (target is null || Reader.Sites(world: world).Any(predicate: site =>
                Reader.Same(left: site.Id, right: target) && Reader.Same(left: site.Kind, right: "Main")))
        {
            return copy.Text(id: "camp.guard.refuge");
        }

        return SiteLabel(copy: copy, world: world, siteId: target);
    }
}

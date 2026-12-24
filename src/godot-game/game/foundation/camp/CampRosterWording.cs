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

    /// <summary>Orders rows by displayed name (invariant culture), then by ordinal survivor ID (UA-8).</summary>
    internal static int Order((string Label, string Id) left, (string Label, string Id) right)
    {
        int byName = StringComparer.InvariantCulture.Compare(x: left.Label, y: right.Label);
        return byName != 0 ? byName : StringComparer.Ordinal.Compare(x: left.Id, y: right.Id);
    }

    /// <summary>
    /// Gets a survivor's current activity text: the controller for a player-controlled survivor, otherwise the
    /// camp.activity row of its committed kind with its food, site or post. An unresolvable target fails closed
    /// (CAMP_ROSTER_TARGET). Fleeing, Defending and Retreating keep the committed interruption visible (D-17).
    /// </summary>
    internal static string Activity(FoundationCampCopy copy, CampRosterPerson person, JsonElement world)
    {
        if (person.ControllerSlot is { } slot)
        {
            return copy.Format(id: "camp.people.controlled",
                    arguments: [CampCopyArgument.Integer(name: "slot", value: slot)]);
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
            _ => copy.Text(id: Reader.Activities[person.Activity]),
        };
    }

    /// <summary>
    /// Gets a site's title: the main building, or `{structure} {number} ({side})` with the number ranked by distance
    /// (|X| ascending, then ordinal ID) within its kind and side. 07-24 reuses it for site titles.
    /// </summary>
    internal static string SiteLabel(FoundationCampCopy copy, JsonElement world, string siteId)
    {
        ImmutableArray<CampRosterSite> sites = Reader.Sites(world: world);
        CampRosterSite site = sites.FirstOrDefault(predicate: item => Reader.Same(left: item.Id, right: siteId))
                ?? throw Reader.Fail(code: "CAMP_ROSTER_TARGET", detail: siteId);
        if (Reader.Same(left: site.Kind, right: "Main"))
        {
            return copy.Text(id: "camp.structure.main");
        }

        string side = site.Side switch
        {
            "Left" => "camp.side.left",
            "Right" => "camp.side.right",
            _ => throw Reader.Fail(code: "CAMP_ROSTER_TARGET", detail: siteId),
        };
        string structure = site.Kind switch
        {
            "Wall" => "camp.structure.wall",
            "Tower" => "camp.structure.tower",
            "Clearing" => "camp.structure.clearing",
            _ => throw Reader.Fail(code: "CAMP_ROSTER_TARGET", detail: siteId),
        };
        int number = 1 + sites.Where(predicate: item => Reader.Same(left: item.Kind, right: site.Kind)
                && Reader.Same(left: item.Side, right: site.Side)).OrderBy(keySelector: item => Math.Abs(value: item.X))
                .ThenBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal).ToList().IndexOf(item: site);
        return copy.Format(id: "camp.site.name", arguments: [CampCopyArgument.Label(name: "structure",
                value: copy.Text(id: structure)), CampCopyArgument.Integer(name: "number", value: number),
            CampCopyArgument.Label(name: "side", value: copy.Text(id: side))]);
    }

    internal static string RoleName(FoundationCampCopy copy, string role)
    {
        return copy.Text(id: "camp.role." + role);
    }

    /// <summary>
    /// Gives the recruit reason for a host status: a blocking rule, the eligible note or unavailable.
    /// </summary>
    internal static (string text, string id) RecruitStatus(CampRosterContext context, string status)
    {
        FoundationCampCopy copy = context.Copy;
        CampRosterScope scope = context.Scope;
        return status switch
        {
            "Accepted" => (copy.Text(id: "camp.people.recruit-note"), "camp.people.recruit-note"),
            "FiresideFull" => (copy.Format(id: "camp.people.recruit-blocked.fireside", arguments:
                    [CampCopyArgument.Integer(name: "count", value: scope.Fireside),
                        CampCopyArgument.Integer(name: "limit", value: scope.FiresideLimit)]),
                    "camp.people.recruit-blocked.fireside"),
            "PopulationLimit" => (copy.Format(id: "camp.people.recruit-blocked.population", arguments:
                    [CampCopyArgument.Integer(name: "population", value: scope.Population),
                        CampCopyArgument.Integer(name: "places", value: scope.PopulationCap)]),
                    "camp.people.recruit-blocked.population"),
            "InsufficientMoney" => (copy.Format(id: "camp.people.recruit-blocked.money", arguments:
                    [CampCopyArgument.Integer(name: "price", value: scope.Recruit.price),
                        CampCopyArgument.Integer(name: "money", value: scope.Money)]),
                        "camp.people.recruit-blocked.money"),
            _ => (copy.Text(id: "camp.error.unavailable"), "camp.error.unavailable"),
        };
    }

    /// <summary>
    /// Gives a job reason for a host status about one survivor, or null for Accepted and the current job.
    /// </summary>
    internal static string? JobStatus(CampRosterContext context, CampRosterPerson person, string label,
            string status, int price)
    {
        FoundationCampCopy copy = context.Copy;
        return status switch
        {
            "Accepted" or "NotEligible" => null,
            "NotAtMainBuilding" => copy.Format(id: "camp.people.job-blocked.away",
                    arguments: [CampCopyArgument.Label(name: "name", value: label)]),
            "Controlled" => copy.Format(id: "camp.people.job-blocked.controlled",
                    arguments: [CampCopyArgument.Integer(name: "slot", value: person.ControllerSlot ?? 0)]),
            "SurvivorGone" => copy.Format(id: "camp.access.survivor",
                    arguments: [CampCopyArgument.Label(name: "name", value: label)]),
            "FiresideFull" => copy.Format(id: "camp.people.job-blocked.fireside", arguments:
                    [CampCopyArgument.Integer(name: "count", value: context.Scope.Fireside),
                        CampCopyArgument.Integer(name: "limit", value: context.Scope.FiresideLimit),
                        CampCopyArgument.Label(name: "name", value: label)]),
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

    private static readonly ImmutableArray<string> _foods = ["IT-08", "IT-09", "IT-10"];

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

    /// <summary>Drops one trailing ASCII full stop, so a reason inside a sentence keeps a single one (UA-12).</summary>
    private static string Clause(string reason)
    {
        return reason.EndsWith(value: '.') ? reason[..^1] : reason;
    }
}

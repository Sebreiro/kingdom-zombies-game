using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using Reader = KingdomZombies.Foundation.Camp.CampOrderReader;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Says why a paid order waits, so that the player knows what to do. The host sends one word for each reason. During
/// an alarm the workers defend the camp, whatever that word is. The word Worker means only that nobody works there
/// now, so the People rows tell whether nobody has the job, the workers wait for a hammer, or they are busy.
/// </summary>
internal static class CampWaitLines
{
    /// <summary>Gets the line of a waiting order, or null when the site waits for nothing.</summary>
    internal static string? Line(CampOrderContext context)
    {
        if (context.Site.Waiting is not { } reason)
        {
            return null;
        }

        string id = context.Alarm ? "camp.wait.alarm" : Reader.Same(left: reason, right: "Worker")
                ? Worker(world: context.World) : "camp.wait." + reason.ToLowerInvariant();
        return context.Copy.Text(id: id);
    }

    /// <summary>
    /// Gets the text row for the word that stops the people of a sawmill or a workshop, or null without a word. Each
    /// building gives its own row for no room. Danger and a blocked way read like the wait of a paid order.
    /// </summary>
    internal static string? Stopped(string? waiting, string room)
    {
        return waiting switch
        {
            null => null,
            "Room" => room,
            "Danger" => "camp.wait.danger",
            "Route" => "camp.wait.route",
            _ => throw Reader.Fail(code: CampWorksReader.RowCode, detail: "Waiting"),
        };
    }

    /// <summary>
    /// Gets the text row for a person of a sawmill or a workshop that cannot go on, or null. The host sets the word of
    /// a building only when every free person of its job is stopped, so the record of the person tells its own cause:
    /// one at its work has no room for the goods, and one that stands idle may not walk there or to the stash. The host
    /// says "Danger" only when nobody lacks room, so one at its work is then kept inside by a hostile. The rows come
    /// from the caller, who asks for every listed person of one world.
    /// </summary>
    internal static string? Stuck(ImmutableArray<CampWorksRow> works, CampRosterPerson person, string? site)
    {
        if (site is null || person.Activity is not ("Sawing" or "Crafting" or "Idle"))
        {
            return null;
        }

        bool idle = Reader.Same(left: person.Activity, right: "Idle");
        CampWorksRow? stopped = works.FirstOrDefault(predicate: row => row.Waiting is not null
                && (idle ? Reader.Same(left: row.Kind, right: site)
                        : Reader.Same(left: row.Id, right: person.TargetId)));
        return stopped is null ? null : idle ? "camp.activity.no-way"
                : stopped.Waiting is "Danger" ? "camp.activity.staying-inside" : "camp.activity.no-room";
    }

    /// <summary>Gets the people that hold one of the jobs and that no player controls.</summary>
    internal static ImmutableArray<CampRosterPerson> Holders(JsonElement world, Func<CampRosterRole, bool> job)
    {
        return Everyone(world: world, job: job).RemoveAll(match: person => person.ControllerSlot is not null);
    }

    /// <summary>
    /// Gets whether players control everyone with the job of a kind of building: the job is taken, and still nobody
    /// does it. False while nobody has the job.
    /// </summary>
    internal static bool Controlled(JsonElement world, string kind)
    {
        ImmutableArray<CampRosterPerson> people = Everyone(world: world,
                job: role => Reader.Same(left: role.Site, right: kind));
        return !people.IsEmpty && people.All(predicate: person => person.ControllerSlot is not null);
    }

    /// <summary>Gets whether the person waits at the stash for the tool of its job.</summary>
    internal static bool Unequipped(CampRosterPerson person)
    {
        return Reader.Same(left: person.Activity, right: "WaitingForEquipment");
    }

    /// <summary>The job that does paid work, as jobs.json names it.</summary>
    private const string WorkerRole = "worker";

    private static ImmutableArray<CampRosterPerson> Everyone(JsonElement world, Func<CampRosterRole, bool> job)
    {
        var roles = FoundationCampRoster.Roles.Where(predicate: job).Select(selector: role => role.Id)
                .ToImmutableHashSet(equalityComparer: StringComparer.Ordinal);
        return [.. CampRosterReader.People(world: world).Where(predicate: person => roles
                .Contains(item: person.Role))];
    }

    private static string Worker(JsonElement world)
    {
        ImmutableArray<CampRosterPerson> workers = Holders(world: world,
                job: role => Reader.Same(left: role.Id, right: WorkerRole));
        return workers.IsEmpty ? "camp.wait.worker" : workers.All(predicate: Unequipped) ? "camp.wait.hammer"
                : "camp.wait.busy";
    }
}

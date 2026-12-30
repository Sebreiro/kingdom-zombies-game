using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.InteropServices;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>
/// Says which zombie may strike which target in a step: at most the DT-05 number of zombies at one structure and at
/// one person. The answer follows from places, IDs and the last strikes, so a restore changes nothing.
/// </summary>
internal static class ContactSlots
{
    /// <summary>
    /// Pairs zombies with living people and structures in the reach of their hands, at most one target for each, and
    /// gives the pairs in ordinal zombie ID order. The limits count everybody who strikes in the same interval. So a
    /// living zombie that winds up a blow or cools down from it keeps its place at the target of the blow, in its
    /// reach or not, and gets no pair. After a shot it keeps none, and one that staggers or is down after its interval
    /// has none. The free places go to zombies that can strike now: first to the target of the zombie's record, then
    /// by the shorter way, the lower zombie ID, a person before a structure and the lower target ID. A retreating
    /// zombie strikes people, and of the structures only the wall in its way.
    /// </summary>
    internal static ImmutableArray<(string zombieId, string targetId)> Grant(RunPublication root)
    {
        var taken = new Dictionary<string, int>(comparer: StringComparer.Ordinal);
        List<Contact> contacts = Contacts(root: root, taken: taken);
        contacts.Sort(comparison: Compare);
        var granted = new SortedDictionary<string, string>(comparer: StringComparer.Ordinal);
        foreach (Contact contact in contacts)
        {
            int strikers = taken.GetValueOrDefault(key: contact.TargetId);
            if (strikers < (contact.Person ? root.Definitions.Combat.SurvivorContacts
                    : root.Definitions.Combat.StructureContacts)
                    && granted.TryAdd(key: contact.ZombieId, value: contact.TargetId))
            {
                taken[contact.TargetId] = strikers + 1;
            }
        }

        return [.. granted.Select(selector: pair => (pair.Key, pair.Value))];
    }

    /// <summary>
    /// Lists every pair in reach of the zombies that can strike now, and counts the places that the others keep. The
    /// way to a person is that between the two contacts, and terrain between them stops the strike. The way to a
    /// structure is the one on the ground to its near side. Zombies walk past the barracks, the sawmill and the
    /// workshop until backlog item 999.19 is done.
    /// </summary>
    private static List<Contact> Contacts(RunPublication root, Dictionary<string, int> taken)
    {
        var contacts = new List<Contact>();
        if (root.Campaign.Zombies.IsEmpty)
        {
            return contacts;
        }

        var people = new NearThreats(candidate: RunCampPolicy.Of(root: root), definitions: root.Definitions);
        ImmutableArray<ZombieGoal> structures = [.. root.World.Defenses.Where(predicate: row => row.Living
                && CampBuildingSites.Site(buildings: root.Definitions.Camp.Buildings, id: row.Id) is null)
                .Select(selector: row => NearThreats.Box(definitions: root.Definitions, defense: row))];
        var bodies = root.Population.Survivors.Where(predicate: row => row.Hostile && row.Health > 0)
                .ToDictionary(keySelector: row => row.Id, comparer: StringComparer.Ordinal);
        foreach (ZombieRecord record in root.Campaign.Zombies)
        {
            if (!bodies.TryGetValue(key: record.Id, value: out RunSurvivor? body))
            {
                continue;
            }

            if (RunCombat.CoolingDown(current: root, attacker: body))
            {
                if (body.StruckId is { } struck)
                {
                    taken[struck] = taken.GetValueOrDefault(key: struck) + 1;
                }

                continue;
            }

            if (Reach(root: root, body: body) is not { } reach)
            {
                continue;
            }

            (decimal x, decimal y) place = RunCombat.Contact(world: root.World, survivor: body);
            int start = contacts.Count;
            foreach ((string id, decimal square) in people.Within(place: place, reach: reach))
            {
                contacts.Add(item: new Contact(record: record, targetId: id, person: true, square: square));
            }

            foreach (ZombieGoal structure in structures)
            {
                decimal way = structure.FaceFrom(x: place.x) - place.x;
                if (Math.Abs(value: way) <= reach && (record.Mode == ZombieMode.Attack
                        || StringComparer.Ordinal.Equals(x: structure.Id, y: record.TargetId)))
                {
                    contacts.Add(item: new Contact(record: record, targetId: structure.Id, person: false,
                            square: way * way));
                }
            }

            if (contacts.Count > start && !RunCombat.CanPayStrike(current: root, attacker: body))
            {
                contacts.RemoveRange(index: start, count: contacts.Count - start);
            }
        }

        return contacts;
    }

    /// <summary>Gets how far the hands of a zombie reach now, or null when it cannot strike with them.</summary>
    private static decimal? Reach(RunPublication root, RunSurvivor body)
    {
        return RunImpact.Refusal(survivor: body, now: root.ElapsedMilliseconds) is not null ? null
                : RunCombat.MeleeReach(definitions: root.Definitions, inventory: root.Inventory, survivor: body);
    }

    private static int Compare(Contact left, Contact right)
    {
        int order = right.Own.CompareTo(value: left.Own);
        order = order != 0 ? order : left.Square.CompareTo(value: right.Square);
        order = order != 0 ? order : StringComparer.Ordinal.Compare(x: left.ZombieId, y: right.ZombieId);
        order = order != 0 ? order : right.Person.CompareTo(value: left.Person);
        return order != 0 ? order : StringComparer.Ordinal.Compare(x: left.TargetId, y: right.TargetId);
    }

    /// <summary>One zombie with one target in its reach.</summary>
    [StructLayout(layoutKind: LayoutKind.Auto)]
    private readonly record struct Contact
    {
        internal Contact(ZombieRecord record, string targetId, bool person, decimal square)
        {
            ZombieId = record.Id;
            TargetId = targetId;
            Own = StringComparer.Ordinal.Equals(x: record.TargetId, y: targetId);
            Person = person;
            Square = square;
        }

        internal string ZombieId { get; }
        internal string TargetId { get; }

        /// <summary>Is true for the target that the zombie chose.</summary>
        internal bool Own { get; }
        internal bool Person { get; }
        internal decimal Square { get; }
    }
}

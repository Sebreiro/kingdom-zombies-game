using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.InteropServices;
using KingdomZombies.Core.Camp;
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
    /// gives the pairs in ordinal zombie ID order. A zombie that cools down from a strike comes first and so keeps its
    /// place, because the limits count everybody who strikes at the same time. It keeps the place at what it struck,
    /// also when it chose another target since. Then come the target of the zombie's record, the shorter way, the lower
    /// zombie ID, a person before a structure and the lower target ID. A retreating zombie strikes people, and of the
    /// structures only the wall in its way.
    /// </summary>
    internal static ImmutableArray<(string zombieId, string targetId)> Grant(RunPublication root)
    {
        List<Contact> contacts = Contacts(root: root);
        contacts.Sort(comparison: Compare);
        var free = new Dictionary<string, int>(comparer: StringComparer.Ordinal);
        var granted = new SortedDictionary<string, string>(comparer: StringComparer.Ordinal);
        foreach (Contact contact in contacts)
        {
            int left = free.GetValueOrDefault(key: contact.TargetId, defaultValue: contact.Person
                    ? root.Definitions.Combat.SurvivorContacts : root.Definitions.Combat.StructureContacts);
            if (left > 0 && granted.TryAdd(key: contact.ZombieId, value: contact.TargetId))
            {
                free[contact.TargetId] = left - 1;
            }
        }

        return [.. granted.Select(selector: pair => (pair.Key, pair.Value))];
    }

    /// <summary>
    /// Lists every pair in reach. The way to a person is that between the two contacts, and terrain between them
    /// stops the strike. The way to a structure is the one on the ground to its near side.
    /// </summary>
    private static List<Contact> Contacts(RunPublication root)
    {
        var contacts = new List<Contact>();
        if (root.Campaign.Zombies.IsEmpty)
        {
            return contacts;
        }

        var people = new NearThreats(candidate: RunCampPolicy.Of(root: root), definitions: root.Definitions);
        ImmutableArray<ZombieGoal> structures = [.. root.World.Defenses.Where(predicate: row => row.Living)
                .Select(selector: row => NearThreats.Box(definitions: root.Definitions, defense: row))];
        var bodies = root.Population.Survivors.Where(predicate: row => row.Hostile && row.Health > 0)
                .ToDictionary(keySelector: row => row.Id, comparer: StringComparer.Ordinal);
        foreach (ZombieRecord record in root.Campaign.Zombies)
        {
            if (!bodies.TryGetValue(key: record.Id, value: out RunSurvivor? body) || RunCombat.MeleeReach(
                    definitions: root.Definitions, inventory: root.Inventory, survivor: body) is not { } reach)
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

            if (RunCombat.CoolingDown(current: root, attacker: body))
            {
                KeepStruck(contacts: contacts, start: start, struckId: body.StruckId);
            }
        }

        return contacts;
    }

    /// <summary>
    /// Leaves only the contact with the struck target of all contacts from the start on. While that target is out of
    /// reach, all of them stay.
    /// </summary>
    private static void KeepStruck(List<Contact> contacts, int start, string? struckId)
    {
        int kept = struckId is null ? -1 : contacts.FindIndex(startIndex: start, match: contact =>
                StringComparer.Ordinal.Equals(x: contact.TargetId, y: struckId));
        if (kept >= 0)
        {
            contacts[start] = contacts[kept] with { Struck = true };
            contacts.RemoveRange(index: start + 1, count: contacts.Count - start - 1);
        }
    }

    private static int Compare(Contact left, Contact right)
    {
        int order = right.Struck.CompareTo(value: left.Struck);
        order = order != 0 ? order : right.Own.CompareTo(value: left.Own);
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

        /// <summary>Is true at the struck target, while that strike keeps the zombie from the next one.</summary>
        internal bool Struck { get; init; }

        /// <summary>Is true for the target that the zombie chose.</summary>
        internal bool Own { get; }
        internal bool Person { get; }
        internal decimal Square { get; }
    }
}

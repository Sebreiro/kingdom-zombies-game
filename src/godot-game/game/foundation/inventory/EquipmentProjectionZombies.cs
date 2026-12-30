using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Rig;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>Maps the public chunks of zombies, living or dead, into the subjects of the equipment projection.</summary>
internal static class EquipmentProjectionZombies
{
    /// <summary>Expands the chunks of the collection into one subject for each zombie.</summary>
    internal static IEnumerable<EquipmentProjectionSubject> Read(JsonElement world, string collection)
    {
        double ground = world.GetProperty(propertyName: "Ground").GetDouble();
        return world.GetProperty(propertyName: collection).EnumerateArray().SelectMany(selector: row =>
                HostileRows.Read(collection: collection, row: row, ground: ground)).Select(selector: Zombie);
    }

    private static EquipmentProjectionSubject Zombie(HostileEntry entry)
    {
        return new EquipmentProjectionSubject(id: entry.Corpse ?? entry.Id,
                body: RigBodies.For(archetype: entry.Archetype, hostile: true), at: entry.At, facing: entry.Facing,
                layers: entry.Layers, crowned: false, hostile: true, movement: entry.Movement,
                strikeAt: entry.Strike?.since, strikeUntil: entry.Strike?.until, aim: entry.Aim,
                flinchAt: entry.FlinchAt, arrowReady: entry.ArrowReady, diedAt: entry.DiedAt)
        {
            Archetype = entry.Archetype,
            Survivor = entry.Corpse is null ? null : entry.Id,
            Strike = entry.Blow,
            LeftShieldUp = entry.LeftShieldUp,
            RightShieldUp = entry.RightShieldUp,
            WindUp = entry.WindUp,
            Hit = entry.Hit,
            Fall = entry.Fall,
            Hurt = entry.Hurt,
        };
    }
}

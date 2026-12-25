using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// Finds the figures of the zombies of a draw record. Every zombie of the world is read, so the cost of a record grows
/// with their number. Only a zombie near the camera has a figure, so only the figures of those are looked for.
/// </summary>
internal static class DrawnZombies
{
    /// <summary>
    /// Gets the zombies near the camera, the living ones and then the bodies, each with the IDs that its figure can
    /// have. The camera counts 16 pixels for each unit from the origin of the world. A body has the figure of its
    /// corpse. The picture of a guest is a little older than his record, so it can still show the living figure.
    /// </summary>
    internal static ImmutableArray<(string kind, string id, ImmutableArray<string> figures)> Near(JsonElement world,
            double camera)
    {
        double ground = world.GetProperty(propertyName: "Ground").GetDouble();
        double middle = (camera * SubunitsPerUnit / FoundationSpectator.PixelsPerUnit)
                + world.GetProperty(propertyName: "OriginX").GetDouble();
        return [.. _collections.SelectMany(selector: kind => world.GetProperty(propertyName: kind)
                .EnumerateArray().SelectMany(selector: row => HostileRows.Read(collection: kind, row: row,
                        ground: ground))
                .Where(predicate: zombie => CrowdBudget.Near(x: zombie.At.x, camera: middle))
                .Select(selector: zombie => (kind, zombie.Id, zombie.Corpse is { } corpse
                        ? ImmutableArray.Create(item1: corpse, item2: zombie.Id) : [zombie.Id])))];
    }

    private const double SubunitsPerUnit = 1000;
    private static readonly string[] _collections = ["Hostiles", "Bodies"];
}

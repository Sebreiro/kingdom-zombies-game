using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// Reads the IDs of the DT-09 map. A run puts its places into the world with these IDs, beside the ones it gives
/// itself, and builds other IDs from them. An ID that breaks a run or its save is refused here with file, field, value
/// and reason, before a run starts.
/// </summary>
internal static class MapIdReader
{
    /// <summary>
    /// Reads the ID of one place, which stands at the index of its list in the map. It holds no control character,
    /// because an animal carries the ID of its zone and the inventory refuses such an owner
    /// (<see cref="StableIdentity"/>). A text with half a character is no text for the word check.
    /// </summary>
    internal static string Read(JsonElement row, string list, int index)
    {
        return CampaignFields.Within(prefix: Prefix(list: list, index: index), read: () =>
        {
            string id = CampaignFields.Word(parent: row, field: Field);
            string? reason = id.Any(predicate: char.IsControl) ? "must not hold a control character" : Kept(id: id);
            return reason is null ? id : throw CampaignFields.Refuse(parent: row, field: Field, reason: reason);
        });
    }

    /// <summary>
    /// Reads the IDs of the wildlife zones. A run drops an animal without a word when the ID of its remains is too
    /// long, so such a zone would stay empty for ever.
    /// </summary>
    internal static ImmutableArray<string> ReadZones(JsonElement rows, WildlifeSettings wildlife)
    {
        ImmutableArray<string> ids = [.. rows.EnumerateArray().Select(selector: (row, index) => Read(row: row,
                list: Zones, index: index))];
        foreach ((int index, string id) in ids.Index())
        {
            if (!wildlife.Batch.All(predicate: entry => RunCamp.ValidId(id: CampWildlifeResources.CarcassId(
                    animalId: CampWildlifeResources.AnimalId(zone: id, day: int.MaxValue, species: entry.Species,
                            ordinal: MostAnimals)))))
            {
                throw CampaignFields.Refuse(field: Prefix(list: Zones, index: index) + "." + Field, value: id,
                        reason: "is too long: the ID of a dead animal has it in it, and a saved run holds IDs of at "
                                + "most 128 characters");
            }
        }

        return ids;
    }

    /// <summary>
    /// Refuses an archer place whose ID gets too long with the ID of the building that holds it, and two places of
    /// different buildings that get one ID.
    /// </summary>
    internal static GuardSettings CheckArchers(GuardSettings guards, SiteMap sites)
    {
        string[] sockets = [.. guards.Sockets.OrderBy(keySelector: pair => pair.Key, comparer: StringComparer.Ordinal)
                .SelectMany(selector: pair => pair.Value).Select(selector: socket => socket.Id)];
        foreach (StructureSite tower in sites.Towers)
        {
            CheckArchers(list: "resources.sockets", places: sockets, building: tower.Id,
                    named: "the tower " + tower.Id + " of content/config/map-sites.json");
        }

        CheckArchers(list: "mainAttachments.attachments", places: [.. guards.MainAttachments.Attachments.Select(
                selector: place => place.Id)], building: RunCampSites.MainId, named: "the main building");
        var posts = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        foreach ((string building, string place) in sites.Towers.SelectMany(collectionSelector: _ => sockets.Distinct(
                comparer: StringComparer.Ordinal), resultSelector: (tower, place) => (tower.Id, place)).Concat(
                        second: guards.MainAttachments.Attachments.Select(selector: place => (RunCampSites.MainId,
                                place.Id))))
        {
            string id = RunCampGuards.SlotId(structureId: building, socketId: place);
            if (!posts.TryAdd(key: id, value: building))
            {
                throw CampaignFields.Refuse(field: "resources.sockets", value: id, reason: "is the ID of an archer on "
                        + posts[id] + " and of one on " + building + " of content/config/map-sites.json");
            }
        }

        return guards;
    }

    private const string Field = "id";
    private const string Zones = "wildlifeZones";

    /// <summary>The highest number of animals of one kind that the loader accepts for one zone and day.</summary>
    private const int MostAnimals = 100;

    private static void CheckArchers(string list, string[] places, string building, string named)
    {
        if (places.FirstOrDefault(predicate: place => !RunCamp.ValidId(id: RunCampGuards.SlotId(
                structureId: building, socketId: place))) is { } refused)
        {
            throw CampaignFields.Refuse(field: list, value: refused, reason: "makes the ID of an archer longer than "
                    + "128 characters on " + named);
        }
    }

    private static string Prefix(string list, int index)
    {
        return list + "." + index.ToString(provider: CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Says why the map cannot have this ID, or gives null for a free one. Two things of the world with one ID stop the
    /// run, and a place with the ID of a zombie makes its save unloadable. The names of piles are kept as a form: the
    /// map cannot have them, also where a run would never give the whole ID.
    /// </summary>
    private static string? Kept(string id)
    {
        return id switch
        {
            RunCampSites.MainId => "is an ID that a run gives to the main building",
            RunWorld.StashId => "is an ID that a run gives to the stash",
            _ when CampaignChecks.ZombieId(id: id) => "is an ID that a run gives to a zombie",
            _ when id.StartsWith(value: "run.", comparisonType: StringComparison.Ordinal)
                    || id.StartsWith(value: CampWildlifeResources.CarcassId(animalId: ""),
                            comparisonType: StringComparison.Ordinal)
                    || id.Contains(value: ".drop.", comparisonType: StringComparison.Ordinal)
                    => "is kept for belongings on the ground",
            _ => null,
        };
    }
}

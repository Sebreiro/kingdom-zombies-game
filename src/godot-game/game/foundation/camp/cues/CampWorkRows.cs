using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using static KingdomZombies.Foundation.Camp.Cues.CampCueReadback;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// The rows of one public world that the work poses of all its actors come from
/// (<see cref="FoundationCampCueState.WorkAction"/>). Each row is read once for all actors, and only when an actor
/// needs it. So a malformed row counts at the same actor as when each actor reads the world alone. Use it for one
/// world on one thread.
/// </summary>
internal sealed class CampWorkRows
{
    internal CampWorkRows(JsonElement world)
    {
        World = world;
    }

    internal JsonElement World { get; }

    /// <summary>Gets the first person with this ID, or null. It reads the rows only up to this person.</summary>
    internal JsonElement? Person(string id)
    {
        if (_people.TryGetValue(key: id, value: out JsonElement known))
        {
            return known;
        }

        ImmutableArray<JsonElement> rows = _rows ??= Rows(world: World, name: "People");
        while (_read < rows.Length)
        {
            JsonElement row = rows[_read];
            string person = Text(row: row, name: "Id");
            _read++;
            if (_people.TryAdd(key: person, value: row) && StringComparer.Ordinal.Equals(x: person, y: id))
            {
                return row;
            }
        }

        return null;
    }

    /// <summary>Gets the place of the actor, or null when it is not in the world.</summary>
    internal (decimal X, decimal Y)? Actor(string id)
    {
        _actors ??= Actors(world: World);
        return _actors.TryGetValue(key: id, value: out (decimal X, decimal Y) place) ? place : null;
    }

    /// <summary>Gets the site with this ID, or null; without an ID it reads no site.</summary>
    internal CampCueSite? Site(string? id)
    {
        if (id is null)
        {
            return null;
        }

        ImmutableArray<CampCueSite> sites = _sites ??= FoundationCampCueState.Sites(world: World);
        return sites.FirstOrDefault(predicate: site => StringComparer.Ordinal.Equals(x: site.Id, y: id));
    }

    private readonly Dictionary<string, JsonElement> _people = new(comparer: StringComparer.Ordinal);
    private ImmutableArray<JsonElement>? _rows;
    private int _read;
    private Dictionary<string, (decimal X, decimal Y)>? _actors;
    private ImmutableArray<CampCueSite>? _sites;
}

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Session;

/// <summary>Assembles complete public worlds independently of the recipient's private control and items.</summary>
internal sealed class FoundationPublicWorld
{
    internal const int MaximumParts = 2048;
    internal const int MaximumRows = 262144;

    /// <summary>Encodes the state with its world as one payload, or gives null when the world is too large.</summary>
    internal static byte[]? EncodeState(FoundationSnapshot roster, JsonElement? world, PeerVersion? own = null)
    {
        FoundationEnvelope Envelope(JsonElement? body)
        {
            return new(kind: "state", sessionId: roster.SessionId, revision: roster.Revision, snapshot: roster,
                    game: body is null ? null : new FoundationRunFrame { Body = body });
        }

        if (world is { } full)
        {
            JsonElement empty = JsonSerializer.SerializeToElement(value: new { });
            int around = FoundationProtocol.Encode(envelope: Envelope(body: empty), own: own).Length
                    - JsonMarshal.GetRawUtf8Value(element: empty).Length;
            if (around + JsonMarshal.GetRawUtf8Value(element: full).Length
                    > FoundationProtocol.MaximumBytes - FoundationProtocol.NativeHeaderBytes)
            {
                return null;
            }
        }

        return FoundationProtocol.Encode(envelope: Envelope(body: world), own: own);
    }

    /// <summary>
    /// Encodes the world as parts. They carry no attempt ID, so every guest can get the same bytes: a connection
    /// belongs to one attempt already.
    /// </summary>
    internal static ImmutableArray<byte[]> Encode(FoundationSnapshot roster, JsonElement world,
            PeerVersion? own = null)
    {
        JsonElement header = Header(world: world);
        var frame = new FoundationRunFrame { Body = header };
        FoundationEnvelope Envelope(FoundationRunFrame part)
        {
            return new(kind: "world-part", sessionId: roster.SessionId,
                    revision: roster.Revision, snapshot: roster, game: part);
        }

        ImmutableArray<JsonElement> rows = [.. _collections.SelectMany(selector: name => world
                .GetProperty(propertyName: name).EnumerateArray().Select(selector: row =>
                        JsonSerializer.SerializeToElement(value: new { Collection = name, Row = row })))];
        return FoundationProtocol.EncodeView(rows: rows, envelope: Envelope, template: frame,
                maximumParts: MaximumParts, maximumRows: MaximumRows, own: own);
    }

    /// <summary>
    /// Checks what one row alone cannot show, after every row was checked: an ID is there once in its collection, a
    /// zombie once among the living and the dead, a corpse once among both kinds, and the picture can be read.
    /// </summary>
    internal static void Check(JsonElement world)
    {
        foreach (string collection in _collections)
        {
            Claim(claimed: new HashSet<string>(comparer: StringComparer.Ordinal), world: world, collection: collection);
        }

        var characters = new HashSet<string>(comparer: StringComparer.Ordinal);
        Claim(claimed: characters, world: world, collection: "Actors");
        Claim(claimed: characters, world: world, collection: "Hostiles", column: "Ids");
        Claim(claimed: characters, world: world, collection: "Bodies", column: "Ids");
        var corpses = new HashSet<string>(comparer: StringComparer.Ordinal);
        Claim(claimed: corpses, world: world, collection: "Corpses");
        Claim(claimed: corpses, world: world, collection: "Bodies", column: "Targets");
        _ = FoundationEquipmentProjection.Read(revision: 0, world: world);
    }

    /// <summary>Gets whether a public world says that its run is lost.</summary>
    internal static bool Ended(JsonElement world)
    {
        return world.TryGetProperty(propertyName: "Outcome", value: out JsonElement outcome)
                && outcome.ValueKind is JsonValueKind.Object
                && outcome.TryGetProperty(propertyName: "DefeatAt", value: out JsonElement at)
                && at.ValueKind is JsonValueKind.Number;
    }

    internal (FoundationSnapshot roster, JsonElement world)? Offer(FoundationEnvelope envelope)
    {
        FoundationSnapshot roster = envelope.Snapshot ?? throw new InvalidDataException(message: "PUBLIC_ROSTER");
        FoundationRunFrame frame = envelope.Game ?? throw new InvalidDataException(message: "PUBLIC_PART");
        if (roster.Revision < _revision || roster.Revision == _revision && _parts is null)
        {
            return null;
        }

        if (roster.Revision > _revision)
        {
            Begin(roster: roster, frame: frame);
        }

        if (_parts is not { } parts || _roster is not { } current || parts.Length != frame.Parts
                || !StringComparer.Ordinal.Equals(x: _header.GetRawText(), y: frame.Body?.GetRawText())
                || !StringComparer.Ordinal.Equals(x: _rosterBytes, y: JsonSerializer.Serialize(value: roster))
                || !Add(parts: parts, frame: frame))
        {
            Discard(revision: roster.Revision);
            throw new InvalidDataException(message: "PUBLIC_PART_MISMATCH");
        }

        if (_received != parts.Length)
        {
            return null;
        }

        Discard(revision: roster.Revision);
        return (current, Complete(header: _header, parts: parts));
    }

    internal void Discard(long revision)
    {
        if (revision >= _revision)
        {
            _revision = revision;
            _parts = null;
            _roster = null;
            _rosterBytes = "";
            _received = 0;
            _count = 0;
        }
    }

    internal void Clear()
    {
        Discard(revision: _revision);
        _revision = -1;
    }

    private const string Invalid = "PUBLIC_PART";
    private static readonly string[] _collections =
    [
        "Actors", "Hostiles", "Corpses", "Bodies", "Defenses", "Loot", "Arrows", "Spits", "Impacts",
        .. FoundationCampProtocol.Collections,
    ];
    private FoundationSnapshot? _roster;
    private string _rosterBytes = "";
    private JsonElement _header;
    private ImmutableArray<JsonElement>[]? _parts;
    private long _revision = -1;
    private int _received;
    private int _count;

    private void Begin(FoundationSnapshot roster, FoundationRunFrame frame)
    {
        _revision = roster.Revision;
        _roster = roster;
        _rosterBytes = JsonSerializer.Serialize(value: roster);
        _header = frame.Body ?? throw new InvalidDataException(message: Invalid);
        _parts = new ImmutableArray<JsonElement>[frame.Parts];
        _received = 0;
        _count = 0;
    }

    private bool Add(ImmutableArray<JsonElement>[] parts, FoundationRunFrame frame)
    {
        if (!parts[frame.Part].IsDefault)
        {
            return parts[frame.Part].Select(selector: row => row.GetRawText()).SequenceEqual(
                    second: frame.Rows.Select(selector: row => row.GetRawText()), comparer: StringComparer.Ordinal);
        }
        if (frame.Rows.Length > MaximumRows - _count)
        {
            return false;
        }

        parts[frame.Part] = frame.Rows;
        _count += frame.Rows.Length;
        _received++;
        return true;
    }

    private static JsonElement Header(JsonElement world)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Elapsed = world.GetProperty(propertyName: "Elapsed"),
            OriginX = world.GetProperty(propertyName: "OriginX"),
            Ground = world.GetProperty(propertyName: "Ground"),
            CampLeft = world.GetProperty(propertyName: "CampLeft"),
            CampRight = world.GetProperty(propertyName: "CampRight"),
            Clock = world.GetProperty(propertyName: "Clock"),
            Outcome = world.GetProperty(propertyName: "Outcome"),
        });
    }

    private static JsonElement Complete(JsonElement header, ImmutableArray<JsonElement>[] parts)
    {
        Dictionary<string, List<JsonElement>> fields = _collections.ToDictionary(keySelector: name => name,
                elementSelector: _ => new List<JsonElement>(), comparer: StringComparer.Ordinal);
        foreach (JsonElement row in parts.SelectMany(selector: part => part))
        {
            string collection = row.GetProperty(propertyName: "Collection").GetString() ?? "";
            fields[collection].Add(item: row.GetProperty(propertyName: "Row"));
        }

        var world = new Dictionary<string, object>(comparer: StringComparer.Ordinal);
        foreach (JsonProperty property in header.EnumerateObject())
        {
            world.Add(key: property.Name, value: property.Value);
        }

        foreach ((string name, List<JsonElement> rows) in fields)
        {
            world.Add(key: name, value: rows);
        }

        JsonElement combined = JsonSerializer.SerializeToElement(value: world);
        Check(world: combined);
        return combined;
    }

    private static void Claim(HashSet<string> claimed, JsonElement world, string collection, string? column = null)
    {
        foreach (JsonElement row in world.GetProperty(propertyName: collection).EnumerateArray())
        {
            JsonElement ids = row.GetProperty(propertyName: column ?? "Id");
            for (int at = 0; at < (column is null ? 1 : ids.GetArrayLength()); at++)
            {
                if (!claimed.Add(item: (column is null ? ids : ids[index: at]).ToString()))
                {
                    throw new InvalidDataException(message: "WIRE_PUBLIC_ID");
                }
            }
        }
    }
}

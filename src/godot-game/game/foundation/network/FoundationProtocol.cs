using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Network;

/// <summary>Maps bounded JSON to explicit detached constructors before any authority mutation.</summary>
internal static class FoundationProtocol
{
    internal const int MaximumBytes = 32768;
    internal const int Version = 11;
    internal const int NativeHeaderBytes = 8;
    internal const int MaximumWindowSelectors = 16;
    internal const int MaximumViewRows = 4096;
    internal const int MaximumViewParts = 256;

    /// <summary>The most items of one pile that the host names; the rest shows only in the inventory.</summary>
    internal const int MaximumLyingItems = 24;

    /// <summary>Encodes a message with the version of its sender, which only a test leaves out.</summary>
    internal static byte[] Encode(FoundationEnvelope envelope, PeerVersion? own = null)
    {
        byte[] bytes = ProtocolHead.Write(own: own ?? PeerVersion.Unknown, envelope: envelope);
        if (bytes.Length > MaximumBytes - NativeHeaderBytes)
        {
            throw new InvalidDataException(message: "WIRE_SIZE");
        }

        return bytes;
    }

    internal static bool WindowScope(string scope, bool external)
    {
        string prefix = external ? "external." : "own.";
        return scope.StartsWith(value: prefix, comparisonType: StringComparison.Ordinal)
                && scope.AsSpan(start: prefix.Length) is "1" or "2" or "3" or "4" or "5" or "6" or "7" or "8"
                        or "9" or "10" or "11" or "12" or "13" or "14" or "15" or "16";
    }

    internal static bool ValidateWorld(JsonElement body)
    {
        Shape(value: body, names: ["Elapsed", "OriginX", "Ground", "CampLeft", "CampRight", "Clock", "Outcome",
            "Actors", "Defenses", "Loot", "Arrows", "Spits", "Impacts", "Corpses", "Hostiles", "Bodies",
            .. FoundationCampProtocol.Collections]);
        FoundationCampProtocol.ValidateClock(clock: body.GetProperty(propertyName: "Clock"));
        CampaignProtocol.ValidateOutcome(outcome: body.GetProperty(propertyName: "Outcome"));
        foreach (string collection in _publicCollections)
        {
            foreach (JsonElement row in body.GetProperty(propertyName: collection).EnumerateArray())
            {
                ValidatePublicRow(collection: collection, row: row);
            }
        }

        FoundationPublicWorld.Check(world: body);
        return true;
    }

    internal static FoundationEnvelope Decode(ReadOnlyMemory<byte> bytes)
    {
        if (bytes.Length is < 2 or > MaximumBytes)
        {
            throw new InvalidDataException(message: "WIRE_SIZE");
        }

        var head = ProtocolHead.Read(bytes: bytes.Span);
        if (head.Version.Protocol != Version)
        {
            throw new InvalidDataException(message: "WIRE_INCOMPATIBLE");
        }

        using var document = JsonDocument.Parse(utf8Json: bytes, options:
                new JsonDocumentOptions { MaxDepth = 16 });
        JsonElement root = document.RootElement;
        Shape(value: root, names: ["ProtocolVersion", "Release", "ContentId", "Kind", "SessionId", "PlayerId",
            "ActorId", "BindingId", "Label", "Sequence", "Direction", "Revision", "Snapshot", "AttemptId", "Reason",
            "Game", "SessionName", "Entry"]);
        var envelope = new FoundationEnvelope(kind: head.Kind,
                sessionId: Text(value: root, name: "SessionId"), playerId: Text(value: root, name: "PlayerId"),
                actorId: Text(value: root, name: "ActorId"), bindingId: Text(value: root, name: "BindingId"),
                label: Text(value: root, name: "Label"), sequence:
                        root.GetProperty(propertyName: "Sequence").GetInt64(),
                direction: root.GetProperty(propertyName: "Direction").GetInt32(),
                revision: root.GetProperty(propertyName: "Revision").GetInt64(),
                snapshot: root.GetProperty(propertyName: "Snapshot").ValueKind == JsonValueKind.Null ? null
                        : ReadSnapshot(value: root.GetProperty(propertyName: "Snapshot")),
                attemptId: Text(value: root, name: "AttemptId"), reason: Text(value: root, name: "Reason"),
                game: root.GetProperty(propertyName: "Game").Deserialize<FoundationRunFrame>(options: _gameOptions),
                sessionName: Text(value: root, name: "SessionName"), entry: Text(value: root, name: "Entry"));
        Validate(envelope: envelope);
        return envelope;
    }

    internal static ImmutableArray<byte[]> EncodeView(ImmutableArray<JsonElement> rows,
            Func<FoundationRunFrame, FoundationEnvelope> envelope, FoundationRunFrame template,
            int maximumParts = MaximumViewParts, int maximumRows = MaximumViewRows, PeerVersion? own = null)
    {
        if (rows.IsDefault || rows.Length > maximumRows)
        {
            throw new InvalidDataException(message: "WIRE_VIEW_ROWS");
        }

        if (rows.IsEmpty)
        {
            return [Encode(envelope: envelope(arg: template with { Parts = 1 }), own: own)];
        }

        ImmutableArray<ImmutableArray<JsonElement>>.Builder chunks =
                ImmutableArray.CreateBuilder<ImmutableArray<JsonElement>>();
        int overhead = ProtocolHead.Write(own: own ?? PeerVersion.Unknown, envelope: envelope(arg: template with
        {
            Part = maximumParts - 1,
            Parts = maximumParts,
        })).Length;
        Partition(rows: rows, maximumParts: maximumParts, available: MaximumBytes - NativeHeaderBytes - overhead,
                chunks: chunks);

        return [.. chunks.Select(selector: (chunk, index) => Encode(envelope: envelope(arg: template with
        {
            Part = index,
            Parts = chunks.Count,
            Rows = chunk,
        }), own: own))];
    }

    internal static int? ExternalLoosePageLength(JsonElement body)
    {
        JsonElement number = body.GetProperty(propertyName: "ItemPage");
        if (number.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        const int Size = FoundationSession.ExternalItemsPageSize;
        int page = number.GetInt32();
        int count = body.GetProperty(propertyName: "ItemCount").GetInt32();
        int total = count > 0 ? 1 + (count - 1) / Size : 1;
        if (count < 0 || page < 1 || page > total)
        {
            throw new InvalidDataException(message: "WIRE_EXTERNAL_PAGE");
        }

        return Math.Min(val1: Size, val2: count - (page - 1) * Size);
    }

    internal static bool IsLooseItem(JsonElement item)
    {
        return Text(value: item.GetProperty(propertyName: "Location"), name: "Kind") is "ground";
    }

    internal static byte[]? ReadStashEffectMask(JsonElement body, JsonElement effect)
    {
        int width = body.GetProperty(propertyName: "Width").GetInt32();
        int height = body.GetProperty(propertyName: "Height").GetInt32();
        if (width is < 1 or > 64 || height is < 1 or > 64)
        {
            return null;
        }

        int cells = width * height;
        byte[] mask = new byte[(cells + 7) / 8];
        string encoded = Text(value: effect, name: "Mask");
        int tail = cells % 8;
        return encoded.Length == 4 * ((mask.Length + 2) / 3)
                && Convert.TryFromBase64String(s: encoded, bytes: mask, bytesWritten: out int length)
                && length == mask.Length && (tail == 0 || mask[^1] >> tail == 0)
                && StringComparer.Ordinal.Equals(x: Convert.ToBase64String(inArray: mask), y: encoded) ? mask : null;
    }

    /// <summary>Reads a required string member or throws WIRE_STRING.</summary>
    internal static string Text(JsonElement value, string name)
    {
        return value.GetProperty(propertyName: name).GetString()
                ?? throw new InvalidDataException(message: "WIRE_STRING");
    }

    /// <summary>Requires an object holding exactly the named members once each, else throws WIRE_SHAPE.</summary>
    internal static void Shape(JsonElement value, string[] names)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException(message: "WIRE_OBJECT");
        }

        string[] actual = [.. value.EnumerateObject().Select(selector: property => property.Name)];
        if (actual.Length != names.Length || actual.Distinct(comparer: StringComparer.Ordinal).Count()
                != actual.Length || actual.Except(second: names, comparer: StringComparer.Ordinal).Any())
        {
            throw new InvalidDataException(message: "WIRE_SHAPE");
        }
    }

    internal static void ValidatePublicRow(string collection, JsonElement row)
    {
        if (FoundationCampProtocol.IsCollection(name: collection))
        {
            FoundationCampProtocol.ValidateRow(collection: collection, row: row);
            return;
        }

        if (HostileRows.IsCollection(name: collection))
        {
            HostileRows.Validate(collection: collection, row: row);
            return;
        }

        string[] fields = collection switch
        {
            "Actors" => ["Id", "X", "Y", "Facing", "Hostile", "BindingId", "Equipment", "Movement",
                "StrikeAt", "StrikeUntil", "Strike", "StrikeHand", "StrikeTurn", "AimX", "AimY", "DrawAt",
                "DrawUntil", "BagAt", "BagOpen", "EatAt", "ReachAt", "Fatigue", "FlinchAt", "ArrowReady",
                "StrikeHeavy", "WindUp", "ShoveAt", "Hit", "Fall", "Hurt"],
            "Corpses" => ["Id", "SurvivorId", "X", "Y", "Facing", "Hostile", "At", "Equipment"],
            "Defenses" => ["Id", "X", "Y", "Living", "Completed", "IsWall"],
            "Loot" => ["Id", "X", "Y", "Kind", "Items"],
            "Arrows" or "Spits" => ["Id", "X", "Y", "VelocityX", "VelocityY"],
            "Impacts" => ["Id", "X", "Y", "VelocityX", "VelocityY", "Kind", "TargetId", "At", "Type"],
            _ => throw new InvalidDataException(message: "WIRE_PUBLIC_COLLECTION"),
        };
        Shape(value: row, names: fields);
        if (collection is "Actors" or "Corpses")
        {
            ValidateRows(body: row, member: "Equipment", fields: ["Slot", "DefinitionId", "Broken"]);
            if (collection is "Actors")
            {
                ProtocolFights.ValidateActor(row: row);
            }
        }
        else if (collection is "Loot")
        {
            ValidateKinds(kinds: row.GetProperty(propertyName: "Items"));
        }
    }

    internal static void ValidateRows(JsonElement body, string member, string[] fields)
    {
        foreach (JsonElement row in body.GetProperty(propertyName: member).EnumerateArray())
        {
            Shape(value: row, names: fields);
        }
    }

    /// <summary>The longest ID of an item definition on the wire.</summary>
    private const int MostKindLetters = 32;

    private const string Content =
            "foundation.fixture.v1|foundation.ground.v1|foundation.building.v1|foundation.player.v1";
    private static readonly string[] _contentFields = ["FixtureId", "GroundId", "BuildingId", "PlayerContentId"];
    private static readonly string[] _publicCollections =
    [
        "Actors", "Hostiles", "Corpses", "Bodies", "Defenses", "Loot", "Arrows", "Spits", "Impacts",
        .. FoundationCampProtocol.Collections,
    ];
    private static readonly JsonSerializerOptions _gameOptions = new()
    {
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    /// <summary>Checks the kinds of the items that lie openly in a pile.</summary>
    private static void ValidateKinds(JsonElement kinds)
    {
        if (kinds.ValueKind is not JsonValueKind.Array || kinds.GetArrayLength() > MaximumLyingItems
                || kinds.EnumerateArray().Any(predicate: kind => kind.ValueKind is not JsonValueKind.String
                        || kind.GetString() is not { Length: > 0 and <= MostKindLetters }))
        {
            throw new InvalidDataException(message: "WIRE_LOOT_ITEMS");
        }
    }

    private static void Partition(ImmutableArray<JsonElement> rows, int maximumParts, int available,
            ImmutableArray<ImmutableArray<JsonElement>>.Builder chunks)
    {
        int first = 0;
        int size = 0;
        for (int index = 0; index < rows.Length; index++)
        {
            int bytes = JsonSerializer.SerializeToUtf8Bytes(value: rows[index]).Length;
            if (bytes > available)
            {
                throw new InvalidDataException(message: "WIRE_VIEW_PARTS");
            }

            if (index > first && size + 1 + bytes > available)
            {
                chunks.Add(item: rows.Slice(start: first, length: index - first));
                if (chunks.Count == maximumParts)
                {
                    throw new InvalidDataException(message: "WIRE_VIEW_PARTS");
                }

                first = index;
                size = 0;
            }

            size += bytes + (index == first ? 0 : 1);
        }

        chunks.Add(item: rows.Slice(start: first, length: rows.Length - first));
    }

    private static void Validate(FoundationEnvelope envelope)
    {
        if (envelope.Kind is not ("hello" or "baseline" or "ack" or "state" or "ping" or "bye"
                or "end" or "end-ack" or "cancel" or "reject" or "action" or "action-result" or "view-part"
                or "view-revoke" or "world-part" or "notice" or "document-part")
                || envelope.Sequence < 0 || envelope.Revision < 0
                || envelope.Direction is < -1 or > 1 || envelope.Label.EnumerateRunes().Count() > 256
                || new[] { envelope.SessionId, envelope.PlayerId, envelope.ActorId, envelope.BindingId,
                    envelope.AttemptId }
                        .Any(predicate: value => value.Length > 128)
                || (envelope.Kind is "reject" ? envelope.Label.Length > 0
                        || SessionRefusal.Read(word: envelope.Reason) is SessionReason.None
                        : envelope.Reason.Length > 0) || !ProtocolFrame.ValidJoin(envelope: envelope))
        {
            throw new InvalidDataException(message: "WIRE_VALUE");
        }

        bool identity = new[] { envelope.SessionId, envelope.PlayerId, envelope.ActorId, envelope.BindingId }
                .All(predicate: value => !string.IsNullOrWhiteSpace(value: value));
        bool missingRoster = envelope.Kind is "baseline" or "state" or "world-part"
                && (envelope.Snapshot is null
                        || !StringComparer.Ordinal.Equals(x: envelope.SessionId, y: envelope.Snapshot.SessionId)
                        || envelope.Revision != envelope.Snapshot.Revision);
        if (envelope.Kind is "hello" && (string.IsNullOrWhiteSpace(value: envelope.PlayerId)
                || string.IsNullOrWhiteSpace(value: envelope.Label)
                || !FoundationDisplay.IsLine(value: envelope.Label)) || envelope.Kind is "ack" && !identity
                || missingRoster)
        {
            throw new InvalidDataException(message: "WIRE_REQUIRED");
        }

        if (envelope.Snapshot is not null && envelope.Kind is not ("baseline" or "state" or "world-part")
                || !ProtocolFrame.ValidRunFrame(envelope: envelope, identity: identity))
        {
            throw new InvalidDataException(message: "WIRE_GAMEPLAY");
        }
    }

    private static FoundationSnapshot ReadSnapshot(JsonElement value)
    {
        Shape(value: value, names: ["SessionId", "Revision", "Participants", "SchemaVersion", "ContentId"]);
        Compatible(value: value, version: "SchemaVersion", expected: 1);
        JsonElement array = value.GetProperty(propertyName: "Participants");
        if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() is < 1 or > 4)
        {
            throw new InvalidDataException(message: "WIRE_ROSTER");
        }

        string session = Text(value: value, name: "SessionId");
        var participants = new List<FoundationParticipantState>();
        foreach (JsonElement participant in array.EnumerateArray())
        {
            participants.Add(item: ReadParticipant(value: participant, sessionId: session));
        }

        return new FoundationSnapshot(sessionId: session, revision: value.GetProperty(propertyName: "Revision")
                .GetInt64(), participants: participants);
    }

    private static FoundationParticipantState ReadParticipant(JsonElement value, string sessionId)
    {
        Shape(value: value, names: ["BindingId", "Label", "Slot", "Ready", "Actor"]);
        JsonElement actor = value.GetProperty(propertyName: "Actor");
        Shape(value: actor, names: ["SessionId", "PlayerId", "ActorId", "PositionSubunits", "Facing",
            "ElapsedMilliseconds", "SchemaVersion", "FixtureId", "GroundId", "BuildingId", "PlayerContentId",
            "GroundSubunits"]);
        ValidateActorContent(value: actor, sessionId: sessionId);
        var state = new FoundationActorState(sessionId: Text(value: actor, name: "SessionId"),
                playerId: Text(value: actor, name: "PlayerId"), actorId: Text(value: actor, name: "ActorId"),
                positionSubunits: actor.GetProperty(propertyName: "PositionSubunits").GetInt64(),
                facing: actor.GetProperty(propertyName: "Facing").GetInt32(),
                elapsedMilliseconds: actor.GetProperty(propertyName: "ElapsedMilliseconds").GetInt64());
        return new FoundationParticipantState(bindingId: Text(value: value, name: "BindingId"),
                label: Text(value: value, name: "Label"), slot: value.GetProperty(propertyName: "Slot").GetInt32(),
                ready: value.GetProperty(propertyName: "Ready").GetBoolean(), actor: state);
    }

    private static void ValidateActorContent(JsonElement value, string sessionId)
    {
        string content = string.Join(separator: "|", values: _contentFields.Select(selector: name =>
                Text(value: value, name: name)));
        if (!StringComparer.Ordinal.Equals(x: content, y: Content)
                || !StringComparer.Ordinal.Equals(x: Text(value: value, name: "SessionId"), y: sessionId)
                || value.GetProperty(propertyName: "SchemaVersion").GetInt32() != 1
                || value.GetProperty(propertyName: "GroundSubunits").GetInt64() != 0)
        {
            throw new InvalidDataException(message: "WIRE_ACTOR_CONTENT");
        }
    }

    private static void Compatible(JsonElement value, string version, int expected)
    {
        if (value.GetProperty(propertyName: version).GetInt32() != expected
                || !StringComparer.Ordinal.Equals(x: Text(value: value, name: "ContentId"), y: Content))
        {
            throw new InvalidDataException(message: "WIRE_INCOMPATIBLE");
        }
    }
}

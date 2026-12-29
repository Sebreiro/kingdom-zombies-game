using System;
using System.IO;
using System.Text.Json;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Network;

/// <summary>
/// The four fields before every message. Their form never changes, so a player with another game can always read who
/// speaks, and both sides can name the part that differs.
/// </summary>
internal sealed record ProtocolHead
{
    /// <summary>Gets the game of the sender.</summary>
    internal required PeerVersion Version { get; init; }

    /// <summary>Gets the kind of the message. Another version may have kinds that this one does not know.</summary>
    internal required string Kind { get; init; }

    /// <summary>
    /// Reads the head and nothing behind it. A wrong form is refused with <c>WIRE_HEAD</c>; another version is not.
    /// </summary>
    internal static ProtocolHead Read(ReadOnlySpan<byte> bytes)
    {
        try
        {
            var reader = new Utf8JsonReader(jsonData: bytes);
            if (reader.Read() && reader.TokenType is JsonTokenType.StartObject
                    && Field(reader: ref reader, name: "ProtocolVersion", type: JsonTokenType.Number)
                    && reader.TryGetInt32(value: out int protocol)
                    && Word(reader: ref reader, name: "Release") is { } release
                    && Word(reader: ref reader, name: "ContentId") is { } content
                    && Word(reader: ref reader, name: "Kind") is { Length: >= 1 and <= MaximumKindLength } kind)
            {
                var version = new PeerVersion { Protocol = protocol, Release = release, Content = content };
                if (version.Valid)
                {
                    return new ProtocolHead { Version = version, Kind = kind };
                }
            }
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            throw new InvalidDataException(message: Wrong, innerException: error);
        }

        throw new InvalidDataException(message: Wrong);
    }

    /// <summary>Encodes a message with the version of its sender in front.</summary>
    internal static byte[] Write(PeerVersion own, FoundationEnvelope envelope)
    {
        byte[] head = JsonSerializer.SerializeToUtf8Bytes(value: new
        {
            ProtocolVersion = own.Protocol,
            own.Release,
            ContentId = own.Content,
            envelope.Kind,
        });
        head[^1] = (byte)',';
        return [.. head, .. JsonSerializer.SerializeToUtf8Bytes(value: envelope).AsSpan(start: 1)];
    }

    /// <summary>Gets the first part that differs from the own version, or None.</summary>
    internal SessionReason Differs(PeerVersion own)
    {
        if (Version.Protocol != own.Protocol)
        {
            return SessionReason.Protocol;
        }

        if (!StringComparer.Ordinal.Equals(x: Version.Release, y: own.Release))
        {
            return SessionReason.Release;
        }

        return StringComparer.Ordinal.Equals(x: Version.Content, y: own.Content) ? SessionReason.None
                : SessionReason.Content;
    }

    private const int MaximumKindLength = 32;
    private const string Wrong = "WIRE_HEAD";

    private static bool Field(ref Utf8JsonReader reader, string name, JsonTokenType type)
    {
        return reader.Read() && reader.TokenType is JsonTokenType.PropertyName && reader.ValueTextEquals(text: name)
                && reader.Read() && reader.TokenType == type;
    }

    private static string? Word(ref Utf8JsonReader reader, string name)
    {
        return Field(reader: ref reader, name: name, type: JsonTokenType.String) ? reader.GetString() : null;
    }
}

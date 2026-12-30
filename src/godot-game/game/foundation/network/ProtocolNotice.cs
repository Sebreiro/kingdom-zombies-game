using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Notices;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Network;

/// <summary>The form of the message with which a host tells its guests what happened to another player.</summary>
internal static class ProtocolNotice
{
    /// <summary>Gets the frame of a notice.</summary>
    internal static FoundationRunFrame Frame(SessionNotice notice)
    {
        return new FoundationRunFrame
        {
            Body = JsonSerializer.SerializeToElement(value: new
            {
                notice.Number,
                Event = notice.Kind switch
                {
                    NoticeKind.Joined => "joined",
                    NoticeKind.Left => "left",
                    NoticeKind.Lost => "lost",
                    _ => throw new ArgumentException(message: "NOTICE_KIND", paramName: nameof(notice)),
                },
                notice.Name,
            }),
        };
    }

    /// <summary>
    /// Gets whether a frame is a notice and nothing else. The name may be as long as the label with which a player
    /// joins.
    /// </summary>
    internal static bool Valid(FoundationRunFrame frame)
    {
        if (frame.Body is not { } body || frame.Epoch != 0 || !frame.Rows.IsEmpty
                || !ProtocolFrame.NoViewScope(frame: frame) || !ProtocolFrame.NoActionFields(frame: frame))
        {
            return false;
        }

        FoundationProtocol.Shape(value: body, names: ["Number", "Event", "Name"]);
        int letters = FoundationProtocol.Text(value: body, name: "Name").EnumerateRunes().Count();
        return body.GetProperty(propertyName: "Number").GetInt64() > 0 && letters is >= 1 and <= MostLetters
                && Kind(word: FoundationProtocol.Text(value: body, name: "Event")) is not null;
    }

    /// <summary>Reads the notice of a frame that is valid.</summary>
    internal static SessionNotice Read(FoundationRunFrame frame)
    {
        JsonElement body = frame.Body ?? throw new InvalidDataException(message: "WIRE_NOTICE");
        return new SessionNotice
        {
            Number = body.GetProperty(propertyName: "Number").GetInt64(),
            Kind = Kind(word: FoundationProtocol.Text(value: body, name: "Event"))
                    ?? throw new InvalidDataException(message: "WIRE_NOTICE"),
            Name = FoundationProtocol.Text(value: body, name: "Name"),
        };
    }

    private const int MostLetters = 256;

    private static NoticeKind? Kind(string word)
    {
        return word switch
        {
            "joined" => NoticeKind.Joined,
            "left" => NoticeKind.Left,
            "lost" => NoticeKind.Lost,
            _ => null,
        };
    }
}

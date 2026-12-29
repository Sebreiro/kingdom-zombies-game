using System.Text.Json.Serialization;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Network;

/// <summary>Holds a completely parsed, detached protocol message before dispatch.</summary>
internal sealed class FoundationEnvelope
{
    public FoundationEnvelope(string kind, string sessionId = "", string playerId = "", string actorId = "",
            string bindingId = "", string label = "", long sequence = 0, int direction = 0, long revision = 0,
            FoundationSnapshot? snapshot = null, string attemptId = "", FoundationRunFrame? game = null,
            string reason = "", string sessionName = "", string entry = "")
    {
        Kind = kind;
        SessionId = sessionId;
        PlayerId = playerId;
        ActorId = actorId;
        BindingId = bindingId;
        Label = label;
        Sequence = sequence;
        Direction = direction;
        Revision = revision;
        Snapshot = snapshot;
        AttemptId = attemptId;
        Reason = reason;
        Game = game;
        SessionName = sessionName;
        Entry = entry;
    }

    /// <summary>Gets the kind. It stands in the head before the other fields.</summary>
    [JsonIgnore]
    public string Kind { get; }
    public string SessionId { get; }
    public string PlayerId { get; }
    public string ActorId { get; }
    public string BindingId { get; }
    public string Label { get; }
    public long Sequence { get; }
    public int Direction { get; }
    public long Revision { get; }
    public FoundationSnapshot? Snapshot { get; }
    public string AttemptId { get; }

    /// <summary>Gets the code word of a refusal. Every other kind has an empty one.</summary>
    public string Reason { get; }
    public FoundationRunFrame? Game { get; }

    /// <summary>Gets the name of the run in a baseline. Every other kind has an empty one.</summary>
    public string SessionName { get; }

    /// <summary>Gets which survivor a guest got, as a word in a baseline. Every other kind has an empty one.</summary>
    public string Entry { get; }
}

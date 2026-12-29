using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Notices;

/// <summary>The sentence about a control that a player has just got, and how long it stands.</summary>
internal sealed class EntryNotice
{
    internal EntryNotice(FoundationCampCopy copy)
    {
        _copy = copy;
    }

    /// <summary>Gets the sentence that stands now, or an empty text.</summary>
    internal string Text { get; private set; } = "";

    /// <summary>Makes the sentence of a new control the next one. Without a kind there is nothing to say.</summary>
    internal void Announce(EntryKind? kind)
    {
        _due = kind;
    }

    /// <summary>
    /// Shows the sentence that is due, or takes the old one away after its time. The world gives the number in the name
    /// of the survivor, so the time starts with the first frame that has a world.
    /// </summary>
    internal void Observe(JsonElement? world, string survivor, long now)
    {
        if (_due is { } kind && world is not null
                && InventoryTargetLabels.Ordinal(id: survivor, world: world) is { } ordinal)
        {
            Text = EntryText.Of(copy: _copy, kind: kind, ordinal: ordinal);
            _until = now + StandMilliseconds;
            _due = null;
        }
        else if (now >= _until)
        {
            Text = "";
        }
    }

    internal void Clear()
    {
        _due = null;
        _until = 0;
        Text = "";
    }

    private const long StandMilliseconds = 4000;
    private readonly FoundationCampCopy _copy;

    /// <summary>What the next sentence says. It waits here until the world is known.</summary>
    private EntryKind? _due;
    private long _until;
}

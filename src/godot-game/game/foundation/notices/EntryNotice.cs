using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Notices;

/// <summary>The sentence about a control that a player has just got or waits for, and how long it stands.</summary>
internal sealed class EntryNotice
{
    internal EntryNotice(FoundationCampCopy copy)
    {
        _copy = copy;
    }

    /// <summary>Gets the sentence that stands now, or an empty text.</summary>
    internal string Text { get; private set; } = "";

    /// <summary>
    /// Gets or sets whether the page of an exit save covers the place. The sentence that stands goes at once and does
    /// not come back. A new one waits until the player is back in play.
    /// </summary>
    internal bool Held
    {
        get => _held;
        set
        {
            _held = value;
            Text = value ? "" : Text;
        }
    }

    /// <summary>Makes the sentence of a new control the next one. Without a kind there is nothing to say.</summary>
    internal void Announce(EntryKind? kind)
    {
        _due = kind;
    }

    /// <summary>
    /// Shows the sentence that is due, or takes the old one away after its time. The world gives the number in the name
    /// of the survivor, so the time starts with the first frame that has a world. A player who waits has no survivor
    /// and needs no world.
    /// </summary>
    internal void Observe(JsonElement? world, string survivor, long now)
    {
        if (Held)
        {
            return;
        }

        long? named = _due is EntryKind.Waiting ? 0 : world is null ? null
                : InventoryTargetLabels.Ordinal(id: survivor, world: world);
        if (_due is { } kind && named is { } ordinal)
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
    private bool _held;
}

using Godot;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>Holds one roster row's persistent controls.</summary>
internal sealed class CampSurvivorRow
{
    internal CampSurvivorRow(Button button, Label name, Label activity, Panel highlight)
    {
        Button = button;
        Name = name;
        Activity = activity;
        Highlight = highlight;
    }

    internal Button Button { get; }
    internal Label Name { get; }
    internal Label Activity { get; }
    internal Panel Highlight { get; }
}

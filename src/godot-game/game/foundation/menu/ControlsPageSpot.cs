using KingdomZombies.Foundation.Controls;

namespace KingdomZombies.Foundation.Menu;

/// <summary>One place the focus can be on the controls page: a field of an action, Reset or Back.</summary>
internal sealed record ControlsPageSpot
{
    internal ControlsPageSpot(ControlAction action, ControlField field)
    {
        Entry = RunMenuEntry.Binding;
        Action = action;
        Field = field;
    }

    internal ControlsPageSpot(RunMenuEntry entry)
    {
        Entry = entry;
    }

    internal RunMenuEntry Entry { get; }

    /// <summary>Gets the action of a field, or null for Reset and Back.</summary>
    internal ControlAction? Action { get; }

    internal ControlField Field { get; }

    /// <summary>Gets the name of the control at this place, such as JumpPrimary or Reset.</summary>
    internal string Name => Action is { } action ? action.ToString() + Field : Entry.ToString();
}

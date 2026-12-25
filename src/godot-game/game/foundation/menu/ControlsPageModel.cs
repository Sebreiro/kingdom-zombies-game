using System.Collections.Immutable;
using KingdomZombies.Foundation.Controls;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Decides the controls page without the engine: which field has the focus and whether it waits for a button. While it
/// waits, the focus cannot move, and the next button that the action can have becomes the field's button.
/// </summary>
internal sealed class ControlsPageModel
{
    internal ControlsPageModel(ControlSettings settings)
    {
        Settings = settings;
    }

    internal ControlSettings Settings { get; }

    /// <summary>Gets whether the focused field waits for its new button.</summary>
    internal bool Listening { get; private set; }

    /// <summary>Gets the place of the focus. Reset and Back have no field.</summary>
    internal ControlsPageSpot Spot => _row < ControlBindings.Actions.Length
            ? new ControlsPageSpot(action: ControlBindings.Actions[_row], field: _field)
            : new ControlsPageSpot(entry: _last[_row - ControlBindings.Actions.Length]);

    /// <summary>Starts the page on its first field.</summary>
    internal void Start()
    {
        Listening = false;
        _row = 0;
        _field = ControlField.Primary;
    }

    /// <summary>Moves the focus over the rows, Reset and Back, and from each end to the other.</summary>
    internal void Step(int offset)
    {
        if (!Listening)
        {
            int rows = ControlBindings.Actions.Length + _last.Length;
            _row = (_row + offset + rows) % rows;
        }
    }

    internal void Choose(ControlField field)
    {
        if (!Listening && Spot.Action.HasValue)
        {
            _field = field;
        }
    }

    internal void Focus(ControlsPageSpot spot)
    {
        if (Listening)
        {
            return;
        }

        if (spot.Action is { } action)
        {
            _row = (int)action;
            _field = spot.Field;
        }
        else if (_last.Contains(item: spot.Entry))
        {
            _row = ControlBindings.Actions.Length + _last.IndexOf(item: spot.Entry);
        }
    }

    internal void Listen()
    {
        Listening = Spot.Action.HasValue;
    }

    internal void Cancel()
    {
        Listening = false;
    }

    /// <summary>
    /// Gives the waiting field the pressed button. A button that the action cannot have, such as the wheel, is ignored
    /// and the field waits on.
    /// </summary>
    internal void Capture(int code)
    {
        if (Listening && Spot.Action is { } action && ControlBindings.Allowed(action: action, code: code))
        {
            Listening = false;
            _ = Settings.Assign(action: action, field: _field, code: code);
        }
    }

    internal void Clear()
    {
        if (!Listening && Spot.Action is { } action)
        {
            Settings.Clear(action: action, field: _field);
        }
    }

    private static readonly ImmutableArray<RunMenuEntry> _last = [RunMenuEntry.Reset, RunMenuEntry.Back];
    private int _row;
    private ControlField _field;
}

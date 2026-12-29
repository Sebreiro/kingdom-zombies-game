using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Controls;

/// <summary>Owns the buttons in use on this computer. Every change is in use and saved at once.</summary>
internal sealed class ControlSettings
{
    internal ControlBindings Current { get; private set; } = ControlBindings.Defaults;

    /// <summary>Gets the shipped buttons, which a reset gives back.</summary>
    internal ControlBindings Defaults { get; private set; } = ControlBindings.Defaults;

    /// <summary>Gets whether the last save failed; the buttons stay in use until the game closes.</summary>
    internal bool SaveFailed { get; private set; }

    /// <summary>
    /// Restores the saved buttons and keeps the file for later saves. The defaults are those of the packaged file.
    /// </summary>
    internal void Restore(ControlBindingFile file, ControlBindings? defaults = null)
    {
        Defaults = defaults ?? ControlBindings.Defaults;
        _file = file;
        SaveFailed = false;
        Current = file.Read(defaults: Defaults);
    }

    /// <summary>Gives a field a button and returns the other actions that lost it.</summary>
    internal ImmutableArray<ControlAction> Assign(ControlAction action, ControlField field, int code)
    {
        (ControlBindings bindings, ImmutableArray<ControlAction> lost) = Current.Assign(action: action, field: field,
                code: code);
        Change(bindings: bindings);
        return lost;
    }

    internal void Clear(ControlAction action, ControlField field)
    {
        Change(bindings: Current.Clear(action: action, field: field));
    }

    internal void Reset()
    {
        Change(bindings: Defaults);
    }

    private ControlBindingFile? _file;

    /// <summary>Uses and saves the bindings. The same bindings are written again only after a failed save.</summary>
    private void Change(ControlBindings bindings)
    {
        if (bindings == Current && !SaveFailed)
        {
            return;
        }

        Current = bindings;
        SaveFailed = _file?.Write(bindings: bindings) == false;
    }
}

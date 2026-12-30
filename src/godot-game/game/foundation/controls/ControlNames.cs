using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Controls;

/// <summary>
/// Names the buttons in use as they are printed on the player's keyboard, for the page and every hint.
/// </summary>
internal sealed class ControlNames
{
    internal ControlNames(MainThreadGateway gateway, ControlSettings settings, FoundationCampCopy copy)
    {
        Copy = new ControlCopy(copy: copy);
        _gateway = gateway;
        Settings = settings;
    }

    /// <summary>Gets the texts about the controls.</summary>
    internal ControlCopy Copy { get; }

    /// <summary>Gets the buttons it names.</summary>
    internal ControlSettings Settings { get; }

    /// <summary>Gets the keys and what they do in the inventory.</summary>
    internal ImmutableArray<(string keys, string text)> InventoryHints => Copy.Inventory(
            quickMove: Of(action: ControlAction.QuickMove), split: Of(action: ControlAction.Split),
            rotate: Of(action: ControlAction.Rotate));

    internal string OpenInventory => Copy.OpenInventory(button: Of(action: ControlAction.Inventory));

    /// <summary>Gets the first button of the shove, or the mark of an empty field when it has none.</summary>
    internal string Shove => Of(action: ControlAction.Shove) ?? ControlCopy.Empty;

    internal string WorldHint => Copy.World(bindings: Settings.Current, name: Name);

    /// <summary>Names the buttons in use in a text of the catalog, which has the shipped ones.</summary>
    [return: NotNullIfNotNull(parameterName: nameof(text))]
    internal string? InText(string? text)
    {
        return text is null ? null : Copy.Current(text: text, interact: Of(action: ControlAction.Interact),
                inventory: Of(action: ControlAction.Inventory), map: Of(action: ControlAction.Map));
    }

    /// <summary>
    /// Names keys in a catalog text that says how to close the open window, see <see cref="ControlBindings.Closing"/>.
    /// </summary>
    [return: NotNullIfNotNull(parameterName: nameof(text))]
    internal string? InClosingText(string? text)
    {
        ControlBindings current = Settings.Current;
        return text is null ? null : Copy.Current(text: text,
                interact: Named(code: current.Closing(action: ControlAction.Interact)),
                inventory: Named(code: current.Closing(action: ControlAction.Inventory)),
                map: Named(code: current.Closing(action: ControlAction.Map)));
    }

    /// <summary>
    /// Gets the name of a button. The keyboard layout decides only over the keys that type a character; the others have
    /// one name everywhere. Without a window there is no layout, and a key keeps the name of its place.
    /// </summary>
    internal string Name(int code)
    {
        _gateway.RequireThread();
        if (Copy.Mouse(code: code) is { } mouse)
        {
            return mouse;
        }

        var key = (Key)code;
        string label = code >= ControlButton.Special || DisplayServer.GetName() is "headless" ? ""
                : OS.GetKeycodeString(code: DisplayServer.KeyboardGetLabelFromPhysical(keycode: key));
        return string.IsNullOrWhiteSpace(value: label) ? OS.GetKeycodeString(code: key) : label;
    }

    private readonly MainThreadGateway _gateway;

    /// <summary>Gets the name of the first button of an action, or null when it has none.</summary>
    private string? Of(ControlAction action)
    {
        return Named(code: Settings.Current.Of(action: action).First);
    }

    private string? Named(int? code)
    {
        return code is { } button ? Name(code: button) : null;
    }
}

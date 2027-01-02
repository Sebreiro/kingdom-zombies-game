using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Setup;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// The line of the main menu about a run that did not end normally, with its two buttons. It never takes the focus by
/// itself and plays no sound. Tab reaches its buttons after Quit.
/// </summary>
internal sealed class MenuRecoveryPane
{
    /// <summary>The place of the button that loads the last save, below the main menu.</summary>
    internal const string LoadButton = "Recovery/Load";

    /// <summary>The place of the button that takes the line away, below the main menu.</summary>
    internal const string DismissButton = "Recovery/Dismiss";

    /// <summary>
    /// <paramref name="load"/> loads the last save, in the mode the run had, and shows its values first.
    /// </summary>
    internal MenuRecoveryPane(Control root, MainThreadGateway gateway, FoundationCampCopy copy, RunRecovery recovery,
            Action<SaveEntry, bool, SetupOpener> load)
    {
        gateway.RequireThread();
        _menu = root.GetNode<Control>(path: "Menu");
        _gateway = gateway;
        _copy = copy;
        _recovery = recovery;
        _load = load;
        _menu.GetNode<Button>(path: LoadButton).Text = copy.Text(id: "menu.recovery.load");
        _menu.GetNode<Button>(path: DismissButton).Text = copy.Text(id: "menu.recovery.dismiss");
    }

    /// <summary>
    /// Shows what the present offer says. It is true when the line went away and one of its buttons had the focus, so
    /// another control needs it.
    /// </summary>
    internal bool Refresh()
    {
        _gateway.RequireThread();
        RecoveryOffer? offer = _recovery.Offer;
        if (ReferenceEquals(objA: offer, objB: _shown))
        {
            return false;
        }

        Control box = _menu.GetNode<Control>(path: "Recovery");
        bool left = offer is null && _menu.GetViewport().GuiGetFocusOwner() is { } owner
                && box.IsAncestorOf(node: owner);
        _shown = offer;
        box.Visible = offer is not null;
        if (offer is not null)
        {
            _menu.GetNode<Label>(path: "Recovery/Text").Text = _copy.Format(id: "menu.recovery.text", arguments:
                    [CampCopyArgument.Label(name: "run", value: offer.Run),
                        CampCopyArgument.Integer(name: "day", value: offer.Day)]);
        }

        _menu.GetNode<Control>(path: "Quit").FocusNext = "../" + (offer is null ? "Profiles" : LoadButton);
        _menu.GetNode<Control>(path: "Profiles").FocusPrevious = "../" + (offer is null ? "Quit" : DismissButton);
        return left;
    }

    /// <summary>Loads the last save of the run. Back and a failure lead to the main menu again.</summary>
    internal void Load()
    {
        _gateway.RequireThread();
        if (_recovery.Offer is { } offer)
        {
            _load(arg1: offer.Entry, arg2: offer.Hosted, arg3: SetupOpener.Recovery);
        }
    }

    /// <summary>Takes the line away for good.</summary>
    internal void Dismiss()
    {
        _gateway.RequireThread();
        _recovery.Dismiss();
    }

    private readonly Control _menu;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampCopy _copy;
    private readonly RunRecovery _recovery;
    private readonly Action<SaveEntry, bool, SetupOpener> _load;
    private RecoveryOffer? _shown;
}

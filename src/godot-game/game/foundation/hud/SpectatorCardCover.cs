using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Hud;

/// <summary>Shows and hides the spectator card and keeps its keyboard focus while a screen lies over it.</summary>
internal sealed class SpectatorCardCover
{
    internal SpectatorCardCover(Control root, MainThreadGateway gateway)
    {
        _root = root;
        _gateway = gateway;
    }

    /// <summary>
    /// Shows the card, or hides it when nobody spectates or a screen covers it. Returns true when it shows for the
    /// first time since the death; then the caller chooses the focus. After a cover, the control that had the focus
    /// gets it back. The focus is read from the root: when the game exits, the card has already left the tree.
    /// </summary>
    internal bool Reveal(Panel card, bool spectating, bool covered)
    {
        _gateway.RequireThread();
        bool shown = spectating && !covered;
        bool entering = shown && !_entered;
        bool returning = _entered && shown && !card.Visible;
        if (!shown && _root.GetViewport().GuiGetFocusOwner() is { } focus
                && (card == focus || card.IsAncestorOf(node: focus)))
        {
            _focused = focus;
            focus.ReleaseFocus();
        }

        _entered = spectating && (_entered || shown);
        card.Visible = shown;
        if (returning && _focused is { } last && GodotObject.IsInstanceValid(instance: last)
                && last.IsVisibleInTree())
        {
            last.GrabFocus();
        }

        if (shown || !spectating)
        {
            _focused = null;
        }

        return entering;
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private bool _entered;
    private Control? _focused;
}

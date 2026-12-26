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

    /// <summary>Gets whether the control with the focus is the card itself or a part of it.</summary>
    internal static bool Holds(Panel card, Control focus)
    {
        return card == focus || card.IsAncestorOf(node: focus);
    }

    /// <summary>
    /// Makes the card a place where the focus can wait: Tab and each arrow key go from it to its first button, and no
    /// key goes back to it. Godot looks for the next control of an arrow key only beyond the edge of the control with
    /// the focus, so it never finds a button inside the card. With the focus mode for all keys, it would also lead each
    /// arrow key from a button to the card, where nothing shows the focus.
    /// </summary>
    internal void Lead(Panel card, Button first)
    {
        _gateway.RequireThread();
        NodePath inside = card.GetPathTo(node: first);
        card.FocusMode = Control.FocusModeEnum.Click;
        card.FocusNeighborLeft = inside;
        card.FocusNeighborTop = inside;
        card.FocusNeighborRight = inside;
        card.FocusNeighborBottom = inside;
    }

    /// <summary>
    /// Shows the card, or hides it when nobody spectates or a screen covers it. A covered card gives up the focus and
    /// remembers its control until it shows again. The focus is read from the root: when the game exits, the card has
    /// already left the tree.
    /// </summary>
    internal void Reveal(Panel card, bool spectating, bool covered)
    {
        _gateway.RequireThread();
        bool shown = spectating && !covered;
        if (!shown && _root.GetViewport().GuiGetFocusOwner() is { } focus && Holds(card: card, focus: focus))
        {
            _last = focus;
            focus.ReleaseFocus();
        }

        card.Visible = shown;
        if (!spectating)
        {
            _last = null;
        }
    }

    /// <summary>
    /// Takes the control that had the focus before the cover, or null when there is none or it is gone.
    /// </summary>
    internal Control? TakeLast()
    {
        _gateway.RequireThread();
        Control? last = _last;
        _last = null;
        return last is not null && GodotObject.IsInstanceValid(instance: last) && last.IsVisibleInTree()
                ? last : null;
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private Control? _last;
}

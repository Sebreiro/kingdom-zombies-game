using Godot;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Shows the camp notice in the HUD notice slot: the one label the window or the site flow raises when a panel closes
/// with a reason, or when the alarm of the bell starts or ends. It names the buttons in use, and it is removed on
/// release and before the next notice.
/// </summary>
internal sealed class CampNotice
{
    internal CampNotice(FoundationCampWindow owner, MainThreadGateway gateway, FoundationCampLayout layout,
            Control root, ControlNames names)
    {
        _owner = owner;
        _gateway = gateway;
        _layout = layout;
        _root = root;
        _names = names;
    }

    /// <summary>
    /// Shows a camp notice in the HUD notice slot (24, 76, at most 580 wide, z 52), for two seconds if not given. It
    /// loads the art of the window for its theme, because a notice can come before any panel was open.
    /// </summary>
    internal void ShowNotice(string text, long milliseconds = Model.NoticeMilliseconds)
    {
        _gateway.RequireThread();
        RemoveNotice();
        _notice = _layout.LabelAt(parent: _root, text: _names.InText(text: text), at: new Rect(x: 24, y: 76,
                width: 580, height: 36));
        StyleDecor.Notice(gateway: _gateway, label: _notice, theme: _owner.LoadedArt.Theme);
        _notice.Name = "CampNotice";
        _notice.ZIndex = 52;
        _noticeUntil = Now + milliseconds;
    }

    internal void UpdateNotice(long now)
    {
        if (_notice is not null && now >= _noticeUntil)
        {
            RemoveNotice();
        }
    }

    internal void RemoveNotice()
    {
        _layout.Retire(node: _notice);
        _notice = null;
    }

    private readonly FoundationCampWindow _owner;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampLayout _layout;
    private readonly Control _root;
    private readonly ControlNames _names;
    private Label? _notice;
    private long _noticeUntil;

    private long Now => _owner.Now;
}

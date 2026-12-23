using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Owns the prompt of the rally point, the node <c>RallyPanel</c>, and the one key that sends its command.
/// </summary>
internal sealed class RallyPanel : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        _context.Workspace.Interact = null;
        _layout.Retire(node: _notice);
        _notice = null;
        _layout.Retire(node: _surface);
        _surface = null;
        _art?.Dispose();
        _art = null;
    }

    /// <summary>Takes the key E before the camp window. The scene is read only from the first frame on.</summary>
    internal RallyPanel(SurfaceContext context)
    {
        _context = context;
        _layout = new FoundationCampLayout(gateway: context.Gateway);
        _prompt = new RallyPrompt(copy: context.Copy);
        context.Workspace.Interact = Press;
    }

    /// <summary>Gets the prompt that shows, or null.</summary>
    internal RallyReport? Report { get; }

    /// <summary>Shows the offer of the rally that E uses now.</summary>
    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        _now = frame.Now;
        _rally = frame is { Connected: true, Spectator: false, World.Defeated: false } ? RallyReach.Winner(
                readback: frame.Readback, epoch: frame.Generation, survivor: frame.Survivor) : null;
        _prompt.Observe(offer: RallyOfferView.Read(world: frame.World, readback: frame.Readback,
                epoch: frame.Generation, survivor: frame.Survivor, rally: _rally), control: frame.Generation,
                now: _now);
        _prompt.Resolve(feedback: _context.Coordinator()?.CampActionFeedback is { } answer
                ? (answer.sequence, answer.status, answer.replayed) : null, now: _now);
        _shown = !frame.PanelOpen && !frame.MapOpen;
        Draw(view: _shown ? _prompt.Show(now: _now) : null);
        DrawNotice();
    }

    /// <summary>Hides the prompt and forgets the run.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        _rally = null;
        _prompt.Reset();
        Draw(view: null);
        DrawNotice();
    }

    private readonly SurfaceContext _context;
    private readonly FoundationCampLayout _layout;
    private readonly RallyPrompt _prompt;
    private FoundationInventoryArt? _art;
    private Panel? _surface;
    private Label? _line;
    private Label? _notice;
    private string? _rally;
    private bool _shown;
    private long _now;

    /// <summary>
    /// Sends the shown command. The key is used whenever the rally wins, also when there is nothing to send, so no
    /// other window opens in place of a blocked offer.
    /// </summary>
    private bool Press()
    {
        _context.Gateway.RequireThread();
        if (_rally is null)
        {
            return false;
        }

        if (_shown && _prompt.Press(now: _now) is { } terms)
        {
            _prompt.Track(terms: terms, receipt: _context.Coordinator()?.SubmitRunAction(kind: terms.Kind,
                    request: terms.Request), now: _now);
        }

        return true;
    }

    private void Draw(RallyView? view)
    {
        _context.Gateway.RequireThread();
        if (view is null)
        {
            _surface?.Hide();
            return;
        }

        _surface ??= Build();
        _surface.Show();
        _line?.Text = view.Title + "\n" + view.Action + " " + view.Reason;
    }

    /// <summary>
    /// Shows a refusal that came after the player left the rally, in the notice slot of the camp window. A notice of
    /// that window takes the slot over.
    /// </summary>
    private void DrawNotice()
    {
        _context.Gateway.RequireThread();
        if (_context.Root.HasNode(path: "CampNotice"))
        {
            _prompt.DropNotice();
        }

        string? text = _prompt.Notice(now: _now);
        if (_notice is not null && !StringComparer.Ordinal.Equals(x: _notice.Text, y: text))
        {
            _layout.Retire(node: _notice);
            _notice = null;
        }

        if (_notice is null && text is not null)
        {
            _notice = _layout.LabelAt(parent: _context.Root, text: text, at: new InventoryModelRect(x: 24, y: 76,
                    width: 580, height: 36));
            StyleDecor.Notice(gateway: _context.Gateway, label: _notice, theme: Art().Theme);
            _notice.Name = "RallyNotice";
            _notice.ZIndex = 52;
        }
    }

    /// <summary>Gets the pictures and the theme of the screens inside a run, loaded with the first use.</summary>
    private FoundationInventoryArt Art()
    {
        _context.Gateway.RequireThread();
        return _art ??= new FoundationInventoryArt(gateway: _context.Gateway);
    }

    private Panel Build()
    {
        _context.Gateway.RequireThread();
        Theme theme = Art().Theme;
        Panel panel = _layout.Surface(parent: _context.Root, name: "RallyPanel", frame: new InventoryModelRect(x: 320,
                y: 544, width: 640, height: 96), opacity: 0.88f, theme: theme);
        panel.Theme = theme;
        panel.ZIndex = HudPaneCover.HudLayer;
        panel.MouseFilter = Control.MouseFilterEnum.Ignore;
        _line = _layout.LabelAt(parent: panel, text: "", at: new InventoryModelRect(x: 24, y: 60, width: 592,
                height: 24));
        return panel;
    }
}

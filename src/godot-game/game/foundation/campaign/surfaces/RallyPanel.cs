using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;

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
                epoch: frame.Generation, survivor: frame.Survivor, rally: _rally), now: _now);
        _shown = !frame.PanelOpen && !frame.MapOpen;
        Draw(offer: _shown ? _prompt.Offer : null);
    }

    /// <summary>Hides the prompt and forgets the run.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        _rally = null;
        _prompt.Observe(offer: null, now: _now);
        Draw(offer: null);
    }

    private readonly SurfaceContext _context;
    private readonly FoundationCampLayout _layout;
    private readonly RallyPrompt _prompt = new();
    private FoundationInventoryArt? _art;
    private Panel? _surface;
    private Label? _line;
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
            _ = _context.Coordinator()?.SubmitRunAction(kind: terms.Kind, request: terms.Request);
        }

        return true;
    }

    private void Draw(RallyOfferView? offer)
    {
        _context.Gateway.RequireThread();
        if (offer is null)
        {
            _surface?.Hide();
            return;
        }

        _surface ??= Build();
        _surface.Show();
        _line?.Text = _context.Copy.Format(id: offer.CanSend ? "campaign.rally.send" : "campaign.rally.send-blocked",
                arguments: [CampCopyArgument.Integer(name: "price", value: offer.Price)]);
    }

    private Panel Build()
    {
        _context.Gateway.RequireThread();
        _art = new FoundationInventoryArt(gateway: _context.Gateway);
        Panel panel = _layout.Surface(parent: _context.Root, name: "RallyPanel", frame: new InventoryModelRect(x: 320,
                y: 544, width: 640, height: 96), opacity: 0.88f, theme: _art.Theme);
        panel.Theme = _art.Theme;
        panel.ZIndex = HudPaneCover.HudLayer;
        panel.MouseFilter = Control.MouseFilterEnum.Ignore;
        _line = _layout.LabelAt(parent: panel, text: "", at: new InventoryModelRect(x: 24, y: 60, width: 592,
                height: 24));
        return panel;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Owns the prompt of the rally point, the node <c>RallyPanel</c>, and sends its command when <see cref="TargetPanel"/>
/// says so. The panel only shows: it has no controls, takes no focus and lets the mouse through.
/// </summary>
internal sealed class RallyPanel : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        _layout.Retire(node: _notice);
        _notice = null;
        _layout.Retire(node: _surface);
        _surface = null;
        _art?.Dispose();
        _art = null;
    }

    /// <summary>Makes the prompt. The scene is read only from the first frame on.</summary>
    internal RallyPanel(SurfaceContext context)
    {
        _context = context;
        _layout = new FoundationCampLayout(gateway: context.Gateway);
        Prompt = new RallyPrompt(copy: context.Copy);
        Hint = new HintSpace(context: context);
    }

    /// <summary>Gets the prompt that shows, or null.</summary>
    internal RallyReport? Report { get; private set; }

    /// <summary>Gets the offer of the rally in reach for its row in the list of targets, without a key.</summary>
    internal RallyView? Offer => Prompt.Show(now: _now, several: true);

    /// <summary>Gets the place of the hint, which a long prompt can need.</summary>
    internal HintSpace Hint { get; }

    /// <summary>Gets the model of the prompt, which also words the notice slot.</summary>
    internal RallyPrompt Prompt { get; }

    /// <summary>
    /// Shows the offer of the rally in reach. The prompt keeps following it behind an open panel, the map or the
    /// victory card, so a request goes on there; only the wait after a changed offer stands still. The list of targets
    /// shows the offer too, so while it is open the wait goes on.
    /// </summary>
    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        _now = frame.Now;
        _rally = frame is { Connected: true, Spectator: false, World.Defeated: false } ? RallyReach.InReach(
                readback: frame.Readback, epoch: frame.Generation, survivor: frame.Survivor) : null;
        bool free = frame.PromptFree;
        _shown = free || _context.Workspace.Choice.Open;
        Prompt.Observe(offer: RallyOfferView.Read(world: frame.World, readback: frame.Readback,
                epoch: frame.Generation, survivor: frame.Survivor, rally: _rally), control: frame.Generation,
                now: _now, shown: _shown);
        Prompt.Resolve(feedback: _context.Coordinator()?.CampActionFeedback is { } answer
                ? (answer.sequence, answer.status, answer.replayed) : null, now: _now);
        Draw(view: free && Prompt.Show(now: _now, several: frame.Several) is { } view
                ? view with { Action = _context.Names.InText(text: view.Action) } : null);
        Report = free ? Prompt.Report(now: _now) : null;
        DrawNotice();
        Settle(view: frame.View);
    }

    /// <summary>
    /// Sends the shown command. The press is used whenever a rally is in reach, also when there is nothing to send, so
    /// no other window opens in place of a blocked offer.
    /// </summary>
    internal bool Press()
    {
        _context.Gateway.RequireThread();
        if (_rally is null)
        {
            return false;
        }

        if (_shown && Prompt.Press(now: _now) is { } terms)
        {
            Prompt.Track(terms: terms, receipt: _context.Coordinator()?.SubmitRunAction(kind: terms.Kind,
                    request: terms.Request), now: _now);
        }

        return true;
    }

    /// <summary>Hides the prompt and forgets the run.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        _rally = null;
        Prompt.Reset();
        Hint.Free();
        Draw(view: null);
        Report = null;
        DrawNotice();
    }

    /// <summary>How much of the steel covers the world.</summary>
    private const float Opacity = 0.88f;

    /// <summary>How far the box of the roster reaches beyond its rows.</summary>
    private const float RosterMargin = 4;

    /// <summary>The place of short notices, shared with the camp window and the inventory.</summary>
    private static readonly InventoryModelRect _slot = new(x: 24, y: 76, width: 580, height: 36);

    private readonly SurfaceContext _context;
    private readonly FoundationCampLayout _layout;
    private readonly List<Control> _rows = [];
    private FoundationInventoryArt? _art;
    private Panel? _surface;
    private Label? _notice;
    private RallyView? _drawn;

    /// <summary>The frame for the shown texts in the smallest view.</summary>
    private InventoryModelRect _frame;
    private string? _rally;
    private bool _shown;
    private long _now;

    /// <summary>Puts the panel below everything that reaches into its place in this frame.</summary>
    private void Settle((int width, int height) view)
    {
        _context.Gateway.RequireThread();
        InventoryModelRect place = ViewPlaces.High(frame: _frame, view: view);
        bool besideRoster = _context.Root.GetNode<Control>(path: "Roster").Position.X - RosterMargin
                >= place.X + place.Width;
        if (_surface?.Visible != true)
        {
            Hint.Free();
            return;
        }

        double? notice = SlotNotices().Select(selector: label => (double?)label.GetRect().End.Y).Max();
        double? hint = Hint.Edge(height: place.Height, floor: view.height - ViewPlaces.ActionsTop);
        _surface.Position = new Vector2(x: place.X, y: place.Y + RallyLayout.Drop(hint: hint,
                transfer: Bottom(name: "ControlTransferred"), notice: notice,
                roster: besideRoster ? null : Bottom(name: "Roster") + RosterMargin));
    }

    /// <summary>
    /// Gets the shown notices in the slot, whoever wrote them: the camp, the inventory or this panel. The place is
    /// what they share, because not all of them have a name.
    /// </summary>
    private IEnumerable<Label> SlotNotices()
    {
        _context.Gateway.RequireThread();
        return _context.Root.GetChildren().OfType<Label>().Where(predicate: label => label.Visible
                && label.Position == new Vector2(x: _slot.X, y: _slot.Y));
    }

    /// <summary>
    /// Gets the lower edge of a shown child of the scene root. The box of the roster can be higher than its rows, so
    /// only the rows count.
    /// </summary>
    private double? Bottom(string name)
    {
        _context.Gateway.RequireThread();
        return _context.Root.GetNodeOrNull<Control>(path: name) is { Visible: true, Modulate.A: > 0 } shown
                ? shown.Position.Y + (shown is Container ? shown.GetCombinedMinimumSize().Y : shown.Size.Y) : null;
    }

    /// <summary>Draws the rows again only when a text changed.</summary>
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
        if (view == _drawn)
        {
            return;
        }

        _drawn = view;
        foreach (Control row in _rows)
        {
            _layout.Retire(node: row);
        }

        _rows.Clear();
        Fill(panel: _surface, view: view);
    }

    private Panel Build()
    {
        _context.Gateway.RequireThread();
        Theme theme = Art().Theme;
        Panel panel = _layout.Surface(parent: _context.Root, name: "RallyPanel", frame: RallyLayout.Of(title: 1,
                squad: 1, message: 0, offer: 1, reason: 0, beside: true).Panel, opacity: Opacity, theme: theme);
        panel.Theme = theme;
        panel.ZIndex = RallyLayout.PanelLayer;
        panel.MouseFilter = Control.MouseFilterEnum.Ignore;
        return panel;
    }

    /// <summary>Adds every text at its width, counts its lines, and then places the rows and the panel.</summary>
    private void Fill(Panel panel, RallyView view)
    {
        _context.Gateway.RequireThread();
        var line = new Panel { Name = "RallyAction", MouseFilter = Control.MouseFilterEnum.Ignore };
        line.AddThemeStyleboxOverride(name: "panel", stylebox: Box(usable: view.CanPress));
        panel.AddChild(node: line);
        _rows.Add(item: line);
        Label title = Row(panel: panel, name: "RallyName", text: view.Title, width: RallyLayout.ColumnWidth);
        title.ThemeTypeVariation = "ControlLabel";
        title.AddThemeConstantOverride(name: "line_spacing", constant: 0);
        Label? portal = view.Portal is null ? null : Row(panel: panel, name: "RallyPortal", text: view.Portal,
                width: RallyLayout.ColumnWidth);
        Label counts = Row(panel: panel, name: "RallyCounts", text: view.Counts, width: RallyLayout.ColumnWidth);
        Label? squad = view.Squad is null ? null : Row(panel: panel, name: "RallySquad", text: view.Squad,
                width: RallyLayout.ColumnWidth);
        Label? message = view.Message is null ? null : Row(panel: panel, name: "RallyMessage", text: view.Message,
                width: RallyLayout.TextWidth, warns: view.Refused);
        Label offer = Row(panel: panel, name: "RallyOffer", text: view.Action, width: null);
        (int left, int width, bool beside) = RallyLayout.Reason(offerWidth: offer.GetCombinedMinimumSize().X);
        Wrap(label: offer, width: beside ? left - RallyLayout.TextLeft : RallyLayout.TextWidth);
        Label? reason = view.Reason is null ? null : Row(panel: panel, name: "RallyReason", text: view.Reason,
                width: width, warns: true);
        var at = RallyLayout.Of(title: Math.Max(val1: title.GetLineCount(), val2: portal?.GetLineCount() ?? 0),
                squad: Math.Max(val1: counts.GetLineCount(), val2: squad?.GetLineCount() ?? 0),
                message: message?.GetLineCount() ?? 0, offer: offer.GetLineCount(),
                reason: reason?.GetLineCount() ?? 0, beside: beside);
        _frame = at.Panel;
        _layout.Put(control: panel, frame: _frame);
        panel.GetNode<Control>(path: "PanelBacking").Size = panel.Size;
        _layout.Put(control: line, frame: at.Action);
        Place(label: title, left: RallyLayout.ColumnLeft, top: RallyLayout.TitleTop);
        Place(label: portal, left: RallyLayout.ColumnRight, top: RallyLayout.TitleTop);
        Place(label: counts, left: RallyLayout.ColumnLeft, top: at.SquadTop);
        Place(label: squad, left: RallyLayout.ColumnRight, top: at.SquadTop);
        Place(label: message, left: RallyLayout.TextLeft, top: at.MessageTop);
        Place(label: offer, left: RallyLayout.TextLeft, top: at.OfferTop);
        Place(label: reason, left: left, top: beside ? at.OfferTop
                : at.OfferTop + (offer.GetLineCount() * RallyLayout.TextLine));
    }

    /// <summary>
    /// Adds a text of the prompt. It enters the tree unwrapped and wraps at the width, or it stays on one line.
    /// </summary>
    private Label Row(Panel panel, string name, string text, int? width, bool warns = false)
    {
        _context.Gateway.RequireThread();
        Label label = _layout.Caption(parent: panel, text: text, height: RallyLayout.TextLine);
        label.Name = name;
        label.AddThemeColorOverride(name: "font_color", color: warns ? StylePalette.WarningTint : StylePalette.Text);
        if (width is { } limit)
        {
            Wrap(label: label, width: limit);
        }

        _rows.Add(item: label);
        return label;
    }

    /// <summary>
    /// Wraps a label at a width. The engine keeps the width of the unwrapped text as the smallest one until it is asked
    /// to measure again.
    /// </summary>
    private void Wrap(Label label, int width)
    {
        _context.Gateway.RequireThread();
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.UpdateMinimumSize();
        label.Size = new Vector2(x: width, y: RallyLayout.TextLine);
    }

    private void Place(Label? label, int left, int top)
    {
        _context.Gateway.RequireThread();
        if (label is not null)
        {
            label.Position = new Vector2(x: left, y: top);
            label.Size = new Vector2(x: label.Size.X, y: label.GetLineCount() * RallyLayout.TextLine);
        }
    }

    /// <summary>Gets the box of the action line. The accent edge shows only while the button sends a command.</summary>
    private StyleBoxFlat Box(bool usable)
    {
        _context.Gateway.RequireThread();
        return new StyleBoxFlat
        {
            BgColor = usable ? StylePalette.Button : StylePalette.EmptySlot,
            BorderColor = StylePalette.Accent,
            BorderWidthLeft = usable ? 4 : 0,
            AntiAliasing = false,
        };
    }

    /// <summary>
    /// Shows a refusal that came after the player left the rally, in the notice slot. Another notice there takes the
    /// slot over.
    /// </summary>
    private void DrawNotice()
    {
        _context.Gateway.RequireThread();
        if (Prompt.Notice(now: _now) is not null && SlotNotices().Any(predicate: other => other != _notice))
        {
            Prompt.DropNotice();
        }

        string? text = Prompt.Notice(now: _now);
        if (_notice is not null && !StringComparer.Ordinal.Equals(x: _notice.Text, y: text))
        {
            _layout.Retire(node: _notice);
            _notice = null;
        }

        if (_notice is null && text is not null)
        {
            _notice = Notice(text: text);
        }
    }

    /// <summary>Adds a notice as wide as its text; a text that is wider than the slot wraps.</summary>
    private Label Notice(string text)
    {
        _context.Gateway.RequireThread();
        Label label = _layout.LabelAt(parent: _context.Root, text: text, at: _slot);
        label.Name = "RallyNotice";
        label.ZIndex = 52;
        StyleDecor.Notice(gateway: _context.Gateway, label: label, theme: Art().Theme);
        return label;
    }

    /// <summary>Gets the pictures and the theme of the screens inside a run, loaded with the first use.</summary>
    private FoundationInventoryArt Art()
    {
        _context.Gateway.RequireThread();
        return _art ??= new FoundationInventoryArt(gateway: _context.Gateway);
    }
}

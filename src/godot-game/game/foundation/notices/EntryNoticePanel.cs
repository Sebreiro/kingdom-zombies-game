using Godot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Notices;

/// <summary>
/// Places the sentence about the control that a player has just got: under the hint in play and on the map, and in the
/// row of the other notices while the inventory or the camp window covers the screen.
/// </summary>
internal sealed class EntryNoticePanel
{
    /// <summary><paramref name="steel"/> is the plate behind the text in play.</summary>
    internal EntryNoticePanel(Label label, Control steel, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _label = label;
        _steel = steel;
        _line = StyleDecor.NoticeBox(gateway: gateway);
        _line.ContentMarginLeft = _line.ContentMarginRight = NoticeBand.BoxMargin / 2;
        _line.ContentMarginTop = _line.ContentMarginBottom = 0;
        _plate = Plate();
        _label.HorizontalAlignment = HorizontalAlignment.Center;
    }

    /// <summary>
    /// Writes the sentence and lays it under the hint, whose box can grow with its text, or in its place when the hint
    /// gave way. It grows down with a second line and goes back to one line with the next text.
    /// </summary>
    internal void Show(string text, Rect2 hint, bool gone)
    {
        _gateway.RequireThread();
        _label.Text = text;
        _label.Visible = text.Length > 0;
        Form(box: _plate, line: false);
        _label.Size = new Vector2(x: PlayWidth, y: _label.Size.Y);
        _label.Position = new Vector2(x: PlayLeft, y: ViewPlaces.BelowHint(top: hint.Position.Y, bottom: hint.End.Y,
                gone: gone));
        _label.Size = new Vector2(x: PlayWidth, y: ViewPlaces.MessageHeight(lines: _label.GetLineCount(),
                line: _label.GetLineHeight(), gap: _label.GetThemeConstant(name: "line_spacing")));
    }

    /// <summary>
    /// Moves the sentence to the left end of the lower band, as one line, and gives what is left for the other notices.
    /// It is the last one to place the sentence in a frame, so the sentence never stands over an open window.
    /// </summary>
    internal InventoryModelRect Settle(InventoryModelRect band, bool shared)
    {
        _gateway.RequireThread();
        if (!_label.Visible)
        {
            return band;
        }

        int text = Mathf.CeilToInt(s: _label.GetThemeFont(name: "font").GetStringSize(text: _label.Text,
                fontSize: _label.GetThemeFontSize(name: "font_size")).X);
        (InventoryModelRect own, InventoryModelRect rest) = NoticeBand.Split(band: band, text: text, shared: shared);
        Form(box: _line, line: true);
        _label.Position = new Vector2(x: own.X, y: own.Y);
        _label.Size = new Vector2(x: own.Width, y: own.Height);
        return rest;
    }

    /// <summary>Takes the sentence off the screen until the next one.</summary>
    internal void Hide()
    {
        _gateway.RequireThread();
        _label.Hide();
    }

    private const float PlayLeft = 424;
    private const float PlayWidth = 432;

    /// <summary>The room beside the text in play.</summary>
    private const int PlateMargin = 12;
    private readonly MainThreadGateway _gateway;
    private readonly Label _label;
    private readonly Control _steel;
    private readonly StyleBoxFlat _line;
    private readonly StyleBoxEmpty _plate;

    private static StyleBoxEmpty Plate()
    {
        return new StyleBoxEmpty { ContentMarginLeft = PlateMargin, ContentMarginRight = PlateMargin };
    }

    private void Form(StyleBox box, bool line)
    {
        _gateway.RequireThread();
        _steel.Visible = !line;
        _label.AddThemeStyleboxOverride(name: "normal", stylebox: box);
        _label.AutowrapMode = line ? TextServer.AutowrapMode.Off : TextServer.AutowrapMode.WordSmart;
        _label.TextOverrunBehavior = line ? TextServer.OverrunBehavior.TrimEllipsis
                : TextServer.OverrunBehavior.NoTrimming;
        _label.UpdateMinimumSize();
    }
}

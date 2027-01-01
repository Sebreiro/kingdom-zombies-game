using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Draws the question before a delete: a card in the middle over a dark cover that takes every click. It decides
/// nothing.
/// </summary>
internal sealed class LoadQuestionPane
{
    /// <summary>
    /// <paramref name="click"/> gets the pressed answer and <paramref name="look"/> the one that got the focus.
    /// </summary>
    internal LoadQuestionPane(Control parent, FoundationCampCopy copy, MainThreadGateway gateway,
            Action<LoadFocus> click, Action<LoadFocus> look)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _copy = copy;
        Cover = Dark(parent: parent, gateway: gateway);
        VBoxContainer lines = Card(cover: Cover, gateway: gateway);
        _title = StartLook.Text(name: "Title", size: 24, gateway: gateway);
        _text = StartLook.Text(name: "Text", size: 16, gateway: gateway);
        lines.AddChild(node: _title);
        lines.AddChild(node: _text);
        var row = new HBoxContainer { Name = "Answers", Alignment = BoxContainer.AlignmentMode.End };
        row.AddThemeConstantOverride(name: "separation", constant: 16);
        lines.AddChild(node: row);
        Keep = Answer(row: row, target: LoadFocus.Keep, click: click, look: look);
        Keep.Text = copy.Text(id: "load.delete.keep");
        Delete = Answer(row: row, target: LoadFocus.Delete, click: click, look: look);
    }

    /// <summary>Gets the answer that changes nothing.</summary>
    internal Button Keep { get; }

    /// <summary>Gets the answer that deletes.</summary>
    internal Button Delete { get; }

    /// <summary>Shows the question of the model, or hides the card.</summary>
    internal void Show(LoadModel model)
    {
        _gateway.RequireThread();
        Cover.Visible = model.Question is not null;
        if (model.Question is not { } question)
        {
            return;
        }

        (_title.Text, _text.Text) = model.Card;
        Delete.Text = _copy.Text(id: question is LoadAction.DeleteRun ? "load.delete-run" : "load.delete-save");
    }

    private const int Width = 560;
    private const int AnswerWidth = 248;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampCopy _copy;
    private readonly Label _title;
    private readonly Label _text;

    private ColorRect Cover { get; }

    private static ColorRect Dark(Control parent, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var cover = new ColorRect
        {
            Name = "Question",
            Color = StylePalette.StartCover,
            MouseFilter = Control.MouseFilterEnum.Stop,
            Visible = false,
        };
        parent.AddChild(node: cover);
        cover.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        return cover;
    }

    /// <summary>Makes the card in the middle of the cover. It grows with its text.</summary>
    private static VBoxContainer Card(ColorRect cover, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var middle = new CenterContainer { Name = "Middle", MouseFilter = Control.MouseFilterEnum.Ignore };
        cover.AddChild(node: middle);
        middle.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        var card = new PanelContainer { Name = "Card", CustomMinimumSize = new Vector2(x: Width, y: 0) };
        var look = new StyleBoxFlat { BgColor = StylePalette.StartGround, BorderColor = StylePalette.StartRow };
        look.SetContentMarginAll(offset: 24);
        look.SetBorderWidthAll(width: 1);
        card.AddThemeStyleboxOverride(name: "panel", stylebox: look);
        middle.AddChild(node: card);
        var lines = new VBoxContainer { Name = "Lines" };
        lines.AddThemeConstantOverride(name: "separation", constant: 16);
        card.AddChild(node: lines);
        return lines;
    }

    private Button Answer(HBoxContainer row, LoadFocus target, Action<LoadFocus> click, Action<LoadFocus> look)
    {
        _gateway.RequireThread();
        var button = new Button
        {
            Name = target.ToString(),
            CustomMinimumSize = new Vector2(x: AnswerWidth, y: 48),
        };
        StartLook.Size(button: button, width: AnswerWidth, gateway: _gateway);
        button.Pressed += () => click(obj: target);
        button.FocusEntered += () => look(obj: target);
        row.AddChild(node: button);
        return button;
    }
}

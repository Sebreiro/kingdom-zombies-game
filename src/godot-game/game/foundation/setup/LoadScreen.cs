using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Shows the saved runs over the whole window: the runs at the left, the saves of the selected run at the right. The
/// model decides everything. This class draws it, gives it each key and each click, and keeps the focus of the engine
/// where the model has it.
/// </summary>
internal sealed class LoadScreen
{
    /// <summary><paramref name="load"/> loads a save, alone or as a host. <paramref name="back"/> leaves.</summary>
    internal LoadScreen(RunTools tools, SaveService saves, Action<SaveEntry, bool> load, Action back)
    {
        tools.Gateway.RequireThread();
        _tools = tools;
        _copy = tools.Scene.Copy;
        Text = new SaveText(copy: _copy, time: RootPlaces.LocalTime);
        Visit = new LoadVisit(model: new LoadModel(copy: _copy, text: Text), saves: saves, load: load, back: back);
        _screen = Cover(tools: tools);
        Label title = Heading(name: "Title", size: 32, place: new Rect2(x: 80, y: 24, width: 1120, height: 48));
        title.Text = _copy.Text(id: "load.title");
        _runsTitle = Heading(name: "RunsTitle", size: 24, place: new Rect2(x: 80, y: 80, width: 400, height: 32));
        _runsTitle.Text = _copy.Text(id: "load.runs");
        _runs = Pane(target: LoadFocus.Runs, place: new Rect2(x: 80, y: 120, width: 400, height: 512));
        _saves = Pane(target: LoadFocus.Saves, place: new Rect2(x: 496, y: 120, width: 704, height: 448));
        _heading = Heading(name: "SavesTitle", size: 24, place: new Rect2(x: 496, y: 80, width: 704, height: 32));
        _heading.MaxLinesVisible = MostTitleLines;
        _heading.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _notice = Heading(name: "Notice", size: 24, place: new Rect2(x: 80, y: 280, width: 1120, height: 64));
        _note = Heading(name: "Note", size: 16, place: new Rect2(x: 80, y: 352, width: 1120, height: 32));
        _notice.VerticalAlignment = VerticalAlignment.Bottom;
        _note.HorizontalAlignment = HorizontalAlignment.Center;
        _reason = StartLook.Text(name: "Reason", size: 16, gateway: tools.Gateway, color: StylePalette.WarningTint);
        Place(control: _reason, place: new Rect2(x: 496, y: 576, width: 704, height: ReasonHeight));
        AddButton(target: LoadFocus.Solo, text: "load.solo", left: 496, width: 176);
        AddButton(target: LoadFocus.Hosted, text: "load.hosted", left: 688, width: 176);
        AddButton(target: LoadFocus.DeleteSave, text: "load.delete-save", left: 880, width: 176);
        AddButton(target: LoadFocus.DeleteRun, text: "load.delete-run", left: 80, width: 192);
        AddButton(target: LoadFocus.Back, text: "load.back", left: 1072, width: 128);
        StartLook.Fill(button: _buttons[LoadFocus.Solo], gateway: tools.Gateway);
        float grown = LongText.Share(row: [.. _footer.Select(selector: target => _buttons[target])],
                left: 80 - HalfWidth, right: 1200 - HalfWidth, upward: true, gateway: tools.Gateway);
        foreach (Control above in new Control[] { _runs.Scroll, _saves.Scroll, _reason })
        {
            above.OffsetBottom -= grown;
        }

        _reason.OffsetTop -= grown;
        _question = new LoadQuestionPane(parent: _screen, copy: _copy, gateway: tools.Gateway,
                click: target => Visit.Do(action: Visit.Model.Click(target: target, row: 0)),
                look: target => Visit.Model.Look(target: target));
    }

    /// <summary>Gets what names a save. The run menu calls it by the same name as the list.</summary>
    internal SaveText Text { get; }

    /// <summary>Gets the present visit with its model.</summary>
    internal LoadVisit Visit { get; }

    /// <summary>Uses a key while the screen shows. The mouse goes on to the controls.</summary>
    internal bool Route(InputEvent input)
    {
        _tools.Gateway.RequireThread();
        if (!Visit.Shown || input is not InputEventKey key)
        {
            return false;
        }

        if (!key.Echo)
        {
            _tools.Input.Set(key: (int)key.PhysicalKeycode, pressed: key.Pressed);
        }

        if (key.Pressed && FoundationRunMenu.Command(key: key) is { } command && (key.Echo
                ? command is not (RunMenuKey.Accept or RunMenuKey.Escape or RunMenuKey.Clear)
                : _tools.Input.FreshPress))
        {
            Visit.Do(action: Visit.Model.Press(key: command));
        }

        return true;
    }

    /// <summary>Draws the present state once per frame, or hides the screen.</summary>
    internal void Show()
    {
        _tools.Gateway.RequireThread();
        _screen.Visible = Visit.Shown;
        if (!Visit.Shown)
        {
            return;
        }

        LoadModel model = Visit.Model;
        _runs.Show(rows: model.Runs, focused: model.Focus is LoadFocus.Runs);
        _saves.Show(rows: model.Saves, focused: model.Focus is LoadFocus.Saves);
        ShowTexts(model: model);
        foreach ((LoadFocus name, Button button) in _buttons)
        {
            button.Disabled = !model.Enabled(target: name);
        }

        _question.Show(model: model);
        Control target = model.Focus switch
        {
            LoadFocus.Runs => _runs.Target,
            LoadFocus.Saves => _saves.Target,
            LoadFocus.Keep => _question.Keep,
            LoadFocus.Delete => _question.Delete,
            _ => null,
        } ?? _buttons.GetValueOrDefault(key: model.Focus) ?? _buttons[LoadFocus.Back];
        if (!target.HasFocus())
        {
            target.GrabFocus();
        }
    }

    private const int HalfWidth = 640;
    private const int ListTop = 120;

    /// <summary>The line below the saves. A longer reason takes its room from the list.</summary>
    private const int ReasonHeight = 56;
    private const int ReasonGap = 8;

    /// <summary>The height of each further line of the title. The list of the saves goes down by it.</summary>
    private const int SecondLine = 37;
    /// <summary>A name of 40 letters needs two lines. The other ones are for a language with longer words.</summary>
    private const int MostTitleLines = 4;
    private static readonly LoadFocus[] _footer = [LoadFocus.DeleteRun, LoadFocus.Solo, LoadFocus.Hosted,
        LoadFocus.DeleteSave, LoadFocus.Back];
    private readonly RunTools _tools;
    private readonly FoundationCampCopy _copy;
    private readonly Control _screen;
    private readonly LoadListPane _runs;
    private readonly LoadListPane _saves;
    private readonly Label _reason;
    private readonly Label _heading;
    private readonly Label _runsTitle;
    private readonly Label _notice;
    private readonly Label _note;
    private readonly LoadQuestionPane _question;
    private readonly Dictionary<LoadFocus, Button> _buttons = [];

    private static Control Cover(RunTools tools)
    {
        tools.Gateway.RequireThread();
        var screen = new Control { Name = "Load", Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        StartLook.Weigh(screen: screen, gateway: tools.Gateway);
        tools.Root.AddChild(node: screen);
        screen.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        return screen;
    }

    /// <summary>
    /// Writes the texts of the present state. A name that needs a second line in the heading pushes the saves down.
    /// </summary>
    private void ShowTexts(LoadModel model)
    {
        _tools.Gateway.RequireThread();
        _reason.Text = model.Message;
        _heading.Text = model.Heading;
        _reason.OffsetTop = _reason.OffsetBottom - Math.Max(val1: ReasonHeight,
                val2: _reason.GetCombinedMinimumSize().Y);
        _saves.Scroll.OffsetBottom = _reason.OffsetTop - ReasonGap;
        _saves.Scroll.OffsetTop = Below(title: _heading);
        _runs.Scroll.OffsetTop = Below(title: _runsTitle);
        (string title, string note)? notice = model.Notice(now: checked((long)Time.GetTicksMsec()));
        StartLook.Tell(line: _notice, text: notice?.title ?? "", wrong: notice is not null && model.Reason
                is not SaveReason.None, gateway: _tools.Gateway);
        _note.Text = notice?.note ?? "";
        _notice.HorizontalAlignment = model.Listed ? HorizontalAlignment.Center : HorizontalAlignment.Left;
    }

    /// <summary>Gets where a list begins, which its title pushes down with each further line.</summary>
    private float Below(Label title)
    {
        _tools.Gateway.RequireThread();
        return ListTop + ((Math.Min(val1: title.GetLineCount(), val2: MostTitleLines) - 1) * SecondLine);
    }

    /// <summary>Puts a control at its place in a view of 1280 x 720. A wider window keeps it in the middle.</summary>
    private void Place(Control control, Rect2 place)
    {
        _tools.Gateway.RequireThread();
        control.AnchorLeft = 0.5f;
        control.AnchorRight = 0.5f;
        control.OffsetLeft = place.Position.X - HalfWidth;
        control.OffsetRight = place.End.X - HalfWidth;
        control.OffsetTop = place.Position.Y;
        control.OffsetBottom = place.End.Y;
        _screen.AddChild(node: control);
    }

    private Label Heading(string name, int size, Rect2 place)
    {
        _tools.Gateway.RequireThread();
        Label label = StartLook.Text(name: name, size: size, gateway: _tools.Gateway);
        Place(control: label, place: place);
        return label;
    }

    private LoadListPane Pane(LoadFocus target, Rect2 place)
    {
        _tools.Gateway.RequireThread();
        var pane = new LoadListPane(name: target.ToString(), gateway: _tools.Gateway,
                click: row => Visit.Do(action: Visit.Model.Click(target: target, row: row)));
        Place(control: pane.Scroll, place: place);
        return pane;
    }

    private void AddButton(LoadFocus target, string text, int left, int width)
    {
        _tools.Gateway.RequireThread();
        var button = new Button { Name = target.ToString(), Text = _copy.Text(id: text) };
        StartLook.Size(button: button, width: width, gateway: _tools.Gateway);
        button.Pressed += () => Visit.Do(action: Visit.Model.Click(target: target, row: 0));
        button.FocusEntered += () => Visit.Model.Look(target: target);
        Place(control: button, place: new Rect2(x: left, y: 648, width: width, height: 48));
        _buttons[target] = button;
    }
}

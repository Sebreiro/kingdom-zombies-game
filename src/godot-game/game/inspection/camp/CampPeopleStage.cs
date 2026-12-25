using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Tabs;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;
using static KingdomZombies.Inspection.Camp.CampJson;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;

namespace KingdomZombies.Inspection.Camp;

/// <summary>
/// Shows a People sample of the inspection hub with the real People tab of the camp window: the same controls, the same
/// model, the game texts and the game theme. Only the camp behind it is made by hand (<see cref="CampJobWire"/>). The
/// developer can press every row and person. A plus, a minus or a recruit sends nothing, and only a sample with an
/// answer plays the one press that its answer belongs to.
/// </summary>
internal sealed class CampPeopleStage
{
    internal CampPeopleStage(Control root, MainThreadGateway gateway, JsonElement definitions, CampWidgets widgets,
            CampStageFrame frame)
    {
        _root = root;
        _gateway = gateway;
        _definitions = definitions;
        _widgets = widgets;
        _frame = frame;
    }

    /// <summary>
    /// Shows one sample. When the tab, its model or the texts fail, the hub says so in a label, so one broken state
    /// never hides the others.
    /// </summary>
    internal void Open(JsonElement state)
    {
        _gateway.RequireThread();
        Clear();
        var camp = CampJobSample.Read(definitions: _definitions, state: state);
        (Control panel, VBoxContainer about) = _frame.Open(state: state, about: CampStageFrame.BelowTab);
        try
        {
            Play(camp: camp, content: _frame.Content(panel: panel));
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            _widgets.AddLabel(parent: about, name: "PeopleError", text: "The People tab failed: " + error.Message);
        }
    }

    /// <summary>Forgets the tab and its camp. The nodes belong to the hub widgets, which free them.</summary>
    internal void Clear()
    {
        _gateway.RequireThread();
        StopReveal();
        _tab?.ForgetControls();
        _tab = null;
        _camp = null;
        _shown = null;
        _content = null;
        _answered = false;
    }

    /// <summary>The time of the window. It stands still, so an answer never fades.</summary>
    private const long Now = 1;

    /// <summary>The most frames that the stage waits until the engine has laid out the lists.</summary>
    private const int LayoutFrames = 10;

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _definitions;
    private readonly CampWidgets _widgets;
    private readonly CampStageFrame _frame;
    private CampPeopleTab? _tab;
    private CampJobSample? _camp;
    private FoundationRunReadback? _shown;
    private Control? _content;
    private SceneTree? _tree;
    private bool _answered;
    private int _frames;

    /// <summary>
    /// Runs the tab: the camp of the moment of the press, the selected row, the selected person, and then the press
    /// with its answer over the camp of now.
    /// </summary>
    private void Play(CampJobSample camp, Control content)
    {
        _gateway.RequireThread();
        var model = new FoundationCampInteraction();
        var tab = new CampPeopleTab(gateway: _gateway, layout: new FoundationCampLayout(gateway: _gateway),
                copy: _frame.Copy, model: model, feed: new CampPeopleFeed(readback: () => _shown,
                        epoch: () => CampJobWire.Epoch, now: () => Now, survivor: () => _camp?.Player,
                        confirm: () => { }, submit: terms => Answer(model: model, terms: terms)));
        _camp = camp;
        _content = content;
        _tab = tab;
        _shown = CampJobWire.Readback(camp: camp.AtPress());
        tab.DrawPeople(content: content);
        if (!Same(left: tab.PeopleView?.Board.Selected ?? "", right: camp.Row))
        {
            Press(path: RowPath(row: camp.Row));
        }

        if (camp.Picked is { } person)
        {
            Press(path: PersonPath(person: person));
        }

        Require(valid: Same(left: tab.PeopleView?.Board.Selected ?? "", right: camp.Row), detail: "row");
        Require(valid: Same(left: tab.Selected ?? "", right: camp.Picked ?? ""), detail: "person");
        if (camp.Answer is { } answer)
        {
            Press(path: "Jobs/JobRows/JobLine_" + answer.row + (answer.plus ? "/JobPlus_" : "/JobMinus_")
                    + answer.row);
            Require(valid: _answered, detail: "answer");
            _shown = CampJobWire.Readback(camp: camp);
            tab.UpdatePeople();
        }

        if (_root.IsInsideTree())
        {
            _frames = 0;
            _tree = _root.GetTree();
            _tree.ProcessFrame += Reveal;
        }
    }

    /// <summary>
    /// Plays the host for the one press of a sample with an answer: the request is tracked as the camp window tracks
    /// it. Every other press sends nothing and only takes an old answer away, so the tab is drawn again. This runs in
    /// a signal, where an error is lost, so it only notes the success.
    /// </summary>
    private void Answer(FoundationCampInteraction model, CampWindowTerms? terms)
    {
        if (terms is null || _answered || _camp?.Answer is not { } answer)
        {
            _tab?.UpdatePeople();
            return;
        }

        _ = model.Requests.Track(tab: CampWindowTab.People, terms: terms, receipt: (1, answer.status),
                watermark: Reader.LastEvent(world: _shown?.World), now: Now);
        _answered = true;
    }

    /// <summary>
    /// Presses a button of the tab without the mouse and without the focus, so the keyboard stays with the hub. A
    /// button that is off is an error of the sample.
    /// </summary>
    private void Press(string path)
    {
        _gateway.RequireThread();
        Button? button = _content?.GetNodeOrNull<Button>(path: path);
        Require(valid: button is { Disabled: false }, detail: path);
        _ = button?.EmitSignal(signal: BaseButton.SignalName.Pressed);
    }

    /// <summary>
    /// Scrolls the selected row and the selected person into view as soon as both lists can scroll. The tab does it by
    /// itself only at an update after the layout, and here the camp stands still, so no update comes.
    /// </summary>
    private void Reveal()
    {
        _gateway.RequireThread();
        _frames++;
        if (_camp is not { } camp || _tab?.PeopleView is not { } view || _content is not { } content
                || !GodotObject.IsInstanceValid(instance: content))
        {
            StopReveal();
            return;
        }

        bool rows = Shown(list: content.GetNodeOrNull<ScrollContainer>(path: "Jobs"), rows: view.Board.Rows.Length,
                index: view.Board.Rows.ToList().FindIndex(match: row => Same(left: row.Id, right: camp.Row)));
        bool people = Shown(list: content.GetNodeOrNull<ScrollContainer>(path: "JobPeople"),
                rows: view.Board.People.Length, index: view.Board.People.ToList().FindIndex(match: row =>
                        Same(left: row.Id, right: camp.Picked ?? "")));
        if (rows && people || _frames >= LayoutFrames)
        {
            StopReveal();
        }
    }

    /// <summary>Shows a row of a list with the rule of the tab. A list without the row has nothing to show.</summary>
    private bool Shown(ScrollContainer? list, int index, int rows)
    {
        _gateway.RequireThread();
        return list is null || index < 0 || CampJobList.Reveal(scroll: list, index: index, rows: rows);
    }

    private void StopReveal()
    {
        _gateway.RequireThread();
        if (_tree is not null)
        {
            _tree.ProcessFrame -= Reveal;
            _tree = null;
        }
    }

    private void Require(bool valid, string detail)
    {
        if (!valid)
        {
            throw CampJobSample.Fail(id: _camp?.Id ?? "", detail: detail);
        }
    }

    private static string RowPath(string row)
    {
        return "Jobs/JobRows/JobLine_" + row + "/JobRow_" + row;
    }

    private static string PersonPath(string person)
    {
        return "JobPeople/PeopleRows/Survivor_" + person;
    }
}

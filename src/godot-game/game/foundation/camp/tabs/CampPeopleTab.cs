using System;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the People tab in the content frame: the recruit header with the three numbers that turn buttons off (the
/// places, the unemployed and the carried money), its reason line, the job list with a minus and a plus for each job
/// (<see cref="CampJobList"/>) and the people of the selected row (<see cref="CampPersonList"/>). The engine-free
/// <see cref="FoundationCampRoster"/> decides every text and enabled flag and <see cref="CampPeopleFrames"/> holds
/// every frame. The controls are updated in place, so scroll position, selection and focus survive live updates
/// (UIC-17), and nothing moves when a text changes.
/// </summary>
internal sealed class CampPeopleTab
{
    internal CampPeopleTab(FoundationCampWindow owner, MainThreadGateway gateway,
            Func<FoundationCoordinator?> coordinator, FoundationCampLayout layout, FoundationCampCopy copy,
            Model model)
    {
        _owner = owner;
        _gateway = gateway;
        _coordinator = coordinator;
        _layout = layout;
        _copy = copy;
        _model = model;
        _jobs = new CampJobList(gateway: gateway, layout: layout, select: SelectRow, change: ChangeJob);
        _persons = new CampPersonList(gateway: gateway, layout: layout, select: SelectSurvivor, leave: _jobs.Focus);
    }

    /// <summary>Gets the People view of the last update, whose feedback ID the window observation records.</summary>
    internal CampRosterView? PeopleView => _peopleView;

    /// <summary>Gets the selected survivor ID, which the window observation records.</summary>
    internal string? Selected => _roster.Selected;

    /// <summary>
    /// Builds the People controls in focus order: the header row, the reason line, the job list, then the people of the
    /// selected row. Then it fills them.
    /// </summary>
    internal void DrawPeople(Control content)
    {
        _gateway.RequireThread();
        int width = (int)content.Size.X;
        Button recruit = _layout.ButtonAt(parent: content, name: "RecruitButton", text: "", at: new Rect(
                x: CampPeopleFrames.Left, y: 0, width: 0, height: CampPeopleFrames.Slot), action: BuyRecruit);
        _header = new HeaderControls
        {
            Recruit = recruit,
            Population = HeaderCaption(content: content, name: "PopulationCount"),
            Unemployed = HeaderCaption(content: content, name: "UnemployedCount"),
            Money = HeaderCaption(content: content, name: "CarriedMoney"),
            Reason = _layout.TextAt(content: content, name: "RecruitReason", at: CampPeopleFrames.Reason(width: width),
                    heading: false),
        };
        _header.Reason.MaxLinesVisible = 2;
        _jobs.Draw(content: content, frame: CampPeopleFrames.Jobs(width: width, height: (int)content.Size.Y),
                minus: _copy.Text(id: "camp.people.minus-symbol"), plus: _copy.Text(id: "camp.people.plus-symbol"));
        _persons.Draw(content: content);
        UpdatePeople();
    }

    /// <summary>
    /// Builds the People view from the current readback and writes it into the persistent controls. Without the
    /// living control or the camp scope (the opening line shows) nothing changes.
    /// </summary>
    internal void UpdatePeople()
    {
        if (_header is not { } header || Readback is not { } readback
                || Model.Read(readback: readback, epoch: Epoch) is not { AtMainBuilding: true }
                || _coordinator()?.LocalRunControl?.survivorId is not { } survivor)
        {
            return;
        }

        CampRosterView view = _roster.Build(copy: _copy, readback: readback, epoch: Epoch, survivor: survivor,
                result: _model.Requests.Result(tab: CampWindowTab.People, now: Now), inFlight: _model.InFlight,
                now: Now, changed: _model.Requests.Accepted(kind: Roster.RoleKind));
        _peopleView = view;
        ApplyHeader(controls: header, view: view);
        _jobs.Apply(board: view.Board);
        _persons.Apply(board: view.Board, hint: view.PickHint);
    }

    /// <summary>Clears the roster selection and memory when the window is released or closed.</summary>
    internal void Reset()
    {
        _roster.Reset();
    }

    /// <summary>Forgets the controls of the last content build when the content is rebuilt or removed.</summary>
    internal void ForgetControls()
    {
        _header = null;
        _jobs.Forget();
        _persons.Forget();
    }

    private readonly FoundationCampWindow _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly FoundationCampLayout _layout;
    private readonly FoundationCampCopy _copy;
    private readonly Model _model;
    private readonly FoundationCampRoster _roster = new();
    private readonly CampJobList _jobs;
    private readonly CampPersonList _persons;
    private HeaderControls? _header;
    private CampRosterView? _peopleView;

    private FoundationRunReadback? Readback => _owner.Readback;
    private long Epoch => _owner.Epoch;
    private long Now => _owner.Now;

    private Label HeaderCaption(Control content, string name)
    {
        _gateway.RequireThread();
        Label caption = _layout.Caption(parent: content, text: "", height: CampPeopleFrames.Slot);
        caption.Name = name;
        caption.AddThemeFontSizeOverride(name: "font_size", fontSize: 20);
        return caption;
    }

    /// <summary>
    /// Writes the header row and its reason line. The reason line keeps its frame, so it never moves the lists. A
    /// recruit button that is off says the reason in its tooltip.
    /// </summary>
    private void ApplyHeader(HeaderControls controls, CampRosterView view)
    {
        _gateway.RequireThread();
        CampRosterHeader header = view.Header;
        string recruit = header.RecruitEnabled ? header.Recruit : header.Reason;
        controls.Recruit.Text = header.Recruit;
        controls.Recruit.TooltipText = recruit;
        controls.Recruit.AccessibilityDescription = recruit;
        CampJobList.Allow(button: controls.Recruit, on: header.RecruitEnabled);
        controls.Population.Text = header.Population;
        controls.Unemployed.Text = view.Board.Rows.FirstOrDefault(predicate: row => Reader.Same(left: row.Id,
                right: Roster.Unemployed))?.Title ?? "";
        controls.Money.Text = header.Money;
        Control[] row = [controls.Recruit, controls.Population, controls.Unemployed, controls.Money];
        foreach (Control control in row)
        {
            control.Size = new Vector2(x: 0, y: CampPeopleFrames.Slot);
        }

        _layout.Flow(left: CampPeopleFrames.Left, top: 0, height: CampPeopleFrames.Slot, controls: row,
                gap: CampPeopleFrames.HeaderGap);
        controls.Reason.Text = header.Reason;
    }

    private void SelectRow(string id)
    {
        Chosen();
        _roster.SelectRow(id: id);
        UpdatePeople();
    }

    private void SelectSurvivor(string id)
    {
        Chosen();
        _roster.Select(id: id);
        UpdatePeople();
    }

    /// <summary>Plays the sound of a choice and takes the last answer away, as every new action does.</summary>
    private void Chosen()
    {
        _owner.Sounds.Add(key: "ui-confirm");
        _model.Requests.Dismiss(tab: CampWindowTab.People);
    }

    /// <summary>Submits the visible recruit price directly from its priced button (D-12: no confirmation).</summary>
    private void BuyRecruit()
    {
        _model.Requests.Dismiss(tab: CampWindowTab.People);
        if (_peopleView is { } view)
        {
            _owner.Submit(tab: CampWindowTab.People, terms: Roster.Recruit(view: view));
        }
    }

    /// <summary>
    /// Submits one change of a job row with its visible price (D-12). The view names the person who gets or leaves
    /// the job; a button that is off sends nothing.
    /// </summary>
    private void ChangeJob(string row, bool plus)
    {
        _model.Requests.Dismiss(tab: CampWindowTab.People);
        if (_peopleView is { } view)
        {
            _owner.Submit(tab: CampWindowTab.People, terms: Roster.Job(view: view, row: row, plus: plus));
        }
    }

    /// <summary>Holds the controls of the header row and its reason line for one content build.</summary>
    private sealed class HeaderControls
    {
        internal required Button Recruit { get; init; }
        internal required Label Population { get; init; }
        internal required Label Unemployed { get; init; }
        internal required Label Money { get; init; }
        internal required Label Reason { get; init; }
    }
}

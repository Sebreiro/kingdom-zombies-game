using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the People tab (D-06 to D-09) in the content frame: the fixed recruit header with the counts and carried
/// money (the sole D-09 header, B-15), its reason line, the grouped roster and the selected survivor's detail. The
/// engine-free <see cref="FoundationCampRoster"/> decides every text and enabled flag; rows and job buttons are
/// persistent controls updated in place, so scroll position, selection and focus survive live updates (UIC-17).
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
    }

    /// <summary>Gets the People view of the last update, whose feedback ID the window observation records.</summary>
    internal CampRosterView? PeopleView => _peopleView;

    /// <summary>Gets the selected survivor ID, which the window observation records.</summary>
    internal string? Selected => _roster.Selected;

    /// <summary>
    /// Builds the People controls at the UI-SPEC content-local frames in focus order: the header row, the reason
    /// line, the roster with its six group headings, then the detail with its five job rows. Then it fills them.
    /// </summary>
    internal void DrawPeople(Control content)
    {
        _gateway.RequireThread();
        Button recruit = _layout.ButtonAt(parent: content, name: "RecruitButton", text: "", at: new Rect(
                x: PeopleLeft, y: 0, width: 0, height: RowHeight), action: BuyRecruit);
        var rows = new VBoxContainer { Name = "RosterRows", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rows.AddThemeConstantOverride(name: "separation", constant: 4);
        var roster = new ScrollContainer { Name = "Roster", FollowFocus = true };
        _layout.Put(control: roster, frame: new Rect(x: PeopleLeft, y: RosterTop, width: ColumnWidth,
                height: ContentBottom - RosterTop));
        _people = new PeopleControls
        {
            Recruit = recruit,
            Fireside = HeaderCaption(content: content, name: "FiresideCount"),
            Population = HeaderCaption(content: content, name: "PopulationCount"),
            Money = HeaderCaption(content: content, name: "CarriedMoney"),
            Reason = _layout.TextAt(content: content, name: "RecruitReason", at: new Rect(x: PeopleLeft, y: ReasonTop,
                    width: ColumnWidth, height: RowHeight), heading: false),
            RosterScroll = roster,
            Rows = rows,
            Headings = DrawGroups(content: content, roster: roster, rows: rows),
            Group = new ButtonGroup(),
            Detail = DrawDetail(content: content),
        };
        UpdatePeople();
    }

    /// <summary>
    /// Builds the People view from the current readback and writes it into the persistent controls. Without the
    /// living control or the camp scope (the opening line shows) nothing changes.
    /// </summary>
    internal void UpdatePeople()
    {
        if (_people is not { } people || Readback is not { } readback
                || Model.Read(readback: readback, epoch: Epoch) is not { AtMainBuilding: true }
                || _coordinator()?.LocalRunControl?.survivorId is not { } survivor)
        {
            return;
        }

        CampRosterView view = _roster.Build(copy: _copy, readback: readback, epoch: Epoch, survivor: survivor,
                result: _model.Requests.Result(tab: CampWindowTab.People, now: Now), inFlight: _model.InFlight,
                now: Now);
        _peopleView = view;
        ApplyHeader(people: people, header: view.Header);
        ApplyRoster(people: people, view: view);
        ApplyDetail(detail: people.Detail, view: view);
    }

    /// <summary>Clears the roster selection and memory when the window is released or closed.</summary>
    internal void Reset()
    {
        _roster.Reset();
    }

    /// <summary>Forgets the controls of the last content build when the content is rebuilt or removed.</summary>
    internal void ForgetControls()
    {
        _people = null;
    }

    private const int PeopleLeft = 16;
    /// <summary>The gap between the counts of the header row, wide enough to read them as separate values.</summary>
    private const int HeaderGap = 24;
    private const int RosterTop = 112;
    private const int ReasonTop = 56;
    private const int ContentBottom = 464;
    private const int DetailLeft = 512;
    private const int DetailWidth = 704;
    private const int JobTop = 144;
    private const int JobGap = 4;
    private const int ColumnWidth = 480;
    private const int RowHeight = 48;
    private readonly FoundationCampWindow _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly FoundationCampLayout _layout;
    private readonly FoundationCampCopy _copy;
    private readonly Model _model;
    private readonly FoundationCampRoster _roster = new();
    private PeopleControls? _people;
    private CampRosterView? _peopleView;

    private FoundationRunReadback? Readback => _owner.Readback;
    private long Epoch => _owner.Epoch;
    private long Now => _owner.Now;
    private FoundationInventoryArt? Art => _owner.Art;

    private Label HeaderCaption(Control content, string name)
    {
        _gateway.RequireThread();
        Label caption = _layout.Caption(parent: content, text: "", height: RowHeight);
        caption.Name = name;
        caption.AddThemeFontSizeOverride(name: "font_size", fontSize: 20);
        return caption;
    }

    /// <summary>Adds the roster and its six 40 px group headings in 16 px bold (UA-13), in the fixed order.</summary>
    private ImmutableDictionary<string, Label> DrawGroups(Control content, ScrollContainer roster, VBoxContainer rows)
    {
        _gateway.RequireThread();
        content.AddChild(node: roster);
        roster.AddChild(node: rows);
        Font? bold = Art?.Theme.GetFont(name: "font", themeType: "Heading");
        ImmutableDictionary<string, Label>.Builder headings = ImmutableDictionary.CreateBuilder<string, Label>(
                keyComparer: StringComparer.Ordinal);
        foreach (string key in Roster.Roles.Select(selector: role => role.Id).Append(element: Roster.ControlledGroup))
        {
            var heading = new Label
            {
                Name = "Group_" + key,
                CustomMinimumSize = new Vector2(x: 0, y: 40),
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            heading.AddThemeFontSizeOverride(name: "font_size", fontSize: 16);
            if (bold is not null)
            {
                heading.AddThemeFontOverride(name: "font", font: bold);
            }

            rows.AddChild(node: heading);
            headings.Add(key: key, value: heading);
        }

        return headings.ToImmutable();
    }

    /// <summary>
    /// Builds the scrolling detail: heading, status, activity, reason, five job rows and the empty state.
    /// </summary>
    private DetailControls DrawDetail(Control content)
    {
        _gateway.RequireThread();
        var scroll = new ScrollContainer { Name = "Detail" };
        _layout.Put(control: scroll, frame: new Rect(x: DetailLeft, y: ReasonTop, width: DetailWidth,
                height: ContentBottom - ReasonTop));
        content.AddChild(node: scroll);
        var body = new Control
        {
            Name = "DetailBody",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Pass
        };
        scroll.AddChild(node: body);
        var jobs = new List<JobControls>(capacity: Roster.Roles.Length);
        var detail = new DetailControls
        {
            Body = body,
            Name = _layout.TextAt(content: body, name: "DetailName", at: new Rect(x: 0, y: 0, width: DetailWidth,
                    height: 36), heading: true),
            Status = _layout.TextAt(content: body, name: "DetailStatus", at: new Rect(x: 0, y: 40, width: DetailWidth,
                    height: 24), heading: false),
            Activity = _layout.TextAt(content: body, name: "DetailActivity", at: new Rect(x: 0, y: 64,
                    width: DetailWidth, height: 24), heading: false),
            Reason = _layout.TextAt(content: body, name: "JobReason", at: new Rect(x: 0, y: 92, width: DetailWidth,
                    height: RowHeight), heading: false),
            Jobs = jobs,
            EmptyHeading = _layout.TextAt(content: body, name: "DetailEmptyHeading", at: new Rect(x: 0, y: 0,
                    width: DetailWidth, height: 36), heading: true),
            EmptyBody = _layout.TextAt(content: body, name: "DetailEmptyBody", at: new Rect(x: 0, y: 40,
                    width: DetailWidth, height: RowHeight), heading: false),
        };
        foreach (Label quiet in new[] { detail.Status, detail.Activity, detail.EmptyBody })
        {
            quiet.ThemeTypeVariation = "QuietLabel";
        }

        foreach (CampRosterRole role in Roster.Roles)
        {
            jobs.Add(item: JobRowControls(body: body, role: role.Id));
        }

        return detail;
    }

    private JobControls JobRowControls(Control body, string role)
    {
        _gateway.RequireThread();
        Button button = _layout.ButtonAt(parent: body, name: "Job_" + role, text: "", at: new Rect(x: 0, y: JobTop,
                width: 320, height: RowHeight), action: () => ChangeJob(role: role));
        button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Label requirement = _layout.TextAt(content: body, name: "JobRequirement_" + role, at: new Rect(x: 336,
                y: JobTop, width: 368, height: RowHeight), heading: false);
        return new JobControls(button: button, requirement: requirement);
    }

    /// <summary>
    /// Writes the fixed header row and its reason line (UIC-14: a fireside above its limit in the warning emphasis).
    /// A reason longer than two lines grows to its wrapped height and pushes the roster top down, so the roster
    /// shrinks and scrolls instead of overlapping.
    /// </summary>
    private void ApplyHeader(PeopleControls people, CampRosterHeader header)
    {
        _gateway.RequireThread();
        people.Recruit.Text = header.Recruit;
        people.Recruit.TooltipText = header.Recruit;
        people.Recruit.Disabled = !header.RecruitEnabled;
        people.Recruit.Size = new Vector2(x: 0, y: RowHeight);
        people.Fireside.Text = header.Fireside;
        people.Fireside.Modulate = header.FiresideOver ? StylePalette.WarningTint : Colors.White;
        people.Population.Text = header.Population;
        people.Money.Text = header.Money;
        foreach (Label caption in new[] { people.Fireside, people.Population, people.Money })
        {
            caption.Size = new Vector2(x: 0, y: RowHeight);
        }

        _layout.Flow(left: PeopleLeft, top: 0, height: RowHeight,
                controls: [people.Recruit, people.Fireside, people.Population, people.Money], gap: HeaderGap);
        people.Reason.Text = header.Reason;
        float height = Math.Max(val1: RowHeight, val2: people.Reason.GetCombinedMinimumSize().Y);
        people.Reason.Size = new Vector2(x: ColumnWidth, y: height);
        float top = Math.Min(val1: ReasonTop + height + 8, val2: ContentBottom - RowHeight);
        people.RosterScroll.Position = new Vector2(x: PeopleLeft, y: top);
        people.RosterScroll.Size = new Vector2(x: ColumnWidth, y: ContentBottom - top);
    }

    /// <summary>
    /// Writes the six group headings and the survivor rows, kept by survivor ID: missing rows are created, gone rows
    /// retired, every row moved to the view order and its pressed state set without signals (UIC-17).
    /// </summary>
    private void ApplyRoster(PeopleControls people, CampRosterView view)
    {
        _gateway.RequireThread();
        var order = new List<Control>();
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (CampRosterGroup group in view.Groups)
        {
            Label heading = people.Headings[group.Key];
            heading.Text = group.Heading;
            order.Add(item: heading);
            foreach (CampRosterRow row in group.Rows)
            {
                if (!people.Survivors.TryGetValue(key: row.Id, value: out CampSurvivorRow? control))
                {
                    control = SurvivorRowControls(people: people, id: row.Id);
                    people.Survivors.Add(key: row.Id, value: control);
                }

                control.Button.SetPressedNoSignal(pressed: row.Selected);
                control.Button.TooltipText = row.Label;
                control.Name.Text = row.Label;
                control.Activity.Text = row.Activity;
                control.Highlight.Visible = row.Highlighted;
                order.Add(item: control.Button);
                _ = seen.Add(item: row.Id);
            }
        }

        foreach (string gone in people.Survivors.Keys.Where(predicate: id => !seen.Contains(item: id)).ToList())
        {
            _layout.Retire(node: people.Survivors[gone].Button);
            _ = people.Survivors.Remove(key: gone);
        }

        for (int index = 0; index < order.Count; index++)
        {
            people.Rows.MoveChild(childNode: order[index], toIndex: index);
        }
    }

    /// <summary>
    /// Builds one 64 px toggle row with the SelectedButton variation: the name at 20 px, ellipsized with the full
    /// label as tooltip (UIC-21), the activity at 16 px below it, and the hidden 4 px accent highlight border.
    /// </summary>
    private CampSurvivorRow SurvivorRowControls(PeopleControls people, string id)
    {
        _gateway.RequireThread();
        var button = new Button
        {
            Name = "Survivor_" + id,
            ToggleMode = true,
            ButtonGroup = people.Group,
            ThemeTypeVariation = "SelectedButton",
            CustomMinimumSize = new Vector2(x: 0, y: 64),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ClipContents = true,
        };
        people.Rows.AddChild(node: button);
        button.Pressed += () => SelectSurvivor(id: id);
        _layout.Hovered(button: button);
        Label name = RowLabel(button: button, top: 4, height: 30, size: 20);
        Label activity = RowLabel(button: button, top: 34, height: 26, size: 16);
        activity.ThemeTypeVariation = "QuietLabel";
        var border = new StyleBoxFlat { DrawCenter = false, BorderColor = StylePalette.Accent };
        border.SetBorderWidthAll(width: 4);
        var highlight = new Panel { Name = "Highlight", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        highlight.AddThemeStyleboxOverride(name: "panel", stylebox: border);
        button.AddChild(node: highlight);
        highlight.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        return new CampSurvivorRow(button: button, name: name, activity: activity, highlight: highlight);
    }

    private Label RowLabel(Button button, int top, int height, int size)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            ClipText = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: size);
        button.AddChild(node: label);
        label.AnchorRight = 1;
        label.OffsetLeft = 12;
        label.OffsetRight = -12;
        label.OffsetTop = top;
        label.OffsetBottom = top + height;
        return label;
    }

    /// <summary>
    /// Writes the selected survivor's detail or the empty state. Each job row takes its wrapped height (at least
    /// 48 px), the next follows 4 px below, and the body takes the total height so the detail scrolls (UIC-18).
    /// </summary>
    private void ApplyDetail(DetailControls detail, CampRosterView view)
    {
        _gateway.RequireThread();
        bool shown = view.Detail is not null;
        foreach (Control control in new Control[] { detail.Name, detail.Status, detail.Activity, detail.Reason })
        {
            control.Visible = shown;
        }

        detail.EmptyHeading.Visible = !shown;
        detail.EmptyBody.Visible = !shown;
        detail.EmptyHeading.Text = view.Empty?.Heading ?? "";
        detail.EmptyBody.Text = view.Empty?.Body ?? "";
        if (view.Detail is not { } selected)
        {
            ShowJobs(detail: detail, visible: false);
            detail.Body.CustomMinimumSize = new Vector2(x: 0, y: 88);
            return;
        }

        detail.Name.Text = selected.Name;
        detail.Status.Text = selected.Status;
        detail.Activity.Text = selected.Activity;
        detail.Reason.Text = selected.Reason ?? "";
        float reason = Math.Max(val1: RowHeight, val2: detail.Reason.GetCombinedMinimumSize().Y);
        detail.Reason.Size = new Vector2(x: DetailWidth, y: reason);
        ShowJobs(detail: detail, visible: true);
        float y = Math.Max(val1: JobTop, val2: 92 + reason + JobGap);
        for (int index = 0; index < selected.Jobs.Length; index++)
        {
            y = PlaceJob(job: detail.Jobs[index], line: selected.Jobs[index], top: y) + JobGap;
        }

        detail.Body.CustomMinimumSize = new Vector2(x: 0, y: y - JobGap);
    }

    private void ShowJobs(DetailControls detail, bool visible)
    {
        _gateway.RequireThread();
        foreach (JobControls job in detail.Jobs)
        {
            job.Button.Visible = visible;
            job.Requirement.Visible = visible;
        }
    }

    /// <summary>Places one job row at its wrapped height and returns its bottom edge.</summary>
    private float PlaceJob(JobControls job, CampRosterJobLine line, float top)
    {
        _gateway.RequireThread();
        job.Button.Text = line.Text;
        job.Button.TooltipText = line.Text;
        job.Button.Disabled = !line.Enabled;
        job.Requirement.Text = line.Note is null ? line.Requirement : line.Requirement + "\n" + line.Note;
        job.Requirement.ThemeTypeVariation = line.Note is null ? "QuietLabel" : "";
        job.Button.Size = new Vector2(x: 320, y: RowHeight);
        job.Requirement.Size = new Vector2(x: 368, y: RowHeight);
        float height = Math.Max(val1: RowHeight, val2: Math.Max(val1: job.Button.GetCombinedMinimumSize().Y,
                val2: job.Requirement.GetCombinedMinimumSize().Y));
        job.Button.Position = new Vector2(x: 0, y: top);
        job.Button.Size = new Vector2(x: 320, y: height);
        job.Requirement.Position = new Vector2(x: 336, y: top);
        job.Requirement.Size = new Vector2(x: 368, y: height);
        return top + height;
    }

    private void SelectSurvivor(string id)
    {
        _owner.Sounds.Add(key: "ui-confirm");
        _model.Requests.Dismiss(tab: CampWindowTab.People);
        _roster.Select(id: id);
        UpdatePeople();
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

    /// <summary>Submits the visible job price for the selected survivor directly from its button (D-12).</summary>
    private void ChangeJob(string role)
    {
        _model.Requests.Dismiss(tab: CampWindowTab.People);
        if (_peopleView is { } view)
        {
            _owner.Submit(tab: CampWindowTab.People, terms: Roster.Job(view: view, role: role));
        }
    }

    /// <summary>Holds one job row's button and requirement text.</summary>
    private sealed class JobControls
    {
        internal JobControls(Button button, Label requirement)
        {
            Button = button;
            Requirement = requirement;
        }

        internal Button Button { get; }
        internal Label Requirement { get; }
    }

    /// <summary>Holds the detail column's persistent controls.</summary>
    private sealed class DetailControls
    {
        internal required Control Body { get; init; }
        internal required Label Name { get; init; }
        internal required Label Status { get; init; }
        internal required Label Activity { get; init; }
        internal required Label Reason { get; init; }
        internal required List<JobControls> Jobs { get; init; }
        internal required Label EmptyHeading { get; init; }
        internal required Label EmptyBody { get; init; }
    }

    /// <summary>Holds the People tab's persistent controls for one content build.</summary>
    private sealed class PeopleControls
    {
        internal Dictionary<string, CampSurvivorRow> Survivors { get; } = new(comparer: StringComparer.Ordinal);
        internal required Button Recruit { get; init; }
        internal required Label Fireside { get; init; }
        internal required Label Population { get; init; }
        internal required Label Money { get; init; }
        internal required Label Reason { get; init; }
        internal required ScrollContainer RosterScroll { get; init; }
        internal required VBoxContainer Rows { get; init; }
        internal required ImmutableDictionary<string, Label> Headings { get; init; }
        internal required ButtonGroup Group { get; init; }
        internal required DetailControls Detail { get; init; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using Jobs = KingdomZombies.Foundation.Camp.Tabs.CampJobList;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Draws the people of the selected row of the job list: a heading and a hint that stay, and below them the scrolling
/// people, or one text when nobody is there. A person's row is made once for the survivor ID and kept while the person
/// is in the list, so the scroll place and the focus survive live updates (UIC-17).
/// </summary>
internal sealed class CampPersonList
{
    /// <summary>Makes the list without its controls.</summary>
    /// <param name="gateway">The guard of the main thread.</param>
    /// <param name="layout">The shared layout helper of the camp window.</param>
    /// <param name="select">Selects the survivor of this ID.</param>
    /// <param name="leave">Gives the focus to the job row of this ID, when a person with the focus leaves.</param>
    internal CampPersonList(MainThreadGateway gateway, FoundationCampLayout layout, Action<string> select,
            Action<string> leave)
    {
        _gateway = gateway;
        _layout = layout;
        _select = select;
        _leave = leave;
    }

    /// <summary>Builds the heading, the hint, the text of an empty list and the list without people.</summary>
    internal void Draw(Control content)
    {
        _gateway.RequireThread();
        Forget();
        int width = (int)content.Size.X;
        Label heading = Fixed(content: content, name: "JobPeopleHeading", frame: CampPeopleFrames.Heading(width: width),
                size: 20);
        Label hint = Fixed(content: content, name: "JobPeopleHint", frame: CampPeopleFrames.Hint(width: width),
                size: 16);
        hint.ThemeTypeVariation = "QuietLabel";
        Label empty = _layout.TextAt(content: content, name: "JobPeopleEmpty", at: CampPeopleFrames.Empty(width: width),
                heading: false);
        var scroll = new ScrollContainer
        {
            Name = "JobPeople",
            FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        _layout.Put(control: scroll, frame: CampPeopleFrames.People(width: width, height: (int)content.Size.Y));
        content.AddChild(node: scroll);
        var box = new VBoxContainer { Name = "PeopleRows", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        box.AddThemeConstantOverride(name: "separation", constant: CampPeopleFrames.RowGap);
        scroll.AddChild(node: box);
        _list = new ListControls { Heading = heading, Hint = hint, Empty = empty, Scroll = scroll, Box = box };
    }

    /// <summary>
    /// Writes the people of the selected row. Another row starts at its top. After a new build the selected person is
    /// scrolled into view once.
    /// </summary>
    internal void Apply(CampJobBoard board, string? hint)
    {
        _gateway.RequireThread();
        if (_list is not { } list)
        {
            return;
        }

        list.Heading.Text = board.Heading;
        list.Hint.Text = hint ?? "";
        list.Hint.Visible = hint is not null;
        list.Empty.Text = board.Empty ?? "";
        list.Empty.Visible = board.Empty is not null;
        Drop(list: list, board: board);
        for (int index = 0; index < board.People.Length; index++)
        {
            CampRosterRow person = board.People[index];
            if (!list.Rows.TryGetValue(key: person.Id, value: out CampSurvivorRow? row))
            {
                row = Row(list: list, id: person.Id);
                list.Rows.Add(key: person.Id, value: row);
            }

            Write(row: row, person: person);
            if (row.Button.GetIndex() != index)
            {
                list.Box.MoveChild(childNode: row.Button, toIndex: index);
            }

            if (person.Selected && !list.Shown)
            {
                list.Shown = Jobs.Reveal(scroll: list.Scroll, index: index, rows: board.People.Length);
            }
        }

        list.Scroll.Visible = !board.People.IsEmpty;
        if (!Reader.Same(left: list.Job, right: board.Selected))
        {
            list.Shown = list.Job is not null;
            list.Job = board.Selected;
            list.Scroll.ScrollVertical = 0;
        }
    }

    /// <summary>Forgets the controls of the last content build.</summary>
    internal void Forget()
    {
        _list = null;
    }

    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampLayout _layout;
    private readonly Action<string> _select;
    private readonly Action<string> _leave;
    private ListControls? _list;

    /// <summary>Makes a line of one fixed place above the list. A text that is too long ends with dots.</summary>
    private Label Fixed(Control content, string name, Rect frame, int size)
    {
        _gateway.RequireThread();
        Label label = _layout.Caption(parent: content, text: "", height: frame.Height);
        label.Name = name;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        label.ClipText = true;
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: size);
        _layout.Put(control: label, frame: frame);
        return label;
    }

    /// <summary>Retires every person who left the list. The focus of such a row goes to the job row first.</summary>
    private void Drop(ListControls list, CampJobBoard board)
    {
        _gateway.RequireThread();
        foreach (string gone in list.Rows.Keys.Except(second: board.People.Select(selector: person => person.Id),
                comparer: StringComparer.Ordinal).ToList())
        {
            Button button = list.Rows[gone].Button;
            if (button.HasFocus())
            {
                _leave(obj: board.Selected);
            }

            _layout.Retire(node: button);
            _ = list.Rows.Remove(key: gone);
        }
    }

    /// <summary>
    /// Makes the row of one person: the name, the activity below it and the hidden 4 px border of a new recruit. It
    /// acts on the press, for the reason that <see cref="CampJobList"/> gives.
    /// </summary>
    private CampSurvivorRow Row(ListControls list, string id)
    {
        _gateway.RequireThread();
        var button = new Button
        {
            Name = "Survivor_" + id,
            ToggleMode = true,
            ButtonGroup = list.Group,
            ActionMode = BaseButton.ActionModeEnum.Press,
            ThemeTypeVariation = "SelectedButton",
            CustomMinimumSize = new Vector2(x: 0, y: CampPeopleFrames.Row),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ClipContents = true,
        };
        list.Box.AddChild(node: button);
        button.Pressed += () => _select(obj: id);
        _layout.Hovered(button: button);
        Label name = Jobs.RowLabel(button: button, name: "Name", top: CampPeopleFrames.TitleTop,
                height: CampPeopleFrames.TitleHeight, size: 20);
        Label activity = Jobs.RowLabel(button: button, name: "Activity", top: CampPeopleFrames.NoteTop,
                height: CampPeopleFrames.NoteHeight, size: 16);
        activity.ThemeTypeVariation = "QuietLabel";
        var border = new StyleBoxFlat { DrawCenter = false, BorderColor = StylePalette.Accent };
        border.SetBorderWidthAll(width: 4);
        var highlight = new Panel { Name = "Highlight", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        highlight.AddThemeStyleboxOverride(name: "panel", stylebox: border);
        button.AddChild(node: highlight);
        highlight.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        return new CampSurvivorRow(button: button, name: name, activity: activity, highlight: highlight);
    }

    private void Write(CampSurvivorRow row, CampRosterRow person)
    {
        _gateway.RequireThread();
        row.Button.SetPressedNoSignal(pressed: person.Selected);
        row.Button.TooltipText = person.Label;
        row.Button.AccessibilityName = person.Label;
        row.Button.AccessibilityDescription = person.Activity;
        row.Name.Text = person.Label;
        row.Activity.Text = person.Activity;
        row.Highlight.Visible = person.Highlighted;
    }

    /// <summary>Holds the controls of one content build.</summary>
    private sealed class ListControls
    {
        internal required Label Heading { get; init; }
        internal required Label Hint { get; init; }
        internal required Label Empty { get; init; }
        internal required ScrollContainer Scroll { get; init; }
        internal required VBoxContainer Box { get; init; }
        internal ButtonGroup Group { get; } = new();
        internal Dictionary<string, CampSurvivorRow> Rows { get; } = new(comparer: StringComparer.Ordinal);

        /// <summary>Gets or sets the ID of the job row whose people the list shows, or null before the first.</summary>
        internal string? Job { get; set; }

        /// <summary>Gets or sets whether the selected person was scrolled into view after the build.</summary>
        internal bool Shown { get; set; }
    }
}

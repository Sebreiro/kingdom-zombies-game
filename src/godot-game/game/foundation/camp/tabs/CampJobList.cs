using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Draws the scrolling job list of the People tab: one line for each row of <see cref="CampJobBoard"/> with the row
/// itself, a minus and a plus. A line is made once for its row ID and then updated in place, so the scroll place, the
/// focus and a held key or click survive live updates, and a second press lands on the same button. It knows no job
/// and counts none.
/// </summary>
internal sealed class CampJobList
{
    /// <summary>Makes the list without its controls.</summary>
    /// <param name="gateway">The guard of the main thread.</param>
    /// <param name="layout">The shared layout helper of the camp window.</param>
    /// <param name="select">Selects the row of this ID.</param>
    /// <param name="change">Sends the change of this row: plus when the flag is true, else minus.</param>
    internal CampJobList(MainThreadGateway gateway, FoundationCampLayout layout, Action<string> select,
            Action<string, bool> change)
    {
        _gateway = gateway;
        _layout = layout;
        _select = select;
        _change = change;
    }

    /// <summary>Builds the empty list at its frame. The next <see cref="Apply"/> makes the lines.</summary>
    internal void Draw(Control content, Rect frame, string minus, string plus)
    {
        _gateway.RequireThread();
        Forget();
        var scroll = new ScrollContainer
        {
            Name = "Jobs",
            FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        _layout.Put(control: scroll, frame: frame);
        content.AddChild(node: scroll);
        var box = new VBoxContainer { Name = "JobRows", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        box.AddThemeConstantOverride(name: "separation", constant: CampPeopleFrames.RowGap);
        scroll.AddChild(node: box);
        _list = new ListControls(scroll: scroll, box: box, width: frame.Width, signs: (minus, plus));
    }

    /// <summary>
    /// Writes the rows into their lines, in the order of the rows. After a new build the selected row is scrolled
    /// into view once.
    /// </summary>
    internal void Apply(CampJobBoard board)
    {
        _gateway.RequireThread();
        if (_list is not { } list)
        {
            return;
        }

        Drop(list: list, board: board);
        for (int index = 0; index < board.Rows.Length; index++)
        {
            CampJobRow row = board.Rows[index];
            if (!list.Lines.TryGetValue(key: row.Id, value: out JobLine? line))
            {
                line = Line(list: list, id: row.Id);
                list.Lines.Add(key: row.Id, value: line);
            }

            Write(line: line, row: row);
            if (line.Root.GetIndex() != index)
            {
                list.Box.MoveChild(childNode: line.Root, toIndex: index);
            }

            if (row.Selected && !list.Shown)
            {
                list.Shown = Reveal(scroll: list.Scroll, index: index, rows: board.Rows.Length);
            }
        }
    }

    /// <summary>Gives the focus to the row of this ID, when the list has it.</summary>
    internal void Focus(string id)
    {
        _gateway.RequireThread();
        if (_list?.Lines.GetValueOrDefault(key: id) is { } line)
        {
            line.Toggle.GrabFocus();
        }
    }

    /// <summary>Forgets the controls of the last content build.</summary>
    internal void Forget()
    {
        _list = null;
    }

    /// <summary>
    /// Turns a button on or off. A button that is off is no focus stop, but the one that has the focus keeps it, so a
    /// press that turns its own button off never loses the focus.
    /// </summary>
    internal static void Allow(Button button, bool on)
    {
        button.Disabled = !on;
        button.FocusMode = on || button.HasFocus() ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
    }

    /// <summary>
    /// Scrolls a list so that the row shows whole. It gives false while the engine has not laid the rows out yet: the
    /// list cannot scroll then, so the caller asks again at its next update.
    /// </summary>
    internal static bool Reveal(ScrollContainer scroll, int index, int rows)
    {
        if (scroll.GetVScrollBar().MaxValue < CampPeopleFrames.Length(rows: rows))
        {
            return false;
        }

        scroll.ScrollVertical = CampPeopleFrames.Reveal(index: index, scroll: scroll.ScrollVertical,
                viewport: (int)scroll.Size.Y);
        return true;
    }

    /// <summary>
    /// Makes one text line of a row. It never grows over its place: a text that is too long ends with dots.
    /// </summary>
    internal static Label RowLabel(Button button, string name, int top, int height, int size)
    {
        var label = new Label
        {
            Name = name,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            ClipText = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: size);
        button.AddChild(node: label);
        label.AnchorRight = 1;
        label.OffsetLeft = CampPeopleFrames.Inset;
        label.OffsetRight = -CampPeopleFrames.Inset;
        label.OffsetTop = top;
        label.OffsetBottom = top + height;
        return label;
    }

    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampLayout _layout;
    private readonly Action<string> _select;
    private readonly Action<string, bool> _change;
    private ListControls? _list;

    /// <summary>
    /// Retires every line whose row is gone. The focus of such a line goes to the selected row first.
    /// </summary>
    private void Drop(ListControls list, CampJobBoard board)
    {
        _gateway.RequireThread();
        foreach (string gone in list.Lines.Keys.Except(second: board.Rows.Select(selector: row => row.Id),
                comparer: StringComparer.Ordinal).ToList())
        {
            JobLine line = list.Lines[gone];
            if (line.Toggle.HasFocus() || line.Minus.HasFocus() || line.Plus.HasFocus())
            {
                Focus(id: board.Selected);
            }

            _layout.Retire(node: line.Root);
            _ = list.Lines.Remove(key: gone);
        }
    }

    /// <summary>
    /// Makes the line of one row: the row toggle with its two text lines, then minus and plus, which is also the order
    /// of the focus. All three act on the press, not on the release: a press gives the focus, the list follows the
    /// focus, and a row that showed only in part has moved away from the pointer before the release.
    /// </summary>
    private JobLine Line(ListControls list, string id)
    {
        _gateway.RequireThread();
        var root = new Control
        {
            Name = "JobLine_" + id,
            CustomMinimumSize = new Vector2(x: 0, y: CampPeopleFrames.Row),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        list.Box.AddChild(node: root);
        var toggle = new Button
        {
            Name = "JobRow_" + id,
            ToggleMode = true,
            ButtonGroup = list.Group,
            ActionMode = BaseButton.ActionModeEnum.Press,
            ThemeTypeVariation = "SelectedButton",
            ClipContents = true,
        };
        _layout.Put(control: toggle, frame: CampPeopleFrames.Toggle(list: list.Width));
        root.AddChild(node: toggle);
        toggle.Pressed += () => _select(obj: id);
        _layout.Hovered(button: toggle);
        Button minus = _layout.ButtonAt(parent: root, name: "JobMinus_" + id, text: list.Signs.minus,
                at: CampPeopleFrames.Minus(list: list.Width), action: () => _change(arg1: id, arg2: false));
        Button plus = _layout.ButtonAt(parent: root, name: "JobPlus_" + id, text: list.Signs.plus,
                at: CampPeopleFrames.Plus(list: list.Width), action: () => _change(arg1: id, arg2: true));
        minus.ActionMode = BaseButton.ActionModeEnum.Press;
        plus.ActionMode = BaseButton.ActionModeEnum.Press;
        return new JobLine
        {
            Root = root,
            Toggle = toggle,
            Title = RowLabel(button: toggle, name: "JobTitle_" + id, top: CampPeopleFrames.TitleTop,
                    height: CampPeopleFrames.TitleHeight, size: 20),
            Note = RowLabel(button: toggle, name: "JobNote_" + id, top: CampPeopleFrames.NoteTop,
                    height: CampPeopleFrames.NoteHeight, size: 16),
            Minus = minus,
            Plus = plus,
        };
    }

    /// <summary>
    /// Writes one row into its line. A reason in the place of the price is bright and the price is quiet, so a closed
    /// job is seen at once. A job without a place and without people (its building does not stand) has a quiet title:
    /// the row reads as closed, and the "0 / 0" does not look like an error.
    /// </summary>
    private void Write(JobLine line, CampJobRow row)
    {
        _gateway.RequireThread();
        line.Toggle.SetPressedNoSignal(pressed: row.Selected);
        line.Toggle.TooltipText = row.Terms ?? "";
        line.Toggle.AccessibilityName = row.Title;
        line.Toggle.AccessibilityDescription = row.Note;
        line.Title.Text = row.Title;
        line.Title.ThemeTypeVariation = row is { Count: 0, Limit: 0 } ? "QuietLabel" : "";
        line.Note.Text = row.Note;
        line.Note.ThemeTypeVariation = row.Buttons && !Reader.Same(left: row.Note, right: row.Terms) ? ""
                : "QuietLabel";
        if (!row.Buttons && (line.Minus.HasFocus() || line.Plus.HasFocus()))
        {
            line.Toggle.GrabFocus();
        }

        foreach ((Button button, bool on, string? hint) in new[]
        {
            (line.Minus, row.MinusEnabled, row.MinusHint), (line.Plus, row.PlusEnabled, row.PlusHint),
        })
        {
            button.Visible = row.Buttons;
            button.TooltipText = hint ?? "";
            button.AccessibilityName = hint ?? "";
            button.AccessibilityDescription = row.Title;
            Allow(button: button, on: on);
        }
    }

    /// <summary>Holds the controls of one row.</summary>
    private sealed class JobLine
    {
        internal required Control Root { get; init; }
        internal required Button Toggle { get; init; }
        internal required Label Title { get; init; }
        internal required Label Note { get; init; }
        internal required Button Minus { get; init; }
        internal required Button Plus { get; init; }
    }

    /// <summary>Holds the controls of one content build.</summary>
    private sealed class ListControls
    {
        internal ListControls(ScrollContainer scroll, VBoxContainer box, int width, (string minus, string plus) signs)
        {
            Scroll = scroll;
            Box = box;
            Width = width;
            Signs = signs;
        }

        internal ScrollContainer Scroll { get; }
        internal VBoxContainer Box { get; }
        internal int Width { get; }
        internal (string minus, string plus) Signs { get; }
        internal ButtonGroup Group { get; } = new();
        internal Dictionary<string, JobLine> Lines { get; } = new(comparer: StringComparer.Ordinal);

        /// <summary>Gets or sets whether the selected row was scrolled into view after the build.</summary>
        internal bool Shown { get; set; }
    }
}

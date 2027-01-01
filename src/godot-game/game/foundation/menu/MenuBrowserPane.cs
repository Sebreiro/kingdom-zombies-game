using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Multiplayer.Abstractions;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// The session list of the browser: the rows built from the discovery results, the detail line and the lock of the
/// controls while a join attempt runs.
/// </summary>
internal sealed class MenuBrowserPane
{
    internal MenuBrowserPane(Control root, MainThreadGateway gateway, FoundationServices services,
            FoundationInput input, FoundationCampCopy copy)
    {
        gateway.RequireThread();
        _root = root;
        _gateway = gateway;
        _services = services;
        _input = input;
        _copy = copy;
        foreach ((string path, string id) in _titles)
        {
            root.GetNode<Label>(path: "Browser/" + path).Text = copy.Text(id: id);
        }

        foreach ((string path, string id) in _buttons)
        {
            root.GetNode<Button>(path: "Browser/" + path).Text = copy.Text(id: id);
        }

        Arrange();
        LongText.Widen(button: root.GetNode<Button>(path: "Browser/Refresh"),
                neighbour: root.GetNode<Control>(path: "Browser/ListHeading"), least: 0, gateway: gateway);
        LongText.Widen(button: root.GetNode<Button>(path: "Browser/JoinAddress"),
                neighbour: root.GetNode<Control>(path: "Browser/Address"), least: 0, gateway: gateway);
    }

    internal void Lock(bool joining)
    {
        _gateway.RequireThread();
        _root.GetNode<LineEdit>(path: "Browser/Address").Editable = !joining;
        foreach (string path in new[] { "Browser/Refresh", "Browser/JoinAddress", "Browser/Footer/Back" })
        {
            _root.GetNode<Button>(path: path).Disabled = joining;
        }

        _root.GetNode<Button>(path: "Browser/Footer/JoinSession").Visible = !joining;
        _root.GetNode<Button>(path: "Browser/JoinAddress").Visible = !joining;

        foreach (Button row in _rows)
        {
            row.Disabled = joining;
        }
    }

    internal void Rows()
    {
        _gateway.RequireThread();
        string key = string.Join(separator: "|", values: _services.Browser.Rows.Select(selector: row =>
                string.Join(
                        separator: "\n", row.SessionId, row.SessionName, row.HostLabel, row.Address, row.Port,
                        row.Occupied, row.Limit, row.Availability, row.Protocol, row.Release, row.Content)));
        if (!StringComparer.Ordinal.Equals(x: key, y: _rowsKey))
        {
            Rebuild(key: key);
        }

        foreach (Button row in _rows)
        {
            bool selected = StringComparer.Ordinal.Equals(x: row.GetMeta(name: "session").AsString(),
                    y: _services.Browser.SelectedId);
            if (row.GetMeta(name: "selected", @default: !selected).AsBool() == selected)
            {
                continue;
            }

            row.SetMeta(name: "selected", value: selected);
            StartLook.Rows(row: row, selected: selected, gateway: _gateway);
        }

        SessionRefusal refusal = _services.Browser.Selected is { } chosen
                ? FoundationBrowser.Refusal(row: chosen, own: _services.Own) : SessionRefusal.None;
        _root.GetNode<Button>(path: "Browser/Footer/JoinSession").Disabled = _services.Browser.Selected is null
                || refusal.Reason is not SessionReason.None;
        if (_services.Browser.Selected is null || refusal.Reason is not SessionReason.None)
        {
            HideDetail();
        }

        Tell(text: _services.Explain(refusal: refusal, copy: _copy));
        Stack();
    }

    /// <summary>
    /// Shows the present sessions of a list that has just opened. The keys start in it, or in the address field while
    /// no session is known.
    /// </summary>
    internal void Open()
    {
        _gateway.RequireThread();
        HideDetail();
        Rows();
        Button? row = _rows.Find(match: button => StringComparer.Ordinal.Equals(x: button.GetMeta(
                name: "session").AsString(), y: _services.Browser.SelectedId)) ?? _rows.FirstOrDefault();
        (row ?? _root.GetNode<Control>(path: "Browser/Address")).GrabFocus();
    }

    /// <summary>
    /// Opens the list again after an attempt to join that failed, with its reason. The rows come first, because a
    /// session can have gone during the attempt. The keys start in the control at <paramref name="origin"/> when it can
    /// be used, and otherwise as in a list that opens. The detail line has the place of the reason, so it hides. What
    /// the player chose himself is not <paramref name="wrong"/>.
    /// </summary>
    internal void Return(string reason, bool wrong, string? origin)
    {
        _gateway.RequireThread();
        _root.GetNode<Control>(path: "Browser").Visible = true;
        Lock(joining: false);
        Rows();
        Control? used = origin is null ? null : _root.GetNode<Control>(path: origin);
        if (used is null or Button { Disabled: true })
        {
            Open();
        }
        else
        {
            used.GrabFocus();
        }

        HideDetail();
        StartLook.Tell(line: _root.GetNode<Label>(path: "Browser/Feedback"), text: reason, wrong: wrong,
                gateway: _gateway);
    }

    /// <summary>Describes the screen for the frame record.</summary>
    internal BrowserObservation Describe()
    {
        _gateway.RequireThread();
        Label[][] lines = [.. _rows.Select(selector: row => row.FindChildren(pattern: "*", type: "Label",
                recursive: true, owned: false).OfType<Label>().ToArray())];
        return new BrowserObservation
        {
            Focused = _root.GetViewport().GuiGetFocusOwner()?.Name.ToString() ?? "",
            Discovery = _root.GetNode<Label>(path: "Browser/Discovery").Text,
            Feedback = _root.GetNode<Label>(path: "Browser/Feedback").Text,
            CanJoin = !_root.GetNode<Button>(path: "Browser/Footer/JoinSession").Disabled,
            Rows = [.. lines.Select(selector: row => row.Select(selector: line => line.Text).ToArray())],
            Whole = lines.All(predicate: row => row.All(predicate: line => line.GetVisibleLineCount()
                    == line.GetLineCount())),
        };
    }

    internal void HideDetail()
    {
        _gateway.RequireThread();
        _root.GetNode<Label>(path: "Browser/Detail").Visible = false;
    }

    /// <summary>
    /// Empties the line below the list. A reason why the chosen session cannot be joined comes back with the next
    /// picture of the list.
    /// </summary>
    internal void Clear()
    {
        _gateway.RequireThread();
        _root.GetNode<Label>(path: "Browser/Feedback").Text = "";
        _told = "";
        HideDetail();
    }

    private const float Width = 1120;

    /// <summary>How far the title reaches beside the line about the own profile.</summary>
    private const float TitleWidth = 544;
    private const float SummaryHeight = 48;
    private const int SmallFont = 20;

    /// <summary>Where the line about the selected session begins.</summary>
    private const float AnswerTop = 480;
    private static readonly (string path, string id)[] _titles =
    [
        ("Title", "lan.title"), ("ListHeading", "lan.available"), ("AddressLabel", "lan.address.label"),
        ("Discovery", "lan.searching"),
    ];
    private static readonly (string path, string id)[] _buttons =
    [
        ("Refresh", "lan.refresh"), ("JoinAddress", "lan.join-address"), ("Footer/JoinSession", "lan.join"),
        ("Footer/Back", "menu.back"),
    ];
    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationServices _services;
    private readonly FoundationInput _input;
    private readonly FoundationCampCopy _copy;
    private readonly List<Button> _rows = [];
    private string _rowsKey = "";

    /// <summary>Why the chosen session cannot be joined, as the feedback line shows it.</summary>
    private string _told = "";

    /// <summary>
    /// Gives a title that is longer than ours the whole width, with the line about the own profile below it. The
    /// buttons at the bottom get a smaller font when they would leave the screen.
    /// </summary>
    private void Arrange()
    {
        _gateway.RequireThread();
        Label title = _root.GetNode<Label>(path: "Browser/Title");
        if (LongText.Wider(label: title, room: TitleWidth, gateway: _gateway))
        {
            title.OffsetRight = Width;
            Label summary = _root.GetNode<Label>(path: "Browser/Summary");
            (summary.OffsetLeft, summary.HorizontalAlignment) = (0, HorizontalAlignment.Left);
            (summary.OffsetTop, summary.OffsetBottom) = (title.OffsetBottom, title.OffsetBottom + SummaryHeight);
            foreach (string path in new[] { "ListHeading", "Refresh" })
            {
                Control below = _root.GetNode<Control>(path: "Browser/" + path);
                (below.OffsetTop, below.OffsetBottom) = (below.OffsetTop + SummaryHeight,
                        below.OffsetBottom + SummaryHeight);
            }

            _root.GetNode<Control>(path: "Browser/Scroll").OffsetTop += SummaryHeight;
        }

        Control footer = _root.GetNode<Control>(path: "Browser/Footer");
        if (footer.GetCombinedMinimumSize().X > Width)
        {
            foreach (Button button in footer.GetChildren().OfType<Button>())
            {
                button.AddThemeFontSizeOverride(name: "font_size", fontSize: SmallFont);
            }
        }
    }

    /// <summary>Puts the line about the selected session below the state of the search, which can need more lines.
    /// </summary>
    private void Stack()
    {
        _gateway.RequireThread();
        Label state = _root.GetNode<Label>(path: "Browser/Discovery");
        float top = MathF.Max(x: AnswerTop, y: state.OffsetTop + state.GetCombinedMinimumSize().Y);
        _root.GetNode<Control>(path: "Browser/Feedback").OffsetTop = top;
        _root.GetNode<Control>(path: "Browser/Detail").OffsetTop = top;
    }

    /// <summary>
    /// Writes in the feedback line why the chosen session cannot be joined. It leaves every other message there alone.
    /// </summary>
    private void Tell(string text)
    {
        _gateway.RequireThread();
        Label feedback = _root.GetNode<Label>(path: "Browser/Feedback");
        if (!StringComparer.Ordinal.Equals(x: text, y: _told))
        {
            if (text.Length > 0 || StringComparer.Ordinal.Equals(x: feedback.Text, y: _told))
            {
                StartLook.Tell(line: feedback, text: text, wrong: true, gateway: _gateway);
            }

            _told = text;
        }
    }

    /// <summary>Makes the rows again. The keys stay in the row of the same session.</summary>
    private void Rebuild(string key)
    {
        _gateway.RequireThread();
        Control? focused = _root.GetViewport().GuiGetFocusOwner();
        string previous = focused?.GetMeta(name: "session", @default: "").AsString() ?? "";
        foreach (Button row in _rows)
        {
            row.GetParent().RemoveChild(node: row);
            row.QueueFree();
        }

        _rows.Clear();
        _rowsKey = key;
        foreach (SessionAdvertisement advertisement in _services.Browser.Rows)
        {
            AddRow(advertisement: advertisement);
        }

        bool restored = false;
        foreach (Button row in _rows)
        {
            if (StringComparer.Ordinal.Equals(x: previous, y: row.GetMeta(name: "session").AsString()))
            {
                row.GrabFocus();
                restored = true;
            }
        }

        if (previous.Length > 0 && !restored)
        {
            _root.GetNode<Control>(path: "Browser/Refresh").GrabFocus();
        }
    }

    private void AddRow(SessionAdvertisement advertisement)
    {
        _gateway.RequireThread();
        var row = new Button
        {
            Name = "Session" + _rows.Count.ToString(provider: CultureInfo.InvariantCulture),
            CustomMinimumSize = new Vector2(x: 0, y: 64),
            Alignment = HorizontalAlignment.Left,
        };
        SessionRefusal refusal = FoundationBrowser.Refusal(row: advertisement, own: _services.Own);
        Fill(row: row, left: [Line(text: advertisement.SessionName, size: 24),
            Line(text: FoundationCopy.Host(row: advertisement, copy: _copy), size: 16)],
                right: [Line(text: FoundationCopy.Players(row: advertisement, copy: _copy), size: 16),
                    Line(text: FoundationCopy.State(refusal: refusal, copy: _copy), size: 16,
                            wrong: refusal.Reason is not SessionReason.None)]);
        row.SetMeta(name: "session", value: advertisement.SessionId);
        row.Pressed += () => SelectRow(session: advertisement.SessionId);
        row.FocusEntered += () => Detail(advertisement: advertisement);
        _root.GetNode<Control>(path: "Browser/Scroll/Rows").AddChild(node: row);
        _rows.Add(item: row);
    }

    private void SelectRow(string session)
    {
        _services.Browser.Select(sessionId: session);
        Rows();
    }

    /// <summary>
    /// Selects the session whose row has the keys and shows where it is. Another session takes the reason of a failed
    /// attempt away. For the same one the reason stays, for example when the list is made again.
    /// </summary>
    private void Detail(SessionAdvertisement advertisement)
    {
        _gateway.RequireThread();
        _input.Clear();
        Label feedback = _root.GetNode<Label>(path: "Browser/Feedback");
        if (!StringComparer.Ordinal.Equals(x: advertisement.SessionId, y: _services.Browser.SelectedId))
        {
            feedback.Text = "";
        }

        _services.Browser.Select(sessionId: advertisement.SessionId);
        Tell(text: "");
        _root.GetNode<Label>(path: "Browser/Detail").Visible = feedback.Text.Length == 0
                && FoundationBrowser.Refusal(row: advertisement, own: _services.Own).Reason is SessionReason.None;
        _root.GetNode<Label>(path: "Browser/Detail").Text = advertisement.SessionName + " · " + advertisement.Address
                + ":" + advertisement.Port.ToString(provider: CultureInfo.InvariantCulture);
        _root.GetNode<ScrollContainer>(path: "Browser/Scroll").EnsureControlVisible(control:
                _root.GetViewport().GuiGetFocusOwner());
    }

    /// <summary>
    /// Puts the lines of a row into two columns. A long name wraps, and the row grows with it. A name from the network
    /// has at most four lines; a name of the game needs two.
    /// </summary>
    private void Fill(Button row, Label[] left, Label[] right)
    {
        _gateway.RequireThread();
        var box = new MarginContainer { Name = "Box", MouseFilter = Control.MouseFilterEnum.Ignore };
        box.SetAnchorsPreset(preset: Control.LayoutPreset.FullRect);
        foreach ((string side, int width) in new[] { ("left", 16), ("right", 16), ("top", 4), ("bottom", 4) })
        {
            box.AddThemeConstantOverride(name: "margin_" + side, constant: width);
        }

        var columns = new HBoxContainer { Name = "Columns", MouseFilter = Control.MouseFilterEnum.Ignore };
        columns.AddThemeConstantOverride(name: "separation", constant: 32);
        columns.AddChild(node: Column(name: "Left", width: 0, lines: left));
        columns.AddChild(node: Column(name: "Right", width: 320, lines: right));
        box.AddChild(node: columns);
        box.MinimumSizeChanged += () => row.CustomMinimumSize = new Vector2(x: 0, y: Math.Max(val1: 64,
                val2: box.GetCombinedMinimumSize().Y));
        row.AddChild(node: box);
    }

    private VBoxContainer Column(string name, int width, Label[] lines)
    {
        _gateway.RequireThread();
        var column = new VBoxContainer
        {
            Name = name,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(x: width, y: 0),
            SizeFlagsHorizontal = width > 0 ? Control.SizeFlags.Fill : Control.SizeFlags.ExpandFill,
        };
        column.AddThemeConstantOverride(name: "separation", constant: 0);
        foreach (Label line in lines)
        {
            line.HorizontalAlignment = width > 0 ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            column.AddChild(node: line);
        }

        return column;
    }

    private Label Line(string text, int size, bool wrong = false)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Text = text,
            TextDirection = Control.TextDirection.Ltr,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MaxLinesVisible = 4,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: size);
        if (wrong)
        {
            label.AddThemeColorOverride(name: "font_color", color: StylePalette.WarningTint);
        }

        return label;
    }
}

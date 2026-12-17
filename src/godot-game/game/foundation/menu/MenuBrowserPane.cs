using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Session;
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
            FoundationInput input)
    {
        _root = root;
        _gateway = gateway;
        _services = services;
        _input = input;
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
        _root.GetNode<Button>(path: "Browser/Footer/Cancel").Visible = joining;
        foreach (Button row in _rows)
        {
            row.Disabled = joining;
        }
    }

    internal void Rows()
    {
        _gateway.RequireThread();
        string key = string.Join(separator: "|", values: _services.Browser.Rows.Select(selector: row =>
                row.SessionId + row.SessionName + row.HostLabel + row.Address + row.Occupied + row.Availability));
        if (!StringComparer.Ordinal.Equals(x: key, y: _rowsKey))
        {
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

        foreach (Button row in _rows)
        {
            bool selected = StringComparer.Ordinal.Equals(x: row.GetMeta(name: "session").AsString(),
                    y: _services.Browser.SelectedId);
            if (row.GetMeta(name: "selected", @default: !selected).AsBool() == selected)
            {
                continue;
            }

            row.SetMeta(name: "selected", value: selected);
            var style = (StyleBoxFlat)row.GetThemeStylebox(name: "normal").Duplicate();
            style.BorderColor = selected ? new Color(r: 0.941f, g: 0.769f, b: 0.416f)
                    : new Color(r: 0.957f, g: 0.949f, b: 0.91f);
            style.BorderWidthTop = 0;
            style.BorderWidthBottom = 0;
            style.BorderWidthRight = 0;
            row.AddThemeStyleboxOverride(name: "normal", stylebox: style);
        }

        _root.GetNode<Button>(path: "Browser/Footer/JoinSession").Disabled = _services.Browser.Selected is null
                || _services.Browser.Selected.Availability is not "Available"
                || _services.Browser.Selected.Occupied >= 4;
    }

    internal void HideDetail()
    {
        _gateway.RequireThread();
        _root.GetNode<Label>(path: "Browser/Detail").Visible = false;
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationServices _services;
    private readonly FoundationInput _input;
    private readonly List<Button> _rows = [];
    private string _rowsKey = "";

    private void AddRow(SessionAdvertisement advertisement)
    {
        _gateway.RequireThread();
        var row = new Button
        {
            Name = "Session" + _rows.Count.ToString(provider: CultureInfo.InvariantCulture),
            CustomMinimumSize = new Vector2(x: 0, y: 64),
            Alignment = HorizontalAlignment.Left,
            TooltipText = advertisement.SessionName + "\n" + advertisement.HostLabel + "\n" + advertisement.Address
                    + ":" + advertisement.Port.ToString(provider: CultureInfo.InvariantCulture),
            ClipText = true,
        };
        RowLabel(row: row, text: advertisement.SessionName, top: 0, size: 24, right: false);
        RowLabel(row: row, text: advertisement.HostLabel.Length > 0 ? advertisement.HostLabel : advertisement.Address,
                top: 36, size: 16, right: false);
        RowLabel(row: row, text: advertisement.Occupied.ToString(provider: CultureInfo.InvariantCulture) + "/4",
                top: 0, size: 24, right: true);
        RowLabel(row: row, text: advertisement.Availability, top: 36, size: 16, right: true);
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

    private void Detail(SessionAdvertisement advertisement)
    {
        _gateway.RequireThread();
        _input.Clear();
        _services.Browser.Select(sessionId: advertisement.SessionId);
        _root.GetNode<Label>(path: "Browser/Detail").Visible = true;
        _root.GetNode<Label>(path: "Browser/Detail").Text = advertisement.SessionName + " · " + advertisement.Address
                + ":" + advertisement.Port.ToString(provider: CultureInfo.InvariantCulture);
        _root.GetNode<ScrollContainer>(path: "Browser/Scroll").EnsureControlVisible(control:
                _root.GetViewport().GuiGetFocusOwner());
    }

    private void RowLabel(Button row, string text, int top, int size, bool right)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Text = text,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorRight = 1,
            AnchorLeft = right ? 1 : 0,
            OffsetLeft = right ? -120 : 16,
            OffsetRight = right ? -16 : -136,
            OffsetTop = top,
            OffsetBottom = top + (size == 24 ? 36 : 24),
            HorizontalAlignment = right ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: size);
        row.AddChild(node: label);
    }
}

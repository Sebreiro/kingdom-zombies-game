using System;
using System.Collections.Generic;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The scroll areas of the carried and nearby panels. Every draw of the workspace builds new controls, so this class
/// carries the scroll position over: an area that still shows the same view starts where it stood before. It also
/// scrolls to a control that gets the focus from the keyboard.
/// </summary>
internal sealed class InventoryPaneScroll
{
    internal InventoryPaneScroll(FoundationInventoryWorkspace owner, MainThreadGateway gateway,
            InventoryPaneLayout layout)
    {
        _owner = owner;
        _gateway = gateway;
        _layout = layout;
    }

    /// <summary>
    /// Adds a scroll area and returns the box for its rows. It keeps its position while <paramref name="view"/>, which
    /// names what the area shows, stays the same. Another view starts at the top.
    /// </summary>
    internal VBoxContainer Add(Control parent, string name, InventoryModelRect at, string view)
    {
        _gateway.RequireThread();
        VBoxContainer rows = _layout.ScrollFlow(parent: parent, name: name, at: at);
        var area = new Area(scroll: rows.GetParent<ScrollContainer>(), view: view);
        if (_areas.TryGetValue(key: name, value: out Area? before)
                && StringComparer.Ordinal.Equals(x: before.View, y: view))
        {
            area.Position = before.Position;
            area.Waiting = true;
        }

        _areas[name] = area;
        rows.GetParent<ScrollContainer>().SortChildren += () => Settle(area: area);
        return rows;
    }

    /// <summary>Reads the positions before the controls of the last draw are removed.</summary>
    internal void Remember()
    {
        _gateway.RequireThread();
        foreach (Area area in _areas.Values)
        {
            if (area.Scroll is { } scroll && !area.Waiting)
            {
                area.Position = scroll.ScrollVertical;
            }

            area.Scroll = null;
        }
    }

    /// <summary>Forgets all positions, so that the next opened inventory starts at the top.</summary>
    internal void Forget()
    {
        _areas.Clear();
    }

    /// <summary>
    /// Prepares the areas for an input event before the controls get it. From now on the player decides the position.
    /// Only the keyboard scrolls to the focus: a mouse press must not move the item under the pointer.
    /// </summary>
    internal void Prepare(InputEvent input)
    {
        _gateway.RequireThread();
        foreach (Area area in _areas.Values)
        {
            area.Waiting = false;
            if (area.Scroll is { } scroll)
            {
                scroll.FollowFocus = input is not InputEventMouse;
            }
        }
    }

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly InventoryPaneLayout _layout;
    private readonly Dictionary<string, Area> _areas = [];

    /// <summary>
    /// Sets the kept position each time the engine has placed the rows. A new area has no height before that, and the
    /// rows need more than one pass. Shorter contents limit the position by themselves.
    /// </summary>
    private void Settle(Area area)
    {
        _gateway.RequireThread();
        if (area is { Waiting: true, Scroll: { } scroll })
        {
            scroll.ScrollVertical = area.Position;
        }

        _owner.Grid?.PlaceFocusDetails();
    }

    /// <summary>One scroll area: its control while it is drawn, what it shows and where it stands.</summary>
    private sealed class Area
    {
        internal Area(ScrollContainer scroll, string view)
        {
            Scroll = scroll;
            View = view;
        }

        internal ScrollContainer? Scroll { get; set; }
        internal string View { get; }
        internal int Position { get; set; }

        /// <summary>Gets or sets whether the area still has to reach its kept position.</summary>
        internal bool Waiting { get; set; }
    }
}

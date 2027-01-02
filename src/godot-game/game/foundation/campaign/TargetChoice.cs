using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Decides what an interaction can use now and keeps the open list of it. One target is used at once; of two or more
/// the player chooses one. The key, the hint in the world and the prompt of a rally all ask <see cref="Find"/>.
/// </summary>
internal sealed class TargetChoice
{
    internal bool Open { get; private set; }

    /// <summary>Gets the rows of the open list, in the order of <see cref="Find"/>.</summary>
    internal ImmutableArray<TargetRow> Rows { get; private set; } = [];

    internal int Focus { get; private set; }

    /// <summary>Gets what the player saw of the open list, which decides whether a press means something.</summary>
    internal TargetSight Sight { get; } = new();

    /// <summary>Gets or sets what runs after each opening and closing.</summary>
    internal Action? Changed { get; set; }

    /// <summary>
    /// Finds the targets in reach: the main building, the rally, the building places from left to right and then by ID,
    /// and one entry for all people, bodies and piles with their number. The distance has no part in the order, so it
    /// stays while the targets stay. Without a camp scope of this control, and with a malformed view, there is none.
    /// </summary>
    internal static ImmutableArray<(TargetKind kind, string id, int count)> Find(FoundationRunReadback? readback,
            long epoch, string? survivor)
    {
        if (readback is null || survivor is null
                || FoundationCampInteraction.AtMain(readback: readback, epoch: epoch) is not { } main)
        {
            return [];
        }

        try
        {
            string? rally = RallyReach.InReach(readback: readback, epoch: epoch, survivor: survivor);
            ImmutableArray<string> sites = FoundationCampSites.InReach(readback: readback, epoch: epoch,
                    survivor: survivor) ?? [];
            int nearby = Nearby(readback: readback, epoch: epoch, main: main);
            return
            [
                .. main ? [(TargetKind.Camp, TargetRow.CampId, 1)] : None,
                .. rally is null ? None : [(TargetKind.Rally, rally, 1)],
                .. FoundationCampSites.Sites(world: readback.World)
                        .Where(predicate: site => sites.Contains(item: site.Id,
                                equalityComparer: StringComparer.Ordinal))
                        .OrderBy(keySelector: site => site.X)
                        .ThenBy(keySelector: site => site.Id, comparer: StringComparer.Ordinal)
                        .Select(selector: site => (TargetKind.Site, site.Id, 1)),
                .. nearby > 0 ? [(TargetKind.Nearby, TargetRow.NearbyId, nearby)] : None,
            ];
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException or FormatException)
        {
            return [];
        }
    }

    /// <summary>
    /// Gets the left edge of the list in a view of 1280 px: beside the figure at this place of the screen, left of it
    /// while there is room. It goes back to the left later than it left it, so it does not jump while the camera
    /// follows.
    /// </summary>
    /// <param name="screenX">The place of the own survivor.</param>
    /// <param name="present">The present left edge.</param>
    internal static int Place(double screenX, int present)
    {
        return screenX >= (present == TargetLayout.Right ? BackFrom : LeftFrom) ? TargetLayout.Left
                : TargetLayout.Right;
    }

    /// <summary>
    /// Gets the place on the screen of a place in the world.
    /// </summary>
    /// <param name="at">The place in the world, in subunits.</param>
    /// <param name="camera">The place in the middle of the view, in subunits.</param>
    /// <param name="width">The width of the view.</param>
    internal static double Screen(double at, double camera, double width)
    {
        return (width / 2) + ((at - camera) * FoundationSpectator.PixelsPerUnit / 1_000 * WorldCamera.Zoom);
    }

    /// <summary>
    /// Answers an interaction while nothing is open. Two or more targets only open the list. A single rally sends its
    /// offer. Everything else is left to the panels, which know their own target.
    /// </summary>
    internal bool Press(ImmutableArray<(TargetKind kind, string id, int count)> found,
            Func<ImmutableArray<TargetRow>> rows, Func<bool> send)
    {
        if (found.Length > 1)
        {
            Show(rows: rows());
            return true;
        }

        return found is [{ kind: TargetKind.Rally }] && send();
    }

    /// <summary>
    /// Opens the list, or gives an open one its new rows. The focus stays on its target. When this target went, the
    /// next one that is left takes the focus, and behind the last one the one before. Without rows the list closes.
    /// </summary>
    internal void Show(ImmutableArray<TargetRow> rows)
    {
        if (rows.IsEmpty)
        {
            Close();
            return;
        }

        Focus = Open ? Follow(rows: rows) : 0;
        Rows = rows;
        if (!Open)
        {
            Open = true;
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// Follows one frame. The list closes without a word when the player lost the control or something else opened;
    /// else it gets the rows of the frame.
    /// </summary>
    internal void Observe(CampaignViewFrame frame, ImmutableArray<TargetRow> rows)
    {
        (string? survivor, long generation) control = (frame.Survivor, frame.Generation);
        bool kept = control == _control && frame is
        {
            Connected: true,
            Spectator: false,
            World.Defeated: false,
            PanelOpen: false,
            MapOpen: false,
        };
        _control = control;
        if (!Open)
        {
            return;
        }

        ImmutableArray<(TargetKind, string)> old = Targets;
        (TargetKind, string) focused = old[index: Focus];
        Show(rows: kept ? rows : []);
        if (!Open || old.SequenceEqual(second: Targets))
        {
            return;
        }

        Sight.Change(now: frame.Now);
        if (focused != Targets[index: Focus])
        {
            Sight.Focus();
        }
    }

    /// <summary>
    /// Moves the focus by one row, and from each end to the other. An arrow just after a change was counted from the
    /// old rows, so the keys wait then, also when only one row is left.
    /// </summary>
    internal void Move(int step)
    {
        Focus = Open ? (Focus + step + Rows.Length) % Rows.Length : 0;
        Sight.Focus();
    }

    /// <summary>
    /// Gets what a press of the mouse at a point of the screen asks for, and puts the focus on the row there. A press
    /// on a row chooses it and one beside the list closes it. One on the frame or on a place where something has just
    /// moved is taken and does nothing.
    /// </summary>
    internal TargetKey Point(double x, double y)
    {
        if (Sight.Press(x: x, y: y) is not { } found)
        {
            return TargetKey.Taken;
        }

        for (int index = 0; index < Rows.Length; index++)
        {
            if (found.id is { } id && Same(row: Rows[index: index], kind: found.kind, id: id))
            {
                Focus = index;
                Sight.Hold();
                return TargetKey.Choose;
            }
        }

        return found.inside ? TargetKey.Taken : TargetKey.Close;
    }

    /// <summary>
    /// Closes the list with its focused row. Gives null for a row that cannot be used, and while the keys wait
    /// after a change.
    /// </summary>
    internal TargetRow? Choose()
    {
        if (!Open || !Sight.Key() || Rows[index: Focus] is not { Enabled: true } row)
        {
            return null;
        }

        Close();
        return row;
    }

    /// <summary>
    /// Chooses the focused row and uses its target, when it is still there. Gets the text for the notice slot when it
    /// has just gone; then nothing is done. The window for people and items says so itself.
    /// </summary>
    internal string? Take(Func<ImmutableArray<(TargetKind kind, string id, int count)>> find, FoundationCampCopy copy,
            Func<bool> send, Action<TargetRow> use)
    {
        if (Choose() is not { } row)
        {
            return null;
        }

        if (row.Kind is not TargetKind.Nearby && !find().Any(predicate: target => Same(row: row, kind: target.kind,
                id: target.id)))
        {
            return TargetText.Lost(copy: copy, row: row);
        }

        if (row.Kind is TargetKind.Rally)
        {
            _ = send();
        }
        else
        {
            use(obj: row);
        }

        return null;
    }

    internal void Close()
    {
        if (Open)
        {
            Reset();
            Changed?.Invoke();
        }
    }

    /// <summary>Forgets the list when the run ends.</summary>
    internal void Reset()
    {
        Open = false;
        Rows = [];
        Focus = 0;
        Sight.Forget();
    }

    /// <summary>From here on the list has room on the left of the figure.</summary>
    private const double LeftFrom = 568;

    /// <summary>From here on a list on the right goes back to the left.</summary>
    private const double BackFrom = 608;

    private (string? survivor, long generation) _control;

    /// <summary>Gets the targets of the rows, whatever the rows say about them.</summary>
    private ImmutableArray<(TargetKind, string)> Targets => [.. Rows.Select(selector: row => (row.Kind, row.Id))];

    private static ImmutableArray<(TargetKind kind, string id, int count)> None => [];

    /// <summary>
    /// Counts the people, bodies and piles on all pages. The stash belongs to the main building. The host puts it
    /// first, so only the first page shows it.
    /// </summary>
    private static int Nearby(FoundationRunReadback readback, long epoch, bool main)
    {
        if (!readback.Views.TryGetValue(key: "nearby", value: out FoundationRunView? view) || view.Epoch != epoch)
        {
            return 0;
        }

        int total = view.Header.GetProperty(propertyName: "Count").GetInt32();
        return main && view.Header.GetProperty(propertyName: "Page").GetInt32() > 1 ? total - 1
                : InventoryInputRules.Count(loot: false, people: true, nearby: InventoryReadback.Nearby(
                        rows: view.Rows), total: total);
    }

    private static bool Same(TargetRow row, TargetKind kind, string id)
    {
        return row.Kind == kind && StringComparer.Ordinal.Equals(x: row.Id, y: id);
    }

    private int Follow(ImmutableArray<TargetRow> rows)
    {
        ImmutableArray<TargetRow> old = Rows;
        foreach (TargetRow row in old.Skip(count: Focus).Concat(second: old.Take(count: Focus).Reverse()))
        {
            for (int index = 0; index < rows.Length; index++)
            {
                if (Same(row: row, kind: rows[index].Kind, id: rows[index].Id))
                {
                    return index;
                }
            }
        }

        return 0;
    }
}

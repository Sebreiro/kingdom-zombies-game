using System;
using System.Globalization;
using System.Linq;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Hud;

/// <summary>Projects a nonfocus-stealing ready roster and explicit temporary-session controls.</summary>
internal sealed class FoundationHud : IDisposable
{
    public void Dispose()
    {
        _alarm.Remove();
        _scene.Dispose();
    }

    internal FoundationHud(Control root, MainThreadGateway gateway, FoundationCampCopy copy, ControlNames names,
            Action open)
    {
        _scene = new HudRunScene(root: root, gateway: gateway, copy: copy, names: names, open: open);
        _alarm = new HudPaneAlarm(owner: _scene, gateway: gateway, root: root, text: copy.Text(id: "camp.bell.on"));
    }

    internal FoundationHudState? Current => _scene.Current;

    /// <summary>The camp clock the HUD shows, or null while it is hidden or no phase is scheduled.</summary>
    internal HudStateClockView? Clock => _scene.Clock;

    /// <summary>
    /// Projects the committed HUD state, then the sign of the camp alarm, which a player without a survivor sees too.
    /// While a panel captures input, <paramref name="capture"/> names why Open inventory is disabled (UIC-12); without
    /// one the delivered tooltip stays.
    /// </summary>
    internal void Observe(FoundationRunReadback? readback, FoundationCoordinator coordinator, bool browsing,
            long now, bool visible, string? capture = null)
    {
        _scene.Observe(readback: readback, coordinator: coordinator, browsing: browsing, now: now, visible: visible,
                capture: capture);
        _alarm.Observe(world: coordinator.WaitingForHost ? null : readback?.World);
    }

    internal void Hide()
    {
        _scene.Hide();
        _alarm.Hide();
    }

    /// <summary>
    /// Shows who plays. A silent host is told by a notice, so the roster has no line about it.
    /// </summary>
    internal static void Project(Control root, FoundationSnapshot snapshot, string bindingId, bool hosting,
            string instructions, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        FoundationParticipantState[] ready = [.. snapshot.Participants.Where(predicate: p => p.Ready)
                .OrderBy(keySelector: p => p.Slot)];
        root.GetNode<Control>(path: "Roster").Visible = hosting || ready.Length > 1;
        root.GetNode<Label>(path: "Hint").Text = instructions;
        root.GetNode<Label>(path: "Roster/Header").Text = (hosting ? "Hosting" : "Connected") + " · "
                + ready.Length.ToString(provider: CultureInfo.InvariantCulture) + "/4 "
                + (ready.Length == 1 ? "player" : "players");
        for (int index = 0; index < 4; index++)
        {
            Label row = root.GetNode<Label>(path: "Roster/Player" + (index + 1).ToString(
                    provider: CultureInfo.InvariantCulture));
            row.Visible = index < ready.Length;
            if (index >= ready.Length)
            {
                continue;
            }

            FoundationParticipantState participant = ready[index];
            string marker = "P" + participant.Slot.ToString(provider: CultureInfo.InvariantCulture)
                    + (StringComparer.Ordinal.Equals(x: participant.BindingId, y: bindingId) ? " (You)" : "");
            row.Text = marker + " · " + participant.Label;
            row.TooltipText = row.Text;
        }
    }

    private readonly HudRunScene _scene;
    private readonly HudPaneAlarm _alarm;
}

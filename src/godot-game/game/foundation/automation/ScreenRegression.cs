using System;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Setup;
using KingdomZombies.Foundation.Sound;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Automation;

/// <summary>Builds screens of the game in the engine and looks at what their controls really show.</summary>
internal static class ScreenRegression
{
    /// <summary>
    /// Goes over every page of the menu and to every entry of it. Each button that shows has a text, and the keys
    /// stand on a control that shows.
    /// </summary>
    internal static void Menu(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        FoundationCampCopy copy = CampCopyLoader.Load(gateway: gateway);
        var controls = new ControlSettings();
        var sound = new SoundSettings(defaults: new SoundVolumes(master: 80, effects: 80, ambience: 60, music: 50),
                apply: _ => { });
        using var panel = new RunMenuPanel(root: root, gateway: gateway, focus: (_, _) => { }, use: _ => { },
                turn: (_, _) => { }, names: new ControlNames(gateway: gateway, settings: controls, copy: copy),
                focusField: (_, _) => { }, useField: _ => { }, copy: copy);
        foreach (RunMenuPage page in Enum.GetValues<RunMenuPage>())
        {
            var menu = new RunMenuModel(sound: sound, controls: controls);
            Open(menu: menu, page: page);
            Require(value: menu.Page == page, message: "MENU_PAGE_NOT_REACHED_" + page);
            int steps = page is RunMenuPage.Controls ? (Enum.GetValues<ControlAction>().Length * 2) + 2
                    : Math.Max(val1: 1, val2: menu.Entries.Length);
            for (int step = 0; step < steps; step++)
            {
                panel.Show(model: menu, role: RunMenuRole.Solo, sound: sound, facts: Facts(copy: copy), now: 0);
                Check(root: root, menu: menu, page: page);
                _ = menu.Press(key: RunMenuKey.Forward, now: 0);
            }
        }

        panel.Hide();
    }

    /// <summary>
    /// The chosen row of the LAN list is dark with a bar at its left, also under the pointer. Another row has no bar.
    /// </summary>
    internal static void RowLook(Control chosen, Control other)
    {
        foreach (string state in new[] { "normal", "hover" })
        {
            var dark = (StyleBoxFlat)chosen.GetThemeStylebox(name: state);
            Require(value: dark.BgColor == StylePalette.StartRowSelected && dark.BorderColor == StylePalette.StartAccent
                    && dark is { BorderWidthLeft: 4, BorderWidthTop: 0 }, message: "ROW_CHOSEN_" + state);
            var plain = (StyleBoxFlat)other.GetThemeStylebox(name: state);
            Require(value: plain is { BorderWidthLeft: 0, BorderWidthTop: 0 } && plain.BgColor
                    == (state is "hover" ? StylePalette.StartRowHover : StylePalette.StartRow),
                    message: "ROW_OTHER_" + state);
        }
    }

    /// <summary>
    /// Shows two players of a run that takes only two. The list says so, as the list of the LAN games does.
    /// </summary>
    internal static void Roster(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var snapshot = new FoundationSnapshot(sessionId: "session", revision: 1, participants: Enumerable.Range(
                start: 1, count: 2).Select(selector: slot => new FoundationParticipantState(bindingId:
                        slot == 1 ? "local" : "binding" + slot,
                        label: "Player", slot: slot, ready: true, actor: new FoundationActorState(sessionId: "session",
                                playerId: "player" + slot, actorId: "actor" + slot, positionSubunits: 0, facing: 1,
                                elapsedMilliseconds: 0))));
        FoundationHud.Project(root: root, snapshot: snapshot, bindingId: "local", limit: 2, hosting: true,
                copy: CampCopyLoader.Load(gateway: gateway), gateway: gateway);
        string text = root.GetNode<Label>(path: "Roster/Header").Text;
        Require(value: text.EndsWith(value: "2/2 players", comparisonType: StringComparison.Ordinal),
                message: "ROSTER_LIMIT_" + text);
    }

    /// <summary>
    /// A guest with a view wider than 16:9 waits for its host. The picture stays where it is, however long that takes.
    /// </summary>
    internal static void HeldView(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var wide = new SubViewport { Size = new Vector2I(x: 1359, y: 720) };
        var screen = new Control();
        var world = new Node2D();
        root.AddChild(node: wide);
        wide.AddChild(node: screen);
        screen.AddChild(node: world);
        using var panel = new FoundationSpectatorPanel(root: screen, gateway: gateway,
                copy: CampCopyLoader.Load(gateway: gateway), authority: () => null);
        var guest = new FoundationCoordinator(playerId: "guest", label: "Guest");
        world.Position = new Vector2(x: 300, y: 0);
        for (int frame = 0; frame < 3; frame++)
        {
            panel.Observe(world: world, readback: null, coordinator: guest, now: frame);
            (double x, double _) = WorldCamera.Offset(camera: panel.State.Camera ?? double.NaN);
            Require(value: Math.Abs(value: x - 300) < 0.01, message: "HELD_VIEW_MOVES_" + (x - 300));
            world.Position = new Vector2(x: (float)x, y: 0);
        }

        wide.QueueFree();
    }

    /// <summary>
    /// The connection of a player breaks while the inventory shows a message. The next opening does not show it again.
    /// </summary>
    internal static void OldMessage(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        FoundationCampCopy copy = CampCopyLoader.Load(gateway: gateway);
        var controls = new ControlSettings();
        var inventory = new FoundationInventoryWorkspace(root: root, gateway: gateway, coordinator: () => null,
                controls: controls, names: new ControlNames(gateway: gateway, settings: controls, copy: copy),
                copy: copy);
        inventory.Observe(readback: null, owner: "survivor-01", epoch: 1, connected: true);
        inventory.PaneSend.FeedbackText = "Moving";
        inventory.Observe(readback: null, owner: "survivor-01", epoch: 1, connected: false);
        Require(value: inventory.PaneSend.FeedbackText.Length == 0, message: "INVENTORY_KEEPS_OLD_MESSAGE");
    }

    private static void Open(RunMenuModel menu, RunMenuPage page)
    {
        if (page is RunMenuPage.Settings)
        {
            menu.ShowSettings();
            return;
        }

        if (page is RunMenuPage.Saving or RunMenuPage.ExitFailed)
        {
            _ = menu.Follow(state: page is RunMenuPage.Saving ? ExitState.Saving : ExitState.Failed,
                    target: ExitTarget.Menu);
            return;
        }

        menu.Show(saves: true, seen: 0);
        if (page is not RunMenuPage.Main)
        {
            _ = menu.Activate(entry: Enum.Parse<RunMenuEntry>(value: page.ToString()), now: 0);
        }
    }

    private static void Check(Control root, RunMenuModel menu, RunMenuPage page)
    {
        string where = page + "_" + menu.Focused;
        Button[] shown = [.. root.GetNode(path: "RunMenu").FindChildren(pattern: "*", type: "Button", recursive: true,
                owned: false).OfType<Button>().Where(predicate: button => button.IsVisibleInTree())];
        Require(value: page is RunMenuPage.Saving || shown.Length > 1, message: "MENU_WITHOUT_BUTTONS_" + where);
        Button? silent = shown.FirstOrDefault(predicate: button => string.IsNullOrWhiteSpace(value: button.Text));
        Require(value: silent is null, message: "MENU_BUTTON_WITHOUT_TEXT_" + where + "_" + silent?.Name);
        Control? owner = root.GetViewport().GuiGetFocusOwner();
        Require(value: owner is not null && owner.IsVisibleInTree(), message: "MENU_FOCUS_OUT_OF_SIGHT_" + where);
        string expected = page switch
        {
            RunMenuPage.Controls => menu.Controls.Spot.Name,
            RunMenuPage.Saving => "Hold",
            _ => menu.Focused.ToString(),
        };
        Require(value: StringComparer.Ordinal.Equals(x: (string?)owner?.Name, y: expected),
                message: "MENU_FOCUS_ON_ANOTHER_CONTROL_" + where);
    }

    private static RunMenuFacts Facts(FoundationCampCopy copy)
    {
        return new RunMenuFacts
        {
            Copy = copy,
            Save = new SaveReport(),
            Seen = 0,
            Name = "Camp",
            Address = null,
            Profile = null,
        };
    }

    private static void Require(bool value, string message)
    {
        if (!value) { throw new InvalidDataException(message: message); }
    }
}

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
using KingdomZombies.Foundation.Notices;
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
    /// The start screens have two weights: each heading is bold, and every other text, field and button is not. The
    /// reason below the saves has the colour of an error, and a narrow button has the smaller font.
    /// </summary>
    internal static void StartTexts(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        foreach (string screen in new[] { "Menu", "Browser", "Load", "Setup", "Joining" })
        {
            Control[] texts = [.. root.GetNode(path: screen).FindChildren(pattern: "*", type: "Control",
                    recursive: true, owned: false).OfType<Control>().Where(predicate: control => control is Label
                            or Button or LineEdit && !((string)control.GetPath()).Contains(value: "/Browser/Scroll/",
                                    comparisonType: StringComparison.Ordinal))];
            Require(value: texts.OfType<Label>().Any(predicate: IsHeading), message: "START_WITHOUT_TITLE_" + screen);
            foreach (Control text in texts)
            {
                bool bold = text is Label label && IsHeading(label: label);
                Require(value: text.GetThemeFont(name: "font") is FontVariation font
                        && font.VariationEmbolden > 0 == bold && font.VariationEmbolden is not 0,
                        message: "START_WEIGHT_" + screen + "_" + text.Name);
            }
        }

        Require(value: Warns(line: root.GetNode<Label>(path: "Load/Reason"))
                && !Warns(line: root.GetNode<Label>(path: "Load/Title")), message: "LOAD_REASON_COLOUR");
        Require(value: root.GetNode<Button>(path: "Setup/Back").GetThemeFontSize(name: "font_size") == 20
                && root.GetNode<Button>(path: "Setup/Start").GetThemeFontSize(name: "font_size") == 24,
                message: "SETUP_BUTTON_SIZE");
    }

    /// <summary>
    /// A start that failed has its title and its sentence in the error colour. The help has the usual one.
    /// </summary>
    internal static void FailedStart(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        foreach (bool failed in new[] { true, false })
        {
            var pane = new SetupSidePane(parent: root, name: "FailedStart", copy: CampCopyLoader.Load(
                    gateway: gateway), gateway: gateway);
            Node screen = root.GetChild(idx: -1);
            pane.Show(side: new SetupSide { Title = FaultText.FileTitle, Error = failed, Sentences = ["Sentence"] });
            Label[] lines = [.. screen.GetNode(path: "Lines").GetChildren().OfType<Label>()];
            Require(value: lines.Length == 2 && lines.All(predicate: line => Warns(line: line) == failed),
                    message: "SETUP_FAILURE_COLOUR");
            root.RemoveChild(node: screen);
            screen.QueueFree();
        }
    }

    /// <summary>
    /// The sentence about a new control goes into the lower band as one line of 24 px and back under the hint. A longer
    /// sentence beside another notice ends before the room of that notice.
    /// </summary>
    internal static void EntryPlace(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        using var art = new FoundationInventoryArt(gateway: gateway);
        var label = new Label { Theme = art.Theme };
        var steel = new Control();
        label.AddChild(node: steel);
        root.AddChild(node: label);
        var panel = new EntryNoticePanel(label: label, steel: steel, gateway: gateway);
        var hint = new Rect2(x: 424, y: 84, width: 300, height: 49);
        var band = new InventoryModelRect(x: 456, y: 692, width: 800, height: 24);
        const string Short = "You now control Survivor 5.";
        foreach ((string text, bool shared) in new[] { (Short, false), (string.Concat(values: Enumerable.Repeat(
                element: Short, count: 5)), true), (Short, true) })
        {
            panel.Show(text: text, hint: hint, gone: false);
            Require(value: label.Position == new Vector2(x: 424, y: 141) && label.Size.X == 432 && label.Size.Y >= 42
                    && steel.Visible, message: "ENTRY_IN_PLAY_" + label.GetRect());
            InventoryModelRect rest = panel.Settle(band: band, shared: shared);
            Rect2 place = label.GetRect();
            Require(value: place.Position == new Vector2(x: 456, y: 692) && place.Size.Y == 24
                    && label.GetLineCount() == 1 && !steel.Visible && rest.X + rest.Width == 1256
                    && rest.X >= place.End.X + 16 && (text.Length == Short.Length ? place.Size.X < 400
                            : rest.Width == 240), message: "ENTRY_IN_BAND_" + place + "_" + rest);
        }

        label.QueueFree();
    }

    /// <summary>Gets whether a line has the colour of an error.</summary>
    internal static bool Warns(Label line)
    {
        return line.GetThemeColor(name: "font_color") == StylePalette.WarningTint;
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

    /// <summary>The lines of the menu. The last one is no error.</summary>
    private static readonly string[] _menuLines = ["Title", "Note", "ExitPage/LastSave"];

    private static bool IsHeading(Label label)
    {
        return label.GetThemeFontSize(name: "font_size") >= 24;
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
        Label[] lines = [.. _menuLines.Select(selector: path => root.GetNode<Label>(
                path: "RunMenu/Center/Card/Backing/Column/" + path))];
        bool failed = page is RunMenuPage.ExitFailed;
        Require(value: lines[2].IsVisibleInTree() == failed && !Warns(line: lines[2]) && lines.Take(count: 2).All(
                predicate: line => Warns(line: line) == failed), message: "MENU_ERROR_COLOUR_" + where);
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

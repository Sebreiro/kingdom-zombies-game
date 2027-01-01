using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Campaign.Surfaces;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Notices;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Automation;

/// <summary>Holds the rules of the look for every control of a kind, and not for one example.</summary>
internal static class LookRegression
{
    /// <summary>Runs every check and names all faults at once.</summary>
    internal static void All(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        string[] faults = [.. ButtonSizes(root: root, gateway: gateway), .. NoticeColours(root: root, gateway:
                gateway), .. ProfileLabel(root: root, gateway: gateway)];
        Require(value: faults.Length == 0, message: "LOOK " + string.Join(separator: " ", value: faults));
    }

    /// <summary>
    /// Every button of a start screen that is narrower than 200 px has the font of 20 px, and every other one has
    /// 24 px. The rows of the session list are buttons without a text of their own.
    /// </summary>
    private static List<string> ButtonSizes(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var wrong = new List<string>();
        foreach ((string screen, int least) in new[] { ("Menu", 9), ("Browser", 4), ("Load", 7), ("Setup", 15),
            ("Joining", 1) })
        {
            Button[] buttons = [.. root.GetNode(path: screen).FindChildren(pattern: "*", type: "Button",
                    recursive: true, owned: false).OfType<Button>().Where(predicate: button =>
                            !((string)button.GetPath()).Contains(value: "/Browser/Scroll/",
                                    comparisonType: StringComparison.Ordinal))];
            Require(value: buttons.Length >= least, message: "LOOK_BUTTONS_" + screen + "_" + buttons.Length);
            foreach (Button button in buttons)
            {
                float width = button.CustomMinimumSize.X > 0 ? button.CustomMinimumSize.X
                        : button.OffsetRight - button.OffsetLeft;
                int size = button.GetThemeFontSize(name: "font_size");
                if (size != (width < 200 ? 20 : 24))
                {
                    wrong.Add(item: "SIZE_" + screen + "/" + button.Name + "_" + size);
                }
            }
        }

        return wrong;
    }

    /// <summary>A notice that warns has the warning colour in its text and its bar, and no other one has it.</summary>
    private static List<string> NoticeColours(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        FoundationCampCopy copy = CampCopyLoader.Load(gateway: gateway);
        var wrong = new List<string>();
        var controls = new ControlSettings();
        var names = new ControlNames(gateway: gateway, settings: controls, copy: copy);
        var ground = new Control();
        root.AddChild(node: ground);
        using var bag = new FoundationInventoryWorkspace(root: ground, gateway: gateway, coordinator: () => null,
                controls: controls, names: names, copy: copy);
        using var art = new CampaignArt(gateway: gateway);
        var workspace = new CampaignWorkspace(panels: bag, interrupt: () => { });
        using var panel = new NoticePanel(context: new SurfaceContext(root: ground, gateway: gateway, art: art,
                copy: copy, coordinator: () => null, workspace: workspace, sounds: new CampAudioRequests(),
                names: names));
        foreach (NoticeKind kind in Enum.GetValues<NoticeKind>())
        {
            bool warns = kind is NoticeKind.Lost or NoticeKind.HostSilent or NoticeKind.WorldStopped
                    or NoticeKind.SaveFailed;
            panel.Reset();
            panel.Ledger.Add(kind: kind, text: "Notice", now: 0);
            panel.Observe(now: 0, entry: null);
            Node box = ground.GetNode(path: "Notices/Box0");
            if (ScreenRegression.Warns(line: box.GetNode<Label>(path: "Text")) != warns
                    || box.GetNode<ColorRect>(path: "Bar").Color == StylePalette.WarningTint != warns)
            {
                wrong.Add(item: "NOTICE_COLOUR_" + kind);
            }
        }

        ground.QueueFree();
        return wrong;
    }

    /// <summary>
    /// The label of the profile list begins where the list begins, also when a long name makes the list wider.
    /// </summary>
    private static List<string> ProfileLabel(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        FoundationCampCopy copy = CampCopyLoader.Load(gateway: gateway);
        var wrong = new List<string>();
        var identity = new LocalProfileService(directory: Path.Combine(path1: ProfileRoot(), path2: "look"),
                copy: copy);
        var services = new FoundationServices(identity: identity, discovery: new FoundationRegressionDiscovery(),
                connection: () => throw new InvalidOperationException());
        var ground = new Control();
        var menu = new Control { Name = "Menu" };
        var label = new Label { Name = "ProfileLabel", OffsetRight = 640 };
        var list = new OptionButton { Name = "Profiles", FitToLongestItem = false, OffsetRight = 640 };
        foreach (Control control in new Control[] { label, list, new LineEdit { Name = "Name" },
            new Label { Name = "Error" } })
        {
            menu.AddChild(node: control);
        }

        ground.AddChild(node: menu);
        root.AddChild(node: ground);
        var pane = new MenuProfilePane(root: ground, gateway: gateway, services: services, copy: copy);
        foreach ((string name, bool wide) in new[] { ("Ann", false), (new string(c: '\u751f', count: 40), true),
            ("Ann", false) })
        {
            Require(value: identity.Load() && identity.Rename(displayName: name), message: "LOOK_PROFILE");
            pane.Profiles();
            if (list.OffsetLeft < 0 != wide || label.OffsetLeft != list.OffsetLeft)
            {
                wrong.Add(item: "PROFILE_LABEL_" + label.OffsetLeft + "_" + list.OffsetLeft);
            }
        }

        ground.QueueFree();
        return wrong;
    }

    private static string ProfileRoot()
    {
        return System.Environment.GetEnvironmentVariable(variable: "KZ_PROFILE_ROOT")
                ?? throw new InvalidDataException(message: "REGRESSION_PROFILE_ROOT");
    }

    private static void Require(bool value, string message)
    {
        if (!value) { throw new InvalidDataException(message: message); }
    }
}

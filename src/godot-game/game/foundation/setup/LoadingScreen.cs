using System;
using Godot;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Covers the window while this player joins the run of somebody else. It shows whose run it is and how far the join
/// is, and its one button ends the attempt. It follows the session, so it cannot stay behind after the join.
/// </summary>
internal sealed class LoadingScreen
{
    /// <summary>
    /// <paramref name="coordinator"/> gives the present session, and <paramref name="cancel"/> ends the attempt.
    /// </summary>
    internal LoadingScreen(Control root, MainThreadGateway gateway, FoundationInput input, FoundationCampCopy copy,
            Func<FoundationCoordinator?> coordinator, Action cancel)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _input = input;
        _copy = copy;
        _coordinator = coordinator;
        _cancel = cancel;
        _screen = Cover(root: root, gateway: gateway);
        Label title = AddText(name: "Title", size: 32, top: 208, height: 48);
        title.Text = copy.Text(id: "join.title");
        title.GrowVertical = Control.GrowDirection.Begin;
        _name = AddText(name: "Name", size: 24, top: 272, height: 32);
        _name.MaxLinesVisible = 2;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _status = AddText(name: "Status", size: 20, top: 344, height: 32);
        _wait = AddText(name: "Wait", size: 16, top: 384, height: 24, color: StylePalette.StartQuiet);
        _button = AddCancel();
    }

    /// <summary>Gets whether a join is under way.</summary>
    internal bool Shown => Stage is not JoinStage.None;

    /// <summary>
    /// Shows a join that has just begun. <paramref name="name"/> is what the player chose: the name of the run in the
    /// list or the typed address. The host replaces it with the name of its run.
    /// </summary>
    internal void Open(string name)
    {
        _gateway.RequireThread();
        _chosen = name;
        Show();
    }

    /// <summary>
    /// Uses a key while the screen shows. Enter, Space and Escape end the attempt, and no key goes on to what lies
    /// under the screen.
    /// </summary>
    internal bool Route(InputEvent input)
    {
        _gateway.RequireThread();
        if (!Shown || input is not InputEventKey key)
        {
            return false;
        }

        if (key.Echo)
        {
            return true;
        }

        _input.Set(key: (int)key.PhysicalKeycode, pressed: key.Pressed);
        if (key.Pressed && _input.FreshPress
                && FoundationRunMenu.Command(key: key) is RunMenuKey.Accept or RunMenuKey.Escape)
        {
            _cancel();
        }

        return true;
    }

    /// <summary>Draws the present step, or hides the screen when no join is under way.</summary>
    internal void Show()
    {
        _gateway.RequireThread();
        JoinStage stage = Stage;
        _screen.Visible = stage is not JoinStage.None;
        if (stage is JoinStage.None || _coordinator() is not { } guest)
        {
            return;
        }

        _name.Text = Known(guest: guest);
        _status.Text = _copy.Text(id: stage switch
        {
            JoinStage.Connecting => "join.connecting",
            JoinStage.Receiving => "join.receiving",
            _ => "join.ready",
        });
        _wait.Text = _copy.Format(id: "join.wait", CampCopyArgument.Integer(name: "count",
                value: guest.Lifetime.JoinMilliseconds / 1000));
        (_button.OffsetTop, _button.OffsetBottom) = (Lowest(), Lowest() + 48);
        if (!_button.HasFocus())
        {
            _button.GrabFocus();
        }
    }

    /// <summary>Describes the join for the frame record.</summary>
    internal JoinObservation Describe()
    {
        return _coordinator() is { } guest && Shown ? new JoinObservation(stage: Stage, name: Known(guest: guest))
                : new JoinObservation();
    }

    private const int HalfWidth = 640;
    private const int CancelTop = 440;
    private const int CancelWidth = 240;
    private const int TextLeft = 320;
    private const int TextWidth = 640;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationInput _input;
    private readonly FoundationCampCopy _copy;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly Action _cancel;
    private readonly Panel _screen;
    private readonly Label _name;
    private readonly Label _status;
    private readonly Label _wait;
    private readonly Button _button;
    private string _chosen = "";

    private JoinStage Stage => _coordinator()?.Stage ?? JoinStage.None;

    /// <summary>Makes the ground of the screen over everything that the scene has.</summary>
    private static Panel Cover(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var screen = new Panel { Name = "Joining", Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        screen.AddThemeStyleboxOverride(name: "panel", stylebox: new StyleBoxFlat
        {
            BgColor = StylePalette.StartGround,
        });
        StartLook.Weigh(screen: screen, gateway: gateway);
        root.AddChild(node: screen);
        screen.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        return screen;
    }

    /// <summary>Gets the name of the run, or what the player chose while the host has not named it.</summary>
    private string Known(FoundationCoordinator guest)
    {
        return FoundationDisplay.Line(value: guest.Replica.Joined?.SessionName ?? _chosen);
    }

    /// <summary>Adds a centred text. The place is the one in a view of 1280 x 720.</summary>
    private Label AddText(string name, int size, int top, int height, Color? color = null)
    {
        _gateway.RequireThread();
        Label label = StartLook.Text(name: name, size: size, gateway: _gateway, color: color);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        Place(control: label, place: new Rect2(x: TextLeft, y: top, width: TextWidth, height: height));
        return label;
    }

    /// <summary>Gets where the button begins: at its place, or below a longer line about the time.</summary>
    private float Lowest()
    {
        _gateway.RequireThread();
        return Math.Max(val1: CancelTop, val2: _wait.OffsetTop + _wait.GetCombinedMinimumSize().Y + 24);
    }

    private Button AddCancel()
    {
        _gateway.RequireThread();
        var button = new Button { Name = "Cancel", Text = _copy.Text(id: "join.cancel") };
        StartLook.Size(button: button, width: CancelWidth, gateway: _gateway);
        button.Pressed += _cancel;
        Place(control: button, place: new Rect2(x: 520, y: CancelTop, width: CancelWidth, height: 48));
        button.GrowHorizontal = Control.GrowDirection.Both;
        return button;
    }

    /// <summary>Puts a control at its place in a view of 1280 x 720. A wider window keeps it in the middle.</summary>
    private void Place(Control control, Rect2 place)
    {
        _gateway.RequireThread();
        control.AnchorLeft = 0.5f;
        control.AnchorRight = 0.5f;
        control.OffsetLeft = place.Position.X - HalfWidth;
        control.OffsetRight = place.End.X - HalfWidth;
        control.OffsetTop = place.Position.Y;
        control.OffsetBottom = place.End.Y;
        _screen.AddChild(node: control);
    }
}

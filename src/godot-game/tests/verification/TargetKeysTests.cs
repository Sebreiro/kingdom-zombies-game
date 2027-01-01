using System;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.TargetWorld;
using Command = KingdomZombies.Foundation.InputWorkspaceCommand;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves what each button does while the list of targets is open. None of them attacks (R21).</summary>
[Trait("Tier", "1")]
public sealed class TargetKeysTests
{
    /// <summary>A held key and every release do nothing in the list.</summary>
    [Theory]
    [InlineData(ControlButton.Escape, "Close")]
    [InlineData(ControlButton.UpArrow, "Up")]
    [InlineData(ControlButton.DownArrow, "Down")]
    [InlineData(ControlButton.Enter, "Choose")]
    [InlineData(ControlButton.KeypadEnter, "Choose")]
    [InlineData(ControlButton.Space, "Choose")]
    [InlineData((int)'E', "Choose")]
    [InlineData((int)'A', "World")]
    [InlineData((int)'D', "World")]
    [InlineData((int)'M', "Taken")]
    [InlineData((int)'I', "Taken")]
    [InlineData((int)'1', "Taken")]
    [InlineData((int)'Q', "Taken")]
    [InlineData(ControlButton.Tab, "Taken")]
    public void Key_InTheOpenList_HasOneMeaning(int key, string meaning)
    {
        ControlBindings bindings = new ControlSettings().Current;
        TargetKeys.Of(key: (key, key), pressed: true, echo: false, bindings: bindings).ToString()
                .ShouldBe(expected: meaning);
        TargetKeys.Of(key: (key, key), pressed: true, echo: true, bindings: bindings).ToString().ShouldBe(
                expected: meaning is "World" ? "World" : "Taken", customMessage: "a held key chooses nothing");
        TargetKeys.Of(key: (key, key), pressed: false, echo: false, bindings: bindings)
                .ShouldBe(expected: TargetKey.World);
    }

    /// <summary>
    /// No action of a fight gets through, whatever button it has. On Enter and Space the list wins, and the left button
    /// of the mouse only points.
    /// </summary>
    [Fact]
    public void Hands_OnEveryButton_NeverReachTheWorld()
    {
        foreach (ControlAction hand in new[] { ControlAction.RightHand, ControlAction.LeftHand,
            ControlAction.HeavyBlow, ControlAction.Shove, ControlAction.CancelShot })
        {
            foreach (int button in new[] { (int)'F', ControlButton.Enter, ControlButton.Space, ControlButton.UpArrow })
            {
                TargetKeys.Of(key: (button, button), pressed: true, echo: false, bindings: Bound(action: hand,
                        button: button)).ShouldBe(expected: button switch
                        {
                            'F' => TargetKey.Taken,
                            ControlButton.UpArrow => TargetKey.Up,
                            _ => TargetKey.Choose,
                        });
            }

            foreach (int button in ControlButton.Mouse)
            {
                TargetKeys.OfMouse(button: button, pressed: true, bindings: Bound(action: hand, button: button))
                        .ShouldBe(expected: button == ControlButton.LeftMouse ? TargetKey.Point : TargetKey.Taken);
            }
        }
    }

    /// <summary>A button of the mouse does what its action does, and the left one only points.</summary>
    [Theory]
    [InlineData("Interact", "Choose")]
    [InlineData("MoveLeft", "World")]
    [InlineData("MoveRight", "World")]
    [InlineData("Inventory", "Taken")]
    [InlineData("Map", "Taken")]
    public void Mouse_FollowsTheBinding(string name, string meaning)
    {
        ControlAction action = Enum.Parse<ControlAction>(value: name);
        ControlBindings bindings = Bound(action: action, button: ControlButton.FourthMouse);
        TargetKeys.OfMouse(button: ControlButton.FourthMouse, pressed: true, bindings: bindings).ToString()
                .ShouldBe(expected: meaning);
        TargetKeys.OfMouse(button: ControlButton.FourthMouse, pressed: false, bindings: bindings)
                .ShouldBe(expected: TargetKey.World);
        TargetKeys.OfMouse(button: ControlButton.LeftMouse, pressed: true, bindings: Bound(action: action,
                button: ControlButton.LeftMouse)).ShouldBe(expected: TargetKey.Point);
    }

    /// <summary>
    /// The engine sends one notch of the wheel as a press and a release. It scrolls one row, and the world gets
    /// neither.
    /// </summary>
    [Theory]
    [InlineData(ControlButton.WheelUp, "ScrollUp")]
    [InlineData(ControlButton.WheelDown, "ScrollDown")]
    public void Wheel_OneNotch_ScrollsOneRow(int button, string meaning)
    {
        ControlBindings bindings = new ControlSettings().Current;
        TargetKeys.OfMouse(button: button, pressed: true, bindings: bindings).ToString().ShouldBe(expected: meaning);
        TargetKeys.OfMouse(button: button, pressed: false, bindings: bindings).ShouldBe(expected: TargetKey.Taken);
    }

    /// <summary>The list follows the key that Interact has now.</summary>
    [Fact]
    public void Interact_OnAnotherKey_ChoosesWithThatKey()
    {
        ControlBindings bindings = Bound(action: ControlAction.Interact, button: 'F');
        TargetKeys.Of(key: ('F', 'F'), pressed: true, echo: false, bindings: bindings)
                .ShouldBe(expected: TargetKey.Choose);
        TargetKeys.Of(key: ('E', 'E'), pressed: true, echo: false, bindings: bindings)
                .ShouldBe(expected: TargetKey.Taken);
    }

    /// <summary>
    /// A bow that either hand holds drawn is let down when the list opens. The release that follows shoots nothing, and
    /// a new press of a direction moves the survivor with the list open.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Open_DrawnBow_IsLetDownAndDoesNotShoot(bool right)
    {
        int button = right ? ControlButton.LeftMouse : ControlButton.RightMouse;
        ControlAction hand = right ? ControlAction.RightHand : ControlAction.LeftHand;
        var input = new FoundationInput();
        var hands = new FoundationHandsInput();
        EquipmentProjectionSubject archer = Archer(right: right);
        CampaignWorkspace workspace = Workspace(panels: new TargetRecording(), world: Beside(), send: Never);
        (string kind, string? hand, (decimal x, decimal y)? aim)? sent = null;
        void Step()
        {
            bool covered = workspace.CapturesWorld;
            input.SetScreen(open: covered);
            input.SetContext(gameplay: !covered);
            sent = (input.Gameplay ? hands.Hold(right: right, held: input.Held(action: hand), aim: (100, 200),
                    actor: archer, elapsed: 0, now: 100) : hands.Cancel()) ?? sent;
        }

        workspace.Changed = Step;
        input.Mouse(pressed: true, button: button);
        _ = hands.Press(right: right, aim: (100, 200), actor: archer, now: 0);
        Step();
        (hands.Drawing, sent).ShouldBe(expected: (true, null));
        _ = workspace.Handle(command: Command.Interact);
        (workspace.Choice.Open, hands.Drawing, sent).ShouldBe(expected: (true, false, ("draw", null, null)));
        sent = null;
        input.Mouse(pressed: false, button: button);
        Step();
        sent.ShouldBeNull(customMessage: "the release shoots nothing");
        input.Set(key: 'D', pressed: true);
        input.Direction.ShouldBe(expected: 1);
    }

    private static ControlBindings Bound(ControlAction action, int button)
    {
        var settings = new ControlSettings();
        _ = settings.Assign(action: action, field: ControlField.Primary, code: button);
        settings.Current.InWorld(code: button).ShouldBe(expected: action);
        return settings.Current;
    }

    private static EquipmentProjectionSubject Archer(bool right)
    {
        (string bow, string arrows) = ("IT-07", "IT-02");
        return new EquipmentProjectionSubject(id: Owner, body: "CH-01", at: (0, 0), facing: 1,
                layers: [new EquipmentProjectionLayer(slot: "left", item: right ? arrows : bow, broken: false),
                    new EquipmentProjectionLayer(slot: "right", item: right ? bow : arrows, broken: false)],
                crowned: false, hostile: false, movement: "idle", strikeAt: null, strikeUntil: null, arrowReady: true);
    }
}

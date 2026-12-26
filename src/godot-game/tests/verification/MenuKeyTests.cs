using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Controls;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves who gets a key that works inside menus when the player gave it to an action too: the open screen, the card of
/// a player who watches, or the world.
/// </summary>
[Trait("Tier", "1")]
public sealed class MenuKeyTests
{
    /// <summary>The list has Tab, the four arrows, both Enter keys and Space, and an action can have each of them.
    /// </summary>
    [Fact]
    public void MenuKeys_List_HasEveryKeyOfAScreen()
    {
        ControlButton.MenuKeys.ShouldBe(expected: [4_194_306, 4_194_320, 4_194_322, 4_194_319, 4_194_321, 4_194_309,
            4_194_310, 32]);
        ControlButton.MenuKeys.ShouldAllBe(elementPredicate: key => ControlButton.Assignable(code: key));
    }

    /// <summary>
    /// The defeat screen, the open map and an open panel get every menu key, whichever action has it. Only the key of
    /// the map goes past the open map, which it closes. A key that no menu uses goes to its action everywhere.
    /// </summary>
    [Theory]
    [InlineData("defeat")]
    [InlineData("map")]
    [InlineData("panel")]
    public void MenuKey_OpenScreen_BelongsToTheScreen(string screen)
    {
        CampaignWorkspace workspace = Workspace(screen: screen);
        foreach (ControlAction action in new[] { ControlAction.Interact, ControlAction.Inventory, ControlAction.Map })
        {
            foreach (int key in ControlButton.MenuKeys)
            {
                FoundationInput input = With(action: action, key: key);
                KeyOwner expected = screen is "map" && action is ControlAction.Map ? KeyOwner.World : KeyOwner.Screen;
                Owner(input: input, workspace: workspace, key: key).ShouldBe(expected: expected,
                        customMessage: action + " " + key);
            }

            Owner(input: With(action: action, key: 'K'), workspace: workspace, key: 'K').ShouldBe(
                    expected: KeyOwner.World);
        }
    }

    /// <summary>In the open world a menu key does its action, also beside the victory card.</summary>
    [Theory]
    [InlineData("play")]
    [InlineData("victory")]
    public void MenuKey_OpenWorld_DoesItsAction(string screen)
    {
        CampaignWorkspace workspace = Workspace(screen: screen);
        foreach (int key in ControlButton.MenuKeys)
        {
            Owner(input: With(action: ControlAction.Map, key: key), workspace: workspace, key: key).ShouldBe(
                    expected: KeyOwner.World);
        }
    }

    /// <summary>
    /// The card of a watching player gets the menu keys, unless a control outside the card has the focus. Every other
    /// key of the map opens the map, and so does a menu key while such a control has the focus.
    /// </summary>
    [Fact]
    public void MenuKey_SpectatorCard_PressesItsButton()
    {
        CampaignWorkspace workspace = Workspace(screen: "play");
        foreach (int key in ControlButton.MenuKeys)
        {
            FoundationInput input = With(action: ControlAction.Map, key: key);
            Owner(input: input, workspace: workspace, key: key, card: true).ShouldBe(expected: KeyOwner.Screen);
            Owner(input: input, workspace: workspace, key: key, card: false).ShouldBe(expected: KeyOwner.World);
            Owner(input: input, workspace: workspace, key: 'M', card: true).ShouldBe(expected: KeyOwner.World);
        }
    }

    /// <summary>
    /// A key that was down while a screen opened is used up until its release. The release itself reaches the screen,
    /// and the next press works.
    /// </summary>
    [Fact]
    public void MenuKey_HeldWhileAScreenOpened_StartsNothing()
    {
        CampaignWorkspace workspace = Workspace(screen: "panel");
        foreach (int key in ControlButton.MenuKeys)
        {
            FoundationInput input = With(action: ControlAction.Inventory, key: key);
            input.SetContext(gameplay: false);
            input.Set(key: key, pressed: true);
            input.SetScreen(open: false);
            Owner(input: input, workspace: workspace, key: key).ShouldBe(expected: KeyOwner.Screen);
            input.SetScreen(open: true);
            Owner(input: input, workspace: workspace, key: key).ShouldBe(expected: KeyOwner.Nobody);
            input.Owner(key: (key, key), screen: false, map: false, card: true).ShouldBe(expected: KeyOwner.Nobody);
            input.Set(key: key, pressed: false);
            Owner(input: input, workspace: workspace, key: key).ShouldBe(expected: KeyOwner.Screen);
            input.Set(key: key, pressed: true);
            Owner(input: input, workspace: workspace, key: key).ShouldBe(expected: KeyOwner.Screen);
        }
    }

    /// <summary>The controls of a screen read the label of a key, and an action has its place on the keyboard.
    /// </summary>
    [Fact]
    public void MenuKey_OtherLabelAndPlace_GoesByTheLabel()
    {
        FoundationInput input = With(action: ControlAction.Map, key: 'K');
        input.Owner(key: (ControlButton.Enter, 'K'), screen: true, map: false, card: false).ShouldBe(
                expected: KeyOwner.Screen);
        input.Owner(key: (ControlButton.Enter, 'K'), screen: true, map: true, card: false).ShouldBe(
                expected: KeyOwner.World);
        input.Owner(key: ('K', ControlButton.Enter), screen: true, map: false, card: false).ShouldBe(
                expected: KeyOwner.World);
    }

    private static KeyOwner Owner(FoundationInput input, CampaignWorkspace workspace, int key,
            bool card = false)
    {
        return input.Owner(key: (key, key), screen: workspace.CapturesWorld, map: workspace.MapOpen, card: card);
    }

    private static FoundationInput With(ControlAction action, int key)
    {
        var settings = new ControlSettings();
        _ = settings.Assign(action: action, field: ControlField.Secondary, code: key);
        return new FoundationInput(controls: settings);
    }

    private static CampaignWorkspace Workspace(string screen)
    {
        var workspace = new CampaignWorkspace(panels: new Panel { CapturesWorld = screen is "panel" },
                interrupt: () => { });
        workspace.Observe(frame: new CampaignViewFrame
        {
            Connected = true,
            Survivor = "survivor-01",
            Generation = 1,
            World = new CampaignWorld
            {
                Exists = true,
                Defeated = screen is "defeat",
                VictoryShown = screen is "victory",
            },
        });
        if (screen is "map")
        {
            _ = workspace.Handle(command: InputWorkspaceCommand.Map);
        }

        return workspace;
    }

    private sealed class Panel : IInputWorkspace
    {
        public bool CapturesWorld { get; init; }

        public bool Handle(InputWorkspaceCommand command)
        {
            return CapturesWorld;
        }
    }
}

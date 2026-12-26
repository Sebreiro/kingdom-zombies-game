using System.Collections.Generic;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a window which builds its controls again for new data loses no press: it waits while the player holds a
/// control, and for nothing else.
/// </summary>
[Trait("Tier", "1")]
public sealed class HeldPressTests
{
    /// <summary>
    /// Data arrive in the frame after a press and again before the release. The control that got the press also gets
    /// the release and acts once, and the first frame after it shows the data.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Press_DataWhileHeld_ActsOnce(bool mouse)
    {
        var window = new Window();
        HeldPressInput input = mouse ? HeldPressInput.Mouse : HeldPressInput.Accept;
        window.Down(input: input);
        for (int version = 1; version <= 3; version++)
        {
            window.Arrived = version;
            window.Frame();
            window.Shown.ShouldBe(expected: 0);
        }

        window.Up(input: input);
        window.Acted.ShouldBe(expected: 1);
        window.Frame();
        window.Shown.ShouldBe(expected: 3);

        window.Down(input: input);
        window.Up(input: input);
        window.Acted.ShouldBe(expected: 2);
    }

    /// <summary>Without a press, or with a key that was down before the window opened, data show at once.</summary>
    [Fact]
    public void Data_NothingPressed_ShowAtOnce()
    {
        var window = new Window { Arrived = 1 };
        window.Frame();
        window.Shown.ShouldBe(expected: 1);
        window.HoldElsewhere(input: HeldPressInput.Accept);
        window.Arrived = 2;
        window.Frame();
        window.Shown.ShouldBe(expected: 2);
    }

    /// <summary>
    /// A press whose release never comes keeps nothing: the game lost the focus, or another window took the release.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Release_NeverComes_ShowsTheData(bool focusLost)
    {
        var window = new Window();
        window.Down(input: HeldPressInput.Mouse);
        window.Arrived = 1;
        window.Frame();
        window.Shown.ShouldBe(expected: 0);
        if (focusLost)
        {
            window.Hold.End();
        }
        else
        {
            window.ReleaseElsewhere(input: HeldPressInput.Mouse);
        }

        window.Frame();
        window.Shown.ShouldBe(expected: 1);
        window.HoldElsewhere(input: HeldPressInput.Mouse);
        window.Arrived = 2;
        window.Frame();
        window.Shown.ShouldBe(expected: 2, customMessage: "the old press is over");
    }

    /// <summary>A drag of an item or a bag window goes on over new controls, so it never waits.</summary>
    [Fact]
    public void Drag_WhileHeld_ShowsTheData()
    {
        var window = new Window { Dragging = true };
        window.Down(input: HeldPressInput.Mouse);
        window.Arrived = 1;
        window.Frame();
        window.Shown.ShouldBe(expected: 1);
    }

    /// <summary>A press that acts while it is still down, like a click with Ctrl, shows its own change.</summary>
    [Fact]
    public void Press_ActsBeforeTheRelease_ShowsItsChange()
    {
        var window = new Window();
        window.Down(input: HeldPressInput.Mouse);
        window.Hold.End();
        for (int version = 1; version <= 2; version++)
        {
            window.Arrived = version;
            window.Frame();
            window.Shown.ShouldBe(expected: version);
        }
    }

    /// <summary>
    /// The rows of the site list stay while a press is held and other sites or labels arrive. After the release, or
    /// without a press, the list shows them.
    /// </summary>
    [Fact]
    public void SiteList_PressHeld_KeepsItsRows()
    {
        var window = new Window();
        window.Down(input: HeldPressInput.Mouse);
        FoundationCampSites.KeepsChoices(drawn: "tower-1", shown: "tower-1\ntower-2",
                held: window.Hold.Waits(dragging: false)).ShouldBeTrue();
        window.Up(input: HeldPressInput.Mouse);
        FoundationCampSites.KeepsChoices(drawn: "tower-1", shown: "tower-1\ntower-2",
                held: window.Hold.Waits(dragging: false)).ShouldBeFalse();
        FoundationCampSites.KeepsChoices(drawn: "tower-1", shown: "tower-1", held: false).ShouldBeTrue();
        FoundationCampSites.KeepsChoices(drawn: null, shown: "tower-1", held: true).ShouldBeFalse();
    }

    /// <summary>A click while Enter is still down shows what the click did, without the release of Enter.</summary>
    [Fact]
    public void Click_WhileAKeyIsDown_IsTheOneThatCounts()
    {
        var window = new Window();
        window.Down(input: HeldPressInput.Accept);
        window.Down(input: HeldPressInput.Mouse);
        window.Arrived = 1;
        window.Frame();
        window.Shown.ShouldBe(expected: 0);
        window.Up(input: HeldPressInput.Mouse);
        window.Acted.ShouldBe(expected: 1);
        window.Frame();
        window.Shown.ShouldBe(expected: 1);
    }

    /// <summary>
    /// A window with one control, without the engine. As there, a new control never saw the press of the old one, so it
    /// does nothing with the release.
    /// </summary>
    private sealed class Window
    {
        internal Window()
        {
            Hold = new HeldPress(down: _down.Contains);
        }

        internal HeldPress Hold { get; }
        internal bool Dragging { get; init; }
        internal int Arrived { get; set; }
        internal int Shown { get; private set; }
        internal int Acted { get; private set; }

        internal void Down(HeldPressInput input)
        {
            HoldElsewhere(input: input);
            Hold.Begin(input: input);
            _pressed = _control;
        }

        internal void Up(HeldPressInput input)
        {
            ReleaseElsewhere(input: input);
            Acted += _pressed == _control ? 1 : 0;
            _pressed = null;
        }

        /// <summary>Holds an input that this window did not get.</summary>
        internal void HoldElsewhere(HeldPressInput input)
        {
            _ = _down.Add(item: input);
        }

        /// <summary>Lets an input go without a release for this window.</summary>
        internal void ReleaseElsewhere(HeldPressInput input)
        {
            _ = _down.Remove(item: input);
        }

        internal void Frame()
        {
            if (Hold.Waits(dragging: Dragging) || Shown == Arrived)
            {
                return;
            }

            Hold.End();
            Shown = Arrived;
            _control++;
        }

        private readonly HashSet<HeldPressInput> _down = [];
        private int _control;
        private int? _pressed;
    }
}

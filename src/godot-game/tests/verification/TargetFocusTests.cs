using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Campaign;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.TargetWorld;
using Command = KingdomZombies.Foundation.InputWorkspaceCommand;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a key chooses only a target that the player can have meant. When the focus came to its target within
/// half a second after the targets of the open list changed, by itself or with an arrow, the keys wait until the half
/// second after this change is over. A focus that stands on its target answers at once.
/// </summary>
[Trait("Tier", "1")]
public sealed class TargetFocusTests
{
    /// <summary>
    /// The player has the focus on the people and is about to press the key. The last one of them walks away, so the
    /// focus passes to the rally. The key sends no squad. Interact and Enter come on two ways and both obey.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Key_FocusedTargetWent_SendsNoSquad(bool interact)
    {
        int sent = 0;
        bool Send()
        {
            return ++sent > 0;
        }

        CampaignWorkspace workspace = Workspace(panels: new TargetRecording(), world: Build(rally: -9000, nearby:
                [("Npc", "2")]), send: Send);
        _ = workspace.Handle(command: Command.Interact);
        TargetChoice choice = workspace.Choice;
        choice.Rows.Select(selector: row => row.Kind).ShouldBe(expected: [TargetKind.Rally, TargetKind.Nearby]);
        choice.Move(step: 1);
        foreach ((long now, int expected) in new[] { (2000L, 0), (2016, 0), (2499, 0), (2500, 1) })
        {
            See(choice: choice, rows: Rows(world: Build(rally: -9000)), now: now);
            if (interact)
            {
                _ = workspace.Handle(command: Command.Interact);
            }
            else
            {
                _ = choice.Take(find: () => [(TargetKind.Rally, "left.rally", 1)], copy: English, send: Send,
                        use: _ => Never());
            }

            (sent, choice.Open).ShouldBe(expected: (expected, expected == 0), customMessage: "at " + now);
        }
    }

    /// <summary>
    /// Each step is what happens 100 ms after the one before: the new rows, or up or down for an arrow. The first rows
    /// are seen at 0, and the key comes right after the last step.
    /// </summary>
    [Theory]
    [InlineData("a b c", 2, "a b", "-", "the focused target went")]
    [InlineData("a b c", 1, "a c", "-", "the next one takes its place")]
    [InlineData("a b c", 2, "a b,up", "-", "the arrow was counted from the old list")]
    [InlineData("a b c", 1, "a b,down", "-", "another target went, and the arrow lands on the first row")]
    [InlineData("a b c", 1, "a b,down,a b,a b,a b", "-", "400 ms after the change")]
    [InlineData("a b c", 1, "a b,down,a b,a b,a b,a b", "a", "500 ms after the change")]
    [InlineData("a b c", 2, "a b,a b,a b,a b,a b,a b,up", "a", "the arrow comes 500 ms after the change")]
    [InlineData("a b", 1, "n a b,up", "-", "a new target came before the arrow")]
    [InlineData("a b", 1, "b a,down", "-", "the order changed before the arrow")]
    [InlineData("a b", 0, "a,down", "-", "the arrow was for the row that went, and only one is left")]
    [InlineData("a b", 1, "a,up", "-", "the focused target went and only one is left")]
    [InlineData("a b", 1, "a b,up", "a", "the list did not change")]
    [InlineData("a b c", 0, "a b,a b c,a b,a b c", "a", "a target flickers and the focus stands still")]
    [InlineData("a b c", 0, "a b,down,a b c,a b,a b c,a b", "b", "a target flickers on after the arrow")]
    [InlineData("a b c", 2, "up,a b", "b", "the player left the target before it went")]
    [InlineData("a b c", 2, "a b,up,b", "-", "the new target went too")]
    [InlineData("a b c", 1, "a b", "b", "another target went")]
    [InlineData("a b", 1, "n a b", "b", "a new target came")]
    [InlineData("a b", 1, "b a", "b", "the order changed")]
    [InlineData("a b", 1, "a,a b", "-", "the target came back, but the focus is no more on it")]
    [InlineData("a b c", 2, "a b,a b,a b,a b,a", "-", "another one went just before the end of the wait")]
    [InlineData("a b c", 2, "a b,a b,a b,a b,a b", "-", "400 ms")]
    [InlineData("a b c", 2, "a b,a b,a b,a b,a b,a b", "b", "500 ms")]
    [InlineData("a b c", 2, "a b,,a b", "a", "the list closed and opened again")]
    public void Key_AfterSteps_ChoosesOnlyWhatThePlayerFocused(string before, int focus, string steps, string chosen,
            string reason)
    {
        var choice = new TargetChoice();
        choice.Observe(frame: Frame(), rows: []);
        choice.Show(rows: Named(ids: before));
        See(choice: choice, rows: choice.Rows, now: 0);
        choice.Move(step: focus);
        long now = 0;
        foreach (string step in steps.Split(separator: ','))
        {
            now += 100;
            if (step is "up" or "down")
            {
                choice.Move(step: step is "up" ? -1 : 1);
                continue;
            }

            if (!choice.Open)
            {
                choice.Show(rows: Named(ids: step));
            }

            See(choice: choice, rows: step.Length == 0 ? [] : Named(ids: step), now: now);
        }

        bool steady = choice.Sight.Steady;
        (choice.Choose()?.Id ?? "-").ShouldBe(expected: chosen, customMessage: reason);
        steady.ShouldBe(expected: chosen is not "-", customMessage: reason);
        choice.Sight.RefusedKeys.ShouldBe(expected: chosen is "-" ? 1 : 0, customMessage: reason);
    }

    /// <summary>
    /// A press of the mouse that counts puts the focus on its row, so it ends the wait of the keys. Escape closes the
    /// list while the keys wait.
    /// </summary>
    [Fact]
    public void Mouse_OnARowThatStood_ChoosesWhileTheKeysWait()
    {
        foreach (bool closes in new[] { false, true })
        {
            var choice = new TargetChoice();
            choice.Observe(frame: Frame(), rows: []);
            choice.Show(rows: Named(ids: "a b c"));
            See(choice: choice, rows: choice.Rows, now: 0);
            See(choice: choice, rows: Named(ids: "b c"), now: 1000);
            choice.Choose().ShouldBeNull();
            if (closes)
            {
                choice.Close();
                (choice.Open, choice.Sight.Steady, choice.Sight.RefusedKeys).ShouldBe(expected: (false, false, 0));
                continue;
            }

            choice.Point(x: 360, y: 558).ShouldBe(expected: TargetKey.Choose);
            choice.Choose().ShouldNotBeNull().Id.ShouldBe(expected: "c");
        }
    }

    private static ImmutableArray<TargetRow> Named(string ids)
    {
        return [.. ids.Split(separator: ' ').Select(selector: id => new TargetRow { Id = id, Enabled = true })];
    }

    /// <summary>Follows one frame as the panel does.</summary>
    private static void See(TargetChoice choice, ImmutableArray<TargetRow> rows, long now)
    {
        choice.Observe(frame: Frame() with { Now = now }, rows: rows);
        if (choice.Open)
        {
            choice.Sight.See(picture: TargetSightTests.Of(rows: choice.Rows), now: now);
        }
    }
}

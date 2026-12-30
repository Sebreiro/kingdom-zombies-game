using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what the tiles of the hands and of the shove show in a fight, and which notice a refused press gets.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightTileTests
{
    /// <summary>
    /// A heavy blow fills the tile of its hand while it winds up, and then the tile shows the longer wait. The other
    /// tiles stay ready.
    /// </summary>
    [Fact]
    public void HandTile_HeavyBlow_ShowsWindUpThenWait()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        Tile(shown: FightSight.Hud(session: session).LeftTile).ShouldBe(expected: (null, 0, null));
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, hand: CombatHand.Left, heavy: true)
                .Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 100);
        FoundationHudState winding = FightSight.Hud(session: session);
        Tile(shown: winding.LeftTile).ShouldBe(expected: ("hud.slot.heavy", 0, 0.25m));
        Tile(shown: winding.RightTile).ShouldBe(expected: (null, 0, null));
        Tile(shown: winding.ShoveTile).ShouldBe(expected: (null, 0, null));
        session.Step(elapsedMilliseconds: 300);
        session.Step(elapsedMilliseconds: 125);
        Tile(shown: FightSight.Hud(session: session).LeftTile).ShouldBe(expected: (null, 0.5m, null));
        session.Step(elapsedMilliseconds: 525);
        Tile(shown: FightSight.Hud(session: session).LeftTile).ShouldBe(expected: (null, 0, null));
    }

    /// <summary>The tile of the shove shows its wait.</summary>
    [Fact]
    public void ShoveTile_AfterAShove_ShowsItsWait()
    {
        FoundationSession session = Shoved();
        session.Step(elapsedMilliseconds: 225);
        FoundationHudState waiting = FightSight.Hud(session: session);
        Tile(shown: waiting.ShoveTile).ShouldBe(expected: (null, 0.75m, null));
        Tile(shown: waiting.RightTile).ShouldBe(expected: (null, 0, null));
    }

    /// <summary>
    /// All three tiles are shaded with the word of the reason while the survivor staggers or is down. Being down is the
    /// stronger reason, and both hide the waits.
    /// </summary>
    [Fact]
    public void EveryTile_StaggerAndFall_IsShadedWithAWord()
    {
        FoundationSession session = Shoved();
        FightDriver.Stagger(session: session, id: SurvivorsMeleeTests.Owner, milliseconds: 300);
        AllShow(state: FightSight.Hud(session: session), word: HudStateTile.Staggered);
        FightDriver.Throw(session: session, id: SurvivorsMeleeTests.Owner);
        FoundationHudState down = FightSight.Hud(session: session);
        (HudStateTile.Staggered, HudStateTile.Down).ShouldBe(expected: ("hud.slot.staggered", "hud.slot.down"));
        AllShow(state: down, word: HudStateTile.Down);
        down.Fight.HeldUntil.ShouldBe(expected: 1400);
        session.Step(elapsedMilliseconds: 1400);
        Tile(shown: FightSight.Hud(session: session).ShoveTile).ShouldBe(expected: (null, 0, null));
    }

    /// <summary>
    /// A refusal gets the reason of the survivor when it staggers or is down, and otherwise the text of the answer. A
    /// lasting reason, such as missing stamina, keeps its own text. The notice marks the part that was asked for.
    /// </summary>
    [Fact]
    public void Notice_RefusedPress_NamesTheReason()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        HudStateFight ready = FightSight.Hud(session: session).Fight;
        Notice(fight: ready, kind: "attack", status: "Cooldown").ShouldBe(expected: ("Attack cooling down.",
                HudNoticePart.Hands));
        Notice(fight: ready, kind: "attack", status: "Rejected").ShouldBeNull();
        FightDriver.Stagger(session: session, id: SurvivorsMeleeTests.Owner, milliseconds: 300);
        HudStateFight shaken = FightSight.Hud(session: session).Fight;
        Notice(fight: shaken, kind: "attack", status: "Cooldown").ShouldBe(expected: ("Staggered. Wait a moment.",
                HudNoticePart.Hands));
        Notice(fight: shaken, kind: "shove", status: "Cooldown").ShouldBe(expected: ("Staggered. Wait a moment.",
                HudNoticePart.Shove));
        Notice(fight: shaken, kind: "shove", status: "InsufficientStamina").ShouldBe(expected: (
                "Not enough stamina to shove.", HudNoticePart.Shove));
        Notice(fight: shaken, kind: "food", status: "Rejected").ShouldBeNull();
        FightDriver.Throw(session: session, id: SurvivorsMeleeTests.Owner);
        FoundationHudState down = FightSight.Hud(session: session);
        foreach ((string kind, HudNoticePart part) in new[] { ("attack", HudNoticePart.Hands),
            ("shove", HudNoticePart.Shove), ("food", HudNoticePart.None) })
        {
            Notice(fight: down.Fight, kind: kind, status: "Rejected").ShouldBe(expected: (
                    "Knocked down. Wait until you stand.", part));
        }

        down.RefusedTiles(part: HudNoticePart.Shove, hand: null).ShouldBe(expected: (false, false, true));
        down.RefusedTiles(part: HudNoticePart.Hands, hand: "left").ShouldBe(expected: (true, false, false));
    }

    /// <summary>
    /// The notice keeps its first text while it shows, and asks again while it has none, because the state of a guest
    /// can come after the answer.
    /// </summary>
    [Fact]
    public void Notice_WhileItShows_KeepsItsText()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        HudStateFight ready = FightSight.Hud(session: session).Fight;
        FightDriver.Throw(session: session, id: SurvivorsMeleeTests.Owner);
        HudStateFight down = FightSight.Hud(session: session).Fight;
        var notice = new HudNotice();
        notice.Read(fight: ready, refused: (1, "attack", "Rejected", "left")).ShouldBeNull();
        notice.Read(fight: down, refused: (1, "attack", "Rejected", "left")).ShouldBe(
                expected: ("hud.blocked.down", HudNoticePart.Hands));
        notice.Read(fight: ready, refused: (1, "attack", "Rejected", "left")).ShouldBe(
                expected: ("hud.blocked.down", HudNoticePart.Hands));
        notice.Read(fight: ready, refused: (2, "attack", "Rejected", "left")).ShouldBeNull();
    }

    /// <summary>A press while the survivor is down is refused without a text, and the HUD gets it to say why.</summary>
    [Fact]
    public void Refusal_WhileDown_ReachesTheHud()
    {
        var room = new SurvivorsPublicationTests.Room();
        FightDriver.Throw(session: SurvivorsPublicationTests.Session(coordinator: room.Host),
                id: room.Host.LocalRunControl.ShouldNotBeNull().survivorId);
        foreach ((string kind, object request) in new (string, object)[] {
            ("attack", new { AimX = 0, AimY = 0, Hand = "right" }), ("shove", new { AimX = 0, AimY = 0 }) })
        {
            room.Host.SubmitRunAction(kind: kind, request: JsonSerializer.SerializeToElement(value: request))
                    .ShouldNotBeNull().status.ShouldBe(expected: "Rejected");
            (_, _, string told, string status, string? hand) = room.Host.ActionHudFeedback.ShouldNotBeNull();
            (told, status, hand).ShouldBe(expected: (kind, "Rejected", kind is "attack" ? "right" : null));
        }
    }

    /// <summary>Gets the words of a notice as the player reads them, and the part that it marks.</summary>
    private static (string text, HudNoticePart part)? Notice(HudStateFight fight, string kind, string status)
    {
        return HudNotices.For(fight: fight, kind: kind, status: status) is { } notice
                ? (CampClockTests.Copy().Text(id: notice.key), notice.part) : null;
    }

    private static FoundationSession Shoved()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.Shove(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: new CombatAim(x: 100_000,
                y: SurvivorsMeleeTests.LevelAim)).Status.ShouldBe(expected: CombatStatus.Accepted);
        return session;
    }

    private static (string? word, decimal shade, decimal? charge) Tile(HudStateTile shown)
    {
        return (shown.Word, shown.Shade, shown.Charge);
    }

    private static void AllShow(FoundationHudState state, string word)
    {
        foreach (HudStateTile tile in new[] { state.LeftTile, state.RightTile, state.ShoveTile })
        {
            Tile(shown: tile).ShouldBe(expected: (word, 1, null));
        }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that everybody sees the fight of a character that is no zombie, that the player gets the waits of the own
/// survivor and nobody else does, and that a guest can ask for a heavy blow and a shove.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightViewTests
{
    /// <summary>
    /// The row of the hit body has the time, the kind of the weapon, the side, the effect, the way in tenths of a unit
    /// and the number of the hit.
    /// </summary>
    [Theory]
    [InlineData(null, "punch", "none", 0)]
    [InlineData("IT-03", "thrust", "none", 0)]
    [InlineData("IT-04", "swing", "stagger", 4)]
    [InlineData("IT-06", "swing", "stagger", 8)]
    public void Hit_OfEachWeapon_ShowsOnTheRow(string? weapon, string kind, string effect, int push)
    {
        FoundationSession session = Facing();
        if (weapon is not null)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: weapon, slot: "right-hand");
        }

        FightSight.Seen(session: session, id: Enemy).Hit.ShouldBeNull();
        Attack(session: session, sequence: 1);
        FightSight.Seen(session: session, id: Enemy).Hit.ShouldBe(expected: new EquipmentProjectionHit
        {
            At = 0,
            Kind = kind,
            Heavy = false,
            Side = -1,
            Effect = effect,
            Push = push,
            Number = 1,
        });
        FightSight.Seen(session: session, id: Person).Hit.ShouldBeNull();
    }

    /// <summary>A hit shows for less than one second.</summary>
    [Fact]
    public void Hit_AfterASecond_IsGone()
    {
        FoundationSession session = Facing();
        Attack(session: session, sequence: 1);
        session.Step(elapsedMilliseconds: 999);
        FightSight.Seen(session: session, id: Enemy).Hit.ShouldNotBeNull().At.ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 1);
        FightSight.Seen(session: session, id: Enemy).Hit.ShouldBeNull();
    }

    /// <summary>
    /// A second hit at the same moment has the same time and another number, so a machine that showed the first one
    /// knows that one is new, and one that showed none before both knows of two.
    /// </summary>
    [Fact]
    public void Hit_NewOne_IsToldByItsNumber()
    {
        FoundationSession session = Facing();
        Attack(session: session, sequence: 1);
        EquipmentProjectionHit first = FightSight.Seen(session: session, id: Enemy).Hit.ShouldNotBeNull();
        first.After(shown: null).ShouldBe(expected: 1);
        FightSight.Seen(session: session, id: Enemy).Hit.ShouldNotBeNull().After(shown: first.Number).ShouldBe(
                expected: 0);
        Attack(session: session, sequence: 2, hand: CombatHand.Left);
        EquipmentProjectionHit second = FightSight.Seen(session: session, id: Enemy).Hit.ShouldNotBeNull();
        (second.At, second.Number, second.After(shown: first.Number)).ShouldBe(expected: (first.At, 2, 1));
        session.Step(elapsedMilliseconds: 700);
        Attack(session: session, sequence: 3);
        Attack(session: session, sequence: 4, hand: CombatHand.Left);
        EquipmentProjectionHit last = FightSight.Seen(session: session, id: Enemy).Hit.ShouldNotBeNull();
        (last.At, last.After(shown: second.Number), last.After(shown: 9)).ShouldBe(expected: (700, 2, 1));
    }

    /// <summary>
    /// A heavy blow shows its hand, its beginning and its landing time from the beginning until its hand is ready. The
    /// strike of the other hand meanwhile is a normal one and hides nothing.
    /// </summary>
    [Fact]
    public void HeavyBlow_ShowsFromItsBeginningUntilItsHandIsReady()
    {
        FoundationSession session = Facing();
        Attack(session: session, sequence: 1, heavy: true);
        var blow = new EquipmentProjectionWindUp { At = 0, LandsAt = 400, Hand = "right" };
        EquipmentProjectionSubject seen = FightSight.Seen(session: session, id: Person);
        (seen.WindUp, seen.StrikeHeavy, seen.StrikeHand).ShouldBe(expected: (blow, true, "right"));
        session.Step(elapsedMilliseconds: 100);
        Attack(session: session, sequence: 2, hand: CombatHand.Left);
        seen = FightSight.Seen(session: session, id: Person);
        (seen.WindUp, seen.StrikeHeavy, seen.StrikeHand).ShouldBe(expected: (blow, false, "left"));
        session.Step(elapsedMilliseconds: 300);
        FightSight.Seen(session: session, id: Person).WindUp.ShouldBe(expected: blow);
        EquipmentProjectionHit hit = FightSight.Seen(session: session, id: Enemy).Hit.ShouldNotBeNull();
        (hit.At, hit.Kind, hit.Heavy, hit.Number).ShouldBe(expected: (400, "punch", true, 2));
        session.Step(elapsedMilliseconds: 649);
        FightSight.Seen(session: session, id: Person).WindUp.ShouldBe(expected: blow);
        session.Step(elapsedMilliseconds: 1);
        FightSight.Seen(session: session, id: Person).WindUp.ShouldBeNull();
    }

    /// <summary>
    /// A cancelled heavy blow is gone at once, before and after its time. The strike that it began still says that it
    /// was heavy, so nobody shows it as a normal one. A new blow does not bring the old one back.
    /// </summary>
    [Fact]
    public void HeavyBlow_ThatIsCancelled_StopsShowing()
    {
        FoundationSession session = Facing();
        Attack(session: session, sequence: 1, heavy: true);
        session.Step(elapsedMilliseconds: 400);
        session.Step(elapsedMilliseconds: 650);
        Attack(session: session, sequence: 2, heavy: true);
        FightSight.Seen(session: session, id: Person).WindUp.ShouldNotBeNull().LandsAt.ShouldBe(expected: 1450);
        session.Step(elapsedMilliseconds: 50);
        FightDriver.Stagger(session: session, id: Person, milliseconds: 100);
        foreach (int wait in new[] { 0, 100, 300 })
        {
            session.Step(elapsedMilliseconds: wait);
            EquipmentProjectionSubject seen = FightSight.Seen(session: session, id: Person);
            (seen.WindUp, seen.StrikeAt, seen.StrikeHeavy).ShouldBe(expected: (null, 1050, true));
        }
    }

    /// <summary>
    /// The kick of a survivor shows until it can kick again, and the kicked body has a hit of its own kind without the
    /// loss of health.
    /// </summary>
    [Fact]
    public void Shove_ShowsOnBothRows()
    {
        FoundationSession session = Facing();
        FightSight.Seen(session: session, id: Person).ShoveAt.ShouldBeNull();
        Shove(session: session);
        FightSight.Seen(session: session, id: Person).ShoveAt.ShouldBe(expected: 0);
        EquipmentProjectionSubject kicked = FightSight.Seen(session: session, id: Enemy);
        kicked.FlinchAt.ShouldBeNull();
        EquipmentProjectionHit hit = kicked.Hit.ShouldNotBeNull();
        (hit.Kind, hit.Effect, hit.Push, hit.Side).ShouldBe(expected: ("kick", "stagger", 12, -1));
        session.Step(elapsedMilliseconds: 899);
        FightSight.Seen(session: session, id: Person).ShoveAt.ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 1);
        FightSight.Seen(session: session, id: Person).ShoveAt.ShouldBeNull();
    }

    /// <summary>
    /// A body that is thrown down shows when it fell, when it acts again and from which side the blow came. A hit from
    /// the other side on the lying body changes the last hit and not the fall.
    /// </summary>
    [Fact]
    public void Fall_KeepsItsSideUntilTheBodyActs()
    {
        FoundationSession session = Facing();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        Attack(session: session, sequence: 1, heavy: true);
        session.Step(elapsedMilliseconds: 400);
        var fall = new EquipmentProjectionFall { At = 400, Until = 1800, Side = -1 };
        EquipmentProjectionSubject thrown = FightSight.Seen(session: session, id: Enemy);
        (thrown.Fall, thrown.Hit?.Effect).ShouldBe(expected: (fall, "down"));
        session.Step(elapsedMilliseconds: 100);
        FightDriver.Change(session: session, id: Enemy, edit: row => RunImpact.Noted(survivor: row, hit: new BodyHit(
                at: 500, by: RunImpact.Arrow, side: 1, effect: HitEffect.None, push: 0)));
        EquipmentProjectionSubject shot = FightSight.Seen(session: session, id: Enemy);
        (shot.Fall, shot.Hit?.Kind, shot.Hit?.Side).ShouldBe(expected: (fall, "arrow", 1));
        session.Step(elapsedMilliseconds: 1299);
        FightSight.Seen(session: session, id: Enemy).Fall.ShouldBe(expected: fall);
        session.Step(elapsedMilliseconds: 1);
        FightSight.Seen(session: session, id: Enemy).Fall.ShouldBeNull();
    }

    /// <summary>At exactly 35 percent of the highest health a survivor looks hurt, and above it does not.</summary>
    [Theory]
    [InlineData(99, false)]
    [InlineData(35.01, false)]
    [InlineData(35, true)]
    [InlineData(0.01, true)]
    public void Hurt_BeginsAtItsShareOfTheHealth(double health, bool hurt)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.TryUpdateVitals(survivorId: Person, health: (decimal)health, stamina: 100).ShouldBeTrue();
        FightSight.Seen(session: session, id: Person).Hurt.ShouldBe(expected: hurt);
    }

    /// <summary>
    /// The public world names none of the waits of a player, and the status of a guest tells of its own survivor only.
    /// </summary>
    [Fact]
    public void Waits_OfAPlayer_StayPrivate()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: room.Host);
        string mine = room.Host.LocalRunControl.ShouldNotBeNull().survivorId;
        Ask(coordinator: room.Host, kind: "shove", request: new { AimX = 0, AimY = 0 }).ShouldBe(expected: "Accepted");
        FightDriver.Stagger(session: session, id: mine, milliseconds: 5000);
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        string world = guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull().GetRawText();
        foreach (string name in new[] { "Stagger", "ShoveReady", "HeavyLands", "DownUntil", "Stamina" })
        {
            world.ShouldNotContain(expected: "\"" + name);
        }

        JsonElement status = guest.ReadRunRender().ShouldNotBeNull().Views.Single(predicate: view =>
                view.Key is "status").Value.Header.GetProperty(propertyName: "Hud");
        foreach (string name in new[] { "StaggerUntil", "ShoveAt", "ShoveReady" })
        {
            status.GetProperty(propertyName: name).ValueKind.ShouldBe(expected: JsonValueKind.Null);
        }
    }

    /// <summary>
    /// The own HUD has the hand and the landing time of the heavy blow and how much of its wind-up and of its longer
    /// wait is left. A cancelled blow leaves only the wait.
    /// </summary>
    [Fact]
    public void Hud_HeavyBlow_HasItsWindUpAndItsWait()
    {
        FoundationSession session = Facing();
        HudStateFight rest = FightSight.Hud(session: session).Fight;
        (rest.Heavy, rest.LeftWindUp, rest.RightWindUp, rest.Held).ShouldBe(expected: (null, 0, 0, false));
        Attack(session: session, sequence: 1, hand: CombatHand.Left, heavy: true);
        session.Step(elapsedMilliseconds: 100);
        FoundationHudState winding = FightSight.Hud(session: session);
        (winding.Fight.Heavy, winding.Fight.LeftWindUp, winding.Fight.RightWindUp).ShouldBe(
                expected: (("left", 400), 0.75m, 0));
        (winding.LeftStrike, winding.LeftShade, winding.RightShade).ShouldBe(expected: ((0, 1050), 950m / 1050, 0));
        FightDriver.Stagger(session: session, id: Person, milliseconds: 100);
        FoundationHudState cancelled = FightSight.Hud(session: session);
        (cancelled.Fight.Heavy, cancelled.Fight.LeftWindUp, cancelled.LeftStrike).ShouldBe(
                expected: (null, 0, (0, 1050)));
    }

    /// <summary>
    /// The own HUD has the end of a stagger, the times of a fall and the wait of the shove, and the first two are gone
    /// when they are over.
    /// </summary>
    [Fact]
    public void Hud_StaggerFallAndShove_HaveTheirEnds()
    {
        FoundationSession session = Facing();
        Shove(session: session);
        FightDriver.Stagger(session: session, id: Person, milliseconds: 300);
        session.Step(elapsedMilliseconds: 225);
        HudStateFight shaken = FightSight.Hud(session: session).Fight;
        (shaken.StaggerUntil, shaken.Fall, shaken.Held).ShouldBe(expected: (300, null, true));
        (shaken.Shove, shaken.ShoveShade).ShouldBe(expected: ((0, 900), 0.75m));
        session.Step(elapsedMilliseconds: 75);
        HudStateFight free = FightSight.Hud(session: session).Fight;
        (free.StaggerUntil, free.Held).ShouldBe(expected: (null, false));
        FightDriver.Throw(session: session, id: Person);
        HudStateFight down = FightSight.Hud(session: session).Fight;
        (down.Fall, down.Held).ShouldBe(expected: ((300, 1700), true));
        session.Step(elapsedMilliseconds: 1400);
        HudStateFight up = FightSight.Hud(session: session).Fight;
        (up.Fall, up.Held, up.ShoveShade).ShouldBe(expected: (null, false, 0));
    }

    /// <summary>A status with a wrong or half member of a fight, or without one, is refused.</summary>
    [Theory]
    [InlineData("HeavyHand", "\"right\"", true)]
    [InlineData("HeavyHand", "\"both\"", false)]
    [InlineData("HeavyHand", "1", false)]
    [InlineData("HeavyHand", "null", false)]
    [InlineData("HeavyLands", "0.5", true)]
    [InlineData("HeavyLands", "-1", false)]
    [InlineData("HeavyLands", "null", false)]
    [InlineData("ShoveReady", "null", false)]
    [InlineData("ShoveAt", "\"0\"", false)]
    [InlineData("DownAt", "5", false)]
    [InlineData("DownUntil", "5", false)]
    [InlineData("StaggerUntil", "5", true)]
    [InlineData("StaggerUntil", "true", false)]
    public void Status_ForgedFight_IsAcceptedOnlyWhenItCanBeTrue(string field, string value, bool valid)
    {
        ProtocolScope.ValidScopeBody(frame: Status(edit: hud => hud[field] = JsonNode.Parse(json: value))).ShouldBe(
                expected: valid);
        Should.Throw<InvalidDataException>(actual: () => ProtocolScope.ValidScopeBody(frame: Status(edit: hud =>
                hud.Remove(propertyName: field).ShouldBeTrue()))).Message.ShouldBe(expected: "WIRE_SHAPE");
    }

    /// <summary>
    /// A row whose hit, fall or blow lacks a member or has one too many does not have its shape, and one with a value
    /// that cannot be true is not drawn.
    /// </summary>
    [Theory]
    [InlineData("Hit", "{\"At\":0}", "WIRE_SHAPE")]
    [InlineData("Hit", "5", "WIRE_OBJECT")]
    [InlineData("Hit/More", "1", "WIRE_SHAPE")]
    [InlineData("Hit/Kind", "\"bite\"", "RUN_APPEARANCE_ACTOR")]
    [InlineData("Hit/Effect", "\"Down\"", "RUN_APPEARANCE_ACTOR")]
    [InlineData("Hit/Side", "0", "RUN_APPEARANCE_ACTOR")]
    [InlineData("Hit/Push", "-1", "RUN_APPEARANCE_ACTOR")]
    [InlineData("Hit/Number", "0", "RUN_APPEARANCE_ACTOR")]
    [InlineData("Hit/Heavy", "1", "RUN_APPEARANCE_ACTOR")]
    [InlineData("Fall/More", "1", "WIRE_SHAPE")]
    [InlineData("Fall/Until", "400", "RUN_APPEARANCE_ACTOR")]
    [InlineData("Fall/Side", "2", "RUN_APPEARANCE_ACTOR")]
    [InlineData("WindUp", "{\"Hand\":\"left\",\"At\":0}", "WIRE_SHAPE")]
    [InlineData("WindUp", "{\"Hand\":\"left\",\"At\":5,\"LandsAt\":4}", "RUN_APPEARANCE_ACTOR")]
    [InlineData("WindUp", "{\"Hand\":\"both\",\"At\":5,\"LandsAt\":6}", "RUN_APPEARANCE_ACTOR")]
    [InlineData("StrikeHeavy", "true", "RUN_APPEARANCE_ACTOR")]
    [InlineData("StrikeHeavy", "null", "RUN_APPEARANCE_ACTOR")]
    [InlineData("Hurt", "0", "RUN_APPEARANCE_ACTOR")]
    public void Actor_ForgedFight_IsRefused(string path, string value, string error)
    {
        FoundationSession session = Facing();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        Attack(session: session, sequence: 1, heavy: true);
        session.Step(elapsedMilliseconds: 400);
        JsonNode world = JsonNode.Parse(json: session.ReadRunPublic().ShouldNotBeNull().world.GetRawText())
                .ShouldNotBeNull();
        JsonNode row = world["Actors"].ShouldNotBeNull().AsArray().Single(predicate: actor =>
                actor?["Id"]?.GetValue<string>() is Enemy).ShouldNotBeNull();
        string[] steps = path.Split(separator: '/');
        JsonNode place = steps.Length == 1 ? row : row[steps[0]].ShouldNotBeNull();
        place[steps[^1]] = JsonNode.Parse(json: value);
        JsonElement forged = JsonSerializer.SerializeToElement(value: world);
        Should.Throw<InvalidDataException>(actual: () =>
        {
            _ = FoundationProtocol.ValidateWorld(body: forged);
            _ = FoundationEquipmentProjection.Read(revision: 1, world: forged);
        }).Message.ShouldBe(expected: error);
    }

    /// <summary>
    /// A guest asks for a heavy blow and for a shove over the encoded wire. The host answers both, and the guest sees
    /// the blow, the kick and its own waits. A second request too early is refused with a notice.
    /// </summary>
    [Fact]
    public void GuestRequests_HeavyBlowAndShove_TraverseTheWire()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: room.Host);
        string survivor = guest.LocalRunControl.ShouldNotBeNull().survivorId;
        Ask(coordinator: guest, kind: "attack", request: new { AimX = 0, AimY = 0, Hand = "left", Heavy = true })
                .ShouldBe(expected: "Pending");
        Pass(room: room, guest: guest);
        guest.RunActionFeedback.ShouldNotBeNull().ShouldBe(expected: (1, "attack", "Accepted", false));
        RunSurvivor body = SurvivorsMeleeTests.Survivor(session: session, id: survivor);
        body.HeavyHand.ShouldBe(expected: CombatHand.Left);
        EquipmentProjectionWindUp blow = Copy(guest: guest, id: survivor).WindUp.ShouldNotBeNull();
        (blow.Hand, blow.LandsAt).ShouldBe(expected: ("left", blow.At + 400));
        Ask(coordinator: guest, kind: "shove", request: new { AimX = 0, AimY = 0 }).ShouldBe(expected: "Pending");
        Pass(room: room, guest: guest);
        guest.RunActionFeedback.ShouldNotBeNull().ShouldBe(expected: (2, "shove", "Accepted", false));
        guest.ActionHudFeedback.ShouldBeNull();
        Copy(guest: guest, id: survivor).ShoveAt.ShouldNotBeNull();
        Ask(coordinator: guest, kind: "shove", request: new { AimX = 0, AimY = 0 }).ShouldBe(expected: "Pending");
        Pass(room: room, guest: guest);
        guest.RunActionFeedback.ShouldNotBeNull().ShouldBe(expected: (3, "shove", "Cooldown", false));
        (_, _, string kind, string status, string? hand) = guest.ActionHudFeedback.ShouldNotBeNull();
        (kind, status, hand).ShouldBe(expected: ("shove", "Cooldown", null));
        Ask(coordinator: guest, kind: "shove", request: new { AimX = 0 }).ShouldBe(expected: "Pending");
        Pass(room: room, guest: guest);
        guest.RunActionFeedback.ShouldNotBeNull().status.ShouldBe(expected: "InvalidAction");
    }

    /// <summary>A refused shove has its own notice and marks no hand.</summary>
    [Fact]
    public void Notice_OfAShove_MarksNoHand()
    {
        (string key, HudNoticePart part) = HudNotices.For(kind: "shove", status: "InsufficientStamina")
                .ShouldNotBeNull();
        (CampClockTests.Copy().Text(id: key), part).ShouldBe(expected: ("Not enough stamina to shove.",
                HudNoticePart.Shove));
        (key, part) = HudNotices.For(kind: "shove", status: "Cooldown").ShouldNotBeNull();
        (CampClockTests.Copy().Text(id: key), part).ShouldBe(expected: ("Shove cooling down.", HudNoticePart.Shove));
        HudNotices.For(kind: "shove", status: "Accepted").ShouldBeNull();
        HudNotices.For(kind: "shove", status: "Rejected").ShouldBeNull();
        FightSight.Hud(session: SurvivorsMeleeTests.Start()).RefusedHands(part: part, hand: null).ShouldBe(
                expected: (false, false));
    }

    private const string Person = SurvivorsMeleeTests.Owner;
    private const string Enemy = "enemy";

    /// <summary>Gives a run with one enemy 0.5 u in front of the player.</summary>
    private static FoundationSession Facing()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -7500);
        return session;
    }

    private static void Attack(FoundationSession session, long sequence, CombatHand hand = CombatHand.Right,
            bool heavy = false)
    {
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence, hand: hand, heavy: heavy).Status
                .ShouldBe(expected: CombatStatus.Accepted);
    }

    private static void Shove(FoundationSession session)
    {
        session.Shove(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: new CombatAim(x: 100_000,
                y: SurvivorsMeleeTests.LevelAim)).Status.ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>Asks the host for an action; gets the first answer.</summary>
    private static string Ask(FoundationCoordinator coordinator, string kind, object request)
    {
        return coordinator.SubmitRunAction(kind: kind, request: JsonSerializer.SerializeToElement(value: request))
                .ShouldNotBeNull().status;
    }

    private static void Pass(SurvivorsPublicationTests.Room room, FoundationCoordinator guest)
    {
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
    }

    private static EquipmentProjectionSubject Copy(FoundationCoordinator guest, string id)
    {
        return FightSight.Find(world: guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull(), id: id);
    }

    /// <summary>
    /// Gets the status frame that the host sends to a player whose heavy blow is in the air and who shoved, with a
    /// change in its HUD. The true status passes the check of the wire.
    /// </summary>
    private static FoundationRunFrame Status(Action<JsonObject> edit)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        Shove(session: session);
        Attack(session: session, sequence: 2, heavy: true);
        (_, long generation, JsonElement header) = FightSight.Status(session: session);
        var frame = new FoundationRunFrame
        {
            Scope = "status",
            Epoch = generation,
            View = 1,
            Parts = 1,
            Body = header,
            Rows = [],
        };
        ProtocolScope.ValidScopeBody(frame: frame).ShouldBeTrue();
        JsonObject body = JsonNode.Parse(json: header.GetRawText()).ShouldNotBeNull().AsObject();
        edit(obj: body["Hud"].ShouldNotBeNull().AsObject());
        return frame with { Body = JsonSerializer.SerializeToElement(value: body) };
    }
}

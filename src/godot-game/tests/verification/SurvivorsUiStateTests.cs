using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using InventoryModel = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves current native HUD, input ownership and spectator presentation decisions.</summary>
[Trait("Tier", "1")]
public sealed class SurvivorsUiStateTests
{
    /// <summary>Panel input cannot attack or steer, and real damage updates the live HUD.</summary>
    [Fact]
    public void Phase06_E125_PanelInputWinsAndTheCommittedHudRemainsCurrent()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "panel-attacker", x: -7350);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand", owner: "panel-attacker");
        FoundationHudState before = Live(session: session);
        var controls = new FoundationInput();
        controls.Set(key: 68, pressed: true);
        controls.SetContext(gameplay: FoundationInput.WorldAllowed(alive: true, focused: true, popup: false,
                panel: true, guiFocused: false));
        controls.Mouse(pressed: true);
        controls.TakeClick(world: true).ShouldBeFalse();
        controls.QueueJump();
        controls.TakeJump().ShouldBeFalse();
        controls.Direction.ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 41);
        session.AttackUncontrolled(survivorId: "panel-attacker", sequence: 1).Hits.Single().Lethal.ShouldBeFalse();
        FoundationHudState damaged = Live(session: session);
        damaged.RunTime.ShouldBe(expected: 41);
        damaged.Health.ShouldBeLessThan(expected: before.Health);
        damaged.Stamina.ShouldBe(expected: before.Stamina);
        FoundationHudState.ShowsDamage(previous: before, next: damaged).ShouldBeTrue();
        controls.SetContext(gameplay: FoundationInput.WorldAllowed(alive: true, focused: true, popup: false,
                panel: false, guiFocused: false));
        controls.Set(key: 68, pressed: true);
        controls.Direction.ShouldBe(expected: 0);
        controls.Set(key: 68, pressed: false);
        controls.Set(key: 68, pressed: true);
        controls.Direction.ShouldBe(expected: 1);
    }

    /// <summary>Repeated readback and local cancellation preserve the real source during nonlethal damage.</summary>
    [Fact]
    public void Phase06_E127_RepeatedReadbackAndCancelPreserveTheCurrentPreview()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem held = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
        SurvivorsMeleeTests.Enemy(session: session, id: "panel-attacker", x: -7350);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand", owner: "panel-attacker");
        InventoryModelItem item = InventoryReadback.ReadItem(row: Scope(session: session, scope: "own").Rows.Single(
                predicate: row => row.GetProperty(propertyName: "Id").GetInt64() == held.Id));
        var workspace = new InventoryModel();
        workspace.Show(external: false);
        workspace.Begin(item: item, external: false, token: 0, split: false).ShouldBeTrue();
        FoundationHudState before = Live(session: session);
        session.AttackUncontrolled(survivorId: "panel-attacker", sequence: 1).Hits.Single().Lethal.ShouldBeFalse();
        FoundationHudState hit = Live(session: session);
        FoundationHudState.ShowsDamage(previous: before, next: hit).ShouldBeTrue();
        FoundationHudState.ShowsDamage(previous: hit, next: Live(session: session)).ShouldBeFalse();
        workspace.Drag.ShouldNotBeNull().Item.ShouldBe(expected: item);
        workspace.Open.ShouldBeTrue();
        workspace.Cancel();
        workspace.Cancel();
        workspace.Drag.ShouldBeNull();
        session.Inventory.Find(itemId: held.Id).ShouldBeSameAs(expected: held);
    }

    /// <summary>HUD food references use one shared real cooldown and held arrow counts ignore reserves.</summary>
    [Fact]
    public void Hud_ReservesPresent_ReadsOnlyCarriedFoodAndReadyArrows()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem bag = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack");
        InventoryItem berries = Carried(session: session, definitionId: "IT-08", bag: bag.Id, x: 0, quantity: 4);
        _ = Carried(session: session, definitionId: "IT-02", bag: bag.Id, x: 1, quantity: 9);
        _ = Carried(session: session, definitionId: "IT-01", bag: bag.Id, x: 3, quantity: 7);
        Live(session: session).Ammo.ShouldBeNull();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand");
        FoundationHudState unloaded = Live(session: session);
        unloaded.Ammo.ShouldBe(expected: 0);
        unloaded.QuietEmptyHand(left: false).ShouldBeTrue();
        unloaded.QuietEmptyHand(left: true).ShouldBeFalse();
        HudNotices.For(kind: "attack", status: "EmptyAmmo").ShouldBeNull();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", quantity: 3);
        AssignFood(session: session, item: berries);
        ItemPath path = session.Inventory.PathTo(itemId: berries.Id).ShouldNotBeNull();
        session.ConsumeFood(controller: SurvivorsMeleeTests.Control(), sequence: 3,
                request: new FoodRequest(expected: path, quickSlot: 1)).Status.ShouldBe(
                        expected: FoodStatus.Consumed);
        FoundationHudState row = Live(session: session);
        row.Ammo.ShouldBe(expected: 3);
        row.Money.ShouldBe(expected: 7);
        row.Left.ShouldNotBeNull().Definition.ShouldBe(expected: "IT-07");
        row.Right.ShouldNotBeNull().Definition.ShouldBe(expected: "IT-02");
        row.Food.Select(selector: slot => slot?.Id).ShouldBe(expected: [berries.Id, null, berries.Id, null]);
        row.Food[0].ShouldNotBeNull().Quantity.ShouldBe(expected: 3);
        row.FoodShade.ShouldBe(expected: 1);
        session.Step(elapsedMilliseconds: 1000);
        decimal shade = Live(session: session).FoodShade;
        shade.ShouldBeGreaterThan(expected: 0);
        shade.ShouldBeLessThan(expected: 1);
    }

    /// <summary>
    /// The tile of each hand shows the interval of that hand alone: a strike of one hand leaves the other tile clear.
    /// After an attack of the whole body the tiles of the hands that took part show its interval, as before. The
    /// status also tells the last strike of each hand, which the held button of that hand repeats by.
    /// </summary>
    [Fact]
    public void Hud_HandStrike_ShadesTheTileOfThatHand()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        (Live(session: session).LeftShade, Live(session: session).RightShade).ShouldBe(expected: (0, 0));
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, hand: CombatHand.Right).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        (Live(session: session).LeftShade, Live(session: session).RightShade).ShouldBe(expected: (0, 1));
        long began = Live(session: session).RunTime;
        (Live(session: session).LeftStrike, Live(session: session).RightStrike).ShouldBe(
                expected: (null, (began, began + 900)));
        session.Step(elapsedMilliseconds: 450);
        (Live(session: session).LeftShade, Live(session: session).RightShade).ShouldBe(expected: (0, 0.5m));
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 2, hand: CombatHand.Left).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        (Live(session: session).LeftShade, Live(session: session).RightShade).ShouldBe(expected: (1, 0.5m));
        session.Step(elapsedMilliseconds: 450);
        FoundationHudState later = Live(session: session);
        (later.LeftShade, later.RightShade).ShouldBe(expected: (250m / 700, 0));
        (later.LeftStrike, later.RightStrike).ShouldBe(
                expected: ((began + 450, began + 1150), (began, began + 900)));
        session.Step(elapsedMilliseconds: 300);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 3).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        FoundationHudState whole = Live(session: session);
        (whole.LeftAttack, whole.RightAttack, whole.LeftShade, whole.RightShade).ShouldBe(
                expected: (false, true, 0, 1));
        (whole.LeftStrike, whole.RightStrike).ShouldBe(expected: (null, null));
        Told(kind: "attack", status: "HandsBusy").ShouldBe(expected: "That hand holds no weapon.");
        Told(kind: "attack", status: "BrokenWeapon").ShouldBe(
                expected: "Weapon broken. Free that hand or change weapons.");
    }

    /// <summary>
    /// The notice of a refused attack marks the tile of the hand that the host refused, whatever that hand holds. An
    /// attack of the whole body and a draw of the bow name no hand: they mark the hands that take part in an attack
    /// of the whole body, as before. A notice about food, and no notice, mark no hand.
    /// </summary>
    [Fact]
    public void Hud_RefusedAttack_MarksTheTileOfTheRefusedHand()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        FoundationHudState club = Live(session: session);
        (club.LeftAttack, club.RightAttack).ShouldBe(expected: (false, true));
        club.RefusedHands(part: HudNoticePart.Hands, hand: "left").ShouldBe(expected: (true, false));
        club.RefusedHands(part: HudNoticePart.Hands, hand: "right").ShouldBe(expected: (false, true));
        club.RefusedHands(part: HudNoticePart.Hands, hand: null).ShouldBe(expected: (false, true));
        club.RefusedHands(part: HudNoticePart.None, hand: null).ShouldBe(expected: (false, false));
        club.RefusedHands(part: HudNoticePart.None, hand: "left").ShouldBe(expected: (false, false));
        HudNotices.For(kind: "food", status: "Cooldown").ShouldNotBeNull().part.ShouldBe(
                expected: HudNoticePart.None);
        club.RefusedHands(part: HudNoticePart.Load, hand: "left").ShouldBe(expected: (false, false));
        club.RefusedHands(part: HudNoticePart.Stamina, hand: "left").ShouldBe(expected: (false, false));
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
        FoundationHudState two = Live(session: session);
        two.RefusedHands(part: HudNoticePart.Hands, hand: null).ShouldBe(expected: (true, true));
        two.RefusedHands(part: HudNoticePart.Hands, hand: "left").ShouldBe(expected: (true, false));
        two.RefusedHands(part: HudNoticePart.Hands, hand: "right").ShouldBe(expected: (false, true));
    }

    /// <summary>
    /// The host and a guest both learn which hand a refused attack named: the request keeps its hand until the answer
    /// of the host comes, over the wire too. A refused attack of the whole body names no hand, and an accepted attack
    /// leaves the last notice as it is.
    /// </summary>
    [Fact]
    public void Notice_RefusedHandAttack_NamesTheHand()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        Strike(coordinator: room.Host, hand: "right").ShouldBe(expected: "Accepted");
        Strike(coordinator: room.Host, hand: "left").ShouldBe(expected: "Accepted");
        room.Host.ActionHudFeedback.ShouldBeNull();
        Strike(coordinator: room.Host, hand: "left").ShouldBe(expected: "Cooldown");
        Refused(coordinator: room.Host).ShouldBe(expected: ("attack", "Attack cooling down.", "left"));
        Strike(coordinator: room.Host, hand: "right").ShouldBe(expected: "Cooldown");
        Refused(coordinator: room.Host).ShouldBe(expected: ("attack", "Attack cooling down.", "right"));
        Strike(coordinator: room.Host, hand: null).ShouldBe(expected: "Cooldown");
        Refused(coordinator: room.Host).ShouldBe(expected: ("attack", "Attack cooling down.", null));
        foreach (string hand in new[] { "left", "right", "right" })
        {
            Strike(coordinator: guest, hand: hand).ShouldBe(expected: "Pending");
        }

        guest.ActionHudFeedback.ShouldBeNull();
        room.Exchange(sender: 2, guest: guest, elapsed: 10);
        room.Exchange(sender: 2, guest: guest, elapsed: 10);
        guest.RunActionFeedback.ShouldNotBeNull().status.ShouldBe(expected: "Cooldown");
        Refused(coordinator: guest).ShouldBe(expected: ("attack", "Attack cooling down.", "right"));
        Strike(coordinator: guest, hand: "left").ShouldBe(expected: "Pending");
        room.Exchange(sender: 2, guest: guest, elapsed: 10);
        room.Exchange(sender: 2, guest: guest, elapsed: 10);
        Refused(coordinator: guest).ShouldBe(expected: ("attack", "Attack cooling down.", "left"));
        Strike(coordinator: guest, hand: null).ShouldBe(expected: "Pending");
        room.Exchange(sender: 2, guest: guest, elapsed: 10);
        room.Exchange(sender: 2, guest: guest, elapsed: 10);
        Refused(coordinator: guest).ShouldBe(expected: ("attack", "Attack cooling down.", null));
    }

    /// <summary>
    /// Health and stamina are whole numbers, cut down and never up. Only somebody without a rest of a point reads 0.
    /// </summary>
    [Theory]
    [InlineData("0", "0 / 100")]
    [InlineData("-1", "0 / 100")]
    [InlineData("0.01", "1 / 100")]
    [InlineData("0.99", "1 / 100")]
    [InlineData("1", "1 / 100")]
    [InlineData("1.99", "1 / 100")]
    [InlineData("92.5", "92 / 100")]
    [InlineData("99.6", "99 / 100")]
    [InlineData("100", "100 / 100")]
    public void HudPoints_AnyValue_IsAWholeNumber(string value, string text)
    {
        FoundationHudState.PointsText(value: Exact(value: value), maximum: 100).ShouldBe(expected: text);
        FoundationHudState.PointsText(value: 100, maximum: Exact(value: value)).ShouldBe(expected: "100 / "
                + text.Split(separator: ' ')[0]);
    }

    /// <summary>
    /// The load counts toward the soft limit while normal and toward the severe one while heavy; overloaded shows a
    /// full bar. Text and fraction use the same limit, and both limits come from the readback.
    /// </summary>
    [Theory]
    [InlineData("Normal", "11.4", "20", "35", "20", "11.4 / 20 kg", "0.57")]
    [InlineData("Normal", "0", "20", "35", "20", "0 / 20 kg", "0")]
    [InlineData("Normal", "20", "20", "35", "20", "20 / 20 kg", "1")]
    [InlineData("Heavy", "28", "20", "35", "35", "28 / 35 kg", "0.8")]
    [InlineData("Heavy", "20.001", "20", "40", "40", "20.001 / 40 kg", "0.500025")]
    [InlineData("Overloaded", "35", "20", "35", "35", "35 / 35 kg", "1")]
    [InlineData("Overloaded", "134.95", "20", "35", "35", "134.95 / 35 kg", "1")]
    [InlineData("Normal", "0", "0", "0", "0", "0 / 0 kg", "0")]
    public void HudLoad_EachLevel_CountsTowardTheNextLimit(string load, string weight, string soft, string severe,
            string limit, string text, string fraction)
    {
        FoundationRunView view = Scope(session: SurvivorsMeleeTests.Start(), scope: "status");
        JsonNode header = JsonNode.Parse(json: view.Header.GetRawText()).ShouldNotBeNull();
        JsonNode hud = header["Hud"].ShouldNotBeNull();
        hud["Load"] = load;
        hud["Weight"] = Exact(value: weight);
        hud["Soft"] = Exact(value: soft);
        hud["Severe"] = Exact(value: severe);
        FoundationHudState state = FoundationHudState.Read(view: new FoundationRunView(revision: view.Revision,
                epoch: view.Epoch, token: view.Token, header: JsonSerializer.SerializeToElement(value: header),
                rows: view.Rows), survivor: SurvivorsMeleeTests.Owner, generation: 1).ShouldNotBeNull();
        HudCopy.LoadLimit(state: state, copy: CampClockTests.Copy()).ShouldBe(expected: text);
        (state.LoadLimit, state.LoadFraction).ShouldBe(expected: (Exact(value: limit), Exact(value: fraction)));
    }

    /// <summary>Zero, one and several authorized peers preserve an explicit, stable follow choice.</summary>
    [Fact]
    public void Phase06_E126_SpectatorFollowsOnlyExplicitLivingTeammates()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        var state = new FoundationSpectator(copy: CampClockTests.Copy());
        state.Observe(readback: Readback(session: session), binding: "local", now: 0, center: -128, span: 1280);
        KillPlayer(session: session);
        state.Observe(readback: Readback(session: session), binding: "local", now: 1, center: -128, span: 1280);
        state.Visible.ShouldBeTrue();
        state.CanDrive.ShouldBeFalse();
        state.Camera.ShouldBe(expected: -128);
        state.Teammates.ShouldBeEmpty();
        (state.Waiting, state.FirstChoice).ShouldBe(expected: (false, SpectatorChoice.Card));
        state.Cycle(previous: false).ShouldBeFalse();
        Join(session: session, ordinal: 2);
        state.Observe(readback: Readback(session: session), binding: "local", now: 2, center: -128, span: 1280);
        state.Followed.ShouldBeNull();
        state.FirstChoice.ShouldBe(expected: SpectatorChoice.Next);
        state.Cycle(previous: false).ShouldBeTrue();
        state.Cycle(previous: false).ShouldBeTrue();
        state.Followed.ShouldNotBeNull().Slot.ShouldBe(expected: 2);
        Join(session: session, ordinal: 3);
        state.Observe(readback: Readback(session: session), binding: "local", now: 3, center: -128, span: 1280);
        state.Teammates.Select(selector: option => option.Slot).ShouldBe(expected: [2, 3]);
        state.Cycle(previous: false).ShouldBeTrue();
        state.Followed.ShouldNotBeNull().Slot.ShouldBe(expected: 3);
        SpectatorTeammate departed = state.Followed.ShouldNotBeNull();
        session.RemoveParticipant(bindingId: departed.Binding).ShouldBeTrue();
        state.Observe(readback: Readback(session: session), binding: "local", now: 4, center: -128, span: 1280);
        state.Followed.ShouldBeNull();
        state.Camera.ShouldBe(expected: -128);
        state.FollowNotice.ShouldContain(expected: "no longer available");
        state.Follow(choice: departed).ShouldBeFalse();
        state.Cycle(previous: true).ShouldBeTrue();
        state.Followed.ShouldNotBeNull().Slot.ShouldBe(expected: 2);
    }

    /// <summary>The exact Respawn interval and pending receipt gate order one current transfer.</summary>
    [Fact]
    public void Phase06_E128_SpectatorWaitsForExplicitCurrentTransfer()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        var state = new FoundationSpectator(copy: CampClockTests.Copy());
        FoundationRunReadback old = Readback(session: session);
        state.Observe(readback: old, binding: "local", now: 0, center: -128, span: 1280);
        KillPlayer(session: session);
        session.Step(elapsedMilliseconds: 999);
        state.Observe(readback: Readback(session: session), binding: "local", now: 999, center: -128, span: 1280);
        state.CanRespawn.ShouldBeFalse();
        state.BeginRequest(epoch: 1, sequence: 1).ShouldBeFalse();
        session.Step(elapsedMilliseconds: 1);
        state.Observe(readback: Readback(session: session), binding: "local", now: 1000, center: -128, span: 1280);
        state.CanRespawn.ShouldBeTrue();
        session.Population.FindLease(bindingId: "local").ShouldBeNull();
        state.BeginRequest(epoch: 1, sequence: 2).ShouldBeTrue();
        state.BeginRequest(epoch: 1, sequence: 2).ShouldBeFalse();
        state.Observe(readback: Readback(session: session, receipt: (1, "Early", false)), binding: "local", now: 1001,
                center: -128, span: 1280);
        state.Pending.ShouldBeTrue();
        state.Status.ShouldBe(expected: "Requesting survivor…");
        state.Observe(readback: old, binding: "local", now: 1002, center: -128, span: 1280);
        state.CanDrive.ShouldBeFalse();
        state.Pending.ShouldBeTrue();
        SuccessionOutcome assigned = Respawn(session: session, sequence: 2);
        assigned.Status.ShouldBe(expected: SuccessionStatus.Assigned);
        state.Observe(readback: Readback(session: session, receipt: (2, "Assigned", false)), binding: "local",
                now: 1003, center: -128, span: 1280);
        state.CanDrive.ShouldBeTrue();
        state.Visible.ShouldBeFalse();
        state.Pending.ShouldBeFalse();
        string sentence = Control(survivor: assigned.View.ShouldNotBeNull().SurvivorId.ShouldNotBeNull());
        state.TransferNotice.ShouldBe(expected: sentence);
        state.Observe(readback: Readback(session: session), binding: "local", now: 5002, center: -128, span: 1280);
        state.TransferNotice.ShouldBe(expected: sentence);
        state.Observe(readback: Readback(session: session), binding: "local", now: 5003, center: -128, span: 1280);
        state.TransferNotice.ShouldBeEmpty();
    }

    /// <summary>A queued request completes once when a genuine candidate is released.</summary>
    [Fact]
    public void Spectator_QueuedRequest_CompletesWithoutRepeating()
    {
        FoundationSession session = SurvivorsSuccessionTests.Start(count: 2);
        Join(session: session, ordinal: 2);
        var state = new FoundationSpectator(copy: CampClockTests.Copy());
        state.Observe(readback: Readback(session: session), binding: "local", now: 0, center: -128, span: 1280);
        KillPlayer(session: session);
        session.Step(elapsedMilliseconds: 1000);
        state.Observe(readback: Readback(session: session), binding: "local", now: 1000, center: -128, span: 1280);
        state.BeginRequest(epoch: 1, sequence: 1).ShouldBeTrue();
        Respawn(session: session, sequence: 1).Status.ShouldBe(expected: SuccessionStatus.Waiting);
        state.Observe(readback: Readback(session: session, receipt: (1, "Waiting", false)), binding: "local",
                now: 1001, center: -128, span: 1280);
        state.Status.ShouldBe(expected: "Waiting for a survivor");
        state.CanRespawn.ShouldBeFalse();
        state.BeginRequest(epoch: 1, sequence: 2).ShouldBeFalse();
        state.Cycle(previous: true).ShouldBeTrue();
        SpectatorTeammate teammate = state.Followed.ShouldNotBeNull();
        session.RemoveParticipant(bindingId: teammate.Binding).ShouldBeTrue();
        state.Observe(readback: Readback(session: session), binding: "local", now: 1002, center: -128, span: 1280);
        state.CanDrive.ShouldBeTrue();
        state.Visible.ShouldBeFalse();
        state.TransferNotice.ShouldBe(expected: Control(survivor: teammate.Survivor));
    }

    /// <summary>
    /// Only a nearby handover through previously shown bounds uses the quarter-second tween. In a view wider than 16:9
    /// the middle of the screen lies right of the camera position (<paramref name="aside"/>), and what was shown lies
    /// around it. The same rule holds there.
    /// </summary>
    [Theory]
    [InlineData(2000, true, true, 0)]
    [InlineData(2000, false, false, 0)]
    [InlineData(20000, true, false, 0)]
    [InlineData(2000, true, true, 300)]
    [InlineData(2000, false, false, 300)]
    public void SpectatorCamera_UnknownOrDistantView_Cuts(int elapsed, bool known, bool smooth, int aside)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        var state = new FoundationSpectator(copy: CampClockTests.Copy()) { Aside = aside };
        state.Observe(readback: Readback(session: session), binding: "local", now: 0, center: -128, span: 1280);
        if (known)
        {
            state.RememberVisible(center: -128 + aside, span: 1280);
        }

        (bool accepted, _) = session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: 1,
                input: new LocomotionInput(right: true));
        accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: elapsed);
        KillPlayer(session: session);
        state.Observe(readback: Readback(session: session), binding: "local", now: 1, center: -128, span: 1280);
        double from = state.Camera.ShouldNotBeNull();
        state.RememberVisible(center: from + aside, span: 1280);
        session.Step(elapsedMilliseconds: 1000);
        state.Observe(readback: Readback(session: session), binding: "local", now: 2, center: from, span: 1280);
        state.BeginRequest(epoch: 1, sequence: 1).ShouldBeTrue();
        Respawn(session: session, sequence: 1).Status.ShouldBe(expected: SuccessionStatus.Assigned);
        state.Observe(readback: Readback(session: session), binding: "local", now: 3, center: from, span: 1280);
        state.Smoothing.ShouldBe(expected: smooth);
        state.Camera.ShouldBe(expected: smooth ? from : -128);
        if (smooth)
        {
            state.Observe(readback: Readback(session: session), binding: "local", now: 128, center: from, span: 1280);
            state.Camera.ShouldBe(expected: (from - 128) / 2);
            state.Observe(readback: Readback(session: session), binding: "local", now: 253, center: from, span: 1280);
            state.Camera.ShouldBe(expected: -128);
            state.Smoothing.ShouldBeFalse();
        }
    }

    /// <summary>
    /// A shown spectator card is never without the focus: it takes the focus when nobody has it, whoever had it before.
    /// It takes nothing from a control that has it, and a hidden card takes nothing.
    /// </summary>
    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    public void SpectatorCard_Shown_IsNeverWithoutTheFocus(bool shown, bool held, bool takes)
    {
        SpectatorFocus.Takes(shown: shown, held: held).ShouldBe(expected: takes);
    }

    /// <summary>Reads what the game of the host has on its screen.</summary>
    internal static FoundationRunReadback Readback(FoundationSession session,
            (long sequence, string status, bool replayed)? receipt = null)
    {
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        return new FoundationRunReadback(roster: roster, world: world,
                views: ImmutableDictionary<string, FoundationRunView>.Empty.Add(key: "status",
                        value: Scope(session: session, scope: "status")), feedback: receipt);
    }

    /// <summary>Gets the sentence after a respawn, with the shown name of a survivor.</summary>
    private static string Control(string survivor)
    {
        return "You now control Survivor " + RunPopulation.Ordinal(id: survivor) + ".";
    }

    private static SuccessionOutcome Respawn(FoundationSession session, long sequence)
    {
        return session.RequestRespawns(requests: [new SuccessionRequest(sessionId: session.Snapshot.SessionId,
                bindingId: "local", deathGeneration: 1, sequence: sequence)]).Single();
    }

    private static void Join(FoundationSession session, int ordinal)
    {
        string binding = FormattableString.Invariant(formattable: $"guest-{ordinal}");
        session.AddParticipant(bindingId: binding, playerId: binding, actorId: binding, label: "Guest").ShouldBeTrue();
        session.MarkReady(bindingId: binding).ShouldBeTrue();
    }

    private static void KillPlayer(FoundationSession session)
    {
        decimal position = SurvivorsMeleeTests.Survivor(session: session).PositionSubunitsExact;
        int facing = position < 58350 ? -1 : 1;
        session.TryAddHostile(id: "spectator-attacker", position: position - 650 * facing,
                facing: facing, health: 100).ShouldBeTrue();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "left-hand", owner: "spectator-attacker");
        session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 1, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "spectator-attacker", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
    }

    private static decimal Exact(string value)
    {
        return decimal.Parse(s: value, provider: CultureInfo.InvariantCulture);
    }

    /// <summary>Asks for an attack of one hand, or of the whole body without a hand; gets the first answer.</summary>
    private static string Strike(FoundationCoordinator coordinator, string? hand)
    {
        return coordinator.SubmitRunAction(kind: "attack", request: JsonSerializer.SerializeToElement(
                value: new { AimX = 0, AimY = 0, Hand = hand })).ShouldNotBeNull().status;
    }

    /// <summary>Gets the kind, the text and the hand of the notice that the HUD of the player shows.</summary>
    private static (string kind, string text, string? hand) Refused(FoundationCoordinator coordinator)
    {
        (_, _, string kind, string status, string? hand) = coordinator.ActionHudFeedback.ShouldNotBeNull();
        return (kind, Told(kind: kind, status: status), hand);
    }

    /// <summary>Gets what the player reads about a refused action.</summary>
    private static string Told(string kind, string status)
    {
        return CampClockTests.Copy().Text(id: HudNotices.For(kind: kind, status: status).ShouldNotBeNull().key);
    }

    private static FoundationHudState Live(FoundationSession session)
    {
        return FoundationHudState.Read(view: Scope(session: session, scope: "status"),
                survivor: SurvivorsMeleeTests.Owner, generation: 1).ShouldNotBeNull();
    }

    private static FoundationRunView Scope(FoundationSession session, string scope)
    {
        (long revision, ImmutableArray<(string scope, long generation, long token, JsonElement header,
                ImmutableArray<JsonElement> rows)> views) = session.ReadRunViews(identity:
                        (session.Snapshot.SessionId, "local", "host"))
                        ?? throw new InvalidOperationException(message: "CURRENT_RUN_VIEW");
        (_, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows) = views.Single(
                predicate: row => StringComparer.Ordinal.Equals(x: row.scope, y: scope));
        return new FoundationRunView(revision: revision, epoch: generation, token: token, header: header, rows: rows);
    }

    private static void AssignFood(FoundationSession session, InventoryItem item)
    {
        session.TryEditInventory(edit: (inventory, definitions, _) =>
        {
            RunInventory? first = RunQuickReferences.Assign(inventory: inventory, definitions: definitions,
                    survivorId: SurvivorsMeleeTests.Owner, slot: 1, itemId: item.Id);
            return first is null ? null : RunQuickReferences.Assign(inventory: first, definitions: definitions,
                    survivorId: SurvivorsMeleeTests.Owner, slot: 3, itemId: item.Id);
        }).ShouldBeTrue();
    }

    private static InventoryItem Carried(FoundationSession session, string definitionId, long bag, int x,
            int quantity)
    {
        ItemDefinition definition = session.Definitions.Items[definitionId];
        var item = new InventoryItem(id: session.Inventory.NextItemId, definitionId: definitionId,
                quantity: quantity, condition: definition.MaximumCondition, location: RunItemTransfer.Container(
                        definition: definition, containerId: bag, x: x, y: 0), storageGrid: definition.Storage);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items:
                inventory.Items.Add(item: item), nextItemId: item.Id + 1)).ShouldBeTrue();
        return item;
    }
}

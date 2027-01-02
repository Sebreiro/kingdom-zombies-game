using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Exercises screen-owned physical holds and local projection selection.</summary>
[Trait("Tier", "1")]
public sealed class FoundationLanInputTests
{
    /// <summary>Menu and text keys cannot become gameplay holds when a screen opens.</summary>
    [Fact]
    public void Input_ScreenFocusAndLocalProjection_StayIndependent()
    {
        var input = new FoundationInput();
        input.SetContext(gameplay: false);
        input.Set(key: 68, pressed: true);
        input.Direction.ShouldBe(expected: 0);
        input.SetContext(gameplay: true);
        input.Direction.ShouldBe(expected: 0);
        input.Set(key: 68, pressed: false);
        input.Set(key: 68, pressed: true);
        input.Direction.ShouldBe(expected: 1);
        input.Set(key: 4194321, pressed: true);
        input.Set(key: 4194321, pressed: true);
        input.FreshPress.ShouldBeFalse();
        input.Direction.ShouldBe(expected: 1);
        input.Set(key: 65, pressed: true);
        input.Direction.ShouldBe(expected: 0);
        input.Clear();
        input.Set(key: 68, pressed: true);
        input.Direction.ShouldBe(expected: 0);
        CheckProjection();
        CheckMarkerBounds();
        ProofProtocol.Record(id: "core.input", diagnostic: "CONTEXT_ALIASES_REPEAT_FOCUS_EXACT_LOCAL_CAMERA_MARKERS");
    }

    /// <summary>Native jump input requires a one-shot, focus-fenced consumer.</summary>
    [Fact]
    public void Input_JumpAndAttack_RequireFreshWorldPresses()
    {
        var input = new FoundationInput();
        input.Set(key: 32, pressed: true);
        input.QueueJump();
        input.TakeJump().ShouldBeTrue();
        input.TakeJump().ShouldBeFalse();
        input.Set(key: 32, pressed: true);
        input.QueueJump();
        input.TakeJump().ShouldBeFalse();
        input.Mouse(pressed: true);
        input.TakeClick(world: false).ShouldBeFalse();
        input.TakeClick(world: true).ShouldBeFalse();
        input.Mouse(pressed: true);
        input.TakeClick(world: true).ShouldBeFalse();
        input.Mouse(pressed: false);
        input.Mouse(pressed: true);
        input.TakeClick(world: true).ShouldBeTrue();
        input.TakeClick(world: true).ShouldBeFalse();
    }

    /// <summary>Opening or leaving a panel fences held modifiers, old clicks and pending discrete actions.</summary>
    [Fact]
    public void Input_WorkspaceTransition_ClearsMovementAndPendingPresses()
    {
        var input = new FoundationInput();
        const int Shift = 4194325;
        input.Set(key: 68, pressed: true);
        input.Set(key: Shift, pressed: true);
        input.Held(key: Shift).ShouldBeTrue();
        input.Direction.ShouldBe(expected: 1);
        input.Set(key: 32, pressed: true);
        input.QueueJump();
        input.Mouse(pressed: true);
        input.SetContext(gameplay: false);
        input.Direction.ShouldBe(expected: 0);
        input.Held(key: Shift).ShouldBeFalse();
        input.TakeJump().ShouldBeFalse();
        input.TakeClick(world: true).ShouldBeFalse();
        input.SetContext(gameplay: true);
        input.Set(key: 68, pressed: true);
        input.Set(key: Shift, pressed: true);
        input.Mouse(pressed: true);
        input.Direction.ShouldBe(expected: 0);
        input.Held(key: Shift).ShouldBeFalse();
        input.TakeClick(world: true).ShouldBeFalse();
        input.Set(key: Shift, pressed: false);
        input.Set(key: Shift, pressed: true);
        input.Held(key: Shift).ShouldBeTrue();
        input.Mouse(pressed: false);
        input.Mouse(pressed: true);
        input.TakeClick(world: true).ShouldBeTrue();
    }

    /// <summary>Cursor resolution honors current world origin, invert-Y ground and finite action bounds.</summary>
    [Fact]
    public void Input_CursorCoordinates_ResolveToBoundedHostAim()
    {
        FoundationInput.Aim(localX: 64, localY: 492, origin: -300, ground: 700)
                .ShouldBe(expected: (3700m, 3700m));
        FoundationInput.Aim(localX: -8, localY: 548, origin: 100, ground: 200)
                .ShouldBe(expected: (-400m, -300m));
        FoundationInput.Aim(localX: double.NaN, localY: 540, origin: 0, ground: 0).ShouldBeNull();
        FoundationInput.Aim(localX: 16000001, localY: 540, origin: 0, ground: 0).ShouldBeNull();
    }

    /// <summary>
    /// A held bow with no arrow ready stays in the aim stage while the pointer is in the world, but it is not raised:
    /// it shows no nocked arrow and an undrawn string, however long that lasts.
    /// </summary>
    [Fact]
    public void Input_UnloadedBow_KeepsTheAimStageButIsNotRaised()
    {
        var subject = new EquipmentProjectionSubject(id: "survivor-01", body: "CH-01", at: (0, 0), facing: 1,
                layers: [new EquipmentProjectionLayer(slot: "left", item: "IT-07", broken: false)], crowned: false,
                hostile: false, movement: "idle", arrowReady: false);
        (double x, double y) cursor = (-1000 * Math.Cos(d: 0.5),
                RigNames.ReleaseHeightSubunits + 1000 * Math.Sin(a: 0.5));
        var bow = new RigBow();
        foreach (long elapsed in new long[] { 0, 800 })
        {
            RigAim aim = bow.Advance(subject: subject, elapsed: elapsed, delta: 0.016, cursor: cursor, target: null);
            (aim.Stage, aim.Raised, aim.Arrow, aim.Draw).ShouldBe(expected: (RigNames.BowAim, false, false, 0));
        }
    }

    /// <summary>A numbered food press uses current recipient authority without exposing its nested window.</summary>
    [Fact]
    public void Input_QuickFood_UsesPermittedReferenceWithoutOpenGrid()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem bag = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack");
        var berries = new InventoryItem(id: session.Inventory.NextItemId, definitionId: "IT-08", quantity: 2,
                condition: null, location: RunItemTransfer.Container(definition: session.Definitions.Items["IT-08"],
                        containerId: bag.Id, x: 0, y: 0), storageGrid: null);
        const string Owner = SurvivorsMeleeTests.Owner;
        session.TryEditInventory(edit: (inventory, definitions, _) => RunQuickReferences.Assign(inventory:
                inventory.WithItems(items: inventory.Items.Add(item: berries), nextItemId: berries.Id + 1),
                definitions: definitions, survivorId: Owner, slot: 1, itemId: berries.Id)).ShouldBeTrue();
        const string Fixture = "QUICK_FOOD_VIEW";
        (string session, string binding, string player) identity = (session.Snapshot.SessionId, "local", "host");
        (_, ImmutableArray<(string scope, long generation, long token, JsonElement header,
                ImmutableArray<JsonElement> rows)> views) = session.ReadRunViews(identity: identity)
                        ?? throw new System.InvalidOperationException(message: Fixture);
        (_, _, _, JsonElement header, ImmutableArray<JsonElement> rows) = views.Single(predicate: view =>
                view.scope is "own");
        rows.Any(predicate: row => row.GetProperty(propertyName: "Id").GetInt64() == berries.Id).ShouldBeFalse();
        JsonElement reference = header.GetProperty(propertyName: "Quick")[0];
        string stamp = reference.GetProperty(propertyName: "Stamp").GetString().ShouldNotBeNull();
        stamp.Length.ShouldBe(expected: 64);
        (string status, _, _) = session.DispatchRunAction(identity: identity, key: (Owner, 1, 1), kind: "food",
                request: JsonSerializer.SerializeToElement(value: new
                {
                    Item = new { Id = reference.GetProperty(propertyName: "ItemId").GetInt64(), Stamp = stamp },
                    QuickSlot = reference.GetProperty(propertyName: "Slot").GetInt32(),
                }));
        status.ShouldBe(expected: "Consumed");
        session.Inventory.Find(itemId: berries.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 1);
    }

    private static void CheckProjection()
    {
        var session = new FoundationSession(sessionId: "session", playerId: "host", actorId: "host-actor",
                secret: "session");
        session.AddParticipant(bindingId: "guest-binding", playerId: "guest", actorId: "guest-actor",
                label: "Equal").ShouldBeTrue();
        FoundationPresentation.Local(snapshot: session.Snapshot, bindingId: "guest-binding").ShouldBeNull();
        session.MarkReady(bindingId: "guest-binding").ShouldBeTrue();
        FoundationParticipantState local = FoundationPresentation.Local(snapshot: session.Snapshot,
                bindingId: "guest-binding") ?? throw new System.InvalidOperationException(message: "LOCAL");
        local.Actor.ActorId.ShouldBe(expected: "guest-actor");
        FoundationPresentation.Local(snapshot: session.Snapshot, bindingId: "old-binding").ShouldBeNull();
        FoundationPresentation.LabelOffset(boxes: Boxes(snapshot: session.Snapshot), slot: local.Slot).ShouldBe(
                expected: 28);
        session.RemoveParticipant(bindingId: "guest-binding").ShouldBeTrue();
        session.AddParticipant(bindingId: "replacement", playerId: "new", actorId: "new-actor", label: "Equal")
                .ShouldBeTrue();
        session.MarkReady(bindingId: "replacement").ShouldBeTrue();
        FoundationPresentation.Local(snapshot: session.Snapshot, bindingId: "guest-binding").ShouldBeNull();
        FoundationPresentation.Local(snapshot: session.Snapshot, bindingId: "replacement").ShouldNotBeNull()
                .Actor.ActorId
                .ShouldBe(expected: "new-actor");
        CheckChainedOverlap();
    }

    private static void CheckChainedOverlap()
    {
        FoundationParticipantState[] actors = [.. Enumerable.Range(start: 1, count: 3).Select(
                selector: slot => new FoundationParticipantState(bindingId: slot == 1 ? "local" : "binding" + slot,
                        label: "Player", slot: slot, ready: true, actor: new FoundationActorState(sessionId: "s",
                                playerId: "player" + slot, actorId: "actor" + slot,
                                positionSubunits: slot * 5000, facing: 1, elapsedMilliseconds: 0)))];
        var snapshot = new FoundationSnapshot(sessionId: "s", revision: 1, participants: actors);
        FoundationPresentation.LabelOffset(boxes: Boxes(snapshot: snapshot), slot: 1).ShouldBe(expected: 0);
        FoundationPresentation.LabelOffset(boxes: Boxes(snapshot: snapshot), slot: 2).ShouldBe(expected: 28);
        FoundationPresentation.LabelOffset(boxes: Boxes(snapshot: snapshot), slot: 3).ShouldBe(expected: 0);
    }

    /// <summary>Gets the widest labels of all players in the middle of the screen, 40 px for each unit.</summary>
    private static (int slot, float left, float width, float height)[] Boxes(FoundationSnapshot snapshot)
    {
        return [.. snapshot.Participants.Select(selector: player => (player.Slot,
                player.Actor.PositionSubunits * 0.04f, 240f, 32f))];
    }

    private static void CheckMarkerBounds()
    {
        foreach (float viewport in new[] { 640f, 1280f, 1920f })
        {
            foreach (float width in new[] { 48f, 96f, 120f })
            {
                foreach (float actor in new[] { 0, 16, viewport / 2, viewport - 16, viewport })
                {
                    float offset = FoundationPresentation.MarkerOffset(actorScreenX: actor,
                            markerWidth: width, viewportWidth: viewport);
                    (actor + offset).ShouldBeGreaterThanOrEqualTo(expected: 0);
                    (actor + offset + width).ShouldBeLessThanOrEqualTo(expected: viewport);
                    if (actor == viewport / 2) { offset.ShouldBe(expected: -width / 2); }
                }

                foreach (float outside in new[] { -width, viewport + width })
                {
                    FoundationPresentation.MarkerOffset(actorScreenX: outside, markerWidth: width,
                            viewportWidth: viewport).ShouldBe(expected: -width / 2);
                }
            }
        }
    }
}

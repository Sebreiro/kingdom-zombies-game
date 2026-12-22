# Handover of plan 08-06 after task 2

Tasks 1 and 2 are done. Tasks 3 and 4 are open. The agent of task 4 moves the content of this page into `08-06-SUMMARY.md` and deletes the page.

START of the plan, for `git diff START..HEAD`: `7df98eb6818ff67490b920c7e5a091fe5f01530e`.

| Commit | Content |
| --- | --- |
| `abdc9d39` | Task 1: state, snapshot section, checks of the portals |
| `47f6194c` | Task 2: settle seam and every call place |

`origin/dev` was fetched before the start. It had no commit that the branch does not have, so #36 had not landed.

## State after task 2

- The campaign is inert. `CampaignClock.Cross` returns its input, `CampaignChecks` checks portals only, `CampaignStage` does not exist.
- No name or signature of outline 2.1, 2.2 or 2.5 changed. The outline has no edit.

## Rules, in the order of `RunCampaign.Settle`

`frame` is `CampaignFrame frame`, and the result is a `CampaignFrame` where nothing else is said.

| Order | Rule | Signature | File under `core/campaign/` |
| ---: | --- | --- | --- |
| 1 | `PortalDamage.Apply` | `(frame)` | `portals/PortalDamage.cs` |
| 2 | `ZombieExit.Apply` | `(frame)` | `zombies/ZombieExit.cs` |
| 3 | `CampaignClock.Cross` | `(frame)` | `CampaignClock.cs` |
| 3, dusk | `ReleaseQueue.Release`, `RegularWaves.Nightfall`, `DawnRetreat.End` | see below | not called yet, task 3 |
| 3, dawn | `ReleaseQueue.Release`, `RegularWaves.Dawn`, `DawnRetreat.Order` | see below | not called yet, task 3 |
| 4 | `PortalDefenders.Provoke`, then `PortalRetaliation.Commit` | `(frame)` | `waves/` |
| 5 | `ReleaseQueue.Release` | `(frame, long until, bool inclusive)`, here with `Interval.Now` and `true` | `waves/ReleaseQueue.cs` |
| 6 | `OutcomeRules.Judge` | `(frame)` | `outcome/OutcomeRules.cs` |
| 7 | `SideAllocation.Settle`, `AssaultProgress.Settle`, `ExploredGround.Reveal`, `ZombieTargets.Choose` | `(frame)` | `army/`, `army/`, `discovery/`, `zombies/` |
| end | The portal hits are dropped (`RunCampaign.DropHits`, private) | | `RunCampaign.cs` |

- `RegularWaves.Nightfall`, `RegularWaves.Dawn`, `DawnRetreat.Order` and `DawnRetreat.End` take `(CampaignFrame frame, int day, long at)`.
- Step 7 is skipped when `frame.Campaign.Ended` is true after step 6.
- An empty campaign runs no rule. Only the hits are dropped.

Rules outside `Settle`:

| Rule | Signature | Called from |
| --- | --- | --- |
| `HostileContacts.Follow` | `(CampBundle candidate)`, returns `CampBundle` | `AdvanceCamp`, first candidate |
| `ZombieStrikes.Act` | `(RunPublication root, CampInterval interval)`, returns `CampBundle` | `ActCamp`, after `CampActionPhase.Act` |
| `AssaultProgress.ReleaseControlled` | `(RunCampaign campaign, RunPopulation population)`, returns `RunCampaign` | `FinishStep` and `TryPublish`, after `RunSuccession.Settle` |
| `ZombieMovement.Control` | `(RunPublication current, RunSurvivor survivor)`, returns `(FoundationHeldIntent? intent, long generation, decimal? stopX)` | `MovementControl`, rows without a lease |

## Members

| Type | Members |
| --- | --- |
| `RunCampaign` | `Seed`, `RuntimeContract`, `NextTrigger`, `LastZombie`, `LastOrder`, `LastNightDay`, `LastDawnDay`, `LastMark`, `Portals`, `Waves`, `Zombies`, `Warriors`, `Orders`, `Explored`, `Outcome`, `IsEmpty`, `Ended`, static `Empty` |
| `RunCampaign`, methods | `Initial(definitions, territory, sessionKey)`, `Settle(moment)`, `Capture(campaign)`, `Restore(data)`, `WithPortals`, `WithWaves`, `WithZombies`, `WithWarriors`, `WithOrders`, `WithExplored`, `WithOutcome`, `WithBoundaries(lastNightDay, lastDawnDay)`, `WithIssued(nextTrigger, lastZombie, lastOrder)`, `WithMark(lastMark)`. It has 18 of 20 methods |
| `CampaignPortal` | `string Id`, `decimal Health`, `long? DestroyedAt`, `long? LastDefenseAt`, `int Defenses` |
| `CampaignWave` | `string Id`, `WaveKind Kind`, `string SourceId`, `long Trigger`, `long TriggeredAt`, `long ReadyAt`, `WaveInputs Inputs`, `long? StartedAt`, `int Released` |
| `WaveInputs` | `int Stage`, `int Count`, `long WindowMs`, `ImmutableArray<int> Weights`, `string Quality` |
| `ZombieRecord` | `string Id`, `string WaveId`, `string SourceId`, `ZombieMode Mode`, `string? DestinationId`, `string? TargetId`, `int Direction`, `decimal? StopX` |
| `WarriorSide` | `string SurvivorId`, `SiteSide Side` |
| `AssaultOrder` | `string Id`, `SiteSide Side`, `string PortalId`, `AssaultPhase Phase`, `ImmutableArray<string> Members`, `string Payer`, `long StartedAt` |
| `ExploredSpan` | `long From`, `long To` |
| `CampaignOutcome` | `long? VictoryAt`, `int? VictoryDay`, `bool Dismissed`, `long? DefeatAt`, `int? DefeatDay`, `bool MainDestroyed`, `bool NoSurvivors`, static `Open` for a run that goes on |
| `CampaignMoment` | `Previous`, `Interval`, `Campaign`, `Candidate`, `Loot` |
| `CampaignFrame` | `Moment`, `Campaign`, `Candidate`, `Loot`, `WithCampaign`, `WithCandidate`, `WithLoot` |
| `CampInterval` | `Previous`, `Now`, `Definitions`, `RunCampaign? Campaign` |
| `CampCandidate` | new optional member `RunCampaign? Campaign` |
| `CombatState` | `PortalHits`, `WithPortalHit(hit)`, `WithoutPortalHits()`; `WithHits`, `WithArrow` and `WithFlight` keep the hits |
| `PortalHit` | `PortalId`, `SourceId`, `SourceKind`, `Damage`, `At` |
| `SessionRevisions` | static `TickInterval(RunPublication current, long now)`; `TryPublish` has the last optional argument `campaign` |
| `CampaignChecks` | `PortalCount` (6), `MaximumPortalHealth` (1,000,000), `Validate(RunPublication root)` |

- `StopX` is in the coordinates of `PositionSubunitsExact`: world X minus `World.Origin.X`.
- **The empty campaign has 0 in every counter**, also in `NextTrigger` and `LastDawnDay`. Its seed is 0, its contract is the pinned one and its outcome is `Open`. Group `COUNTERS` of task 4 can compare with these values.
- A new authored campaign has `NextTrigger` 1, `LastDawnDay` 1 (`Opening.InitialDay`) and 0 in the others.
- The section `Campaign` is the last member of the snapshot document. That made the digest proof below possible.

## Test helpers in `CampaignRootTests` (internal static)

| Helper | Use |
| --- | --- |
| `Authored(destroyed)` | An authored run at 0 ms with the survivors at the main building |
| `Moment(root, duration, candidate, campaign)` | A hand-made moment from a root to `duration` ms later |
| `Section(root)`, `Rows(root, name)`, `Row(root, name, index)`, `Taken(rows, index)` | The campaign section of a captured snapshot as JSON |

Use them with `CampOrderTests.Seed(session, edit)` for an accepted edit and `CampSeamTests.RejectEdit(session, baseline, edit, problem)` for a refused one. `RejectEdit` compares the root by reference. No helper for a run near a boundary exists yet; task 3 makes its own.

## Digests of `CampaignCostTests`

All 20 digests changed, because each snapshot now has the campaign section. Nothing else changed:

- For the proof the test was changed for one run and restored. It cut the text from `,"Campaign":{"Seed":` to the end of each capture, added `}` and hashed the rest. The section is the last member, so the rest is byte for byte the old document.
- The 20 digests without the section equal the list "Final commit" in 08-01-SUMMARY.md, compared with `diff`. This was done after task 1 and again on the code of task 2.
- The cut section was the same text in all 20 captures: the first state of a new campaign.

New digests of whole snapshots on the code of task 2, for later comparisons:

```text
dusk-small 1 c500f05d9a5b06941db192c554df5d6efca20afe3936c3718bc50cd07e87a1a4
dusk-small 100 85d3fb39d5d1eecf5be345f9820ddc03f2bc1648a3e8e48fda2787d97d6abb5f
dusk-small 150 a8ac3fcd9548286771f6a90108074475d55bed974056064a1fd98fa516d47b24
dusk-small 200 cd682a0674f5188992bf56cb6e5c04d916dd61f2bc5d60ad2c5fbb11d9814e5d
dusk-small 50 506e4f04f76895cf8354af1a4150c93c63f8cca16dbee800de1a57adcb1a224b
morning-small 1 028c84ca521741d65e18af1eec657e587043d6c1ef921e149be93d205dd6c9e6
morning-small 100 d44c4311db9ddb3086f336d9993a586ccbd82c57b4e0431653de440bc8bfcad9
morning-small 150 e9b45e69b952368e0806dd52a0203abf66b259021617f7cb61c568be360ca6a9
morning-small 200 9047c255ba0259ef135b0c695eaffc931b20828af67b9c39be784f7e2d86bb86
morning-small 50 10037a59e0b4b4f1e466cc122143b2bbf8a65320c7dc7c6f214ae49c121e8739
night 1 0ce9aca3d6feddd9adf8e8f7bb3bcc4916f748d0103fa7dfc992b425a000550c
night 15 1f51479f802a7f84227dbe55150e3a69166bbbdf8a1aec727cf390d8f9bd03d5
night 30 2bff9bd2eb405d4163055a4e45351a78d3bce224f58832de6d19351609a6dbc7
night 45 81251118a7676331e414a5f43c5ff0375094e9e8f37f22af416e9066a3a6fb45
night 60 25c47f0358f5b4167f224a6a9fbc049a1acec12b5ac15975f2079d841d51f0fb
night-corpses 1 9ecf3a9cff9a4c44edc7bfb08df04dc14661f4b009f5dbbdb1c2f14c08ce4066
night-corpses 10 594d43aed9c87d1c42397f9721836723dde41fdc482f46e560add825ea38d1a2
night-corpses 15 387a4f9aedb00d1947d31700cd65f6c826bc9e67e11a29a471fbc4e64cc61d2e
night-corpses 20 d5af557c986654146e8ef6d108dd6278de74ee927286486ba86a86a57142406d
night-corpses 5 e77e2ce354f0c472f901754d7120d7466ede2a365494e4afa49c39c0dce9c312
```

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build` on `47f6194c` | PASS, 1 of 1 |
| `basic.repository` with this page | PASS, 1 of 1 |
| The classes of tasks 1 and 2: CampaignRoot, CampCoherence, CampSeam, CampPayment, CampMovement, SurvivorsMovement, CampaignCost, CampTerritory, CampClearing, SurvivorsSnapshot | 161 passed, 0 failed |
| The same with 15 more classes that use portals, arrows, hostiles or snapshots, on the same code before the commit | 396 passed, 0 failed |

Eighteen rules were broken one at a time, and at least one test of `CampaignRootTests` failed each time. Among them: the restore of the counters, destroyed portals at the start, the call of the check, the campaign of the interval, of a payment, of a command and of a camp frame, dropped hits, the gate after a defeat, a stop behind the body, a stop beyond a barrier and the stop for arrows. The code was restored each time.

No existing test changed. The Release measurement of the step cost was not run.

## Deviations and facts for tasks 3 and 4

- **`RunSnapshotCodec.RestoreCampaign` is a private method of its own.** With the call inside `Decode` the method had 41 coupled types, and the limit is 40. `Decode` has no room left.
- **The test `CampaignChecks_ImpossiblePortals_AreRefused` exists already.** It has nine edits for the group `PORTALS` and the accepted reverse case. Task 4 adds the times and `Defenses`.
- Three more tests than the plan names: a changed camp frame keeps the campaign, a stop behind a portal keeps the portal, and an arrow meets a body at its stop.
- The game has no row with a stop yet, so no test can see that `AdvancePopulation` hands the stop to `RunLocomotion.Advance`. The first plan that fills `ZombieMovement.Control` (08-16) must prove it in a real step.
- The same is true for the calls of `HostileContacts.Follow`, `ZombieStrikes.Act` and `ReleaseControlled`: they are in place, and the plans that fill them prove them.
- **The session does not check an inventory that `Settle` changed.** It checks only the world. A rule that adds or removes items must keep the inventory valid itself.
- The world that `HostileContacts.Follow` returns is not validated again when the camp tick keeps it. Movement and hits of the flight have the same rule today.
- Every rule body returns its input on purpose. These are the stubs of the plan; outline 2.2 names the plan that fills each one.

---
phase: 08-zombie-campaign-and-outcomes
plan: "06"
subsystem: campaign-core
status: complete
tags: [campaign, settle, snapshot, clock, checks]
requires: ["08-01", "08-04", "08-43"]
provides: [RunCampaign, CampaignMoment, CampaignFrame, CampaignClock, CampaignStage, CampaignChecks, PortalHit, CampInterval.Campaign, "one empty rule per file", "snapshot section Campaign"]
affects: ["08-10 to 08-24", "08-31", "08-33", "Phase 9"]
tech-stack:
  added: []
  patterns: [one settle seam for all campaign rules, state records that are also the snapshot rows]
key-files:
  created:
    - src/godot-game/core/campaign/RunCampaign.cs
    - src/godot-game/core/campaign/CampaignClock.cs
    - src/godot-game/core/campaign/CampaignStage.cs
    - src/godot-game/core/campaign/CampaignChecks.cs
    - src/godot-game/core/campaign/CampaignMoment.cs
    - src/godot-game/core/campaign/CampaignFrame.cs
    - src/godot-game/core/campaign/CampaignData.cs
    - src/godot-game/core/combat/PortalHit.cs
    - src/godot-game/tests/verification/CampaignRootTests.cs
    - src/godot-game/tests/verification/CampaignClockTests.cs
  modified:
    - src/godot-game/core/session/SessionRevisions.cs
    - src/godot-game/core/session/SessionOpening.cs
    - src/godot-game/core/session/SessionCommands.cs
    - src/godot-game/core/session/RunPublication.cs
    - src/godot-game/core/camp/CampInterval.cs
    - src/godot-game/core/camp/CampCandidate.cs
    - src/godot-game/core/camp/RunCampPayment.cs
    - src/godot-game/core/camp/RunCampPolicy.cs
    - src/godot-game/core/combat/CombatState.cs
    - src/godot-game/core/combat/RunProjectiles.cs
    - src/godot-game/core/world/RunLocomotion.cs
    - src/godot-game/core/snapshot/RunSnapshotCodec.cs
    - src/godot-game/core/snapshot/RunSnapshotDocument.cs
decisions: []
requirements-completed: [WORLD-03]
metrics:
  completed: 2026-12-22
actuals:
  tokens: 40300
  tasks: 4
  commits: 5
plan_head_before: 7df98eb6818ff67490b920c7e5a091fe5f01530e
plan_head_after: d1dc386efc8f55ce895a16e1af208982d180ce48
---

# Phase 8 Plan 06: Campaign root Summary

**Every run carries one campaign state. All campaign rules have their file and their call place in one settle seam, every dusk and dawn reaches them once at its exact instant, and a snapshot with an impossible campaign is refused as a whole.**

The game plays as before: apart from the clock, every rule still returns its input. No name or signature of outline 2.1, 2.2 or 2.5 changed, and the outline has no edit.

| Commit | Content |
| --- | --- |
| `abdc9d39` | State, snapshot section, checks of the portals |
| `47f6194c` | Settle seam and every call place |
| `252ed167` | Handover between the two agents (removed again, its content is here) |
| `21bf76a7` | Clock markers and stage |
| `d1dc386e` | Refusals of a changed snapshot |

## Rules, in the order of `RunCampaign.Settle`

`frame` is `CampaignFrame frame`, and the result is a `CampaignFrame` where nothing else is said.

| Order | Rule | Signature | File under `core/campaign/` |
| ---: | --- | --- | --- |
| 1 | `PortalDamage.Apply` | `(frame)` | `portals/PortalDamage.cs` |
| 2 | `ZombieExit.Apply` | `(frame)` | `zombies/ZombieExit.cs` |
| 3 | `CampaignClock.Cross` | `(frame)` | `CampaignClock.cs` |
| 3, dusk | `ReleaseQueue.Release` (`until` = the boundary, `inclusive` false), `RegularWaves.Nightfall`, `DawnRetreat.End` | see below | `waves/`, `zombies/` |
| 3, dawn | `ReleaseQueue.Release` (the same), `RegularWaves.Dawn`, `DawnRetreat.Order` | see below | `waves/`, `zombies/` |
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

A later plan fills the body of its rule and edits neither `RunCampaign.cs` nor `SessionRevisions.cs` nor `CampInterval.cs`. The owner of each rule stands in outline 2.2.

## Clock

- `CampaignClock.Due` lists the dusks and dawns in (previous, now] that are above the day markers, oldest first, as `(int day, bool night, long at)`. The instants come from `RunCampClock.Segments`. `Cross` runs the boundary rules for each of them.
- A dusk has the number of the day it ends, so night 2 begins at 1,500,000 ms.
- **The marker moves after the rules of its boundary.** Inside `Nightfall(day, at)` the frame still has `LastNightDay` of the night before.
- A step over more than about 260 boundaries acts on the newest only, as the camp clock does. Play never makes such a step.
- A run that is restored exactly at a boundary with an old marker does not act on it any more, because the next interval starts there.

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
| `CampaignClock` | `Cross(frame)`, `Due(RunCampaign campaign, CampClockState clock, CampInterval interval)` |
| `CampaignStage` | `Of(RunDefinitions definitions, int day)`, from 0 |
| `CampaignChecks` | `Validate(RunPublication root)` and the limits `PortalCount`, `MaximumPortalHealth`, `MaximumWaves`, `MaximumWaveCount`, `MaximumWaveMilliseconds`, `MaximumSpans` |

- `StopX` is in the coordinates of `PositionSubunitsExact`: world X minus `World.Origin.X`.
- **The empty campaign has 0 in every counter**, also in `NextTrigger` and `LastDawnDay`. Its seed is 0, its contract is the pinned one and its outcome is `Open`. The group `COUNTERS` checks exactly this.
- A new authored campaign has `NextTrigger` 1, `LastDawnDay` 1 (`Opening.InitialDay`) and 0 in the others.
- The section `Campaign` is the last member of the snapshot document. That made the digest proof below possible.

## Refusals

The problem is `RUN_SNAPSHOT_CAMPAIGN_` plus the group. "Past" means from 0 to the time of the root.

| Group | Accepted only |
| --- | --- |
| `COUNTERS` | Pinned contract; `NextTrigger` from 1, the other numbers from 0; both day markers up to the day of the clock; `LastMark` past. Without portals: no row, only zeros, the outcome `Open` |
| `PORTALS` | The six IDs of the territory in ordinal order; health 0 to 1,000,000 and 0 exactly when destroyed; a destroyed portal has an inactive territory row; both times past; `Defenses` from 0 |
| `WAVES` | At most 256, in ID order; ID, kind and source fit; the source lives; triggers from 1, below `NextTrigger`, each once; `TriggeredAt` ≤ `ReadyAt` ≤ `StartedAt`, past, only `ReadyAt` up to 600,000 ms ahead; count 1 to 1,000; window 1 to 600,000 ms; stage 0 to 100; seven weights from 0 with the sum 100; `Released` up to the count, and 0 before the start; a quality of 1 to 128 characters |
| `ZOMBIES` | In ID order; `zombie-` with the number as `D6`, from 1 to `LastZombie`; a hostile population row with an archetype role; known source and destination portal; known mode; direction -1 to 1; `StopX` up to 320,000 to each side |
| `WARRIORS` | In ID order; an own survivor; left or right |
| `ORDERS` | In ID order, one for each side; ID fits side and `LastOrder`; a portal of this side, also a destroyed one; at least one member, all own survivors, each once over both orders; a payer ID; start past |
| `EXPLORED` | At most 64 spans from left to right without a shared place, inside -320,000 to 320,000 |
| `OUTCOME` | Time and day together, time past, day 1 to today; a victory with six destroyed portals; dismissed only after a victory; a defeat exactly when there is a cause |

- A number in an ID has one form only: no sign, no leading zero except the six digits of a zombie.
- The JSON reader itself refuses a missing or null list, also `Weights` and `Members`. Its problem starts with `RUN_SNAPSHOT_DOCUMENT`.
- **Accepted on purpose:** an archetype row without a record (it never moves), and a record whose wave is gone. A dead warrior or member and an inactive territory row with a living campaign portal are accepted too.
- **Not refused, because the plan does not list it:** spans that only touch, the order of `Members`, a defense wave with a number above `Defenses`, a retaliation for a portal that still lives, a regular wave of a later day, and a `LastNightDay` of today in daylight. 08-15 skips a wave ID that exists, and 08-12 merges spans again, so none of them breaks a run.

## Test helpers

| Helper | Use |
| --- | --- |
| `CampaignRootTests.Authored(destroyed)` | An authored run at 0 ms with the survivors at the main building |
| `CampaignRootTests.Moment(root, duration, candidate, campaign)` | A hand-made moment from a root to `duration` ms later |
| `CampaignRootTests.Section(root)`, `Rows(root, name)`, `Row(root, name, index)`, `Taken(rows, index)` | The campaign section of a captured snapshot as JSON |
| `CampaignRootTests.Full()`, `Won()`, `Refused(...)`, private | A state with a row in every list, a won run, and a list of refused edits. Make them internal when another class needs them |
| `CampaignClockTests.Before(session, boundary, day, night)`, private | Brings a run to 1 s before a dusk or dawn, with the markers and the camp work of that day |

Use them with `CampOrderTests.Seed(session, edit)` for an accepted edit and `CampSeamTests.RejectEdit(session, baseline, edit, problem)` for a refused one. `RejectEdit` compares the root by reference and the bytes.

## Digests of `CampaignCostTests`

**New list, on `d1dc386e`.** Compare later plans with it:

```text
dusk-small 1 c500f05d9a5b06941db192c554df5d6efca20afe3936c3718bc50cd07e87a1a4
dusk-small 100 67685d6106c5dca0e6884d9201cf19e12aaba854d1d0cad83c5936b134b3e855
dusk-small 150 c04afe38cb586282c6e6f16d40fe9714fefabd8f27d6696d69968e1bc5c24fb4
dusk-small 200 a5e559666a10f74728666931d164127e1073efa2a3d29752eab0b87820c79059
dusk-small 50 506e4f04f76895cf8354af1a4150c93c63f8cca16dbee800de1a57adcb1a224b
morning-small 1 028c84ca521741d65e18af1eec657e587043d6c1ef921e149be93d205dd6c9e6
morning-small 100 d44c4311db9ddb3086f336d9993a586ccbd82c57b4e0431653de440bc8bfcad9
morning-small 150 e9b45e69b952368e0806dd52a0203abf66b259021617f7cb61c568be360ca6a9
morning-small 200 9047c255ba0259ef135b0c695eaffc931b20828af67b9c39be784f7e2d86bb86
morning-small 50 10037a59e0b4b4f1e466cc122143b2bbf8a65320c7dc7c6f214ae49c121e8739
night 1 0687698f6cac83fdd288b7f5f02c3063585a07349137847d625707da1c063a7e
night 15 f8d557f3b49786903e2bf7687cae3b7234032ae78b7b4f2b496ba0ef069b76c6
night 30 31f566e2b9f6c504c922a42a16bf2955b026f8696adfb275d0b6b074ace34a4b
night 45 ea2faeb9f2972ce2d1cc265b29fe0ca19a6729f38e64f7e1267bafbcc3601702
night 60 e28c2ec13a4766191654e30f273f710496012260360744e4f9d88f60655d1b43
night-corpses 1 de1d311c8a43d28429fbb1fed69401be729ca337b413cf17a2c2024368e3155b
night-corpses 10 5e01fdd6c9da7787ed9dbaa63d5cafd03b437fcf1dd76dbf7c725f300cf573e8
night-corpses 15 80a8cc4776dba62145a8f22f99f4ab685feb9984dfa513ddc7a73dbf920181e5
night-corpses 20 119c773c395f8e7adac79e819e8cd7ed055af53cf970c15153ed5cde330bacfe
night-corpses 5 22287f07083cdf8d125f2154adb6cc762c3f5699f3d6663d0f70033c42d01cd7
```

How to get it: set `KZ_CAMPAIGN_COST` to an absolute file path and run `--filter-method "*CampaignCost_Scenes*"`. The lines start with `COST digest`.

All 20 differ from 08-01-SUMMARY.md, because each snapshot now has the campaign section. The proof that nothing else changed, repeated on `d1dc386e`:

- The section is the last member of the document. For one run the test cut the text from `,"Campaign":{"Seed":` to the end, added `}` and hashed the rest. Then the test file was restored.
- The 20 digests of the rest equal the list "Final commit" of 08-01-SUMMARY.md, compared with `diff`.
- The section has two texts in the 20 captures. They differ only in `LastNightDay`: 0 before the first dusk, 1 after it.
- So task 3 changed 13 digests of the list in the handover: `dusk-small` from step 100 on, `night` and `night-corpses`. The other 7 are equal.

Keep `Campaign` the last member of the document, or this method stops working.

## Checks

| Check on the code of `d1dc386e` | Result |
| --- | --- |
| `basic.strict-build` | PASS, 1 of 1 |
| `basic.repository` with this summary | PASS, 1 of 1 |
| The classes of tasks 2, 3 and 4 with `CampClockTests` | 197 passed, 0 failed |
| All 38 classes that restore or edit a snapshot | 590 passed, 0 failed |
| `git diff --stat START..HEAD -- src/godot-game/tests` | Only the two new classes |

- Each main rule was broken once and a test failed: 18 rules of tasks 1 and 2, 6 of the clock, 52 conditions of the checks. The code was restored each time.
- One clock mutation first survived: the comparison with the day markers. The rule moved into `Due`, where a test sees it.
- The Release measurement of the step cost was not run.

## Deviations and facts for later plans

- **`CampaignClock.Due` is an extra internal method.** The boundary rules are empty, so only the list can show order and idempotency.
- `RunSnapshotCodec.RestoreCampaign` is a method of its own, because `Decode` is at the limit of 40 coupled types. `Decode` has no room left.
- `SessionPersistence.cs` is in the file list of the plan but needed no change.
- The checks go beyond the table of the plan in small things: no negative time, day 1 to today for an outcome, the order of `Orders`, and no empty text for quality, wave, target and payer. `CampaignChecks.cs` has 289 lines and 19 of 20 methods. A new group needs a second class.
- **The order of the calls inside a boundary is not tested yet.** 08-15 and 08-23 prove it: a release due before the dusk comes before the new wave, and one due exactly at dawn has expired.
- The game has no row with a stop yet, so no test sees that a step uses it. 08-16 proves it. The same is true for `HostileContacts.Follow` (08-10, 08-16), `ZombieStrikes.Act` (08-18) and `ReleaseControlled` (08-19).
- **The session checks only the world after `Settle`, not the inventory.** A rule that adds or removes items must keep the inventory valid itself (08-15, 08-23).
- The world that `HostileContacts.Follow` returns is not validated again when the camp tick keeps it. Movement and hits of the flight have the same rule today.
- **A stored wave can name a quality that the present table no longer has.** The checks accept it, because a changed table is no reason to refuse. The plans that read it (08-07, 08-15) must not fail on it.

## Known Stubs

Every rule body except `CampaignClock.Cross` returns its input on purpose. Outline 2.2 names the plan that fills each one.

## Open points

None that stop a later plan.

## Self-Check: PASSED

All files above exist, and the commits are in the branch.

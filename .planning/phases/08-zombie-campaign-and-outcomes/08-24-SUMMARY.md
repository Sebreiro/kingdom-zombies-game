---
phase: 08-zombie-campaign-and-outcomes
plan: "24"
subsystem: wire
status: complete
tags: [wire, explored-ground, portals, rallies, spit, outcome, privacy]
requires: ["08-08", "08-09", "08-12", "08-14", "08-19", "08-20", "08-21", "08-22", "08-23"]
provides: [CampaignProjections, CampaignProtocol, CampaignWorld.Stage, CampaignWorld.Explored, CampaignWorld.Portals, CampaignWorld.Rallies, CampaignWorld.Outcome, EquipmentProjectionArrow.Type, EquipmentProjectionImpact.Type, FoundationCoordinator.DismissVictory]
affects: ["08-25", "08-26", "08-27", "08-28", "08-29", "08-30", "08-31", "08-32", "08-40", "08-42"]
tech-stack:
  added: []
  patterns: [one filter in the core before anything is encoded]
key-files:
  created:
    - src/godot-game/core/projections/CampaignProjections.cs
    - src/godot-game/game/foundation/campaign/CampaignProtocol.cs
    - src/godot-game/game/foundation/campaign/PortalRow.cs
    - src/godot-game/game/foundation/campaign/RallyRow.cs
    - src/godot-game/game/foundation/campaign/OutcomeRow.cs
    - src/godot-game/tests/verification/CampaignWireTests.cs
  modified:
    - src/godot-game/core/projections/CampProjections.cs
    - src/godot-game/core/projections/HostileProjections.cs
    - src/godot-game/core/projections/RunProjections.cs
    - src/godot-game/core/campaign/definitions/ProgressionReader.cs
    - src/godot-game/game/foundation/camp/FoundationCampProtocol.cs
    - src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs
    - src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs
    - src/godot-game/game/foundation/campaign/CampaignWorld.cs
    - src/godot-game/game/foundation/inventory/EquipmentProjectionArrow.cs
    - src/godot-game/game/foundation/inventory/EquipmentProjectionImpact.cs
    - src/godot-game/game/foundation/inventory/FoundationEquipmentProjection.cs
    - src/godot-game/game/foundation/network/FoundationProtocol.cs
    - src/godot-game/game/foundation/network/ProtocolFrame.cs
    - src/godot-game/game/foundation/session/FoundationCoordinator.cs
    - src/godot-game/game/foundation/session/FoundationPublicWorld.cs
    - src/godot-game/game/foundation/sound/characters/SoundBows.cs
    - src/godot-game/game/foundation/world/AppearanceTimeline.cs
    - src/godot-game/game/foundation/world/FoundationAppearance.cs
    - src/godot-game/game/foundation/world/StuckArrows.cs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 43304
  tasks: 4
  commits: 9
plan_head_before: 6c1ee7ca95ce77d20bcfe7ad2b08a2c8f2c676ba
plan_head_after: 3c7c219bb42f1c77afce7596d9eb5308f7c2fb0c
---

# Phase 8 Plan 24: Campaign rows of the public world Summary

**The host sends every campaign fact that a view needs, and nothing about unexplored ground, waves or the seed. A guest reads all of it typed from `CampaignWorld` and from the typed frame. Only the host can close the victory card.**

| Commit | Content |
| --- | --- |
| `89a119dc` | `HostileRowsTests`: the map of the crowd tests is explored (U-43) |
| `e9b02e86` | Task 1: stage, explored ground, known portals, filter |
| `eb25a4a9` | Task 2: rallies, spit, impacts, outcome, Continue |
| `b155aec5` | `SpitAndAcidTests`: one older test of this phase adapted (U-43) |
| `4b9088ff` | Task 3: every refusal of a wave count names 1000 |
| `a010ea5c` | Task 3: hidden facts and E057 (tests only) |
| `c298c4fe` | Task 4: drivers (tests only) |
| `bc405692` | No card after a defeat (tests only) |
| `3c7c219b` | Hidden pile (tests only) |

The requirements ZOMB-03, WORLD-01, ARMY-02, ARMY-03 and RUN-07 are helped, not completed: their views come in 08-25 to 08-32.

## Names for later plans

A guest reads "Before" until the first publication has arrived. `CampaignWorld.Exists` is false then.

| Name | File | Meaning | Before |
| --- | --- | --- | --- |
| `CampaignWorld.Stage` (int) | `game/foundation/campaign/CampaignWorld.cs` | Difficulty stage from 0. No upper limit | 0 |
| `CampaignWorld.Explored` (`ImmutableArray<(double from, double to)>?`) | same | Explored spans from left to right. Null means "nothing known", not "nothing explored" | null |
| `CampaignWorld.Portals` (`ImmutableArray<PortalRow>`) | same | Known portals in ID order | empty |
| `CampaignWorld.Rallies` (`ImmutableArray<RallyRow>`) | same | Left rally, then right rally. No row in a run without a camp | empty |
| `CampaignWorld.Outcome` (`OutcomeRow?`) | same | Victory and defeat, null while there was neither | null |
| `CampaignWorld.Defeated` (bool) | same | The run is lost | false |
| `CampaignWorld.VictoryShown` (bool) | same | Won, not closed by the host, not followed by a defeat. Can be true in the first world | false |
| `PortalRow` | `game/foundation/campaign/PortalRow.cs` | `Id`, `X`, `Health`, `Maximum` (double), `DestroyedAt` (`long?`, null while it stands) | no row |
| `RallyRow` | `game/foundation/campaign/RallyRow.cs` | `Id`, `Side`, `X`, `Stationed`, `Ready`, `Needed`, `Melee`, `Archers`, `Unarmed`, `Next`, `State`, `Order`, `Target`, `Out`, `OnTheWay` | no row |
| `OutcomeRow` | `game/foundation/campaign/OutcomeRow.cs` | `VictoryAt`, `VictoryDay`, `Dismissed`, `DefeatAt`, `DefeatDay`, `MainDestroyed`, `NoSurvivors` | null |
| `EquipmentProjectionArrow.Type` | `game/foundation/inventory/EquipmentProjectionArrow.cs` | `Arrow` or `Spit`. `EquipmentProjectionFrame.Arrows` has both | no frame |
| `EquipmentProjectionImpact.Type` | `game/foundation/inventory/EquipmentProjectionImpact.cs` | `Arrow` or `Spit`. `Target` is empty when the host does not name the target | no frame |
| `FoundationCoordinator.DismissVictory()` | `game/foundation/session/FoundationCoordinator.cs` | Closes the card for everybody. True only when this call closed it. On a guest always false, without a packet | false |
| `CampaignProtocol` | `game/foundation/campaign/CampaignProtocol.cs` | `Collections`, the field lists, `ValidateRow`, `ValidateStage`, `ValidateOutcome` | |
| `CampaignProjections` | `core/projections/CampaignProjections.cs` | `Visible(root, x)`, `Seen(root, shot)`, `Target(root, id)`, `HiddenLoot(root, id)`, `Explored`, `Portals`, `Rallies`, `Outcome` | |

- `RallyRow.State` is `None`, `Out` or `Returning`. `RallyRow.Side` is `Left` or `Right`. `Next`, `Order` and `Target` are IDs or null.
- `RallyRow.Next` is null both for an unexplored next portal and for a side without a living one. The host does not tell which.
- The price and the reason of a player come from its private `camp` scope: the rows `camp-assault` and `camp-recall` with `TargetId` = rally ID, `Price` and `Status`. They are there only while the survivor stands at this rally.
- A view test builds a `CampaignWorld` with `CampaignWorld.Read(readback, binding)` from sample JSON.

## Rows on the wire

One example each. The protocol number stays 5.

| Place | Example |
| --- | --- |
| `Clock` | `{"Day":1,"Night":false,"PhaseStartedAt":0,"PhaseEndsAt":600000,"Stage":0}` |
| `Explored` | `{"Id":"explored","Spans":[-24000,100000]}` |
| `Portals` | `{"Id":"right.portal.1","X":100000,"Health":2500,"Maximum":2500,"DestroyedAt":null}` |
| `Rallies` | `{"Id":"left.rally","Side":"Left","X":-9000,"Stationed":8,"Ready":8,"Needed":8,"Melee":4,"Archers":4,"Unarmed":0,"Next":"left.portal.1","State":"None","Order":null,"Target":null,"Out":0,"OnTheWay":0}` |
| `Spits` | `{"Id":1,"X":19201.436,"Y":1552.086,"VelocityX":-7.986,"VelocityY":-0.479}` |
| `Impacts` | `{"Id":1,"X":10250.000,"Y":1015.000,"VelocityX":-7.986,"VelocityY":-0.479,"Kind":"Survivor","TargetId":"survivor-01","At":1420.941779,"Type":"Spit"}` |
| header `Outcome` | `{"VictoryAt":0,"VictoryDay":1,"Dismissed":true,"DefeatAt":500,"DefeatDay":1,"MainDestroyed":true,"NoSurvivors":true}` or `null` |

Order of the collections: `Actors, Hostiles, Corpses, Bodies, Defenses, Loot, Arrows, Spits, Impacts, Explored, Portals, Rallies, Sites, Plants, Wildlife, People, Guards, CampEvents`.

## Where explored ground filters

`CampaignProjections.Visible` holds the only call of `ExploredGround.Contains` in the projections. A run without a campaign hides nothing.

| What | Where |
| --- | --- |
| Living and dead zombies | `HostileProjections.Alive`, `Dead`, before the chunks form |
| Portals | `CampaignProjections.Portals` |
| Spit, and arrows shot by a zombie, also by one that left | `CampaignProjections.Seen` |
| Every end of a shot | `RunProjections.Public`, `Impacts` |
| Generated piles | `RunProjections`, `Loot` |
| Targets in `Guards`, `People` and `Impacts` | `CampaignProjections.Target` gives null |
| `Next` of a rally | `RallyOffer.For` (08-19) |

## Proof that nothing leaks

`Hidden_Facts_AreInNoByte` searches every packet to a guest and its private views, after 21 seconds with three waves. With the filter removed (`Visible` always true) it failed, together with five other tests. The try is undone.

`Phase08_E057_StaleGuestProgression_HostDataDecides` sends six packets of a guest before and after the event: a later action with progression data at the top, in the frame and in the request, the world of the host as it was and under the name of the guest, and the old action again. The host refuses four of them. The waves equal those of a host without a guest.

**Mutations, one at a time, then restored.** Each one failed at least one test: no filter; targets named; arrows of zombies shown; a shooter that left not known; hidden piles shown; stage always 0; impact type always `Arrow`; `OnTheWay` = `Out`; card shown after Continue; card shown after a defeat; no pending publication after Continue; a dismissal without a victory accepted; a negative rally count accepted; spit without its type in both places of `AppearanceTimeline`; spit in `StuckArrows`; spit in both loops of `SoundBows`; unknown members of a frame accepted; `Outcome` missing in the parts; the old limit of the wave count.

No unit test covers one change: tower archers aim at zombies again (`FoundationCampWorld`). It needs the engine, so please look at it in 08-42.

## Build cost (U-14)

Release build with `DEBUG` defined, as in 08-08. 300 zombies, 100 survivors, 500 corpses, 60 builds, one process. PC load before the runs: 0 0 0 0 3 % and 0 0 1 0 1 %. **The target of 8 ms is met.**

| Median / worst in ms | Run 1 | Run 2 | 08-08, run 1 | 08-08, run 2 |
| --- | --- | --- | --- | --- |
| Build | **6.32** / 8.18 | **6.99** / 9.48 | 6.41 / 9.79 | 5.74 / 11.91 |
| Encode | 1.94 / 4.80 | 2.45 / 5.95 | 2.39 / 5.85 | 2.21 / 3.54 |
| Check on a guest | 7.68 / 11.77 | 9.11 / 16.55 | 8.88 / 15.96 | 8.01 / 19.25 |

The world has 4 parts and 110,496 bytes; 08-08 had 98,568 bytes. This plan did not look for the share of each plan in between. The new parts `explored` and `portals` cost 0.00 to 0.02 ms, `people` with its targets 0.47 to 0.56 ms (0.15 to 0.39 before).

## Existing tests that changed

| Test | Change | Decision |
| --- | --- | --- |
| `CampFixtureTests` | No portal is public at the start. A survivor beside the first left portal makes it public | U-15 |
| `CampWireTests` | Exact texts of clock and portals; `SeededCamp` has six portals and explored ground; the new collections | U-24 |
| `WorldProportionTests` | One portal row by hand | U-24 |
| `HostileRowsTests` | Two tests explore the map for their crowd. `Zombie`, `Enter` and `Explore` are internal | U-24, U-43 |
| `CampaignDefinitionsTests` | Two texts name 1000 instead of 10000 | U-36, U-43 |
| `SpitAndAcidTests.PublicWorld_Spit_IsNoArrow` | Expects the spit in the typed frame with the type `Spit`. Before it expected only the arrow | U-43 |
| `ZombieRetreatTests` | `SetClock` is internal, new helper `Leaving`. No test changed | U-43 |
| `AppearanceTimelineTests`, `StuckArrowsTests`, `BowSoundTests` | One new test each | plan |
| `camp-headless.cjs`, `camp-headless-lan.cjs`, `camp-lan.cjs` | New collections, `DestroyedAt` instead of `Active` | U-24 |
| `camp-solo.cjs` (`camp.solo.night`) | Portal place from the map file, no row before the walk. **Not run**: 08-42 | U-15 |
| `survivors-headless.cjs` | The health of a known portal is public | U-24 |

## Checks

| Check | Result |
| --- | --- |
| `check.cjs --case basic.strict-build` | PASS on `3c7c219b` |
| `check.cjs --case basic.repository` | PASS with this summary |
| 86 classes that read the public world, the campaign or the portals | 1613 of 1613 |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests` | 19 of 19 |
| Self-tests of `camp-drivers` and `survivors-drivers` | 588 of 588 |
| `camp.headless`: clearing, guards, lan.races, lan.orders, lan.spectator | PASS |
| `survivors.headless`: world, combat, lifecycle, bow-draw, lan-privacy | PASS |
| `basic.headless` | PASS |

**Not run:** any game window, the whole tier, the long groups.

## Deviations from Plan

1. **The last place without a view of the portal is 75,999, not 76,001.** The plan says "at X 76,001 none". The sight is 24,000 and the portal stands at 100,000, so a walk from the camp sees it at 76,000.
2. **`PublicWorld_Spit_IsNoArrow` had to change.** The plan says that it passes without an edit. It also read the typed arrows, and the plan itself puts the spit there.
3. **More is hidden than the plan names:** a generated pile or corpse on unexplored ground has no `Loot` row, and its ID in a target becomes null. Without this a pile would show where something happened.
4. **`CampaignProjections.Target` is shared** by `Guards`, `People` and `Impacts`, instead of one private helper in `CampProjections`.
5. **A nameless target is accepted only for `Kind` `Survivor`.** For another kind the guest refuses the impact, because the host never sends it.
6. **`ReadCount` still explains a number above 1000** with "the largest wave that a saved run can hold". Every other wrong value says "a whole number from 1 to 1000".
7. **`convergence` in `camp-headless.cjs` also fails** when no frame has a compared member, so a reader cannot drop one unseen.
8. **Commits:** four more small test commits than planned: explored ground in `HostileRowsTests`, the adapted spit test, the card after a defeat, the hidden pile.

## For later plans

- **08-25, 08-32:** read spit only from `EquipmentProjectionFrame.Arrows` and `Impacts` by `Type`. `StuckArrows`, `SoundBows` and `FoundationAppearance.ProjectArrows` leave spit out.
- **08-26:** a portal at the edge of the view may have no row yet. It appears when a survivor comes within 24 u.
- **08-28:** `Explored` null means that no map can be drawn yet.
- **08-29:** "there is no squad" is `State` `None`. The answer `SquadReturning` of the recall row does not say it. When a squad is still inside the border, a recall goes from `Out` to `None` at once.
- **08-30:** `VictoryShown` can be true in the first world of a guest. `Outcome.VictoryDay` stays after a defeat.
- **Accepted rest (T-08-119):** the numbers of arrows, zombies and corpses have gaps, so a gap says that somebody shot or that a zombie exists, but not where.

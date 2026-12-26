---
phase: 08-zombie-campaign-and-outcomes
plan: "31"
subsystem: test-fixtures
status: complete
tags: [fixtures, scenarios, audit, siege, portals, release]
requires: ["08-07", "08-17", "08-20", "08-23", "08-24"]
provides: [fixture-portal-attack, "mode camp-last-portal", "mode camp-siege", FoundationSession.ReadCampaignAudit, CampaignAudit.Read, CampaignFixtureTests]
affects: ["08-32", "08-34", "08-35", "08-36", "08-37", "08-38", "08-39"]
tech-stack:
  added: []
  patterns: [a fixture adds one fact and leaves the rest to the normal rules, one list of test-only names that a parse without DEBUG must not find]
key-files:
  created:
    - src/godot-game/core/projections/CampaignAudit.cs
    - src/godot-game/tests/verification/CampaignFixtureTests.cs
  modified:
    - src/godot-game/core/combat/CampCombatFixture.cs
    - src/godot-game/core/combat/RunCombatFixture.cs
    - src/godot-game/core/projections/RunActionDispatch.cs
    - src/godot-game/core/session/FoundationSession.cs
    - src/godot-game/game/foundation/automation/FoundationAutomation.cs
    - src/godot-game/game/foundation/session/FoundationFixtureEntry.cs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 18200
  tasks: 3
  commits: 5
plan_head_before: eba602d2e8eb8d5d5d32709063f80c4818a9e3dd
plan_head_after: 5145b08482f59338531a96cd9b387566b60c0a35
---

# Phase 8 Plan 31: Campaign fixtures and audit read Summary

**A driver can start before the last portal or in a defended camp, hit any living portal with one request, and read every hidden fact of the campaign. The normal rules do all the rest, and a release build has none of it.**

## Setups for the scenario plans

A driver writes the mode into `fixture.request` before it presses Start or Host. The file may hold at most 16 characters; `camp-last-portal` has exactly 16. All modes use the authored map.

| Name | New | What the world looks like |
| --- | --- | --- |
| `camp` | no | Nothing built, two passive stand-ins 1 u inside the reach of the first left tower site |
| `camp-breach` | no | As `camp`, stand-ins 6 u from the main building |
| `camp-portal` | no | As `camp`, stand-ins on the right, `left.portal.1` destroyed |
| `camp-works` | no | As `camp-portal` but all portals live, 5,000 more money in the stash |
| `camp-last-portal` | yes | As `camp`, but only `right.portal.1` lives, with 2,500 health. The other five were destroyed at time 0 |
| `camp-siege` | yes | Walls, a tower, six armed warriors, a full stash. No stand-in. All six portals live |

**`camp-siege` in detail**

- `left.wall.1` at -25 u, `right.wall.1` at 25 u, `left.tower.1` at -21 u, each tier 1 with full health. The camp borders are at -25 u and 25 u, the rallies at -20 u and 20 u.
- `survivor-01` belongs to the host and has no job. `survivor-08` has no job.
- `survivor-02` to `-04` are melee warriors with a club (IT-04). `survivor-05` to `-07` are archers with a bow (IT-07) and 30 arrows.
- Sides from the first publication: left 02, 04, 06; right 03, 05, 07. After 15 s everybody stands at a post 22 u from the center.
- The stash has the usual start and 10 clubs, 10 bows, 300 arrows and 5,000 money more. In total: 15 clubs, 15 bows, 540 arrows, 7,000 money.
- One player and four players get the same people, items and campaign facts.

**`fixture-portal-attack`** is an input request with `Target` (a portal ID) and `Damage` (above 0, at most 10,000, parts allowed). Other members do not count.

| Answer | When |
| --- | --- |
| `Accepted` | The portal took the hit. Damage, defenders, retaliation, lost waves, returning squads and a victory are in the same publication |
| `InvalidAction` | Wrong, missing or doubled `Target` or `Damage`; unknown or destroyed portal |
| `Unavailable` | The mode has no camp |
| `AccessLost` | No fixture mode, a guest, no control, an ended run |
| `StaleRequest` | An older sequence. The same sequence repeats its answer and hits once |

The hit belongs to the survivor of the host. It needs no reach and leaves no row in `PortalHits`.

**Each of these answers is acknowledged, a refusal too.** The answer stands in the frame record as `runAction.status`. The other fixture actions still fail the driver with `DRIVER_ACTION` when they are refused.

## The audit row

`FoundationSession.ReadCampaignAudit()` gives one `JsonElement`, or null in a closed session. 08-32 writes it to a file. Every mode gives the same members. All places are in thousandths of a unit, all times in milliseconds of the run.

| Member | Content |
| --- | --- |
| `Elapsed`, `Day`, `Seed`, `RuntimeContract` | Clock and random source |
| `NextTrigger`, `LastZombie`, `LastOrder`, `LastMark` | Counters |
| `Waves` | `Id`, `Kind`, `SourceId`, `Trigger`, `TriggeredAt`, `ReadyAt`, `StartedAt`, `Released`, `Inputs` (`Stage`, `Count`, `WindowMs`, `Weights`, `Quality`) |
| `Zombies` | Only living ones: `Id`, `Archetype`, `WaveId`, `SourceId`, `Mode`, `DestinationId`, `TargetId`, `X`, `Health`, `Maximum`, `Items` (`Id`, `Definition`, `Quantity`, `Durability`) |
| `Portals` | All six: `Id`, `X`, `Health`, `Maximum`, `DestroyedAt`, `LastDefenseAt`, `Defenses` |
| `PortalHits` | Arrows that met a portal in this publication: `SourceId`, `TargetId`, `At`, `Damage`. `Damage` is what the portal lost, so the last arrow can have less than its weapon |
| `Explored`, `Warriors`, `Orders` | `From`, `To`; `SurvivorId`, `Side`; `Id`, `Side`, `PortalId`, `Phase`, `Members`, `Payer`, `StartedAt` |
| `Outcome` | `VictoryAt`, `VictoryDay`, `Dismissed`, `DefeatAt`, `DefeatDay`, `MainDestroyed`, `NoSurvivors` |

An example from `camp-siege`, 2,000 ms after a hit of 1 on `right.portal.1`. The test added the order by hand. Lists are shortened.

```json
{"Elapsed":898500,"Day":1,"Seed":1583758744,"RuntimeContract":"dotnet-10.0.15/next-int64-v1",
 "NextTrigger":2,"LastZombie":1,"LastOrder":1,"LastMark":44,
 "Waves":[{"Id":"wave.defense.right.portal.1.1","Kind":"Defense","SourceId":"right.portal.1","Trigger":1,
  "TriggeredAt":896500,"ReadyAt":898500,"StartedAt":898500,"Released":1,
  "Inputs":{"Stage":0,"Count":6,"WindowMs":10000,"Weights":[75,20,0,0,0,5,0],"Quality":"Q0"}}],
 "Zombies":[{"Id":"zombie-000001","Archetype":"shambler","WaveId":"wave.defense.right.portal.1.1",
  "SourceId":"right.portal.1","Mode":"Attack","DestinationId":null,"TargetId":"right.wall.1","X":102000,
  "Health":65,"Maximum":65,"Items":[{"Id":207,"Definition":"IT-03","Quantity":1,"Durability":97.2}]}],
 "Portals":[{"Id":"right.portal.1","X":100000,"Health":2499,"Maximum":2500,"DestroyedAt":null,
  "LastDefenseAt":896500,"Defenses":1}],
 "PortalHits":[],"Explored":[{"From":-32000,"To":124000}],
 "Warriors":[{"SurvivorId":"survivor-02","Side":"Left"}],
 "Orders":[{"Id":"assault.left.1","Side":"Left","PortalId":"left.portal.1","Phase":"Outbound",
  "Members":["survivor-02","survivor-04"],"Payer":"survivor-01","StartedAt":890000}],
 "Outcome":{"VictoryAt":null,"VictoryDay":null,"Dismissed":false,"DefeatAt":null,"DefeatDay":null,
  "MainDestroyed":false,"NoSurvivors":false}}
```

## Proven in a running game without a window

A throwaway driver, now deleted, ran the game once through both new modes on `c7934cfc`:

1. Start in `camp-siege`, take 2,000 money, recruit ten people and give them jobs. After 3.6 s of host time both rallies show 8 ready. At that moment five archers on the right were still without a bow.
2. At the left rally the prompt says that no portal is known. After a walk to -80 u it names `left.portal.1`.
3. **E sends the squad:** `camp-assault` is accepted, the money falls from 1,730 to 1,705, and eight warriors have the activity `Assaulting`. **E again calls them back:** `camp-recall` is accepted, 8 are on the way.
4. `fixture-portal-attack` with damage 1, damage 0 and an unknown portal gives `Accepted`, `InvalidAction`, `InvalidAction`. The run goes on.
5. Start in `camp-last-portal`, one hit of 10,000: the victory is recorded and the card shows.

For the drivers: the prompt takes no key for 1,000 ms after its offer changed (`RallyPrompt.WaitMilliseconds`, real time). A second E right after the first does nothing.

## Not in a release build

- `ReleaseBuild_HasNoFixtureAndNoAudit` parses the core and the game. Without `DEBUG` it finds none of seven names, with `DEBUG` all seven. A new test-only name of 08-32 belongs into its list `_testOnly`.
- A real `ExportRelease` build was searched as well: `KingdomZombies.dll` and `KingdomZombies.Core.dll` hold none of the names. The debug files hold them.
- In a debug build the game takes a mode or a fixture action only from the owner of a test run (`FixtureOwned`), which is unchanged. A session without a mode and a guest get `AccessLost`.
- No packet to a guest and none of its views holds a wave, a seed, a zombie ID or the name of an unexplored portal.

## Checks

All on `5145b084`, one after another. No game window was opened.

| Check | Result |
| --- | --- |
| `basic.strict-build` | PASS |
| `basic.repository` | PASS on `b0fb1cfe`, and again with this document |
| `CampaignFixtureTests` alone | 48 of 48, 4.0 s, no test over 1 s |
| With `CampFixtureTests`, `CampScenarioFixtureTests`, `SurvivorsFixtureTests`, `CampDefeatTests`, `CampVictoryTests`, `EngineBoundaryTests`, `PortalDefenseTests`, `CampaignWireTests`, `RallyPromptTests`, `CampaignRootTests` | 278 of 278 |
| `ArchitectureRuleTests`, `NamespaceRuleTests` | 18 of 18, 5 min 16 s |
| `camp.headless.sales`, `camp.headless.walls`, `survivors.headless.combat` | PASS, 3 of 3 |

**Rules broken on purpose, in two builds.** Each break made its test fail: no receipt, a limit of 20,000, a second living portal, a tower with 9 health, a fixture name outside `DEBUG`, two swapped counters, the wrong kind of hit, a refusal without an answer, dead zombies in the audit, and a portal name that reaches a guest. Nine instead of ten extra clubs passed at first, because the usual stash has five. The test now compares with the usual stash and fails.

Not broken on purpose: the passive stand-ins and the equal start of one and four players.

## Deviations from Plan

1. **[Rule 3] A refused portal hit is acknowledged.** The plan said that `FoundationFixtureEntry` needs no change. A refusal threw `DRIVER_ACTION` in every frame and never got an answer, but 08-34 (`.defenders` step 2, `.retaliation` step 6) and 08-35 (`.barriers` step 7) send refused hits. Commit `6be4ba79`.
2. **[Rule 1] The receipt has the survivor and generation 0.** The plan's key `fixture.portal` is no survivor and no zombie, so a run saved after a hit could not be loaded.
3. The audit uses anonymous types in place of private row types. The names are the same.
4. **Order of the checks.** The receipt comes before the look at the portal. A repeated lethal request gives `Accepted` again and not `InvalidAction`. A new request on the destroyed portal gives `InvalidAction`, as 08-34 and 08-35 expect.

**Plan text corrected:** 08-34, helper `portalHit`: it now says where a refusal stands. No two plans disagree about a name.

## Known Stubs

None.

## Self-Check: PASSED

Both created files exist, and `6be4ba79`, `390b599e`, `c7934cfc`, `b0fb1cfe` and `5145b084` are in the history.

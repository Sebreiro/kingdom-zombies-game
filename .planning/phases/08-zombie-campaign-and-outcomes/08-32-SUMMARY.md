---
phase: 08-zombie-campaign-and-outcomes
plan: "32"
subsystem: campaign-sound-and-observation
status: complete
tags: [sound, portals, spit, outcome, audit, scenarios, frame-log]
requires: ["08-25", "08-26", "08-27", "08-28", "08-29", "08-30", "08-31"]
provides: [CampaignSounds, "blow on a portal", "spit.hit at the impact", campaign-audit.ndjson, campaign-continue, campaignContinue, survivors.Brief, FrameLogRule, campaign.Wire, CampaignEars]
affects: ["08-34", "08-35", "08-36", "08-37", "08-38", "08-39", "08-40", "08-42"]
tech-stack:
  added: []
  patterns: [each event has one sound owner, a campaign sound belongs to a picture that shows, a short frame record keeps the brief facts]
key-files:
  created:
    - src/godot-game/game/foundation/campaign/CampaignSounds.cs
    - src/godot-game/game/foundation/automation/CampaignAuditFile.cs
    - src/godot-game/game/foundation/automation/FrameBrief.cs
    - src/godot-game/game/foundation/automation/FrameLogRule.cs
    - src/godot-game/game/foundation/automation/FrameSurvivor.cs
    - src/godot-game/tests/verification/CampaignSoundTests.cs
    - src/godot-game/tests/verification/CampaignEars.cs
  modified:
    - src/godot-game/game/foundation/automation/FoundationAutomation.cs
    - src/godot-game/game/foundation/automation/FoundationDiagnostics.cs
    - src/godot-game/game/foundation/automation/FoundationDrawObserver.cs
    - src/godot-game/game/foundation/camp/audio/CampAudioPlayer.cs
    - src/godot-game/game/foundation/camp/audio/CampAudioProgress.cs
    - src/godot-game/game/foundation/camp/audio/CampAudioRoute.cs
    - src/godot-game/game/foundation/camp/audio/FoundationCampAudio.cs
    - src/godot-game/game/foundation/campaign/CampaignObservation.cs
    - src/godot-game/game/foundation/campaign/WireReport.cs
    - src/godot-game/game/foundation/network/HostileRows.cs
    - src/godot-game/game/foundation/session/FoundationFixtureEntry.cs
    - src/godot-game/game/foundation/sound/characters/SoundBows.cs
    - src/godot-game/game/foundation/sound/characters/SoundStrikes.cs
    - src/godot-game/game/foundation/sound/characters/SoundTerrain.cs
    - src/godot-game/game/foundation/sound/characters/SoundWall.cs
    - src/godot-game/game/foundation/sound/characters/SoundWalls.cs
    - src/godot-game/tests/verification/BowSoundTests.cs
    - src/godot-game/tests/verification/CampaignFixtureTests.cs
    - src/godot-game/tests/verification/CharacterSoundTests.cs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-24
actuals:
  tokens: 22843
  tasks: 4
  commits: 8
plan_head_before: bb5e8431081b4fc04521cd5971980d2021e238de
plan_head_after: 883f0a7de91cb7b29d3c08d580e5e4692552fa35
---

# Phase 8 Plan 32: Campaign sounds and observations Summary

**A player hears a spit land, a blow on a portal, a portal that falls, the victory and the defeat, each once. Defenders and retaliation stay silent. A driver gets the hidden facts of the host in a file, can press Continue, and gets a smaller frame log in a large fight.**

## The sounds as delivered

**Packaged sounds, played by `CampAudioPlayer`.** The rules are in `CampaignSounds`. A play stands in `campCues` of the frame record as `{time}:Campaign:{route}`.

| Event | Route | Heard | Cooldown |
| --- | --- | --- | --- |
| A portal falls | `portal.destroy.permanent-destruction` | Up to 40 u from the own survivor, 40 u included. A spectator hears nothing | 100 ms |
| Victory | `outcome.victory` | Everywhere, also by a spectator | 100 ms |
| Defeat | `outcome.defeat` | Everywhere, also by a spectator | 100 ms |

- The first world of a session plays nothing. So a guest that joins and a restored run are silent about the past.
- An event that is 2 s old or older plays nothing. A repeated world plays nothing.
- **The victory follows its card.** A victory that is already closed, or that comes together with a defeat, is not heard.

**Generated sounds, played by `GameSound`.** They get quieter with distance like every sound of a character.

| Event | Cue | Rule |
| --- | --- | --- |
| A spitter strikes | `spit.release` | At the mouth, 48 to 66 ms after the strike. Unchanged |
| A spit ends | `spit.hit` | New place: at the impact, whatever it met, in the frame that shows it |
| A bloater's blow lands on a survivor | `spit.hit`, half as loud | Unchanged, from #40 |
| A bloater dies | `zombie.burst` | Unchanged |
| A zombie's blow on a wall, a tower or the main building | `hit.wall.wood` or `hit.wall.metal` | Unchanged, from #40. Now proven with real zombies |
| A survivor's blow on a portal | `hit.wall.metal` | New. The strike must be in reach and look at the portal, and the portal must lose health. Also for the blow that destroys it |

Nothing plays for a hit on a portal as such, for defenders, a retaliation, an assault or a recall. `ForbiddenRoutes_AreNeverBound` keeps the packaged routes for these unused.

## For the drivers of 08-34 to 08-39

### The `campaign` block

It is in every frame record, short or complete, also in a release build. The names are written as here.

```json
{"Map":{"Open":false,"Explored":[],"Markers":[]},
 "Rally":null,
 "Outcome":{"Card":false,"Screen":false,"Day":null,"Causes":[],"EarlierVictoryDay":null,"MayContinue":false},
 "Sky":{"Body":null,"X":0,"Y":0},
 "Portal":[],
 "Effect":{"Spits":0,"Splashes":0,"Bursts":0,"Stains":0},
 "Crowd":{"Built":0,"Animated":0,"Settled":0,"Pooled":0},
 "Wire":{"Parts":0,"AgeMilliseconds":0}}
```

| Member | When it is filled |
| --- | --- |
| `Map.Explored` | From, to, from, to in subunits |
| `Map.Markers` | One row per drawn marker: `Kind`, `Id`, `X` |
| `Rally` | Null without a prompt. Else `Id`, `Action` (`Send`, `Recall`), `State` (`None`, `Out`, `Returning`), `Stationed`, `Ready`, `Needed`, `Melee`, `Archers`, `Unarmed`, `Out`, `OnTheWay`, `Price`, `Next`, `Order`, `Target`, `Reason`, `Message` |
| `Portal` | One row per drawn portal: `Id`, `Stage` (`Intact`, `Damaged`, `BadlyDamaged`, `Destroying`, `Ruin`) |
| `Sky.Body` | Sun or moon, or null |

- `Wire` is new. On the host `Parts` is the number of parts of the last shared message and the age is 0. A run without guests shares nothing, so it has 0 parts.
- On a guest `Parts` belongs to the message that it installed last, and `AgeMilliseconds` says how long ago that was.
- The other members are those of 08-25 to 08-30 and did not change.

### A short record

| Bodies in the world | `survivors.World` |
| --- | --- |
| Up to 64 people and zombies, living and dead | In every record, as before |
| 65 and more | At least every 100 ms, else null |

- Also complete: the first record, the first of another run, one after a time that went back, and one while a `draw.request` waits.
- The time is `nowMilliseconds` of the process.
- `survivors.Brief` is in both kinds: `Elapsed`, `Day`, `Night`, `Survivor` (`Id`, `X`, or null), `People`, `Zombies`, `Bodies`, `Spits`, `Impacts`. A driver that needs only the host time must read it there.
- Everything else is in every record: views, `campCues`, `campWorldCues`, `campWindow`, `hud`, `sounds`, `campaign`.
- `stream` and `sample` of `camp-headless.cjs` skip records without a world, so older drivers need no change.
- With a window the draw observer always gets the complete record. Only the file is short.

**Sizes.** The world with 37 zombies, 20 zombie bodies and 8 people has 15.5 KB, one with 300, 200 and 8 has 33.8 KB. The rest of a record has about 9 KB. So with 65 bodies a complete record has about 24 KB and a short one about 9 KB. The saving is smaller than the plan expected, because zombies are packed in chunks since 08-24.

### `campaign-audit.ndjson`

- Only the process that owns the run writes it: `solo` or the host. It is in the folder of that process, beside `frames.ndjson`. A guest never has it.
- It is read every 100 ms and gets one row for a change. The time alone is no change. Zombies that only walk give at most one row per second.
- While a survivor explores new ground, there can be a row every 100 ms.
- The members of a row are in [08-31-SUMMARY.md](08-31-SUMMARY.md). A shortened first row of a real run:

```json
{"Elapsed":127,"Day":1,"Seed":-535106986,"RuntimeContract":"dotnet-10.0.15/next-int64-v1","NextTrigger":1,
 "LastZombie":0,"LastOrder":0,"LastMark":0,"Waves":[],"Zombies":[],
 "Portals":[{"Id":"left.portal.1","X":-100000,"Health":2500,"Maximum":2500,"DestroyedAt":null,
  "LastDefenseAt":null,"Defenses":0}],
 "PortalHits":[],"Explored":[{"From":-32000,"To":16000}],"Warriors":[],"Orders":[],
 "Outcome":{"VictoryAt":null,"VictoryDay":null,"Dismissed":false,"DefeatAt":null,"DefeatDay":null,
  "MainDestroyed":false,"NoSurvivors":false}}
```

### `campaign-continue`

An input request without other members. It works only without a window and in an owned test folder. It is always acknowledged. The answer is the record member `campaignContinue`:

| Case | `campaignContinue` | World |
| --- | --- | --- |
| Before the first request | `null` | |
| Card open | `{"sequence":6,"closed":true}` | `Outcome.Dismissed` becomes true |
| **Refused:** no victory, already closed, or a guest | `{"sequence":7,"closed":false}` | `Outcome.Dismissed` does not change |

A temporary driver edit, now undone, ran this in the real game on `camp-last-portal`: refused before the victory, closed after it, refused again. `campCues` had `324:Campaign:outcome.victory` once.

### The draw record

`MapStrip`, `CampaignMap`, `Picture`, `RallyPanel`, `OutcomeCard` and `DefeatScreen` have a row each, with rectangle and `drawn` and without text (U-58). They exist only with a window, so no run of this plan has seen these rows.

## Measured

| What | Result |
| --- | --- |
| One heard frame with 300 striking zombies, 100 survivors and 200 bodies | 1.1 ms, median of 20. It was 3.0 ms before the wounds were looked up once per frame |
| Silence test, both places | 1.9 s |
| Reading one audit with 6 portals and no zombie | 0.1 to 0.6 ms |

## Checks

All on the final code, one after another. No game window was opened.

| Check | Result |
| --- | --- |
| `basic.strict-build`, `basic.headless`, `camp.headless.clock`, `survivors.headless.combat` | PASS, 4 of 4 |
| `camp.headless.lan.races` | Failed once in that run, then passed twice. See below |
| `basic.repository` | PASS on `292cfa44`, and again with this document |
| All 21 cases of `survivors.headless`, `camp.headless` and `camp.headless.lan` with a strict build | PASS, 22 of 22, on `292cfa44`. After that only the release fix came |
| Driver self-tests of all three scenario files | 623 of 623 (391 camp, 35 campaign, 197 survivors) |
| 35 affected test classes | 856 of 856, 31 s |
| `ArchitectureRuleTests`, `NamespaceRuleTests` | 18 of 18, 5 min 27 s |
| A real `ExportRelease` build, searched | It compiles and has none of the new test-only names |

In the runs over LAN the host had `campaign-audit.ndjson` and no guest had it. `Wire` showed one part, with age 0 on the host and 0 to 14 ms on the guest.

**The failure of `camp.headless.lan.races`: `SUBJECT_TIMEOUT camp tab People`.** It is an older weakness and not caused by this plan.

- A guest opens the camp window. The driver presses Enter on the tab `People` 125 ms later and lets it go 61 ms after that. The window stays on `Stash`.
- In the frame of the press the item pages of the guest arrive (`own.1`, `own.2`). `FoundationInventoryWorkspace.Draw` then builds all controls again and gives the focus to the new button. The old button had the press, the new one gets only the release, so nothing happens.
- A player on a guest computer can lose a key press or a click in the same way, just after the window opens. Nothing breaks, a second press works.
- This plan did not touch the inventory or its driver. The frames show the order of events. The redraw itself is read from the code and was not measured.
- It is not fixed here. It should get an issue with the label `bug`.

**Rules broken on purpose.** 33 breaks in as many builds, one after another, and each made its test fail. Sounds: range edge, range at all, first world, freshness, once, cooldown, closed victory, victory with defeat, silent spit, looking away from a portal, a zombie at a portal, a destroyed portal, the material of a portal for arrows, a blow on a body, the reach. Audit: time as a change, walking, a younger run, a guest, 100 ms, time back, a name in a release build. Log: 64, 65, 100 ms, capture, session, time back, own survivor, dead people, second chunk, age on a guest. Release: a name of a file that is left out. The two breaks for the own survivor and the dead people passed at first. The test now has dead people, and a check that did nothing is gone.

## For the window run 08-42

Listen for these, with the sound on:

1. **Spit:** stand 10 u from a spitter. The splash comes when the drop lands, not with the strike. After a miss it splashes on the ground.
2. **Portal under blows:** strike a portal with a club. Metal, in the moment of the drawn hit. Two weapons sound twice.
3. **Portal falls:** once, near it. From more than 40 u away nothing. At the limit it is as loud as beside it, because this sound has no direction.
4. **Victory and defeat:** once each, together with the card or the screen.
5. **Zombies at a wall:** wood for tier 1 and the main building, metal for tier 3. A crowd is one sound per moment and not a rattle.
6. **Silence:** after a hit on a portal nothing announces the defenders. The danger music starts only when they are near.
7. The draw record has rows for the six campaign surfaces.

## Existing tests that changed

- `Spit_AtASurvivor_LeavesTheMouthAndSplashes` (U-37): the spit now lands 400 ms after the strike.
- `Spit_IsNoArrow` (U-43): a test of this phase (08-24). Its spit now splashes. Own commit `adda757b`.
- `CampaignFixtureTests`: five more test-only names in `_testOnly`, and the new test `ReleaseBuild_NamesNoFileThatIsLeftOut`.

## Deviations from Plan

1. **[Rule 1] The victory follows its card.** The plan only said "heard everywhere". Without this rule a victory in the same moment as a defeat would sound without its card.
2. **A survivor that looks away from a portal does not meet it.** Several survivors stand at one portal, so the reach alone would give the blow to the wrong one.
3. **[Rule 2] The wounds are looked up once per frame.** The limit of 4 ms was kept before, with 3.0 ms, but only just.
4. **[Rule 1] The release build did not compile.** The record read `FoundationAutomation.CampaignContinue`, as the plan says, but the project leaves that file out of a release build. No planned check saw it. `FoundationDiagnostics.Continued` now reads it only in DEBUG, and a test guards every such name. Commit `883f0a7d`.
5. `CampAudioProgress.cs` changed: `LocalX` is shared now. `FrameSurvivor.cs` is a new file, because each type has its own. `CampaignObservation` got the method `With`.
6. `CampaignEars` is a new test helper that hears a real session through all sounds of the game.

## Known Stubs

None.

## Self-Check: PASSED

All seven created files exist, and the 8 commits from `56611fd2` to `883f0a7d` are in the history.

---
phase: 08-zombie-campaign-and-outcomes
plan: "04"
subsystem: campaign-definitions
status: complete
tags: [configuration, validation, progression, loot, portals]
requires: ["08-03"]
provides: ["RunDefinitions.Campaign with Progression, Zombies, Loot, Portals and Assault", "WeightTable.Pick", "refusal of the retired campaign values"]
affects: ["08-06", "08-07", "08-10 to 08-23", "08-28"]
tech-stack:
  added: []
  patterns: [errors with field, value and reason, a load check that uses the same cell search as a spawn]
key-files:
  created:
    - src/godot-game/core/campaign/definitions/ (18 files)
    - src/godot-game/tests/verification/CampaignDefinitionsTests.cs
  modified:
    - src/godot-game/core/content/RunDefinitions.cs
    - src/godot-game/core/content/CombatDefinitionsReader.cs
    - src/godot-game/core/camp/definitions/CampWorldReader.cs
    - src/godot-game/core/camp/definitions/RunCampDefinitions.cs
    - src/godot-game/core/camp/definitions/MapPortal.cs
    - src/godot-game/core/camp/definitions/SiteMap.cs
    - src/godot-game/core/KingdomZombies.Core.csproj
    - src/godot-game/tests/verification/CampDefinitionsTests.cs
    - src/godot-game/tests/scenarios/survivors-packaged.cjs
decisions:
  - "08-04: ZombieLootSettings has HelmetItem, because DT-13 has a helmet chance but names no helmet"
  - "08-04: a portal or assault number that differs from DT-07 is reported under DT-15"
metrics:
  completed: 2026-12-22
actuals:
  tokens: 36504
  tasks: 3
  commits: 3
plan_head_before: 9a98d2c28f909134d8a232d4f998c800bf148c66
plan_head_after: 07b6e04cba814c409136b19c1577934674c70ea6
---

# Phase 8 Plan 04: Campaign definitions Summary

**The game reads 15 tables. The four campaign tables are typed values under `RunDefinitions.Campaign`, and a wrong, retired or impossible value stops the run before play with field, value and reason.**

## Names for later plans

All types are `internal sealed record` in `KingdomZombies.Core.Campaign.Definitions`, folder `core/campaign/definitions/`. Every member is an `internal` property with a getter only. Times are `decimal` milliseconds, distances `long` subunits.

| Type | Members |
| --- | --- |
| `RunCampaignDefinitions` | `ProgressionSettings Progression`, `ZombieSettings Zombies`, `ZombieLootSettings Loot`, `PortalSettings Portals`, `AssaultSettings Assault` |
| `ProgressionSettings` | `int OriginDay`, `int IntervalDays`, `int FirstScheduledNight`, `int WavesPerSource`, `decimal RegularRelease`, `ImmutableArray<StageSettings> Stages`, `int StageIndex(int day)` |
| `StageSettings` | `int Index`, `int Regular`, `int Retaliation`, `string Quality`, `WeightTable Weights` |
| `WeightTable` | `const int Total` (100), `ImmutableArray<int> Weights`, `int Pick(int roll)`, `static WeightTable Read(JsonElement parent, string field, int count)` |
| `ZombieSettings` | `ImmutableArray<string> Order`, `ImmutableDictionary<string, ArchetypeSettings> Archetypes`, `decimal Stamina`, `decimal StaminaPerSecond`, `decimal StaminaDelay`, `decimal UnarmedStamina`, `long UnarmedReach`, `long ThreatRange`, `SpitSettings Spit` |
| `ArchetypeSettings` | `string Id`, `string BodyId`, `decimal Health`, `decimal WalkSpeed` (units per second), `decimal UnarmedDamage`, `decimal UnarmedInterval`, `decimal WeaponFactor` |
| `SpitSettings` | `decimal Damage`, `decimal Interval`, `long Reach`, `decimal Stamina`, `decimal Speed` (units per second), `decimal Lifetime` |
| `ZombieLootSettings` | `ImmutableDictionary<string, QualitySettings> Qualities`, `string MoneyItem`, `string TrousersItem`, `string ArrowsItem`, `string BowItem`, `string HelmetItem`, `ImmutableArray<string> WeaponPool`, `ArmorPool`, `FoodPool`, `(int lowest, int highest) ArcherArrows`, `(int lowest, int highest) BowArrows`, `int HandArrows`, `ImmutableDictionary<string, LootRoll> Optional`, `ImmutableArray<string> Backpacks` |
| `QualitySettings` | `string Id`, `(int lowest, int highest) Money`, `WeightTable WeaponWeights`, then `int`: `BodyArmorPercent`, `PlatedSharePercent`, `HelmetPercent`, `BackpackPercent`, `MinimumConditionPercent`, `CoatSharePercent`, `FieldBackpackSharePercent`, `SecondMeleePercent` |
| `LootRoll` | `string Id`, `int Percent`, `int Lowest`, `int Highest`, `ImmutableArray<string> Items`, `ImmutableArray<int> Weights` |
| `PortalSettings` | `ImmutableDictionary<string, PortalProfile> Profiles`, `decimal DefenseDelay`, `DefenseRelease`, `DefenseCooldown`, `RetaliationRelease`, `long ThreatenedPortalRange`, `ThreatenedDefenderRange`, `RevealRange` |
| `PortalProfile` | `string Id`, `MapSide Side`, `int Ordinal`, `long X`, `decimal Health`, `int Defenders`, `int MinimumStage`, `long SpawnX`, `SubunitRect HitBox` |
| `AssaultSettings` | `int Price`, `int SquadSize`, `int PreferredMelee`, `int PreferredArchers`, `long InsideWall`, `long InteractionRange`, `long ThreatEngagement`, `long ArcherFiring`, `decimal RebalanceInterval` |

- The integers of a stage are `stage.Weights.Weights`.
- `StageIndex` throws for a day below 1, `Pick` for a roll outside 0 to 99.
- `LootRoll.Items` of `spare-weapon` is the weapon pool without `fists`, and of `spare-armor` the armor pool. `Weights` has three values for `food` and is empty for the other rolls.
- `ArmorPool` is improvised, then plated; `Backpacks` is small, then field; `shirt-or-coat` is shirt, then coat.
- `ProgressionReader.ArchetypeIds` is the fixed order of the seven IDs, `ProgressionReader.MaximumStages` is 100.
- `MapPortal` has `long SpawnXSubunits` and `SubunitRect HitBox`, `SiteMap` has `long RevealSubunits`.
- `RunDefinitions` has the property `Campaign` and the last optional constructor argument `campaign`.
- The other classes are static: `CampaignFields`, `ProgressionReader`, `ZombieReader`, `ZombieLootReader`, `PortalReader`. **`CampaignFields` has 20 of 20 methods.** A new check needs its own class.

## Messages

| Table | Example |
| --- | --- |
| DT-12 | `RUN_DEFINITION_INVALID content/config/zombies.json: archetypes.1.health, value 0, must be a number from 0.001 to 1000000` |
| DT-13 | `RUN_DEFINITION_INVALID content/config/zombie-loot.json: guarantees.archer.arrows, value 200, does not fit an empty body: archer with quality Q0` |
| DT-14 | `RUN_DEFINITION_INVALID content/config/zombie-progression.json: stages.1.days, value [4,7], must end on day 6: only the last stage stays open` |
| DT-15 | `RUN_DEFINITION_INVALID content/config/portals-assaults.json: rally.price, value 25, must equal content/config/jobs.json army.assaultPrice, which is 26` |

Rows count from 0. A list that spans lines in the file is shown on one line.

## Refused old names and values

| Table | Name or value | Reason in the message |
| --- | --- | --- |
| DT-01 | `activeZombieCap` | living zombies have no limit |
| DT-02 | `regularWavesPerLivingPortalPerNight` | only the nearest surviving portal of each side sends regular waves |
| DT-14 | `queues.activeLivingCap`, `queues.includes`, `queues.full` | living zombies have no limit |
| DT-14 | `warnings` in `queues.saved` | no wave announces itself |
| DT-15 | `profiles[].activeDefenderCap` | living defenders have no limit |
| DT-15 | `defense.warningSeconds` | the delay is silent, use `delaySeconds` |
| DT-15 | `retaliation.warningTo`, `retaliation.warningSeconds` | a retaliation wave starts without a warning |
| DT-14, DT-15 | source `each-surviving-portal` or `every-surviving-portal` | the rule is retired, with the allowed word |

Every other source word is refused with `must be "nearest-surviving-portal-of-each-side"`.

## Tests

`CampaignDefinitionsTests` has 21 tests. E051, E052, E053, E055 and E056 have their named methods.

| Check | Result |
| --- | --- |
| `basic.strict-build`, `basic.repository` on `07b6e04c` | PASS, 2 of 2 |
| All 33 test classes that load or edit the tables, with the classes of the three tasks | 479 passed, 0 failed, 54 s |
| `basic.headless`, `survivors.headless.start` (the real game reads the 15 files, no window) | PASS, 2 of 2 |
| `node --check` of `survivors-packaged.cjs`; count in the project file | passes; 15 |

No check reached a time limit. Fifteen rules were broken one at a time (stage limit, first day, weight sum, pick edge, two retired names, old source word, rank, minimum stage, missing DT-07 number, spawn side, archer reserve, occupied cells, hand limit, quality reference). At least one test failed each time, and the code was restored. The first try for the old source word did not compile and was repeated.

## Pins

- `CampDefinitionsTests`: the document list went from 11 to 15 rows (U-15). Nothing else in this file changed.
- `survivors-packaged.cjs`: `expectedConfig` is not a complete list. The driver checks ID, version and bytes of the listed files only. It has 10 rows now. DT-02, DT-07, DT-09, DT-10 and DT-11 were missing before and still are. This driver did not run, because it needs a packaged build.

## Deviations

- **`HelmetItem` is new.** DT-13 has `helmetPercent` but names no helmet. The reader takes the headwear with a condition from DT-04 (IT-18). 08-07 needs it, because its generator may hold no item ID.
- **A field of an object is read directly** and not through `JsonFields.Field`, because a missing field must give `value missing`. `JsonFields.cs` did not change.
- **The four tables load in the order DT-12, DT-13, DT-14, DT-15.** So the quality of a stage and the minimum stage of a portal are checked in one pass.
- **`CampGuardTests` did not change**, as the plan expected.
- Tests and code of a task are in one commit. There is no separate commit with failing tests.

## Open points

- A wrong `id`, `version`, a repeated property or broken JSON still gives the short message of `RunDefinitions.Read` (for example `header`), also for the four new tables. The check is shared with the older tables, whose messages must not change.
- New checks in DT-05 and DT-09 use the short style of those files (for example `projectiles.spit`).
- Origin day 1 and one wave for each source and night are fixed, because the core has no other rule. The interval, the first night and the number of stages can change.
- DT-12 names the archer guarantee `usable-bow-and-24-48-arrows`. The real amounts come from DT-13; the reader treats the word as a name and does not compare the numbers.
- Values that only the picture uses (`label`, `deathEffect`, `bloater.radiusUnits`, `bloater.lifetimeSeconds`) are not loaded. A client plan that needs them must add them.

No stub and no new security surface was added.

## Self-Check: PASSED

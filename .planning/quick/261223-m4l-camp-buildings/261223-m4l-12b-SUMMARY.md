---
phase: 261223-m4l-camp-buildings
plan: 12b
subsystem: core-camp-works
status: complete
completed: 2026-12-24
tags: [bell, AlarmBorrow, AlarmDuty, UpkeepDuty, ShelterDuty, CampShelter, CampJobsReader, client-reach]

requires:
  - "Rows 01 to 13; head 76e62eca (last code commit 5b59ed8d)"
provides:
  - "AlarmBorrow.Draw: the strongest own weapon comes into a hand during an alarm"
  - "AlarmDuty.Answered: the stage of a Defending record that answered the bell"
  - "ShelterDuty.StashClosed: no trip to the stash at night when the way is closed"
  - "CampEquipmentTransfers.Planned: the cheap question whether a visit has anything to try"
  - "CampArtJson.ArtReach: one checked reader of every work reach in the client"
affects: [row 14, row 15, rows 24 to 30, Phase 8 merge]

key-files:
  created: []
  modified:
    - src/godot-game/core/camp/CampEquipmentTransfers.cs
    - src/godot-game/core/camp/definitions/CampJobsReader.cs
    - src/godot-game/core/camp/duty/AlarmDuty.cs
    - src/godot-game/core/camp/duty/ShelterDuty.cs
    - src/godot-game/core/camp/duty/UpkeepDuty.cs
    - src/godot-game/core/camp/people/CampPeopleValidation.cs
    - src/godot-game/core/camp/people/CampWorkStop.cs
    - src/godot-game/core/camp/works/AlarmBorrow.cs
    - src/godot-game/core/camp/works/AlarmWatch.cs
    - src/godot-game/core/camp/works/CampShelter.cs
    - src/godot-game/core/combat/RunCombat.cs
    - src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs
    - src/godot-game/game/foundation/camp/cues/CampArtJson.cs
    - src/godot-game/game/foundation/camp/cues/CampArtModel.cs
    - src/godot-game/game/foundation/camp/cues/CampArtReader.cs
    - src/godot-game/game/foundation/camp/cues/CampBuildingReader.cs

actuals:
  tokens: 19700
  tasks: 3
  commits: 5
plan_head_before: 76e62eca5bb9163af50463cc7512e2dfee616fc7
plan_head_after: 4daa066c12b72961b32b3edce5624958591ee9ca
---

# Quick task 261223-m4l, row 12b: Fixes after the reviews A2 and B Summary

At the bell a survivor now fights with its own strongest weapon and borrows only what is stronger, nobody stands outside at night because the way to the stash is closed, and the three small findings of review A2 are closed. No test ran and the game was not started: every statement about behaviour below comes from reading the code. Only the strict build ran.

## What was built

Commits, not pushed:

- `c3662bbc` Fight with the own weapon first when the bell rings
- `f900c749` Go to bed at night when the way to the stash is closed
- `2f29ac08` Try a refused equipment change once in an interval
- `6a388b2d` Name the job and the site when a definition is refused
- `4daa066c` Keep the hands when a drawn weapon could not attack (found in my own review)

## Findings

Every finding was true on the code after row 13. None was judged wrong. S3 needed no change.

### Task 1

| Finding | What was wrong | Change | Why it holds |
| --- | --- | --- | --- |
| B-M1 | `UpkeepDuty.Waits` listed the kinds of a waiting unemployed survivor. `Mustering` was missing, so it took reserve food. **One step further:** `Depositing` was missing too, so an unemployed borrower took food when it brought the club back. | `Waits` is turned round: an unemployed survivor always waits, except on the three upkeep trips. | A new kind waits by default. The only way to stash food is the meal trip. |
| B-M1, further | A survivor that lost its job on a reserve trip kept a `RestockingFood` record at stage 0 and would have filled its reserve. | `Meal` is true for every food trip of an unemployed survivor. | `Purpose`, `Stock` and `Equip` all ask `Meal`. |
| B-m1 | An own bow without arrows was ignored. | `AlarmBorrow.Choose` asks first for the own bow when the stash has arrows. `Take` then takes arrows only. A kind of which a usable weapon is carried is never offered. | Nobody can get a second bow or club. A hunter keeps the arrows, because its job needs them; every other job returns them through the job change flow. |
| Strongest weapon | A stronger weapon in the pack counted as carried but stayed in the pack. | New `AlarmBorrow.Draw`, called by `AlarmDuty.Decide` before the danger rule. | Only a strictly stronger weapon is drawn, so each draw raises the damage of the hands. It runs only during an alarm; afterwards `ToolHand` plans the tool once and nothing draws again. Nothing is listed or owed. |
| B-m3 | "Job change mark and `Defending`" also matched a guard hired before the bell. | `AlarmDuty` writes `Defending` at stage 1 (`Answered`). `Owned` asks for the civilian job, `Mustering` or that stage. | The safety rules write stage 0. `AlarmWatch.Ended` sets stage 1 back to 0, also for a controlled survivor. |
| Woken sleeper | It could strike for one step while inside. | `RunCombat.Prepare` rejects an attacker with `InsideId`, at no cost. | It is the one gate of the NPC strike, the shot of the hunter and the player command, and the mirror of `RunDamage.Apply`. |
| Woken sleeper, further | `UpkeepDuty.Arm` could make a survivor inside stow or drop its bow outside. | `Arm` stops after the refill when `InsideId` is set. | Read. |

**The plan said "decide by the job, not by the mark" for B-m3.** The job alone is not enough: a civilian that answered the bell and then becomes a guard must go on defending (decision U-19 of row 12). So the job decides, and the stage keeps the one exception.

**S3, no endless walk.** A walk needs a weapon that lies in the stash now and is stronger than everything the survivor carries. (1) The walk only goes toward the stash. (2) At the stash the survivor is listed whether the take works or not, and a listed survivor never walks again in that alarm. (3) When the weapon goes away on the way, the survivor goes to its post. It walks again only when another stronger weapon is free. Survivors take at most one weapon each, so they cause a bounded number of such turns; more needs a player who moves weapons. (4) A refused or blocked way gives the post, not a wait.

### Task 2

| Finding | What was wrong | Change | Why it holds |
| --- | --- | --- | --- |
| B-m2 | The walk to the stash was refused on every step, so the survivor stood outside. | New `ShelterDuty.StashClosed`. Goods and owed gear no longer go first when it is true. | The `Sheltering` record then stays on `Bed`, so nobody turns round when the way opens. The mark and the cargo stay until dawn. |
| B-m2, further | Trips for food and arrows had the same fault, because they run before the shelter duty. | `NecessaryFood` and `EssentialRestocking` start and continue no trip when `StashClosed` is true. | They return null, and the shelter duty decides in the same step. |
| New guard inside | It stayed inside and held a place until its next step. | `CampShelter.Derived` and `Taken` ask for a civilian job. | The settle runs in the publication of the job change. |

### Task 3

| Finding | Change | Why it holds |
| --- | --- | --- |
| A2 m-1 | `Equipment` first asks `Planned` (no `IsValid`). Nothing planned: no stamp. Planned and refused at the stash: the record stays and `DecidedAt` is Now. Away from the stash: no stamp, and `Apply` refuses body and storage changes at the Severe load before any move. | One trial in 20 s at the stash. Missing essentials are asked before the gate and are never delayed. A useful new item can wait at most 20 s after a refused trial: this is the interval of section 7.2. |
| A2 m-2 | `ReadRole` reads `roleId` first. Texts: `roles.<id>.price`, `.work`, `.requiredItems`, also when the key is missing or has a wrong type. An unknown or missing id: `roles[<index>].roleId`. A missing or double job: `roles.<id>.roleId`. | The words that `CampDefinitionsTests` looks for are still in the text. |
| A2 m-3 | `CampArtJson.ArtReach` reads whole units from 1 to 1000 and names the owner. Used for `mainBuildingUnits`, `npcUnits`, building sites, and also walls, towers and plants of the map, which had the same gap. `MainReach` and `LocalReach` have no default. | A catalog without `inventory.json` throws `CAMP_CUE_ART inventory` when such a reach is asked. A static read of the packaged files found no radius outside the range. |

## Lists over CampActivityKind

"Default" means that the kind falls into the default and the default is right.

| Place | Sheltering | Mustering | Sawing |
| --- | --- | --- | --- |
| `CampActionPhase` strike loop (`Defending` only) | no strike | no strike | no strike |
| `UpkeepDuty.Waits` | default: waits | **was wrong**, now default: waits | default: waits; the job is never unemployed |
| `UpkeepDuty.Equipment` (four kinds) | none | none, so a borrowed weapon is not planned away | none |
| `UpkeepDuty.EssentialRestocking` | may start an arrow trip when the way is open | not reached, `AlarmDuty` decides | same rule as other work |
| `UpkeepDuty.Arm`, `Eat`, `Equip`, `Purpose`, `Meal` | default | default | default |
| `RoleDuty.Decide`, `Settle`, `Claimed` | default: null, or release (it has no reservation) | not reached in `Decide`; `Settle` keeps it | default |
| `RoleDuty.Act` approach (`Defending`) | none | none | none |
| `ShelterDuty.Early`, `Decide` | named | not reached during an alarm; ended after it | `Holds` by day; ended at night |
| `AlarmDuty.Called`, `Owned` | ended, owned by the job | named | ended, owned by the job |
| `AlarmWatch.Ended` | kept | named: Idle | kept |
| `AlarmReturn.Released` (Returning, Depositing) | kept, sleeps on | ended before it | kept |
| `CampShelter.Derived`, `Admits`, `Taken` | named | default: outside | named |
| `CampWorkStop.End`, `Ends` | named: stage 0 only | default: kept, on purpose | named |
| `CampPeopleValidation.MaximumStage` | 1 | default: 0 | 1 |
| `GatherDuty`, `HaulDuty`, `HuntDuty`, `BuildDuty`, `StoreCarry` start and act lists | default: no work | default: no work | default: no other work |
| `SawDuty.Decide`, `Holds` | default: null | default: null | named |
| `BuildDuty.Act`, `CampSiteOrders`, `RunCampTerritory`, `RunCampSites.Contributors` (Building, Repairing, Clearing) | no builder | no builder | no builder |
| `CampPlantResources` (Gathering), `RunCampPeople.Loots` | none | none | none |
| `RunCampPolicy.Apply` gate (all but Guarding, Defending) | gated | gated there; the post walk of the bell is written by `AlarmDuty` without the gate | gated |
| `RunCampPolicy` escape, defence, nightfall, `Safety` | default: ordinary record | not reached | default; a guard never has it |
| Client: `FoundationCampProtocol.Activities`, `CampRosterReader.Activities` | named | named | named |
| Client: `CampRosterWording` | plain default text | plain default text | plain default text |
| Client: `FoundationCampCueState.WorkAction`, `ArcherSight`, `FoundationCampRoster` | no pose | no pose | no pose, it is inside |

## The three proofs

**1. The inside count never passes the limit** (barracks, sawmill). `InsideId` has one writer, `CampShelter.Settle`, and both publications call it; a restore is refused by `Validate`, which asks the same `Rule`.
- Survivors that are inside already are seated in id order and stop at `Places`. So a lost level or a smaller limit sends out the rest.
- A newcomer gets in only when `Free` is true: `Places` is above the records of all others that name the building. Every seated survivor and every other admitted newcomer has such a record and is a civilian that no player controls, so `Taken` counts it. With s seated and n admitted, `Places > s + n - 1`, so `s + n <= Places`.
- A guard and a controlled survivor are left out of `Taken` and also refused by `Derived` and `Doors`. So the two counts leave out the same people. When one comes back, it is a newcomer.
- The main building has no limit by design.

**2. A survivor inside is out of the fight and gets no work.**
- Target: `RunCombat.PickTarget` and `RunProjectiles` skip it, `RunDamage.Apply` refuses harm, `RunExternalAccess` refuses access, and the Actors rows leave it out.
- Strike: `RunCombat.Prepare` rejects it.
- Work: a survivor has one record, and inside needs a `Sheltering` or `Sawing` record, so it is on no work list. `ShelterDuty.Early` returns before the overrides and the duties while it is held.
- The other direction: when it leaves, the settle clears the mark at the publication of that step, and from the next step it fights and can be hit.

**3. Every survivor has an owning rule.**
- Alarm, day or night: `AlarmDuty` for every civilian and for those that answered; the guard rules for the rest.
- Night, civilian: held by `Early`, or an override (flight, defence, food with an open way), or `ShelterDuty.Decide`. That one gives null only when owed gear goes first over an open way, and then `RoleDuty` walks. With no standing building the survivor is Idle where it is.
- Night, guard: defence, then `RoleDuty.Guard`. A `Sheltering` record becomes Idle.
- Dawn: `Sheltering` becomes Idle with its cargo. The mark sends it to the stash through `RoleDuty`; cargo without a mark goes through `HaulDuty` or the carry of its job; else the job starts.
- Limit: when the way to every building is refused too, the survivor waits where it is until the way is safe. This is the rule of row 11.

## Deviations from the row plan

1. B-m3 uses the job and a record stage, see above. This allows stage 1 for `Defending` in `CampPeopleValidation.MaximumStage`.
2. Files beyond the plan's lists: `AlarmWatch`, `CampPeopleValidation`, `CampWorkStop` (summary text only), `RunCombat`, `CampEquipmentTransfers`, `CampArtCatalog`, `CampArtJson`.
3. Task 1 and task 3 have two commits each; the second one of task 1 came out of the final review.
4. The commit trailer is `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`, as the harness asked, not the line of the brief.

## Stale tests for rows 24 to 27

- `CampReviewTests.ActivityStage_BeyondTheKindsStages_RejectsAtomically`: only the comment is stale ("every other kind 0"). Sheltering, Sawing and Defending also have stage 1. The cases still fit.
- No test names the alarm, `Mustering`, `Sheltering` or `InsideId` yet.
- `CampEquipmentTests` (E068, Severe load): by reading it still fits. A new check may ask that `DecidedAt` is Now after the refusal.
- Tests that ask a reach must use a catalog with `inventory.json`; `CampWorldCueTests.Packaged()` has it.

## Facts for the pure tests of rows 28 to 30

1. Unemployed, calm, at the stash, `Mustering` and then `Depositing`: the food in the stash does not change.
2. Unemployed with `RestockingFood` stage 0: takes one item when hungry, none when fed.
3. Own bow, no arrow, club and arrows in the stash: gets up to 20 arrows, no club, no second bow. Without arrows in the stash: gets the club.
4. Hunter with a bow and no arrows: after the alarm it has one bow.
5. Worker, hammer in the hand, machete in the pack: the machete is in a hand in the first alarm step and the borrower list is empty. After the alarm the hammer is in a hand again.
6. No room to stow for a drawn bow: the hands do not change.
7. Guard with the job change mark and `Defending` stage 0 at the bell: stays under the guard rules. A civilian that answered and becomes a guard stays with the bell until the end. After the end no record has `Defending` stage 1.
8. Two survivors, one club: the second is not listed, goes to its post and does not walk again.
9. Attacker with `InsideId`: `RunCombat.Prepare` gives Rejected and no candidate. A sleeper with a bow and no arrows and a zombie within 12 u: no new pile.
10. Night, cargo, zombie on the way to the stash, free barracks in reach: inside with the cargo. The same with owed gear, with hunger and with a hunter without arrows. At dawn the goods reach the stash.
11. Full barracks, one sleeper becomes a guard: at that publication `InsideId` is null and `Free` is true for another survivor.
12. Better armor that reaches the Severe load, survivor at the stash: `DecidedAt` is Now after the first step and does not change for 20 s. Then a missing tool comes into the stash: it is fetched at once.
13. `jobs.json`: empty `work`, `price` -1, 20000, 8.5 and missing, unknown `requiredItems`: the text has `roles.<id>.<key>`. Unknown `roleId`: `roles[<index>].roleId`.
14. `npcUnits` 0, -3, 2.5 and 1001: `CAMP_CUE_ART ranges.npcUnits`. Wall radius 0: `CAMP_CUE_ART left.wall.1.interactionRadius`. Site radius 0: `CAMP_CUE_ART camp-buildings sites.<id>.interactionRadius`. No `inventory.json`: `StructureReach` for the main building throws `CAMP_CUE_ART inventory`.

## Sentences for section 17.9

- Bullet "Bell", before the sentence on the club: "A survivor first takes the strongest weapon that it carries into its hand. This is its own weapon: nothing is borrowed. A survivor with a bow of its own and no arrow takes up to 20 arrows for it from the stash, before any other weapon. Nobody takes a second weapon of a kind that it carries."
- In place of "The tool stays with the survivor.": "The tool stays with the survivor, in its hand or in its bag, and comes back into the hand after the alarm."
- After "Then the borrowed weapons go back to the stash": "a hunter keeps the arrows, because its job needs them".
- Sentence A4 of row 12 changes to: "A weapon in its carried storage counts as a weapon it carries, and it comes into the hand when it is the strongest."
- New: "A guard that got its job before the bell stays a guard and does not answer it."
- New: "An unemployed survivor takes no food reserve and no gear for itself at the bell, only a weapon."
- Bullet "Night shelter", after "finishes that first.": "When the way to the stash is not safe, it goes to shelter with what it carries and brings it to the stash at dawn. It also makes no trip for food or arrows then."
- New: "A guard is never inside a building. A sleeper that becomes a guard is outside at once and its place is free."
- New: "A survivor inside a building does not attack."

## Notes for rows 14, 15

No name in the two plans was changed. `RunCampPolicy.cs`, `CampWorksState`, `RunCampWorks`, `StoreCarry`, `CampActivityKind` and `FoundationCampProtocol` were not touched.

- `CampPeopleValidation.MaximumStage`: one new arm, `CampActivityKind.Defending => AlarmDuty.Answered,` after the `Sawing` arm, and `using KingdomZombies.Core.Camp.Duty;`. The arms you edit are as before.
- `CampWorkStop.cs`: one sentence in the type summary. `Ends` is unchanged, so add your kind there as planned.
- `UpkeepDuty.Waits`: `Crafting` and `Foraging` are covered by the default. Add nothing.
- `UpkeepDuty.cs`: `NecessaryFood` and `EssentialRestocking` ask `ShelterDuty.StashClosed`; `Meal` has the parameters `definitions` and `survivor`; the end of `Equipment` is new.
- `ShelterDuty.cs`: `StashClosed` is new; `OwesFirst` takes the context; `Decide` has one more condition before `Bed`.
- `CampShelter.cs`: `Derived` and the private `Taken` ask for a civilian job. `Taken` has the parameter `definitions`.
- A new kind that can carry goods at night needs nothing: `ShelterDuty` reads the cargo, not the kind.

## Notes for the Phase 8 merge

- `RunCombat.Prepare`: three new lines at the top, before the bow branch. Keep them first. If `PrepareSpit` or `StrikeAt` ever serves a camp survivor, it needs the same check.
- `UpkeepDuty.NecessaryFood`: one more line in the condition of the food trip. The squad checks go before that `if` as before.
- `UpkeepDuty.EssentialRestocking`: a new `if` at the top. The order of it and the squad check does not matter.
- `UpkeepDuty.Arm`: the pattern is now `is not { InsideId: null } survivor`; keep the extra line of Phase 8 in the same condition.
- `AlarmBorrow` knows a shooting weapon by its missing reach. A new weapon without a reach that needs no arrows would need a look there.

## Checks run, with result

- Strict build (`basic.strict-build`): PASS 1/1 before each commit. Commits `2f29ac08` and `6a388b2d` were built together, so `2f29ac08` alone was not built. The last PASS is on exactly the tree of `4daa066c`.
- It failed four times in between, on line length, indentation, member order and a missing comparer in new code. Each was fixed. "Source changed during execution" did not appear.
- Static read of `map.json` and `inventory.json`: all radii are whole numbers from 1 to 1000.

Not verified: no test, no other check case, no scenario, no saved run and no game start. The behaviour is shown by reading only.

## Known limits

- An own bow or its arrows that a survivor without a bow job had before the bell also go to the stash when it borrowed something (accepted in row 12, R12-5 and S5).
- A survivor that answered the bell, becomes a guard and is eating in that very step falls to the guard rules at once.

## Self-Check: PASSED

The five commits are in the history of the branch, the sixteen files exist, no planning file but this one was written, and nothing under `.planning/` was committed.

---
phase: 07-camp-economy-and-development
plan: "11"
subsystem: core
tags: [csharp, debug-fixture, camp, stand-ins, structure-attack, projectiles, tier-1]

requires:
  - phase: 07-camp-economy-and-development
    provides: "07-05 fixture-structure-attack Dispatch arm and the TriggerStructure stub; 07-07 RunPopulation.Ordinary and RunCampPeople.Counts; 07-08 FoundationSession authoredCamp/destroyedPortals constructor parameters, SurvivorBarriers and TravelLimitSubunits; 07-10 NPC autonomy that skips Hostile survivors"
provides:
  - "DEBUG camp fixture family camp, camp-breach and camp-portal through CreateFromResources(fixture:) and RunCombatFixture.Create"
  - "Stationary hostile stand-ins fixture.camp.melee (IT-04) and fixture.camp.ranged (IT-07 + 30 IT-02) at content-derived positions"
  - "camp-portal destroyed-portal variant (left.portal.1 inactive, five barriers)"
  - "fixture-structure-attack: one production hostile arrow from a bow-armed stand-in at a living RunWorld.Defense, through AttackUncontrolled"
  - "Tier-1 Phase07CampFixtureTests (17 methods, 42 cases)"
affects: [07-14, 07-17, 07-20, 07-21, 07-23, 07-26, 07-27]

actuals:
  tokens: 26000
  tasks: 3
  commits: 4
plan_head_before: 297c487001a53f735c5706aec7c0acaeafe1f6e9
plan_head_after: 86668998b6365e137877ec035c8354030b0b45a5

tech-stack:
  added: []
  patterns:
    - "DEBUG partial class split: the Phase 6 fixture file routes camp names to a separate #if DEBUG partial"
    - "Fixture effects only through production seams (TryAddHostile, TryEditInventory, AttackUncontrolled); validation before the attack fence"
    - "Theory display arguments kept ASCII and under 50 characters so basic.pure membership matches declared names"

key-files:
  created:
    - src/godot-game/core/RunCombatFixture.Camp.cs
    - src/godot-game/tests/verification/Phase07CampFixtureTests.cs
  modified:
    - src/godot-game/core/RunCombatFixture.cs

key-decisions:
  - "07-11: fixture-structure-attack is a camp-family capability; Phase 6 fixture modes keep returning Unavailable, so 07-05's pinned route test stays valid"
  - "07-11: the trigger validates attacker (living hostile holding IT-07) and target (living RunWorld.Defense) before the production attack fence, so a retry after the target is destroyed is InvalidAction and no path applies damage twice"
  - "07-11: camp stand-ins sit at content-derived x: camp -40 000 (+1), camp-breach +6 000 (-1), camp-portal +40 000 (-1); camp-portal destroys left.portal.1 through 07-08's destroyedPortals"

requirements-completed: []

coverage:
  - id: D1
    description: "camp, camp-breach and camp-portal start the authored production camp with two stationary kitted stand-ins at derived positions; camp-portal destroys only left.portal.1"
    requirement: "NPC-06"
    verification:
      - kind: unit
        ref: "Phase07CampFixtureTests#CampFixture_ResourceStart_SeedsAuthoredCampAndStandIns, CampFixture_EveryMode_PlacesStandInsAtDerivedPositions, CampFixture_PortalMode_DestroysOnlyTheFirstLeftPortal"
        status: pass
    human_judgment: false
  - id: D2
    description: "Fixture state integrity: stationary across daylight, nightfall and dawn; outside ordinary counts; codec round trip; guest ValidateWorld; ordinary start carries nothing"
    requirement: "NPC-06"
    verification:
      - kind: unit
        ref: "Phase07CampFixtureTests#CampFixture_LongSteps_StandInsStayStationary, CampFixture_StandIns_StayOutsideOrdinaryCounts, CampFixture_SnapshotRoundTrip_RestoresByteIdentical, CampFixture_PublicWorld_PassesGuestValidation, CampFixture_OrdinaryStart_HasNoFixtureState"
        status: pass
    human_judgment: false
  - id: D3
    description: "fixture-structure-attack damages a named living defense only through a production hostile arrow, with the production fence, cooldown and ammunition, and rejects malformed, foreign or ineligible requests without effect"
    requirement: "BUILD-03"
    verification:
      - kind: unit
        ref: "Phase07CampFixtureTests#StructureAttack_RangedStandIn_DamagesDefenseThroughProductionArrow, StructureAttack_PhaseSixMode_ReturnsUnavailable, StructureAttack_MalformedRequest_RejectsWithoutChange, StructureAttack_AutomationEnvelope_IgnoresExtraMembers, StructureAttack_IneligibleAttackerOrTarget_RejectsWithoutChange, StructureAttack_AccessGuards_RejectBeforeReadingRequest, StructureAttack_DuplicateDispatch_ResolvesOnce, StructureAttack_RepeatedShots_FollowProductionCooldown"
        status: pass
    human_judgment: false
  - id: D4
    description: "Defense impact joined with the launched arrow's SourceId names the attacking stand-in (AC-37 witness)"
    requirement: "BUILD-07"
    verification:
      - kind: unit
        ref: "Phase07CampFixtureTests#StructureAttack_TowerTarget_RecordsAttackerImpact"
        status: pass
    human_judgment: false

duration: 30min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 11: Camp DEBUG Fixtures and the Structure-Attack Trigger Summary

**The DEBUG fixture names camp, camp-breach and camp-portal now start the authored production camp (six portals, sixteen unbuilt sites, six clearings, the ordinary population and inventory) with two stationary hostile stand-ins at content-derived positions, and camp-portal destroys left.portal.1. `fixture-structure-attack` makes the bow-armed stand-in fire one real hostile arrow at a named living `RunWorld.Defense` through `AttackUncontrolled`, with the production fence, ammunition, cooldown, flight and defense damage. The defense impact joined with the arrow's `SourceId` names the attacker.**

## Performance

- **Duration:** about 30 min (2026-12-01, 15:45 to 16:15)
- **Tasks:** 3 of 3, plus one fix commit
- **Files:** 2 created, 1 modified (about 830 insertions, 22 deletions)

## Accomplishments

- **Task 1, tracer (f5f4d70):** `RunCombatFixture` is now `internal static partial class`; `Create` hands camp names to `CreateCamp` before the unchanged Phase 6 whitelist. The 07-05 stub moved to the new DEBUG partial `RunCombatFixture.Camp.cs`, which builds the configured `RunWorld.Foundation` world, constructs the session with `fixtureMode: mode, authoredCamp: true`, adds both stand-ins through `TryAddHostile` and kits them through `TryEditInventory`. Tracer gate: the automated verify passed end to end (strict build; Phase07CampFixtureTests 3/3, Phase06FixtureTests 9/9, Phase07CampWireTests 22/22) before expansion.
- **Task 2 (13c257c):** `IsCamp` accepts the three names; `CampThreat` derives camp-breach and camp-portal positions with checked arithmetic; `DestroyedPortals` hands left.portal.1 to the 07-08 constructor. Seven Tier-1 proofs.
- **Task 3 (cd2eca2):** the tightened request reader (exactly one string `Attacker` and one string `Target`, ordinal and case-sensitive, both passing `RunCamp.ValidId`; other members ignored), the IT-07-in-either-hand attacker rule and the living-defense target rule, split into `ReadStructureRequest`, `StructureAttacker` and `StructureTarget`. Seven Tier-1 proofs.
- **Fix (8666899):** theory display names kept ASCII and short (see Deviations).

## Final names and signatures

No rename against "Artifacts this phase produces". Every 07-05, 07-07 and 07-08 name matched the plan, except that 07-08 extracted no world helper, so `CreateCamp` builds the configured world inline exactly as the ordinary `CreateFromResources` branch does.

- `RunCombatFixture` (DEBUG): `internal static partial class`. `Create(mode, sessionId, playerId, actorId, definitions)` calls `CreateCamp` when `IsCamp(mode)`; `Trigger`, `Kit`, `World` and the Phase 6 constants are unchanged.
- `RunCombatFixture.Camp.cs` (DEBUG, first line `#if DEBUG`, last line `#endif`):
  - `internal const string CampMelee = "fixture.camp.melee"`, `internal const string CampRanged = "fixture.camp.ranged"`.
  - `internal static bool IsCamp(string? mode)`: true for exactly `camp`, `camp-breach`, `camp-portal` (ordinal; `Camp`, `camp-x`, `camp-portals` throw FIXTURE_MODE through `Create`).
  - `internal static (string status, bool replayed) TriggerStructure(FoundationSession session, FoundationSession.RunPublication root, RunItemActions.Controller controller, long sequence, JsonElement request)`.
  - private `CreateCamp`, `CampThreat(mode, definitions)`, `DestroyedPortals(mode, definitions)` (returns `ImmutableArray<string>`), `CampKit`, `StructureAimHeight = 1250`, `ReadStructureRequest`, `StructureAttacker`, `StructureTarget`.
- Diagnostics: reuses `FIXTURE_MODE` and `FIXTURE_SETUP`; no new message.

The plan's `requirements: [NPC-06, BUILD-03, BUILD-07]` are contributions only (A-19). Credit stays with the owners 07-10, 07-17 and 07-23, so `requirements-completed` is empty and REQUIREMENTS.md is not marked.

## Stand-in positions (measured, for 07-27)

| Mode | Both stand-ins x (subunits) | Facing | Portals | Notes |
|---|---|---|---|---|
| `camp` | -40 000 | +1 | 6 active, 6 barriers | 19 u from left.tower.1 (tier-1 range 20 u), 15 u from left.wall.1, 10 u from left.clearing.1, all of left.wall.1/2 and left.tower.1/2 within the 50 u arrow reach, outside the 12 u refuge |
| `camp-breach` | +6 000 | -1 | 6 active, 6 barriers | inside the camp border, 6 u from the stash, 14 u from the starting survivors at -8 000 |
| `camp-portal` | +40 000 | -1 | left.portal.1 inactive, 5 barriers | mirror of camp on the right side |

Kit: melee IT-04 in the left hand; ranged IT-07 in the left hand and IT-02 × `MaxStack` (30) in the right hand; health `definitions.MaximumHealth`. The ordinary population (8 survivors, local control on survivor-01) and inventory are unchanged.

## Request members and statuses (verbatim for 07-27)

- Request: a JSON object with exactly one string member `Attacker` and one string member `Target` (ordinal, case-sensitive names, each value 1 to 128 UTF-16 units and not blank). Any other member, including the automation envelope's `action`, `sequence` and `nonce`, is ignored.
- Statuses, in check order:
  - `AccessLost`: no fixture mode, a binding other than `local`, or sequence ≤ 0 on a direct call (Dispatch itself returns `StaleRequest` for sequence ≤ 0 first);
  - `Unavailable`: a Phase 6 fixture mode (field, bow, life, far, wire);
  - `InvalidAction`: a malformed request, an attacker that is not a living hostile holding IT-07 in either hand, or a target that is not a living `RunWorld.Defense` (unbuilt sites, anchors and unknown IDs included);
  - otherwise the production `RunCombat.Status` name with the replayed flag: `Accepted`, `Cooldown`, `InsufficientStamina`, `EmptyAmmo`, `BrokenWeapon`, `IncompatibleHands`, `InvalidAim`, `Rejected`, or `StaleRequest` for a lower sequence.
- Aim: the defense contact x and contact y + 1 250 (the middle of the 2 500-subunit hostile-arrow contact box).

## Hand-offs to later plans (verbatim)

- **07-10 (same wave).** The NPC intent table and the activity, safety and retreat policy must skip Hostile survivors. The stand-ins are stationary, and `RunWorld.Hostiles` must stay in sync (B-08). `CampFixture_LongSteps_StandInsStayStationary` fails if a policy moves them. Its Tier-1 danger witnesses keep using internal `TryAddHostile`, because this plan lands in the same wave.
- **07-14 (warriors).** Headless engagement witnesses: camp (the pair 15 u beyond left.wall.1's site) and camp-breach (the pair inside the refuge).
- **07-17 (structures).**
  - The main building becomes a fixture-structure-attack target as soon as it has a `RunWorld.Defense` row. In camp-breach the ranged stand-in stands 6 u from it.
  - Once the hostile-arrow filter accepts frames, frames are hit with no fixture change.
  - Defense rows without a camp structure record (Phase 6 fixture defenses and the test defenses here) must stay valid non-camp defenses.
  - If 07-17 changes the six-argument `RunWorld.Defense` constructor or this rule, it updates `Phase07CampFixtureTests` and the camp partial in the same task. Neither file has a wave-5 writer.
- **07-20 (repair under damage).** The damage source is fixture-structure-attack, or `AttackUncontrolled` in Tier 1. The bow limits are production limits: 30 arrows, the DT-05 1.2 s interval and 6 stamina per shot.
- **07-21 (clearing and unlocks).** camp-portal is the representative destroyed-portal world for headless unlock rows: left.portal.1 destroyed and the left side free of threats. Right.portal.1 stays active, so right.wall.3 keeps its portal block. Tier-1 proofs keep using 07-08's constructor parameters directly.
- **07-23 (guards).** The "attacker of the defended structure" fact (AC-37) derives from this plan's witness: a defense `Impact` (TargetId, ArrowId) joined to the launched arrow's `SourceId`. 07-23 owns persisting the source on the impact or the arrow/hit discriminator, in `RunProjectiles` and the codec. If it renames `SourceId`, it updates `StructureAttack_TowerTarget_RecordsAttackerImpact`. The co-located pair (melee sorts before ranged) makes the attacker preference observable over the stable-ID tie-break.
- **07-27 (headless scenarios).**
  - Select a mode by writing `camp`, `camp-breach` or `camp-portal` into `fixture.request`.
  - Inject `{action: 'fixture-structure-attack', Attacker: 'fixture.camp.ranged', Target: '<Defense ID>'}`.
  - Advance with `fixture-step` (at most 180 000 ms per call), stepping at most 1 s around observed transitions (Pitfall 4).
  - Extra camp modes go into `RunCombatFixture.Camp.cs`. 07-27 must list that file beside `RunCombatFixture.cs`.
  - `fixture-attack` still accepts only the Phase 6 names. If a scenario needs a stand-in to strike a survivor, 07-27 extends `Trigger` there.
- **07-26 (coherence).** Camp fixture sessions are valid production state and can seed whole-camp round trips. `CampFixture_SnapshotRoundTrip_RestoresByteIdentical` is the codec half only (B-18).

Additional note for every later Tier-1 writer: keep `[InlineData]` string arguments ASCII and at most 50 characters. xUnit truncates longer display arguments with a non-ASCII ellipsis, and basic.pure then cannot match the declared test name (see Deviation 2).

Evidence rule (research A7, C-05): fixture worlds that use only production combat rules count for Phase 7 rule acceptance, as in Phase 6. Stationary stand-ins are not zombies: zombie AI, pursuit, waves and portal destruction stay with Phase 8.

## Plan-close verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `node src/godot-game/tools/workspace-cleanup.cjs` | cd2eca2 | n/a | 120.3 GiB free on the checkout drive, 12.8 GiB on the profile drive |
| `node src/godot-game/tools/game-tests/check.cjs --pr` (first attempt) | cd2eca2 | `88bce6cf-de9d-419a-881e-7d1f45102c97` | Exit 1, FAIL 3/4: basic.pure TEST_RESULT_MEMBERSHIP on this plan's own theory cases (display names truncated with a non-ASCII ellipsis, and the Cyrillic lookalike argument). Not in the 07-01 baseline; fixed in 8666899 |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | 86668998b6365e137877ec035c8354030b0b45a5 | `2971d9ea-da9c-48bf-a5f5-0b5304fce13d` | Exit 0, PASS 4/4 (basic.strict-build, basic.repository, basic.pure 439/439, basic.headless), `failures` empty, `clean: true` |
| `node src/godot-game/tools/game-tests/check.cjs --group phase06.headless` | 8666899 | `921b7b7b-3d1e-4db8-ba50-ccc3c669ff2a` | Exit 0, PASS 6/6 |

Per-task cadence (test DLL with `PHASE1_ROOT` set; every run Failed 0, Skipped 0):

- Task 1: strict build `6f9863f2-6013-4acd-ac29-981fc322b9e9` PASS; Phase07CampFixtureTests 3/3, Phase06FixtureTests 9/9, Phase07CampWireTests 22/22.
- Task 2: strict build `ab61f969-bca8-4740-8a4f-a38fe7f90cf7` PASS; Phase07CampFixtureTests 20/20, Phase07WorldTests 16/16.
- Task 3: strict build `8625de49-8160-45af-83c4-f8f3ee3ced64` PASS; Phase07CampFixtureTests 42/42, Phase06FixtureTests 9/9, Phase07CampWireTests 22/22.
- Fix: strict build `4024eb5f-06fb-48f4-9c17-7684c6b4b71a` PASS; Phase07CampFixtureTests 42/42.
- No game window opened; no rendered group, rule suite, edge census or binding chain ran.

Acceptance greps re-run: `#if DEBUG`/`#endif` first and last lines of both fixture files; `static partial class RunCombatFixture` 1; `git grep -c "TriggerStructure(FoundationSession" -- src/godot-game/core/` prints only `src/godot-game/core/RunCombatFixture.Camp.cs:1`; `authoredCamp: true` 1, `AttackUncontrolled(` 1, `CreateCamp(` 1 in RunCombatFixture.cs; `"camp-breach"`, `"camp-portal"`, `destroyedPortals:`, `DestroyedPortals(`, `RefugeUnits`, `RangeSubunits`, `ValidId(` and `Equipped(` each at least 1; the three Task 1 and seven Task 2 behavior methods exist; `Phase07_E` 0. Task 3's grep pattern counts 6 with `void` (see Deviation 3).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Analyzer shape] Layout adjustments**
- The private `StructureAimHeight` constant sits after the internal methods (SCR0008), its explanation is a member comment, and the `CampThreat` purpose is an XML summary (SCR0002 forbids comments inside bodies). `Phase07CampFixtureTests` uses `_standIns`, `_modes` and `_cyrillicRanged` (IDE1006) and an ordinal-comparer dictionary for the envelope request (MA0002).

**2. [Rule 1 - Bug] Theory display names broke basic.pure membership**
- **Found during:** plan-close `--pr` (`88bce6cf`).
- **Issue:** xUnit truncates a theory's string argument longer than 50 characters with a non-ASCII ellipsis, and the lookalike case carried a Cyrillic а in its display name. basic.pure compares executed and declared names, and both forms mismatched (the declared side reads them in another encoding), so five cases reported TEST_RESULT_MEMBERSHIP.
- **Fix:** the malformed-request theory uses short JSON with `@R`, `@W` and `@L` tokens that the test replaces with the ranged ID, the target wall ID and a 129-character attacker; the ineligible theory names the lookalike case `lookalike-ranged` and builds `fixture.camp.rаnged` (U+0430) at run time. The cases and assertions are unchanged.
- **Files modified:** Phase07CampFixtureTests.cs. **Commit:** 8666899.

**3. [Acceptance grep] `StructureAttack_DuplicateDispatch_ResolvesOnce` is `async Task`**
- The plan asks the concurrency test to follow Phase06_E130 (two `Task.Run` calls and `await Task.WhenAll`), which needs `async Task`. The Task 3 grep anchors on `void` and therefore prints 6; with `(void|Task)` it prints 7. Blocking on the tasks from a `void` method would trip the xUnit blocking-call analyzer.

**4. Test shape choices**
- The codec round trip restores into a fresh session of the same mode (FixtureMode is a session property, not snapshot data), then compares the re-capture bytes, stand-in stations, portal flags and the in-flight arrow with the source.
- The round-trip and guest-wire target sits 40 u from the stand-ins away from the starting survivors: -80 000 for camp, +46 000 for camp-breach, +80 000 for camp-portal.
- The broken-wall Defense is constructed with health 0 and living false at -30 000.

### TDD note

All three tasks carry `tdd="true"` on an `execute` plan. As in 07-01 and 07-05 to 07-10, each task's tests were written with its implementation and committed in the same task commit, because the hooked strict build rejects test code that does not compile. This is recorded in `.planning/WINDOWS.md`.

**Total deviations:** 1 bug fix (own tests), analyzer shapes, 1 acceptance-grep note. **Impact:** none on the planned contract.

## Known Stubs

None. The camp modes keep every authored site unbuilt by design; structures come from 07-17 or test-added Defense rows (hand-off above).

## Threat surface

All new surface is covered by the plan's threat model: T-07-51 (both files `#if DEBUG`, ordinary start proof), T-07-52 (local binding checked before the request is read), T-07-53 (shape, ValidId, ordinal lookups, eligibility), T-07-54 (production attack fence, validation first) and T-07-55 (production seams only, codec and guest-wire proofs). No endpoint, protocol member, action kind, public type or content file was added.

## Cleanup

The results above were recorded first. Then `node src/godot-game/tools/workspace-cleanup.cjs --apply --path <entry>` deleted the three `imported-game` payloads under `.local/runs/game-tests/2971d9ea-.../basic.headless/8f14159f-.../`, `.local/runs/game-tests/921b7b7b-.../e4964504-.../` and `.local/runs/game-tests/88bce6cf-.../basic.headless/a28e6eae-.../`. All reports stay until the phase ends.

## How to reproduce

From the worktree root at 8666899, with `PHASE1_ROOT` set to that root for the DLL runs:

```
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampFixtureTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase06FixtureTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampWireTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07WorldTests
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/check.cjs --group phase06.headless
```

Next: ready for 07-12.

## Self-Check: PASSED

RunCombatFixture.Camp.cs and Phase07CampFixtureTests.cs exist. Commits f5f4d70, 13c257c, cd2eca2 and 8666899 are ancestors of HEAD.

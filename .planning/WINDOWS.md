---
schema_version: 1
open_count: 29
waived_count: 0
fixed_count: 29
total_count: 58
last_updated: 2026-12-02T00:50:17.762Z
---

# Broken Windows Ledger

> Cross-phase defect register. With `workflow.windows_enforce` enabled, `/gsd-ship` blocks while `open_count > 0`.
> Waive with `gsd-tools windows waive <id> "<reason>"` (reason required).
> Mark fixed with `gsd-tools windows fixed <id>`.

| id | phase | kind | file | line | description | status | reason | recorded_at | resolved_at |
|----|-------|------|------|------|-------------|--------|--------|-------------|-------------|
| 1 | 01 | deviation | .planning/phases/01-code-rules-and-documentation/01-01-PLAN.md |  | Task 1 bootstrap TDD annotation has no valid RED commit; actual engine integration and failure controls pass, C# runner proofs belong to 01-02. | open |  | 2026-11-13T17:09:33.726Z |  |
| 2 | 01 | deviation | tools/phase1/bootstrap.cjs |  | Duplicate pin candidate initially returned PINS_MISSING before duplicate detection; fixed ordering and verified intended PINS_CONFLICT in 01-02. | fixed |  | 2026-11-13T17:38:49.703Z | 2026-11-13T17:39:05.630Z |
| 3 | 01 | deviation | tests/phase1/packages.lock.json |  | Added the omitted test dependency lock required for exact locked restore; committed and verified in 01-02. | fixed |  | 2026-11-13T17:39:05.981Z | 2026-11-13T17:39:06.328Z |
| 4 | 01 | deviation | tools/phase1/required-cases.json |  | Plan 01-03 supplied case names were absent from the required inventory; bound actual C# methods and added explicit pending R-37 boundary cases without crediting later enforcement. | fixed |  | 2026-11-13T17:58:02.412Z | 2026-11-13T17:58:29.380Z |
| 5 | 01 | deviation | tests/phase1/RegisterValidator.cs |  | Strict configuration exposed existing proof-source prerequisites; added explicit imports, ordinal identity/culture handling, bounded named-capture regexes, smaller helpers and useful XML contracts; renamed methods/selectors without changing case IDs. | fixed |  | 2026-11-13T18:20:41.987Z | 2026-11-13T18:21:54.163Z |
| 6 | 01 | deviation | tools/code-rules/packages.lock.json |  | Committed canonical generated dependency locks required by shared analyzer restore ahead of plan 01-18 final lock verification, as explicitly authorized. | fixed |  | 2026-11-13T18:20:42.350Z | 2026-11-13T18:21:54.509Z |
| 7 | 01 | deviation | tools/phase1/bootstrap.cjs |  | Updated the exact engine package closure and mapped feed copy for three new pinned global analyzers; missing, unexpected and wrong-version closures remain rejected. | fixed |  | 2026-11-13T18:20:42.720Z | 2026-11-13T18:21:54.853Z |
| 8 | 01 | stub | tools/code-rules/Sebreiro.CodeRules.Analyzers.csproj |  | Four real custom analyzers are implemented and proven in 01-05; eight remaining source families belong to 01-06 and 01-07 and are not credited as enforcement. | fixed |  | 2026-11-13T18:20:43.090Z | 2026-11-13T21:12:32.380Z |
| 9 | 01 | unmet-truth | tools/phase1/required-cases.json |  | Five pins runner-edge identities declared to 01-02 remain pending; 01-14 must bind distinct actual cases before full phase acceptance. | fixed |  | 2026-11-13T18:47:31.762Z | 2026-11-14T13:24:24.221Z |
| 10 | 01 | deviation | tools/phase1/required-cases.json |  | Plan 01-05 authored family selectors are absent from the independent inventory; exact required rule IDs and distinct captured edge IDs supply the proof selections. | fixed |  | 2026-11-13T19:21:03.747Z | 2026-11-13T19:21:22.539Z |
| 11 | 01 | deviation | tools/code-rules/NamedArgumentAnalyzer.cs |  | Inherited named-argument analyzer reported compiler-synthesized collection construction arguments; ignore implicit operations while explicit collection arguments remain checked by the real Roslyn regression. | fixed |  | 2026-11-13T19:22:07.026Z | 2026-11-13T19:22:19.339Z |
| 12 | 01 | deviation | tests/phase1/ConfigurationTests.cs |  | Active inherited analyzers exposed handwritten call/comment and verifier construction prerequisites; sources and throwaway fixture subjects now comply, and the compile-only test owns a minimal explicit entry point. | fixed |  | 2026-11-13T19:22:19.538Z | 2026-11-13T19:23:02.368Z |
| 13 | 01 | deviation | docs/code/generated-callsite-adaptations.json |  | Observed pinned xUnit/Microsoft Testing Platform and Godot generated members require exact SCR0001 symbol permissions; all ten are registered with source/package origin and adjacent/collision controls, with no blanket generated exemption. | fixed |  | 2026-11-13T19:22:19.745Z | 2026-11-13T19:23:02.564Z |
| 14 | 01 | deviation | tools/phase1/required-cases.json |  | Independent input identity omitted the previously empty analyzer project; owned analyzer sources are now included and isolated copied-source mutation rejects old evidence with INPUT_MISMATCH while cache output remains excluded. | fixed |  | 2026-11-13T19:22:19.942Z | 2026-11-13T19:23:02.760Z |
| 15 | 01 | deviation | tools/phase1/required-cases.json |  | Plan01-06 authored family6 selectors are absent; exact independently bound rule and captured-case IDs supply real verification, with no fabricated selector pass. | fixed |  | 2026-11-13T20:02:17.681Z | 2026-11-13T20:03:53.296Z |
| 16 | 01 | deviation | tests/phase1/ConfigurationTests.cs |  | New null and layout enforcement required explicit handwritten null checks, compliant wrapped source and member ordering, and formatting of compile-only fixture subjects; severities and approved requirements remain unchanged. | fixed |  | 2026-11-13T20:02:17.873Z | 2026-11-13T20:04:20.561Z |
| 17 | 01 | deviation | docs/code/generated-layout-adaptations.json |  | Observed pinned generated layout requires four exact immutable source/path/line entries and seven exact diagnostic/member permissions; actual origin, modified-content, wrong-path, adjacent and existing collision proofs bound these permissions. | fixed |  | 2026-11-13T20:02:18.059Z | 2026-11-13T20:06:31.089Z |
| 18 | 01 | deviation | tests/phase1/Verification/InheritedAnalyzerVerifier.cs |  | Actual same-process consumer builds exposed Windows DLL locks; loading analyzer bytes preserves actual diagnostic behavior without holding the output file open. | fixed |  | 2026-11-13T20:02:18.253Z | 2026-11-13T20:04:20.744Z |
| 19 | 01 | deviation | tools/phase1/required-cases.json |  | Plan01-07 authored family7 selectors are absent; exact distinct required rule and captured-case IDs provide real reconciliation, without fabricated selector passes. | fixed |  | 2026-11-13T20:36:42.706Z | 2026-11-13T21:12:32.744Z |
| 20 | 01 | deviation | tests/phase1/ConfigurationTests.cs |  | SCR0009/SCR0010 enforcement exposes handwritten continuation and import prerequisites; corrected source layout, nullable fixture contracts and unused fixture variables while preserving literal values and diagnostic scopes. | fixed |  | 2026-11-13T20:36:42.897Z | 2026-11-13T21:12:33.089Z |
| 21 | 01 | deviation | tests/phase1/Analyzers/ContinuationIndentAnalyzerTests.cs |  | Captured formatter compatibility proof uses the SDK-bundled dotnet format whitespace folder verifier instead of adding a Workspaces package; original agreed sample remains unchanged by formatting. | fixed |  | 2026-11-13T20:36:43.087Z | 2026-11-13T21:12:33.448Z |
| 22 | 01 | deviation | docs/code/generated-syntax-adaptations.json |  | Whole-solution build requires one Core qualification fix, handwritten Godot continuation layout fixes, and two exact Godot syntax permissions bounded by diagnostic, full content hash, path and span with actual origin, mutation, adjacency and impostor proofs. | fixed |  | 2026-11-13T20:56:19.761Z | 2026-11-13T21:12:33.814Z |
| 23 | 01 | unrun-verify | tests/phase1/EnforcementTests.cs |  | 01-08 incomplete. Last full run remains 417 passed/zero failed/142 pending of 559. Later source-format, formatter/tab, async/test-project and authentic xUnit portability focused increments pass. Producer REDf93cef3/GREEN6df071f proves root/two-path exact generation, seed/hash/bypass/shape failures and handwritten call-site/layout boundaries with no broad suppression or disabled generation. Current declarations 448 implemented/122 pending of 570 are not a new full-suite verdict. Remaining R44/R48, broader exemptions/generated-surface/numeric and final immutable-source closure must finish. Exact evidence and one-shot cautions are in 01-08-CHECKPOINT.md. | fixed |  | 2026-11-13T21:25:19.535Z | 2026-11-14T02:15:17.940Z |
| 24 | 01 | deviation | tests/phase1/KingdomZombies.Phase1.Tests.csproj |  | 01-10 required a direct internal Core test inspection edge, exact independent graph permissions, scoped friend assembly and regeneration of the existing canonical test lock; all product boundaries and five-project inventory remain enforced. Final full run db2fb6c5-f77d-4bbc-8d2f-e535f25e2d72 accepts all 563 implemented controls. | fixed |  | 2026-11-14T06:07:07.719Z | 2026-11-14T06:07:08.101Z |
| 25 | 01 | deviation | tools/phase1/bootstrap.cjs |  | 01-16 clean setup required supported Windows ZIP extraction and exact canonical managed archive packages on both native platforms; verified by clean bootstrap, locked builds and final 670 accepted controls. | fixed |  | 2026-11-14T15:42:03.004Z | 2026-11-14T15:43:30.009Z |
| 26 | 01 | deviation | tools/code-rules/GeneratedLayout.cs |  | 01-16 actual Linux SDK emits distinct exact assembly-attribute bytes; authenticated two Linux source variants and producer identity at unchanged suffix/line boundaries, with actual builds and passing origin/boundary controls. | fixed |  | 2026-11-14T15:42:03.428Z | 2026-11-14T15:43:30.385Z |
| 27 | 01 | deviation | tests/phase1/ExemptionValidator.cs |  | 01-16 actual Linux testing-platform helper has one MSBuild-hook newline variant; authenticated its exact raw source at the same member/package scope, with actual permission reader and passing origin/collision controls. | fixed |  | 2026-11-14T15:42:03.803Z | 2026-11-14T15:43:30.753Z |
| 28 | 01 | unmet-truth | docs/workflow/platform-proof.md |  | 01-17 final complete 676-case Linux-VM acceptance remains pending for repaired source 59f032c. Matching clean source/input and authenticated tools/cache are prepared; owned TCG guest shut down cleanly, but HypervisorPresent remains false until the creator restarts Windows and actual WHPX startup is verified. Historical f4658bb representative run accepted seven of sixteen cases with nine unchanged-deadline TCG timeouts; longer diagnostics supply no acceptance. Keep this gap open until complete current Linux scope passes under unchanged checks/deadlines. | open |  | 2026-11-14T16:47:55.807Z |  |
| 29 | 04 | deviation | src/godot-game/content/pack-index.json |  | 04-04 extra source.provenance adb38f27-592b-4700-880c-3fa1d65d0c15 on committed1ffe807 failed PARTIAL_PACK_REQUIRED: common.bow has a stale Inspection.tscn hash binding. Upstream snapshot/index/tracer inputs are unchanged across5533fff..1ffe807; new media conversion/scale/discovery gates pass independently. Active within-phase repair owner04-23 for current shard/index/provenance adoption and04-31 for current-hub tracer/export reconciliation, required before final review and acceptance. Preserve historical hashes and failed evidence; authenticate current bindings and publish metadata atomically. Common/scale-pilot remain pending runtime adoption. | open |  | 2026-11-16T23:33:25.806Z |  |
| 30 | 04 | deviation | tests/phase1/EngineAccessPolicy.cs |  | 04-06 fresh source-policy cc21a87b fails 290 actual operations:166 BuildingPreview/17 methods and124 CharacterPreview/11 methods. Exact operations recorded in04-06-r4-policy-observation; final exact native permissions/positive-negative guard controls belong04-23 per04-06 plan. Required open phase integration failure before independent review, no waiver or policy pass. | open |  | 2026-11-17T03:31:20.745Z |  |
| 31 | 04 | deviation | tests/phase1/EngineGeneratedTests.cs | 751 | 04-06 generated-boundary ae38be89 fails CurrentProducer Single(no matching current source-path/hash cohort),102s not timeout. Original cohorts/controls unchanged; generated-origin and hub current capture pass. Final04-23 must authenticate final actual producer inputs/output and retain historical replay/negative controls before independent review; no test/permission relaxation or inferred pass. | open |  | 2026-11-17T03:31:25.883Z |  |
| 32 | 07 | stub | src/godot-game/core/RunCampActions.cs |  | 07-01 seam: the eight camp handlers and three eligibility stubs return Unavailable by design until owners 07-06, 07-07, 07-17, 07-20 and 07-21 implement them. | open |  | 2026-12-01T10:45:31.937Z |  |
| 33 | 07 | deviation | src/godot-game/core/RunCampPeople.cs |  | 07-01: activity Cargo and Reservation ItemId use long item IDs (the RunInventory identity type) instead of the planned string; Header and Capacity rows are named HeaderRow and Limits because a C# type cannot share its builder method's name. | open |  | 2026-12-01T10:45:36.352Z |  |
| 34 | 07 | deviation | .planning/phases/07-camp-economy-and-development/07-01-PLAN.md |  | 07-01 Tasks 2-4 (tdd=true) committed tests with implementation in one commit per task; no separate RED commit, because the hooked strict build rejects a non-compiling test commit. | open |  | 2026-12-01T10:45:36.740Z |  |
| 35 | 07 | deviation | .planning/phases/07-camp-economy-and-development/07-02-PLAN.md |  | 07-02 Tasks 2-4 (tdd=true) committed tests with implementation in one commit per task; no separate RED commit, because the hooked strict build rejects a non-compiling test commit. | open |  | 2026-12-01T11:10:30.519Z |  |
| 36 | 07 | deviation | src/godot-game/core/RunCampDefinitions.cs |  | 07-02: the DT-01 opening record is named OpeningSettings (property Opening) because a nested type cannot share its containing class's property name; Tree.OffsetSubunits holds the authored x offset only, the y offset is range-checked and left untyped as presentation. | open |  | 2026-12-01T11:10:33.752Z |  |
| 37 | 07 | deviation | src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj |  | 07-03: the FoundationCampCopy.cs link changes the proof-project bytes, so R-67.positive (SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions, verification case, not Tier 1) fails on docs/code/generated-callsite-adaptations.json phase1-baseline-mtp sourceInputs[0].sha256 (5ced3273... expected) until 07-30 commit C2 rebinds the proof project; --pr and basic.pure pass. | open |  | 2026-12-01T11:35:39.798Z |  |
| 38 | 07 | stub | src/godot-game/core/RunCombatFixture.cs |  | 07-05: DEBUG RunCombatFixture.TriggerStructure returns Unavailable after the fixture access guard; 07-11 implements the stationary structure attack. | open |  | 2026-12-01T12:13:08.084Z |  |
| 39 | 07 | deviation | src/godot-game/core/RunProjections.Camp.cs |  | 07-05: RunStash.StashQuantity had not landed, so CampView uses a private StashStock fallback with 07-06's direct-stash rule; 07-26/07-29 fold it into RunStash.StashQuantity (B-10 single authority). | open |  | 2026-12-01T12:13:08.992Z |  |
| 40 | 07 | deviation | src/godot-game/tests/verification/Phase07CampWireTests.cs |  | 07-05: tdd=true tasks committed tests with implementation (no separate RED commit, hooked strict build); CampCommand_GuestBuild proves no-effect by unchanged camp/inventory instances and a revision raised only by the exchange's own host step. | open |  | 2026-12-01T12:13:09.864Z |  |
| 41 | 07 | deviation | src/godot-game/tests/verification/Phase07SaleTests.cs |  | 07-06: tdd=true tasks committed tests with implementation (no separate RED commit, hooked strict build rejects non-compiling tests); RunStash.TakeInIdOrder added as a shared internal helper used by RemoveFromStash and RunCampPayment.Spend. | open |  | 2026-12-01T12:33:09.070Z |  |
| 42 | 07 | deviation | src/godot-game/tests/verification/Phase07RecruitTests.cs |  | 07-07: tdd=true tasks committed tests with implementation (no separate RED commit, hooked strict build rejects non-compiling tests); RunPopulation.SurvivorId takes a long ordinal to match the persisted NextRecruitOrdinal; retired stub assertions also edited in Phase07CampSeamTests (null Capacity) and Phase07CampWireTests (partial-null header mutation). | open |  | 2026-12-01T13:01:32.845Z |  |
| 43 | 07 | deviation | src/godot-game/core/RunCampTerritory.cs |  | 07-08: tdd=true tasks committed tests with implementation (no separate RED commit, hooked strict build rejects non-compiling tests); RunCampTerritory.WithBarriers validates the derived world when it adds or changes barriers, so a barrier ID clash rejects inside TryPublish (beyond the plan's codec-only check). | open |  | 2026-12-01T13:21:14.233Z |  |
| 44 | 07 | deviation | src/godot-game/core/RunCampClock.cs |  | 07-09: tdd=true Task 2 committed tests with implementation (no separate RED commit, hooked strict build rejects non-compiling tests); RunCampClock saturates instead of overflowing (a phase ending at long.MaxValue never ends; the clock stops in the night before day int.MaxValue+1) and replays at most 128 whole cycles per step one boundary at a time (older cycles skipped arithmetically without dawn effects), so Step(long.MaxValue) stays valid; FoundationCampAudio.ReadSample takes the Bank as a third parameter (tuple ReadSample(MainThreadGateway,Sample,Bank)) and the player adds Reap() and Stop(long) presenters. | open |  | 2026-12-01T14:00:04.632Z |  |
| 45 | 07 | unmet-truth | src/godot-game/tests/verification/Phase07CampSeamTests.cs | 28 | 07-09 hand-off to 07-26: the live clock (first Step schedules PhaseEndsAt and records the opening dawn) breaks two 07-01 seam assertions that this plan may not edit: CampSeam_EveryPublication_CarriesTheCamp line 28 (Camp ShouldBeSameAs initial after Step(100)) and CampSeam_MalformedCampData_RejectsAtomically via RejectEveryCampMember (nulling Clock.PhaseEndsAt after Step(10) is a valid unscheduled clock, so the restore no longer rejects). --pr 11b0e347 fails basic.pure 361/363 on exactly these two. | fixed |  | 2026-12-01T14:00:09.275Z | 2026-12-02T00:50:07.918Z |
| 46 | 07 | deviation | src/godot-game/core/RunCampPolicy.cs |  | 07-10: tdd=true tasks committed tests with implementation (no separate RED commit, hooked strict build rejects non-compiling tests); SafetyTracer_DistantThreat_LeavesTheWorkerAlone follows the 2026-12-01 orchestrator amendment (worker at +50 000 inside right.clearing.1 with a seeded Clearing order, stand-in at +62 001, 12.001 u from both) instead of the plan's +30 000/+42 001 seed; flee transitions keep a record only when needed (an Idle survivor without cargo or record gets none). | open |  | 2026-12-01T14:42:12.443Z |  |
| 47 | 07 | stub | src/godot-game/core/RunCampDuty.Build.cs |  | 07-10: the six RunCampDuty hooks (Roles 07-14, Upkeep 07-15, Gather 07-16, Hunt and Haul 07-19, Build 07-22) decide null and Act returns the frame unchanged by design until their owner plans fill them. | open |  | 2026-12-01T14:42:16.324Z |  |
| 48 | 07 | deviation | src/godot-game/tests/verification/Phase07CampFixtureTests.cs |  | 07-11: tdd=true tasks committed tests with implementation (no separate RED commit, hooked strict build rejects non-compiling tests); theory InlineData strings kept ASCII and at most 50 characters (xUnit truncates longer display arguments with a non-ASCII ellipsis and basic.pure TEST_RESULT_MEMBERSHIP then fails, --pr 88bce6cf), so malformed requests use @R/@W/@L tokens and the Cyrillic lookalike attacker is built at run time; StructureAttack_DuplicateDispatch_ResolvesOnce is async Task (Phase06_E130 pattern), so the plan's void-anchored Task 3 grep counts 6 of 7. | open |  | 2026-12-01T15:07:32.694Z |  |
| 49 | 07 | deviation | src/godot-game/tests/verification/Phase07WildlifeTests.cs |  | 07-12: tdd=true Tasks 2 and 3 committed their tests with the implementation (no separate RED commit; the hooked strict build rejects tests that do not compile); MintStacks mints before drawing X, so an overflow-skipped addition consumes no wildlife draw; the animal arrow box (±250 x 1 000 subunits) is assumed from the character box because DT-08 authors no animal size. | open |  | 2026-12-01T15:39:02.876Z |  |
| 50 | 07 | stub | src/godot-game/game/foundation/FoundationCampWindow.cs |  | 07-13: FoundationCampWindow.DrawContent draws only the camp.pending.opening line; the People and Food sales arms belong to 07-18 and the Main building arm to 07-24 (frame, header, capture and focus order delivered here). | fixed |  | 2026-12-01T16:14:59.089Z | 2026-12-01T23:25:35.614Z |
| 51 | 07 | deviation | src/godot-game/tests/scenarios/phase06-drivers.test.cjs |  | 07-13: CampHeader_RightAligned_UsesFlowWidth accepts Model.Layout( (FoundationCampWindow aliases Model = FoundationCampInteraction) besides the literal FoundationCampInteraction.Layout(, so the Task 2 file was not edited in Task 4; the alias line is pinned too. | open |  | 2026-12-01T16:14:59.471Z |  |
| 52 | 07 | deviation | src/godot-game/tests/verification/Phase07RolesTests.cs |  | 07-14: tdd=true tasks on an execute plan; each task's tests were committed with its implementation (no separate RED commit) because the hooked strict build rejects test code that does not compile, as in 07-01 and 07-05 to 07-13. | open |  | 2026-12-01T16:46:48.571Z |  |
| 53 | 07 | deviation | src/godot-game/tests/verification/Phase07GatherTests.cs |  | 07-16: tdd=true tasks on an execute plan; each task's tests were committed with its implementation (no separate RED commit) because the hooked strict build rejects test code that does not compile, as in 07-01 and 07-05 to 07-15. | open |  | 2026-12-01T18:12:34.140Z |  |
| 54 | 07 | deviation | src/godot-game/core/RunCampResources.cs |  | 07-16: the PlantDay 0 half of PLANT_SET (no plant before the opening dawn on an authored map) is not enforced, because the 07-01 and 07-05 seam seeds hold plants at PlantDay 0 on a seeded portal territory; handed to 07-26. | fixed |  | 2026-12-01T18:12:34.503Z | 2026-12-02T00:50:08.285Z |
| 55 | 07 | deviation | src/godot-game/tests/verification/Phase07OrderTests.cs |  | 07-17: tdd=true tasks on an execute plan; each task's tests were committed with its implementation (no separate RED commit) because the hooked strict build rejects test code that does not compile, as in 07-01 and 07-05 to 07-16. The arrow-trace proof's RED was shown by removing the world argument (1 failure). | open |  | 2026-12-01T18:47:47.862Z |  |
| 56 | 07 | deviation | .planning/phases/07-camp-economy-and-development/07-25-PLAN.md |  | 07-25: tdd=true Tasks 1 and 2 on an execute plan; each task's tests were committed with its implementation (no separate RED commit) because the hooked strict build rejects test code that does not compile, as in 07-01 and 07-05 to 07-24. | open |  | 2026-12-02T00:27:49.274Z |  |
| 57 | 07 | deviation | src/godot-game/game/foundation/FoundationCampAudio.cs |  | 07-25: E155 sound half keeps 07-09's ledger freshness (a play is skipped when Elapsed - At exceeds 2000 ms, so exactly 2000 ms still plays); the visual cue uses the 2000 ms-or-more rule. Phase07_E155 proves the sound half at 2001 ms. 07-26 may tighten the ledger only together with Phase07CampAudioTests. | open |  | 2026-12-02T00:27:49.635Z |  |
| 58 | 07 | deviation | src/godot-game/core/RunCampClock.cs |  | 07-26: CLOCK_PHASE_END allows null only on the unstepped clock (elapsed 0, per the 07-09 amendment) and keeps the saturated long.MaxValue end; GUARD_SLOT_SOURCE rule (a) also broke Phase07PopulationTests E055's seed, renamed in the Task 1 commit under the standing authorization; refill-plants and introduce-wildlife are spelled again in RunCampResources (RunCampClock.Dawn literals are outside Validate); tests committed with implementation, RED shown by a temporary revert. | open |  | 2026-12-02T00:50:17.762Z |  |

````json
[
  {
    "id": 1,
    "kind": "deviation",
    "phase": "01",
    "file": ".planning/phases/01-code-rules-and-documentation/01-01-PLAN.md",
    "line": null,
    "description": "Task 1 bootstrap TDD annotation has no valid RED commit; actual engine integration and failure controls pass, C# runner proofs belong to 01-02.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-11-13T17:09:33.726Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 2,
    "kind": "deviation",
    "phase": "01",
    "file": "tools/phase1/bootstrap.cjs",
    "line": null,
    "description": "Duplicate pin candidate initially returned PINS_MISSING before duplicate detection; fixed ordering and verified intended PINS_CONFLICT in 01-02.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T17:38:49.703Z",
    "resolved_at": "2026-11-13T17:39:05.630Z",
    "milestone": "v0.1"
  },
  {
    "id": 3,
    "kind": "deviation",
    "phase": "01",
    "file": "tests/phase1/packages.lock.json",
    "line": null,
    "description": "Added the omitted test dependency lock required for exact locked restore; committed and verified in 01-02.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T17:39:05.981Z",
    "resolved_at": "2026-11-13T17:39:06.328Z",
    "milestone": "v0.1"
  },
  {
    "id": 4,
    "kind": "deviation",
    "phase": "01",
    "file": "tools/phase1/required-cases.json",
    "line": null,
    "description": "Plan 01-03 supplied case names were absent from the required inventory; bound actual C# methods and added explicit pending R-37 boundary cases without crediting later enforcement.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T17:58:02.412Z",
    "resolved_at": "2026-11-13T17:58:29.380Z",
    "milestone": "v0.1"
  },
  {
    "id": 5,
    "kind": "deviation",
    "phase": "01",
    "file": "tests/phase1/RegisterValidator.cs",
    "line": null,
    "description": "Strict configuration exposed existing proof-source prerequisites; added explicit imports, ordinal identity/culture handling, bounded named-capture regexes, smaller helpers and useful XML contracts; renamed methods/selectors without changing case IDs.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T18:20:41.987Z",
    "resolved_at": "2026-11-13T18:21:54.163Z",
    "milestone": "v0.1"
  },
  {
    "id": 6,
    "kind": "deviation",
    "phase": "01",
    "file": "tools/code-rules/packages.lock.json",
    "line": null,
    "description": "Committed canonical generated dependency locks required by shared analyzer restore ahead of plan 01-18 final lock verification, as explicitly authorized.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T18:20:42.350Z",
    "resolved_at": "2026-11-13T18:21:54.509Z",
    "milestone": "v0.1"
  },
  {
    "id": 7,
    "kind": "deviation",
    "phase": "01",
    "file": "tools/phase1/bootstrap.cjs",
    "line": null,
    "description": "Updated the exact engine package closure and mapped feed copy for three new pinned global analyzers; missing, unexpected and wrong-version closures remain rejected.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T18:20:42.720Z",
    "resolved_at": "2026-11-13T18:21:54.853Z",
    "milestone": "v0.1"
  },
  {
    "id": 8,
    "kind": "stub",
    "phase": "01",
    "file": "tools/code-rules/Sebreiro.CodeRules.Analyzers.csproj",
    "line": null,
    "description": "Four real custom analyzers are implemented and proven in 01-05; eight remaining source families belong to 01-06 and 01-07 and are not credited as enforcement.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T18:20:43.090Z",
    "resolved_at": "2026-11-13T21:12:32.380Z",
    "milestone": "v0.1"
  },
  {
    "id": 9,
    "kind": "unmet-truth",
    "phase": "01",
    "file": "tools/phase1/required-cases.json",
    "line": null,
    "description": "Five pins runner-edge identities declared to 01-02 remain pending; 01-14 must bind distinct actual cases before full phase acceptance.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T18:47:31.762Z",
    "resolved_at": "2026-11-14T13:24:24.221Z",
    "milestone": "v0.1"
  },
  {
    "id": 10,
    "kind": "deviation",
    "phase": "01",
    "file": "tools/phase1/required-cases.json",
    "line": null,
    "description": "Plan 01-05 authored family selectors are absent from the independent inventory; exact required rule IDs and distinct captured edge IDs supply the proof selections.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T19:21:03.747Z",
    "resolved_at": "2026-11-13T19:21:22.539Z",
    "milestone": "v0.1"
  },
  {
    "id": 11,
    "kind": "deviation",
    "phase": "01",
    "file": "tools/code-rules/NamedArgumentAnalyzer.cs",
    "line": null,
    "description": "Inherited named-argument analyzer reported compiler-synthesized collection construction arguments; ignore implicit operations while explicit collection arguments remain checked by the real Roslyn regression.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T19:22:07.026Z",
    "resolved_at": "2026-11-13T19:22:19.339Z",
    "milestone": "v0.1"
  },
  {
    "id": 12,
    "kind": "deviation",
    "phase": "01",
    "file": "tests/phase1/ConfigurationTests.cs",
    "line": null,
    "description": "Active inherited analyzers exposed handwritten call/comment and verifier construction prerequisites; sources and throwaway fixture subjects now comply, and the compile-only test owns a minimal explicit entry point.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T19:22:19.538Z",
    "resolved_at": "2026-11-13T19:23:02.368Z",
    "milestone": "v0.1"
  },
  {
    "id": 13,
    "kind": "deviation",
    "phase": "01",
    "file": "docs/code/generated-callsite-adaptations.json",
    "line": null,
    "description": "Observed pinned xUnit/Microsoft Testing Platform and Godot generated members require exact SCR0001 symbol permissions; all ten are registered with source/package origin and adjacent/collision controls, with no blanket generated exemption.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T19:22:19.745Z",
    "resolved_at": "2026-11-13T19:23:02.564Z",
    "milestone": "v0.1"
  },
  {
    "id": 14,
    "kind": "deviation",
    "phase": "01",
    "file": "tools/phase1/required-cases.json",
    "line": null,
    "description": "Independent input identity omitted the previously empty analyzer project; owned analyzer sources are now included and isolated copied-source mutation rejects old evidence with INPUT_MISMATCH while cache output remains excluded.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T19:22:19.942Z",
    "resolved_at": "2026-11-13T19:23:02.760Z",
    "milestone": "v0.1"
  },
  {
    "id": 15,
    "kind": "deviation",
    "phase": "01",
    "file": "tools/phase1/required-cases.json",
    "line": null,
    "description": "Plan01-06 authored family6 selectors are absent; exact independently bound rule and captured-case IDs supply real verification, with no fabricated selector pass.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T20:02:17.681Z",
    "resolved_at": "2026-11-13T20:03:53.296Z",
    "milestone": "v0.1"
  },
  {
    "id": 16,
    "kind": "deviation",
    "phase": "01",
    "file": "tests/phase1/ConfigurationTests.cs",
    "line": null,
    "description": "New null and layout enforcement required explicit handwritten null checks, compliant wrapped source and member ordering, and formatting of compile-only fixture subjects; severities and approved requirements remain unchanged.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T20:02:17.873Z",
    "resolved_at": "2026-11-13T20:04:20.561Z",
    "milestone": "v0.1"
  },
  {
    "id": 17,
    "kind": "deviation",
    "phase": "01",
    "file": "docs/code/generated-layout-adaptations.json",
    "line": null,
    "description": "Observed pinned generated layout requires four exact immutable source/path/line entries and seven exact diagnostic/member permissions; actual origin, modified-content, wrong-path, adjacent and existing collision proofs bound these permissions.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T20:02:18.059Z",
    "resolved_at": "2026-11-13T20:06:31.089Z",
    "milestone": "v0.1"
  },
  {
    "id": 18,
    "kind": "deviation",
    "phase": "01",
    "file": "tests/phase1/Verification/InheritedAnalyzerVerifier.cs",
    "line": null,
    "description": "Actual same-process consumer builds exposed Windows DLL locks; loading analyzer bytes preserves actual diagnostic behavior without holding the output file open.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T20:02:18.253Z",
    "resolved_at": "2026-11-13T20:04:20.744Z",
    "milestone": "v0.1"
  },
  {
    "id": 19,
    "kind": "deviation",
    "phase": "01",
    "file": "tools/phase1/required-cases.json",
    "line": null,
    "description": "Plan01-07 authored family7 selectors are absent; exact distinct required rule and captured-case IDs provide real reconciliation, without fabricated selector passes.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T20:36:42.706Z",
    "resolved_at": "2026-11-13T21:12:32.744Z",
    "milestone": "v0.1"
  },
  {
    "id": 20,
    "kind": "deviation",
    "phase": "01",
    "file": "tests/phase1/ConfigurationTests.cs",
    "line": null,
    "description": "SCR0009/SCR0010 enforcement exposes handwritten continuation and import prerequisites; corrected source layout, nullable fixture contracts and unused fixture variables while preserving literal values and diagnostic scopes.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T20:36:42.897Z",
    "resolved_at": "2026-11-13T21:12:33.089Z",
    "milestone": "v0.1"
  },
  {
    "id": 21,
    "kind": "deviation",
    "phase": "01",
    "file": "tests/phase1/Analyzers/ContinuationIndentAnalyzerTests.cs",
    "line": null,
    "description": "Captured formatter compatibility proof uses the SDK-bundled dotnet format whitespace folder verifier instead of adding a Workspaces package; original agreed sample remains unchanged by formatting.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T20:36:43.087Z",
    "resolved_at": "2026-11-13T21:12:33.448Z",
    "milestone": "v0.1"
  },
  {
    "id": 22,
    "kind": "deviation",
    "phase": "01",
    "file": "docs/code/generated-syntax-adaptations.json",
    "line": null,
    "description": "Whole-solution build requires one Core qualification fix, handwritten Godot continuation layout fixes, and two exact Godot syntax permissions bounded by diagnostic, full content hash, path and span with actual origin, mutation, adjacency and impostor proofs.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T20:56:19.761Z",
    "resolved_at": "2026-11-13T21:12:33.814Z",
    "milestone": "v0.1"
  },
  {
    "id": 23,
    "kind": "unrun-verify",
    "phase": "01",
    "file": "tests/phase1/EnforcementTests.cs",
    "line": null,
    "description": "01-08 incomplete. Last full run remains 417 passed/zero failed/142 pending of 559. Later source-format, formatter/tab, async/test-project and authentic xUnit portability focused increments pass. Producer REDf93cef3/GREEN6df071f proves root/two-path exact generation, seed/hash/bypass/shape failures and handwritten call-site/layout boundaries with no broad suppression or disabled generation. Current declarations 448 implemented/122 pending of 570 are not a new full-suite verdict. Remaining R44/R48, broader exemptions/generated-surface/numeric and final immutable-source closure must finish. Exact evidence and one-shot cautions are in 01-08-CHECKPOINT.md.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-13T21:25:19.535Z",
    "resolved_at": "2026-11-14T02:15:17.940Z",
    "milestone": "v0.1"
  },
  {
    "id": 24,
    "kind": "deviation",
    "phase": "01",
    "file": "tests/phase1/KingdomZombies.Phase1.Tests.csproj",
    "line": null,
    "description": "01-10 required a direct internal Core test inspection edge, exact independent graph permissions, scoped friend assembly and regeneration of the existing canonical test lock; all product boundaries and five-project inventory remain enforced. Final full run db2fb6c5-f77d-4bbc-8d2f-e535f25e2d72 accepts all 563 implemented controls.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-14T06:07:07.719Z",
    "resolved_at": "2026-11-14T06:07:08.101Z",
    "milestone": "v0.1"
  },
  {
    "id": 25,
    "kind": "deviation",
    "phase": "01",
    "file": "tools/phase1/bootstrap.cjs",
    "line": null,
    "description": "01-16 clean setup required supported Windows ZIP extraction and exact canonical managed archive packages on both native platforms; verified by clean bootstrap, locked builds and final 670 accepted controls.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-14T15:42:03.004Z",
    "resolved_at": "2026-11-14T15:43:30.009Z",
    "milestone": "v0.1"
  },
  {
    "id": 26,
    "kind": "deviation",
    "phase": "01",
    "file": "tools/code-rules/GeneratedLayout.cs",
    "line": null,
    "description": "01-16 actual Linux SDK emits distinct exact assembly-attribute bytes; authenticated two Linux source variants and producer identity at unchanged suffix/line boundaries, with actual builds and passing origin/boundary controls.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-14T15:42:03.428Z",
    "resolved_at": "2026-11-14T15:43:30.385Z",
    "milestone": "v0.1"
  },
  {
    "id": 27,
    "kind": "deviation",
    "phase": "01",
    "file": "tests/phase1/ExemptionValidator.cs",
    "line": null,
    "description": "01-16 actual Linux testing-platform helper has one MSBuild-hook newline variant; authenticated its exact raw source at the same member/package scope, with actual permission reader and passing origin/collision controls.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-11-14T15:42:03.803Z",
    "resolved_at": "2026-11-14T15:43:30.753Z",
    "milestone": "v0.1"
  },
  {
    "id": 28,
    "kind": "unmet-truth",
    "phase": "01",
    "file": "docs/workflow/platform-proof.md",
    "line": null,
    "description": "01-17 final complete 676-case Linux-VM acceptance remains pending for repaired source 59f032c. Matching clean source/input and authenticated tools/cache are prepared; owned TCG guest shut down cleanly, but HypervisorPresent remains false until the creator restarts Windows and actual WHPX startup is verified. Historical f4658bb representative run accepted seven of sixteen cases with nine unchanged-deadline TCG timeouts; longer diagnostics supply no acceptance. Keep this gap open until complete current Linux scope passes under unchanged checks/deadlines.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-11-14T16:47:55.807Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 29,
    "kind": "deviation",
    "phase": "04",
    "file": "src/godot-game/content/pack-index.json",
    "line": null,
    "description": "04-04 extra source.provenance adb38f27-592b-4700-880c-3fa1d65d0c15 on committed1ffe807 failed PARTIAL_PACK_REQUIRED: common.bow has a stale Inspection.tscn hash binding. Upstream snapshot/index/tracer inputs are unchanged across5533fff..1ffe807; new media conversion/scale/discovery gates pass independently. Active within-phase repair owner04-23 for current shard/index/provenance adoption and04-31 for current-hub tracer/export reconciliation, required before final review and acceptance. Preserve historical hashes and failed evidence; authenticate current bindings and publish metadata atomically. Common/scale-pilot remain pending runtime adoption.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-11-16T23:33:25.806Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 30,
    "kind": "deviation",
    "phase": "04",
    "file": "tests/phase1/EngineAccessPolicy.cs",
    "line": null,
    "description": "04-06 fresh source-policy cc21a87b fails 290 actual operations:166 BuildingPreview/17 methods and124 CharacterPreview/11 methods. Exact operations recorded in04-06-r4-policy-observation; final exact native permissions/positive-negative guard controls belong04-23 per04-06 plan. Required open phase integration failure before independent review, no waiver or policy pass.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-11-17T03:31:20.745Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 31,
    "kind": "deviation",
    "phase": "04",
    "file": "tests/phase1/EngineGeneratedTests.cs",
    "line": 751,
    "description": "04-06 generated-boundary ae38be89 fails CurrentProducer Single(no matching current source-path/hash cohort),102s not timeout. Original cohorts/controls unchanged; generated-origin and hub current capture pass. Final04-23 must authenticate final actual producer inputs/output and retain historical replay/negative controls before independent review; no test/permission relaxation or inferred pass.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-11-17T03:31:25.883Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 32,
    "kind": "stub",
    "phase": "07",
    "file": "src/godot-game/core/RunCampActions.cs",
    "line": null,
    "description": "07-01 seam: the eight camp handlers and three eligibility stubs return Unavailable by design until owners 07-06, 07-07, 07-17, 07-20 and 07-21 implement them.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T10:45:31.937Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 33,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/core/RunCampPeople.cs",
    "line": null,
    "description": "07-01: activity Cargo and Reservation ItemId use long item IDs (the RunInventory identity type) instead of the planned string; Header and Capacity rows are named HeaderRow and Limits because a C# type cannot share its builder method's name.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T10:45:36.352Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 34,
    "kind": "deviation",
    "phase": "07",
    "file": ".planning/phases/07-camp-economy-and-development/07-01-PLAN.md",
    "line": null,
    "description": "07-01 Tasks 2-4 (tdd=true) committed tests with implementation in one commit per task; no separate RED commit, because the hooked strict build rejects a non-compiling test commit.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T10:45:36.740Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 35,
    "kind": "deviation",
    "phase": "07",
    "file": ".planning/phases/07-camp-economy-and-development/07-02-PLAN.md",
    "line": null,
    "description": "07-02 Tasks 2-4 (tdd=true) committed tests with implementation in one commit per task; no separate RED commit, because the hooked strict build rejects a non-compiling test commit.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T11:10:30.519Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 36,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/core/RunCampDefinitions.cs",
    "line": null,
    "description": "07-02: the DT-01 opening record is named OpeningSettings (property Opening) because a nested type cannot share its containing class's property name; Tree.OffsetSubunits holds the authored x offset only, the y offset is range-checked and left untyped as presentation.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T11:10:33.752Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 37,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj",
    "line": null,
    "description": "07-03: the FoundationCampCopy.cs link changes the proof-project bytes, so R-67.positive (SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions, verification case, not Tier 1) fails on docs/code/generated-callsite-adaptations.json phase1-baseline-mtp sourceInputs[0].sha256 (5ced3273... expected) until 07-30 commit C2 rebinds the proof project; --pr and basic.pure pass.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T11:35:39.798Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 38,
    "kind": "stub",
    "phase": "07",
    "file": "src/godot-game/core/RunCombatFixture.cs",
    "line": null,
    "description": "07-05: DEBUG RunCombatFixture.TriggerStructure returns Unavailable after the fixture access guard; 07-11 implements the stationary structure attack.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T12:13:08.084Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 39,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/core/RunProjections.Camp.cs",
    "line": null,
    "description": "07-05: RunStash.StashQuantity had not landed, so CampView uses a private StashStock fallback with 07-06's direct-stash rule; 07-26/07-29 fold it into RunStash.StashQuantity (B-10 single authority).",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T12:13:08.992Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 40,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/tests/verification/Phase07CampWireTests.cs",
    "line": null,
    "description": "07-05: tdd=true tasks committed tests with implementation (no separate RED commit, hooked strict build); CampCommand_GuestBuild proves no-effect by unchanged camp/inventory instances and a revision raised only by the exchange's own host step.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T12:13:09.864Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 41,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/tests/verification/Phase07SaleTests.cs",
    "line": null,
    "description": "07-06: tdd=true tasks committed tests with implementation (no separate RED commit, hooked strict build rejects non-compiling tests); RunStash.TakeInIdOrder added as a shared internal helper used by RemoveFromStash and RunCampPayment.Spend.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T12:33:09.070Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 42,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/tests/verification/Phase07RecruitTests.cs",
    "line": null,
    "description": "07-07: tdd=true tasks committed tests with implementation (no separate RED commit, hooked strict build rejects non-compiling tests); RunPopulation.SurvivorId takes a long ordinal to match the persisted NextRecruitOrdinal; retired stub assertions also edited in Phase07CampSeamTests (null Capacity) and Phase07CampWireTests (partial-null header mutation).",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T13:01:32.845Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 43,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/core/RunCampTerritory.cs",
    "line": null,
    "description": "07-08: tdd=true tasks committed tests with implementation (no separate RED commit, hooked strict build rejects non-compiling tests); RunCampTerritory.WithBarriers validates the derived world when it adds or changes barriers, so a barrier ID clash rejects inside TryPublish (beyond the plan's codec-only check).",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T13:21:14.233Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 44,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/core/RunCampClock.cs",
    "line": null,
    "description": "07-09: tdd=true Task 2 committed tests with implementation (no separate RED commit, hooked strict build rejects non-compiling tests); RunCampClock saturates instead of overflowing (a phase ending at long.MaxValue never ends; the clock stops in the night before day int.MaxValue+1) and replays at most 128 whole cycles per step one boundary at a time (older cycles skipped arithmetically without dawn effects), so Step(long.MaxValue) stays valid; FoundationCampAudio.ReadSample takes the Bank as a third parameter (tuple ReadSample(MainThreadGateway,Sample,Bank)) and the player adds Reap() and Stop(long) presenters.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T14:00:04.632Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 45,
    "kind": "unmet-truth",
    "phase": "07",
    "file": "src/godot-game/tests/verification/Phase07CampSeamTests.cs",
    "line": 28,
    "description": "07-09 hand-off to 07-26: the live clock (first Step schedules PhaseEndsAt and records the opening dawn) breaks two 07-01 seam assertions that this plan may not edit: CampSeam_EveryPublication_CarriesTheCamp line 28 (Camp ShouldBeSameAs initial after Step(100)) and CampSeam_MalformedCampData_RejectsAtomically via RejectEveryCampMember (nulling Clock.PhaseEndsAt after Step(10) is a valid unscheduled clock, so the restore no longer rejects). --pr 11b0e347 fails basic.pure 361/363 on exactly these two.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-12-01T14:00:09.275Z",
    "resolved_at": "2026-12-02T00:50:07.918Z",
    "milestone": "v0.1"
  },
  {
    "id": 46,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/core/RunCampPolicy.cs",
    "line": null,
    "description": "07-10: tdd=true tasks committed tests with implementation (no separate RED commit, hooked strict build rejects non-compiling tests); SafetyTracer_DistantThreat_LeavesTheWorkerAlone follows the 2026-12-01 orchestrator amendment (worker at +50 000 inside right.clearing.1 with a seeded Clearing order, stand-in at +62 001, 12.001 u from both) instead of the plan's +30 000/+42 001 seed; flee transitions keep a record only when needed (an Idle survivor without cargo or record gets none).",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T14:42:12.443Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 47,
    "kind": "stub",
    "phase": "07",
    "file": "src/godot-game/core/RunCampDuty.Build.cs",
    "line": null,
    "description": "07-10: the six RunCampDuty hooks (Roles 07-14, Upkeep 07-15, Gather 07-16, Hunt and Haul 07-19, Build 07-22) decide null and Act returns the frame unchanged by design until their owner plans fill them.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T14:42:16.324Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 48,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/tests/verification/Phase07CampFixtureTests.cs",
    "line": null,
    "description": "07-11: tdd=true tasks committed tests with implementation (no separate RED commit, hooked strict build rejects non-compiling tests); theory InlineData strings kept ASCII and at most 50 characters (xUnit truncates longer display arguments with a non-ASCII ellipsis and basic.pure TEST_RESULT_MEMBERSHIP then fails, --pr 88bce6cf), so malformed requests use @R/@W/@L tokens and the Cyrillic lookalike attacker is built at run time; StructureAttack_DuplicateDispatch_ResolvesOnce is async Task (Phase06_E130 pattern), so the plan's void-anchored Task 3 grep counts 6 of 7.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T15:07:32.694Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 49,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/tests/verification/Phase07WildlifeTests.cs",
    "line": null,
    "description": "07-12: tdd=true Tasks 2 and 3 committed their tests with the implementation (no separate RED commit; the hooked strict build rejects tests that do not compile); MintStacks mints before drawing X, so an overflow-skipped addition consumes no wildlife draw; the animal arrow box (±250 x 1 000 subunits) is assumed from the character box because DT-08 authors no animal size.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T15:39:02.876Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 50,
    "kind": "stub",
    "phase": "07",
    "file": "src/godot-game/game/foundation/FoundationCampWindow.cs",
    "line": null,
    "description": "07-13: FoundationCampWindow.DrawContent draws only the camp.pending.opening line; the People and Food sales arms belong to 07-18 and the Main building arm to 07-24 (frame, header, capture and focus order delivered here).",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-12-01T16:14:59.089Z",
    "resolved_at": "2026-12-01T23:25:35.614Z",
    "milestone": "v0.1"
  },
  {
    "id": 51,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/tests/scenarios/phase06-drivers.test.cjs",
    "line": null,
    "description": "07-13: CampHeader_RightAligned_UsesFlowWidth accepts Model.Layout( (FoundationCampWindow aliases Model = FoundationCampInteraction) besides the literal FoundationCampInteraction.Layout(, so the Task 2 file was not edited in Task 4; the alias line is pinned too.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T16:14:59.471Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 52,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/tests/verification/Phase07RolesTests.cs",
    "line": null,
    "description": "07-14: tdd=true tasks on an execute plan; each task's tests were committed with its implementation (no separate RED commit) because the hooked strict build rejects test code that does not compile, as in 07-01 and 07-05 to 07-13.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T16:46:48.571Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 53,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/tests/verification/Phase07GatherTests.cs",
    "line": null,
    "description": "07-16: tdd=true tasks on an execute plan; each task's tests were committed with its implementation (no separate RED commit) because the hooked strict build rejects test code that does not compile, as in 07-01 and 07-05 to 07-15.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T18:12:34.140Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 54,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/core/RunCampResources.cs",
    "line": null,
    "description": "07-16: the PlantDay 0 half of PLANT_SET (no plant before the opening dawn on an authored map) is not enforced, because the 07-01 and 07-05 seam seeds hold plants at PlantDay 0 on a seeded portal territory; handed to 07-26.",
    "status": "fixed",
    "reason": "",
    "recorded_at": "2026-12-01T18:12:34.503Z",
    "resolved_at": "2026-12-02T00:50:08.285Z",
    "milestone": "v0.1"
  },
  {
    "id": 55,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/tests/verification/Phase07OrderTests.cs",
    "line": null,
    "description": "07-17: tdd=true tasks on an execute plan; each task's tests were committed with its implementation (no separate RED commit) because the hooked strict build rejects test code that does not compile, as in 07-01 and 07-05 to 07-16. The arrow-trace proof's RED was shown by removing the world argument (1 failure).",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-01T18:47:47.862Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 56,
    "kind": "deviation",
    "phase": "07",
    "file": ".planning/phases/07-camp-economy-and-development/07-25-PLAN.md",
    "line": null,
    "description": "07-25: tdd=true Tasks 1 and 2 on an execute plan; each task's tests were committed with its implementation (no separate RED commit) because the hooked strict build rejects test code that does not compile, as in 07-01 and 07-05 to 07-24.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-02T00:27:49.274Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 57,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/game/foundation/FoundationCampAudio.cs",
    "line": null,
    "description": "07-25: E155 sound half keeps 07-09's ledger freshness (a play is skipped when Elapsed - At exceeds 2000 ms, so exactly 2000 ms still plays); the visual cue uses the 2000 ms-or-more rule. Phase07_E155 proves the sound half at 2001 ms. 07-26 may tighten the ledger only together with Phase07CampAudioTests.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-02T00:27:49.635Z",
    "resolved_at": null,
    "milestone": "v0.1"
  },
  {
    "id": 58,
    "kind": "deviation",
    "phase": "07",
    "file": "src/godot-game/core/RunCampClock.cs",
    "line": null,
    "description": "07-26: CLOCK_PHASE_END allows null only on the unstepped clock (elapsed 0, per the 07-09 amendment) and keeps the saturated long.MaxValue end; GUARD_SLOT_SOURCE rule (a) also broke Phase07PopulationTests E055's seed, renamed in the Task 1 commit under the standing authorization; refill-plants and introduce-wildlife are spelled again in RunCampResources (RunCampClock.Dawn literals are outside Validate); tests committed with implementation, RED shown by a temporary revert.",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-02T00:50:17.762Z",
    "resolved_at": null,
    "milestone": "v0.1"
  }
]
````

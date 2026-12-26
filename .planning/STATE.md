---
gsd_state_version: "1.0"
milestone: v0.1
milestone_name: Complete playable LAN campaign
current_phase: 08
current_phase_name: Zombie campaign and outcomes
current_plan: 44
status: verifying
stopped_at: "Phase 8: all 44 plans done; the verification waits for the creator"
last_updated: "2026-12-26T16:03:17.374Z"
last_activity: 2026-12-26
last_activity_desc: Phase 8 plans finished, verification human_needed
state_head: cf3907236963efe9c5a3a33d1ed33813ea1b1805
progress:
  total_phases: 12
  completed_phases: 7
  total_plans: 168
  completed_plans: 168
  percent: 58
---

# Project State

## Project Reference

See: [PROJECT.md](PROJECT.md) (updated 2026-11-14).
Scope: [REQUIREMENTS.md](REQUIREMENTS.md); implementation context: [research/SUMMARY.md](research/SUMMARY.md); delivery: [ROADMAP.md](ROADMAP.md).

**Core value:** Players can build, equip, and defend a shared survivor camp through a complete solo or four-player LAN campaign, with consistent ownership of their survivors, items, and progress.
**Phase 4 closure (November 22).** Phase 4 is complete under the creator's [closure exception](phases/04-asset-production/04-CLOSURE-EXCEPTION.md). Its rendered cases, four named judgments and the engine-race follow-up move to Phase 5; named listening moves to Phase 9.

Phase 4 closes on the reviewed source `5c637da`: a clean independent review and all 776 selected pre-window results. See the [04-24 summary](phases/04-asset-production/04-24-SUMMARY.md).

## Current Position

Phase: 08 (Zombie campaign and outcomes) — ALL PLANS DONE, VERIFICATION DEFERRED TO THE CREATOR (2026-12-26; started 2026-12-22 by `/gsd-autonomous --only 8`)
Current Plan: 44
Total Plans in Phase: 44
Status: All 44 plans of Phase 8 are done. The [verification](phases/08-zombie-campaign-and-outcomes/08-VERIFICATION.md) has the status `human_needed`: the look, the sounds and the pace need a person, and `verification.rules` has no complete run in this phase. `dev` with pull requests #36, #38 and #40 is merged into this branch, see the [merge notes](phases/08-zombie-campaign-and-outcomes/08-MERGE-NOTES.md). Decisions without the creator are in [08-DECISIONS.md](phases/08-zombie-campaign-and-outcomes/08-DECISIONS.md).
Last activity: 2026-12-26 - Phase 8: the last plan, 08-42, is done. Earlier: 2026-12-23 - Completed quick task 261223-0ji: small visual flaws and a sound for blows on walls, no rule changes; all 84 headless cases pass at 39498d95, and the creator waived the full window run; PR #40 is merged into `dev`. Earlier: 2026-12-23 - Completed quick task 261222-i0x: the inventory, the camp window and the other in-game screens in the "Last camp" style, presentation only (specification amendment 17.6); each of the 128 selected cases has a pass at efd9d8c2, two of them after a repeat because of test races that dev has too (camp.solo.sales, survivors.packaged); PR #38 is merged into `dev`. Earlier: 2026-12-22 - Completed quick task 261222-q4v: living characters, falling arrows, sound and an in-run menu (specification amendment 17.5); PR #36 is merged into `dev`. Earlier: 2026-12-22 - Completed quick task 261221-xc4: item icons, starting stash and tower archers: one generated vector sheet with 24 item icons that match the character art, a starting stash with at least five of every item and 2000 money in stacks of 500, tower and main-building archers drawn with the survivor rig in a cap and coat (specification amendment 17.4); all 110 checks without a game window passed at 3a4ffdc1, and all 64 window tests passed across two runs (hub image judgments open for the creator); PR #34 ready for review, not merged, and it needs PR #33 merged first. Earlier: 2026-12-22 - Completed quick task 261221-lnw. Every identifier that carried a delivery-phase number is renamed by purpose (a renamed-identifiers table is in repository-layout.md). Backlog 999.1, 999.17, 999.13, 999.2 and 999.4 are removed and 999.18 is added. The Phase 7 edge tests E005–E011 and eight territory tests lost in 261208-1vt are restored. Verification passed at 0a386c27: strict build, `--pr` 4/4, verification 519/519 (2 timing flakes passed on rerun), tier 2 83/83 after reruns, and a focused rendered run 4/4. The history gate flagged only the expected record at 7d778904. PR #35 is ready for review and not merged. Earlier: 2026-12-21 - Completed quick task 261221-lln: realistic world proportions; the main building is composed from its parts at half size, the chest, crates and campfire at 0.35, archers at 0.75 on watch platforms, stumps, bushes and wildlife at real size, animal arrow boxes follow the drawn body and camp archer arrows leave the drawn bow (specification amendment 17.3); a hidden platform found by the capture review was fixed; --pr 4/4, phase07.headless 15/15 and the six rendered cases 6/6 passed at 8862f739 (creator acceptance of the proportions open); PR #33 ready for review, not merged. Earlier: 2026-12-20 - Completed quick task 261220-r7k: a selected rig humanoid gets the hub selection outline, the rig page hides the nocked arrow without a bow, the game root collects at exit, and arrows leave 1.6 u above the feet with a 2 u arrow hit box (specification amendment 17.2); pull-request set, tier 1, tier 2 83/83 and tier 3 64/64 objective checks passed at 1ca96fda; PR #32 ready for review, not merged. Earlier: 2026-12-20 - Completed quick task 261219-m5e: every humanoid is a skeletal rig driven by the game clock, the art is code-generated SVG, the world is drawn 2.5 times larger and the pixel character pipeline is deleted; a hub exit texture leak found by the first full runs was fixed; pull-request set, verification groups 474/474, tier 2 83/83 and tier 3 64/64 objective checks passed at 01a2734f (hub image judgments P1–P4 observed by the agent, creator acceptance open); PR #31 ready for review, not merged. Earlier: 2026-12-18 - Completed quick task 261218-h68: tests now reproduce on a fresh clone (fresh-clone rule in local-testing.md); the 999.13 cases, the 14 source zips and their extractors, and every commit-pinned gate and completion command were deleted, with the lost proof recorded in REQUIREMENTS.md; Godot is found through KZ_GODOT or PATH with a version check and CI installs it; backlog 999.13 retired; tier 1, tier 2 (after repairs), verification 519/519 and GitHub CI passed. Earlier: 2026-12-18 - Completed quick task 261217-wdh: added the focused step 4 to the phase workflow (4a no-window tests of new or changed code, 4b new or changed game-window cases, then step 5 runs the rest of the selected set and step 8 reruns repair-affected cases first), aligned shared-game-tests.md and verification.md, and retired backlog 999.6; docs group 958b1abc passed 40/40. Earlier: 2026-12-17 — Completed quick task 261217-sjc: guarded the verification case set (backlog 999.8, 999.9 and 999.10 promoted and removed from the roadmap backlog): per-group case floors and group-name checks in the runner (DISCOVERY_FLOOR, DISCOVERY_CATALOG), a Group test without a Case fails, each verification group takes the test sources that carry its Group trait as phase-end inputs, the docs rebind gate enforces the docs floor, basic.repository requires two Check=repository tests; `--pr` f2d55b36 passed 4/4. Earlier: 2026-12-07 — Completed quick task 261207-jye: Solve merge conflict and prepare for merge PR 20 (feature/261203-j2s-nuget-auto-restore into dev); merged dev twice (af70f558, 805db186), rebound the asset and ac-08 hash chains, PR 20 MERGEABLE with both hosted checks passing; Tier C last passed before the second merge (Needs Review). Earlier: 2026-12-07 — Completed quick task 261207-kwt: merged dev into PR #21 (feature/261205-vad-unattended-decisions), re-derived the ac-08 catalogs (rows=715) and fixed the 261205-vad row link that failed basic.repository; PR #21 is MERGEABLE with both hosted checks passing. Earlier: 2026-12-07 — Phase 7 complete. Earlier: 2026-12-05 — Completed quick task 261205-vad: added the unattended-decisions rule for /gsd-autonomous (docs/workflow/unattended-decisions.md), indexed from AGENTS.md, ai-collaboration.md and gsd.md. Earlier: 2026-12-01 — 07-21 paid tree clearing: camp-clear {Site, Price} with ClearBlock (OutOfReach, OrderInProgress, NotEligible, PortalBlocks via Passable) then StaleQuote and Charge last; the territory tick accrues counted Clearing workers within the 6 u extent and clears once with OrderCompleted, opening the pair only through Access; ORDER_KIND and CLEARING_UNKNOWN; clearing rows carry Workers and Waiting; E087 single Contributors assertion updated; E103-E109 pass; `--pr` 1e022a51 passed 4/4 (660 tests). Earlier: 07-20 upgrades, flat-fee repair and rebuild: camp-upgrade, camp-repair and camp-rebuild {Site, Price} with current-state Block helpers and Charge last; AccrueRepair restores 10 health per counted Repairing worker-second up to Defense.Maximum and closes once; rebuild frames at the last completed tier; Destroyed rows report LastCompletedTier; E124-E138 and E167 pass; `--pr` 2467fd33 passed 4/4 (646 tests). Earlier: 07-18 People and Food sales tabs: engine-free FoundationCampQuote (UA-9 default, steps, Max, ASCII digits, live clamp, visible camp-sell terms) and FoundationCampRoster (D-09 header, six job groups, detail with live job reasons, recruit naming and 2 s highlight, camp-recruit and camp-role terms); one request in flight per window and one Submit path; campWindow records the whole Observation; E153 and E154 pass; `--pr` 811dd181 passed 4/4 (596 tests) and phase06.headless be0c0b02 passed 6/6. Earlier: 07-16 finite plants and gathering: authored camps grow the six DT-09 plants at the opening dawn (berry 8, fruit 6) and each dawn refills them to the limit once (PlantDay guard); gatherers walk to the nearest open permitted plant, spend 3 s of their own work per unit into real carried storage (Harvest rows hold progress) and deliver through Deposit; exterior work stops at nightfall and danger discards progress; PLANT_DAY/SET/STOCK/HARVEST restore rules (PlantDay 0 half of PLANT_SET handed to 07-26); E026-E032 pass; seven earlier Safety/Roles/Reserves methods isolated from real gathering under the standing authorization (8f9f4b7); `--pr` 9c876fdd passed 4/4 (549 tests) and phase06.headless 929f55e4 passed 6/6. Earlier: 07-15 NPC upkeep: hungry NPCs eat real food with the 6 s NPC cooldown on FoodAvailableAt; RunCombatRefill refills an empty arrow hand and falls back to melee or fists in a fight (stow or drop pile); calm NPCs at the stash top up 3 food and their role arrows; RunCampEquipment acquires missing essentials at once and upgrades every 20 s with container-preserving swaps; E068-E081 pass; the orchestrator-authorized test-only fix 535bb6f isolated five earlier Roles/Safety methods from upkeep (outline deviation 3); `--pr` 63d7b560 passed 4/4. Earlier: 07-14 roles: an accepted camp-role change marks the survivor (people JobChanges, PEOPLE_JOB_CHANGE) and Roles deposits its collected cargo and obsolete role gear at the stash before any new duty (cargo first, ascending ID, identities, conditions and nesting kept); missing data-derived essentials the stash cannot supply give WaitingForEquipment (TargetId null) and Roles yields to Equipment when it can; warriors guard the nearest completed living camp wall site or the refuge, re-target on destruction and close on local hostiles to weapon reach (archers stand); E061-E067 pass; `--pr` c6317484 passed 4/4 (496 tests). Earlier: 07-13 camp window: E at the main building opens FoundationCampWindow (the WorkspaceInput slot, single camp scope requester) on Stash with the stash preselected, in the delivered frame (24, 112, 1232, 528) with four measured tabs and Close camp in the Stash header row; engine-free FoundationCampInteraction holds all view state; shared FoundationCampLayout; HUD capture reason, main-building hint and campWindow frames; E156 and E168 pass; `--pr` 137a8e45 passed 4/4 (470 tests) and phase06.headless c9a5d26f passed 6/6 with the updated drivers. Earlier: 07-12 persistent daily wildlife: authored camps admit 2 rabbits and 1 deer per zone each dawn within the living cap of 24, each animal owning real IT-10 meat in a hidden AnimalBody location; friendly arrows hit animals (Kind.Wildlife), a dead animal's meat moves once to a lootable carcass pile, and animals flee camp characters within 8 u; E040-E046 pass; `--pr` 554284d0 passed 4/4 (458 tests) and phase06.headless afbebe41 passed 6/6. Earlier: 07-11 camp DEBUG fixtures: camp, camp-breach and camp-portal start the authored camp with stationary melee and ranged stand-ins at content-derived positions; fixture-structure-attack fires one production hostile arrow at a living defense; `--pr` 2971d9ea passed 4/4 (439 tests) and phase06.headless 921b7b7b passed 6/6. Earlier: 07-10 camp NPC movement and safety: portal barrier collision, DT-07 dispatcher, flee/defend/retreat with committed interruption events and the post-tick action phase; `--pr` feb39154 passed 4/4 (397 tests) and phase06.headless 29832d31 passed 6/6. Earlier: 07-05 camp wire contract: protocol 3, eight camp kinds and camp-view, Clock plus seven public camp collections, private reach-gated camp scope via RequestRunCamp; `--pr` 874cf11a passed 4/4 and phase06.headless bab7f277 passed 6/6. (07-01 Step 0 baseline `--pr` d9838c4d passed 4/4 with no failures.)

Progress: [██████░░░░] 58%

Milestone progress: 7 of 12 phases, 166 of 168 planned plans complete with two Phase 4 plans waived, and 99 of 136 requirements complete.

## Performance Metrics

**Velocity:**
- Total plans completed: 64. Two Phase 4 plans were waived.
- Phase 1 recorded windows: 1352min, 75min average (rounded); historical per-plan scopes remain below.
- Phase 3 recorded plan windows: 944min total, 236min average. Plan 03-04's 833min includes reviews, failed attempts and five fresh full attempts; it is not the final selected-run duration.
- Final Phase 3 selected execution: 3,363,558ms / 56.06min, 481/481. No overall execution-time total is inferred for plans without recorded duration metadata.
- Final Phase 5 Windows selection: 11,748,289ms, 92/92 with all four recorded hub judgments.

**By Phase:**

| Phase | Plans | Total | Avg/Plan |
| --- | --- | --- | --- |
| 1 | 18 | 1352min | 75min |
| 2 | 3 | Partial duration metadata | - |
| 3 | 4 | 944min | 236min |
| 3 | 4 | - | - |

**Recent Trend:**
- Latest completed phase: 03-01 (39min), 03-02 (29min), 03-03 (43min), 03-04 (833min).
- Trend: Genuine failures drove bounded repair batches, focused acceptance and a fresh entire selection. The final full pass and image review retain their original execution identities; earlier failed runs remain preserved.

**Per-Plan Metrics:**

| Plan | Duration | Tasks | Files |
|------|----------|-------|-------|
| Phase 01 P01 | 9min | 2 tasks | 10 files |
| Phase 01 P02 | 21min | 2 tasks | 9 files |
| Phase 01 P03 | 17min | 2 tasks | 7 files |
| Phase 01 P04 | 17min | 2 tasks | 25 files |
| Phase 01 P18 | 21min | 2 tasks | 16 files |
| Phase 01 P05 | 25min | 2 tasks | 30 files |
| Phase 01 P06 | 44min | 2 tasks | 41 files |
| Phase 01 P07 | 47min | 2 tasks | 38 files |
| Phase 01 P08 | 289min | 2 tasks | 55 files |
| Phase 01 P09 | 158min | 2 tasks | 18 files |
| Phase 01 P10 | 62min | 2 tasks | 22 files |
| Phase 01 P11 | 68min | 2 tasks | 15 files |
| Phase 01 P12 | 154min | 3 tasks | 30 files |
| Phase 01 P13 | 69min | 2 tasks | 20 files |
| Phase 01 P14 | 101min | 2 tasks | 31 files |
| Phase 01 P15 | 11min | 2 tasks | 10 files |
| Phase 01 P16 | 84min | 2 tasks | 11 files |
| Phase 01 P17 | 155min | 2 tasks | 9 files |
| Phase 04 P01 | 10min | 2 tasks | 5 files |
| Phase 04 P25 | 12min | 2 tasks | 6 files |
| Phase 04 P34 | 20min | 2 tasks | 7 files |
| Phase 04 P35 | 13min | 2 tasks | 5 files |
| Phase 04 P02 | 157min | 2 tasks | 9 files |
| Phase 04 P36 | 12min | 2 tasks | 7 files |
| Phase 04 P37 | 99min | 2 tasks | 12 files |
| Phase 04 P03 | 20min | 2 tasks | 8 files |
| Phase 04 P26 | 130min | 2 tasks | 14 files |
| Phase 06 P16 | 689min | 2 tasks | 11 files |
| Phase 06 P17 | 5min | 3 tasks | 12 files |
| Phase 06 P18 | 175min | 3 tasks | 5 files |
| Phase 06 P19 | 17min | 3 tasks | 8 files |
| Phase 06 P20 | 90min | 3 tasks | 10 files |
| Phase 06 P21 | 41min | 3 tasks | 8 files |
| Phase 06 P22 | 64min | 3 tasks | 11 files |
| Phase 06 P23 | 24min | 2 tasks | 6 files |
| Phase 06 P24 | 2688min | 2 tasks | 35 files |
| Phase 06 P15 | 330min | 2 tasks | 5 files |
| Phase 06 P26 | 808min | 4 tasks | 17 files |
| Phase 07 P01 | 30min | 4 tasks | 15 files |
| Phase 07 P02 | 25min | 4 tasks | 7 files |
| Phase 07 P03 | 22min | 4 tasks | 14 files |
| Phase 07 P04 | 25min | 3 tasks | 4 files |
| Phase 07 P05 | 26min | 4 tasks | 16 files |
| Phase 07 P06 | 17min | 3 tasks | 7 files |
| Phase 07 P07 | 25min | 3 tasks | 9 files |
| Phase 07 P08 | 75min | 4 tasks | 17 files |
| Phase 07 P09 | 33min | 4 tasks | 13 files |
| Phase 07 P10 | 35min | 4 tasks | 14 files |
| Phase 07 P11 | 30min | 3 tasks | 3 files |
| Phase 07 P12 | 31min | 3 tasks | 9 files |
| Phase 07 P13 | 33min | 4 tasks | 18 files |
| Phase 07 P14 | 50min | 4 tasks | 4 files |
| Phase 07 P16 | 29min | 3 tasks | 7 files |
| Phase 07 P17 | 31min | 4 tasks | 13 files |
| Phase 07 P18 | 40min | 4 tasks | 11 files |
| Phase 07 P19 | 3h | 4 tasks | 10 files |
| Phase 07 P20 | 26min | 4 tasks | 7 files |
| Phase 07 P21 | 22min | 3 tasks | 6 files |
| Phase 07 P22 | 31min | 3 tasks | 3 files |
| Phase 07 P23 | 40min | 4 tasks | 9 files |
| Phase 07 P24 | 52 min | 4 tasks | 9 files |
| Phase 07 P25 | 57min | 4 tasks | 16 files |
| Phase 07 P26 | 25min | 4 tasks | 6 files |
| Phase 07 P27 | 9h | 4 tasks | 14 files |
| Phase 07 P28 | 38min | 4 tasks | 11 files |
| Phase 07 P32 | 90 min | 4 tasks | 11 files |
| Phase 7 P29 | multi-session (2026-12-02) | 4 tasks | 71 files |
| Phase 07 P30 | 18 min | 3 tasks | 19 files |
| Phase 07 P31 | about 3 days 21 hours (13 runs, 30 repair rounds) | 3 tasks | 81 files |

## Accumulated Context

### Decisions

- [Phase 07 replan, 2026-12-01]: Phase 7 was fully replanned (D-19) after the three-auditor revision audit ([07-REVIEWS](phases/07-camp-economy-and-development/07-REVIEWS.md)) found the 2026-11-18 plans could not execute against the delivered tree. D-20: the 12 release-acceptance rows (A-06, A-10, A-11, A-12, A-13, A-15, A-18, A-19, A-20, A-21, A-25, A-29) go to Phase 10 with no Phase 7 credit. D-21: the UI contract 07-UI-SPEC is approved with UA-1 rejected (the HUD action row stays visible, so the camp window uses the delivered Phase 6 workspace frame) and UA-2–UA-13 accepted. D-22: survivors are named Survivor {ordinal} from the stable ID. D-23: all Phase 7 player-facing copy goes through the TXT-01 text catalog now, accepting the binding chain and reselected asset rows. D-24: the six UIH form/control handoff rows run in the kept inspection hub (phase07.inspection, replacing phase07.forms). The replan has 32 plans in 11 waves ([outline](phases/07-camp-economy-and-development/07-PLAN-OUTLINE.md); 07-26 split into 07-26 and 07-32 on 2026-12-01), uses the shared runner with 168 Tier-1 edge methods, rendered LAN with a host and one guest (four-player variants to Phase 11), and regenerated [07-VALIDATION](phases/07-camp-economy-and-development/07-VALIDATION.md); the 2026-11-18 coverage ledger and plan check are retired, and the 2026-11-18 records below are history. The new plan check is in progress; no implementation or acceptance is claimed.

- [Phase 07 planning, 2026-11-18, superseded by the 2026-12-01 replan]: Camp economy and development is planned in 24 plans / 49 tasks / 18 waves (0–17). Research, pattern mapping and the revised independent plan check (since retired; findings in [07-REVIEWS](phases/07-camp-economy-and-development/07-REVIEWS.md)) were complete with no remaining findings. The coverage ledger (since retired; ownership now in [07-PLAN-OUTLINE](phases/07-camp-economy-and-development/07-PLAN-OUTLINE.md)) assigned all 22 global requirements, 25 local requirements, 48 acceptance criteria, 168 edges and 18 decisions. Implementation remains blocked on actual Phase 5/6 delivery and the 07-01 contract/evidence audit; validation flags remain draft/pending. Phase 04 stays the active implementation/continuation on its existing branch and draft PR. This future-phase planning record grants no feature/test acceptance or phase advancement.

- [Phase 07 specification, 2026-11-18]: [07-SPEC.md](phases/07-camp-economy-and-development/07-SPEC.md) locks 25 local requirements for the same 22 Phase 7 project IDs, with 48 future acceptance checks, 168 explicit edge resolutions and ambiguity 0.026. Reviewed civilian danger remains at or within 12 u. Next preparatory step is discuss-phase 7; current Phase 04 implementation/continuation and all feature acceptance statuses remain unchanged.

- [Phase 07 specification, creator decisions 2026-11-17]: All civilian jobs may work in safe reachable exterior daylight territory; role changes require the NPC returned to the main building and cargo/obsolete gear deposit before new duties. Basic warriors guard the nearest completed wall/refuge, and shared paid orders dispatch automatically. Construction/rebuild/upgrade completion restores full health at original price/time. Repair uses one fixed 50%-valuation fee independent of missing HP to restore full health, covering further damage during the active order without extra charges; it closes at full health. Replacement builders preserve payment/progress regardless of buyer death/disconnection. Interim extra-charge/funding/cumulative-billing ideas are superseded. Phase 04 implementation and its continuation remain current; no feature acceptance or phase advancement is claimed.

Full project decisions are in [PROJECT.md](PROJECT.md); detailed Phase 1 implementation history and immutable report identities remain in its eighteen plan summaries.

- The approved v0.1 scope now contains 134 requirements and eleven sequential phases. RULE-01–RULE-07, BASE-01–BASE-03 and LAN-01–LAN-04 are complete; 120 requirements remain Pending.
- Phase 1 establishes the pinned Godot/C# five-project baseline, twelve inherited analyzers, bounded generated permissions, controlled state/snapshots and real native lifecycle/thread proofs. Phases 2–3 add the playable menu/walking scene and four-player LAN foundation.
- Accept Phase 1 through the creator-authorized Windows 676 baseline plus actual focused Linux strict/native/rule/state/graph evidence and one platform-name test correction checked on both OSes. No host restart occurred.
- Keep the complete Linux suite, original graph-case timeout and fourteen unreviewed human components as explicit follow-ups. Never convert them into passed cases or reviews.
- The latest 2026-11-15 local policy supersedes earlier other-OS VM requirements: routine phase closure uses development Windows at 1280×720 without a VM. Phase 5 retains hosted Windows/Linux compatibility, measured 90%/80% coverage and eight pending certification declarations.
- Phase implementation uses `feature/<task-id>-<short-description>` branches and draft PRs to `dev` at the first implementation push; the same PR becomes ready for review after phase completion and required verification. Follow the [phase branch and PR rules](../docs/workflow/ai-collaboration.md#phase-branches-and-pull-requests).
- [Phase 05]: Latest 2026-11-15 testing policy supersedes earlier VM and full-catalog phase-closure bullets: use development OS only, no VM, 1280x720, finish implementation and review/fixes before game windows. Select all active Critical cases plus every new/changed case and affected regression immediately. Save reusable scenarios with importance and ordered run groups; collect failures, batch repairs, check failures, then rerun the whole selected set. Phase 11 owns TEST-11 nightly full regression testing; hosted and distinct release evidence remains separate.
- [Phase 11]: TEST-11 adds nightly full regression testing after Phase 10; original requirement IDs/owners remain preserved.
- [Phase 03]: Independent verification passed 21/21 must-haves, all four roadmap criteria and LAN-01–LAN-04. Source/build remains `c69442148c975de974ebbb1d8ef409380940ecb0`; original full execution HEAD is `6ea600953be031bf2b467a50d35090a94e44f802`. Metadata closure must retain both the assembly revision and reviewed SourceLink target.
- [Phase 03]: Final full `841e10b1-f825-4527-865b-4703382f51eb` passed 481/481 in 56.06min: 433 Phase 1, sixteen Phase 2 and 32 Phase 3. All 48 physical timing rows meet 250ms (maximum 197.8586ms); all sixteen stopped comparisons agree with host. Current visual review accepts 319 bindings / 255 distinct contents. This is local Windows proof, with separate physical LAN, supported-display, hardware and endurance release owners.
- [Phase 04]: 04-01 provides common.bow source/headless tracer only; ASSET-01/02/05 remain pending complete census, portable export and actual 04-32/04-33 acceptance.
- [Phase 04]: 04-25 validates exact180 expectations and atomic partial-pack publication; one partial bow and zero completed obligations; all ASSET requirements and final native/listening/judgment acceptance remain pending 04-32/04-33.
- [Phase 04]: Publish validated partial content with explicit incomplete status; current bow contributes zero completed obligations.
- [Phase 04]: Retain immutable output identities and generations; replace only the validated current manifest pointer under an exclusive lock.
- [Phase 04]: 04-34 permits only six authenticated Windows SDK export path/hash/line tuples; original Debug/source/member permissions and IDs remain unchanged.
- [Phase 04]: 04-34 completes only the ASSET-05 managed export layout prerequisite; all ASSET requirements remain pending and preserved 04-02 Task1 resumes without repeating committed audio Task2.
- [Phase 04]: 04-35 permanently selects Inspection through asset_inspection export feature and qualified main; ordinary Foundation configuration remains exact.
- [Phase 04]: 04-35 source/headless configuration/resource proof alone supplies no packaged Inspection startup credit. Completed 04-02 subsequently supplies that actual native feasibility proof without repeating its committed audio task; all ASSET requirements remain pending.
- [Phase 04]: 04-02 proves actual natural packaged Inspection startup and local self-contained runtime closure through read-only native observations; complete content and rendered acceptance remain pending.
- [Phase 04]: 04-02 retains three exact decoded audio candidates with listening blocked, null listener and empty verdicts; AC-12 and all ASSET requirements remain pending 04-32/04-33.
- [Phase 04]: 04-36 discovers strict saved modules at CLI main; published expectations retain the independently pinned 180-row source authority and zero completion credit.
- [Phase 04]: Preserve original220/18/16/26 generated contracts; authenticate exact current observations in both directions and retain raw producer snapshots for historical regeneration.
- [Phase 04]: Only engine.generated-boundary receives validated120000ms case capacity with a122000ms outer deadline; all other defaults and original case identities remain unchanged.
- [Phase 04]: 04-37 completes generated proof only. All ASSET requirements stay pending, and04-03 resumes actual native hub/source-policy/visibility before later current-hub delivery and04-32/33 acceptance.
- [Phase 04]: 04-03 proves actual compiled CSharp native hub semantics and exact16-signature authored policy; rendering, physical input, clipboard round-trip, final packaging and allASSET acceptance remain separate pending work.
- [Phase 04]: 04-03 bounded visibility amendment appends only ContentPack and InspectionRoot to independent original15 public identities; graph-next04-26 owns future input/lifetime expansion.
- [Phase 04]: 04-26 proves source/headless owned input/transport/lifetimes and exact32 authored signatures with fresh complete29-operation proof plus tracer; all ASSET and04-32/33 acceptance remain pending.
- [Phase 04]: Retain exact reviewed per-case capacity: ac08 75000 and companion-negative60000 alongside existing boundary120000; positive/default45s,686 IDs and original220/18/16/26 contracts unchanged.
- [Phase 04]: Creator closed Phase 4 on 2026-11-22 on source/headless evidence: "this phase is only about assets ... We don't need to test real clicks and so on in this phase." ASSET-01–05 complete under the [closure exception](phases/04-asset-production/04-CLOSURE-EXCEPTION.md); 04-32/04-33 waived and not executed. Phase 5 owns the 18 rendered Phase 4 IDs, 21 inherited rendered regressions, judgments P1–P4, the driver declaration and the world.replacement engine-race follow-up; Phase 9 owns the 95 listening verdicts.
- [Phase 06]: Creator defers all stash/inventory filtering to Phase 12 (INV-14); no filtering UI or acceptance in Phases 6-11. INV-10/R12/AC-18/AC-33 retain pages, navigation and transfers without filtering. This supersedes older filtering delivery wording and older eleven-phase/134-requirement totals; current scope is 12 phases and 135 requirements.

- [Phase 04]: 04-04 retains725 sprites/35 clips/2434 ZIP members and source-side density1; conversion/scale/discovery pass, final appearance/listening pending. WINDOWS29 tracks inherited current-hub tracer/index binding for04-23/31 before review.

- [Phase 04]: 04-05 retains24 identities/20 generated originals/88 art parts/166 component inputs and185 ZIP members. Two new scriptless preview scenes raise actual phase inventory234; all-zoom native reachability repaired and final item/discovery gates pass. Full-hub/appearance acceptance remains pending.

- [Phase 04]: 04-11 delivers three main tiers/47 parts/153 retained members; shared stash,8/12/16 seats and two independent single-guard attachments. Final strict production and harness0warnings/errors,17 compiled tests/260 native observations pass. Original failures and consumed repair budgets remain preserved. Inventory234 unchanged; actual appearance/full-hub acceptance remains pending.

- [Phase 04]: 04-06 commits2c54e53/531573e and SUMMARY96979df retain3 bodies/48 poses/193 parts/232 source members; complete fits2976 tuples/12 H13/5972 observations/10 compiled0skip with strict production/harness0warnings. Fresh broader selection11PASS/2FAIL is preserved. WINDOWS30/31 remain required04-23 integration; no policy pass or ASSET acceptance. Inventory234 unchanged.

- [Phase 04]: 04-14 fonts/frame kit and native theme committeded5c404/a05fff3, SUMMARYa889513;5-case fresh selection passes583.901s with2462 unchanged inputs. Native172 includes original165 IDs/12 logical canvas-scale-text combinations; strict production/harness0warnings,3compiled0skip,original hub25/50native+63compiled each. Inventory234 unchanged,actualappearance pending.

- [Phase 04]: 04-18 six editable baseline documents/984fields committed02ae884/7e3b7e5,SUMMARYc25f4be. Fresh foundation390fc7b3/items4d5d4ed7/discoverycd5a840d pass:384directsource assertions/52data negatives/5legal loadouts,35discovery negatives. Nine accepted hashes frozen; no gameplay/native permission claim. Inventory234 unchanged; wave12 complete.

- [Phase 04]: 04-07 adds5 distinct neutral bodies,80poses,320parts and418 retained b/c members. All8 choices/7936tuples/16158native/12H13 pass;12-case final local selection passes383 unchanged inputs. Shared helper Image ownership fixes confirmed by scoped treatment/reversal; strict report-only2MiB/125k reader retains14 negative controls and global100k limit. Source5eb6b7f/5d0f5e8,SUMMARYbbfc57e. Current policy291operations remains OPEN23-owned;inventory234 unchanged.

- [Phase04]: 04-28 resources/production projector committedaa0bf15/e2dea70/be65d18,SUMMARYb7186e7. Final11casePASS404unchanged inputs; identity127/integrity402 exact4shape vectors/native theme172+3compiled0skip; originalhub63compiled each/native25/50. Two new source/scene paths raise inventory234→236. Separate native-policyFAIL369 and unenrolled49input producer remain23-owned. Current icon.svg replacement/export embedding remains31; allactualacceptance pending.

- [Phase04]: 04-08 Task 1 bc7883d, Task 2 9da8f88 and canonical SUMMARY 4d1c1c1 complete. Final 16/16 PASS, 399 unchanged inputs; both animation cases retain 704 samples, five strict negatives, 41 replacement/control checks, seven UI states and 35 compiled passes with zero skips. Original body/hub/item/data/theme/identity regressions pass. Nine existing/planned paths leave inventory 236. Native policy c7f92490 remains FAIL 414 and producer 49 inputs/32 surfaces remains unenrolled for 23/31. All actual acceptance remains pending.
- [Phase 06]: Creator amendment 2026-11-17: Respawn enables one second after death; an explicit button request assigns an available eligible survivor or joins the waiting queue. Pending requests complete automatically in request order, with player-slot ties; no automatic transfer without requesting. Spectating follows living teammates using Previous/Next and a teammate list. Camera smooth nearby/cuts distant; survivor state and possessions stay unchanged.

- [Phase04]: 04-09 Task 1 dbf792f/642affe/60da583, Task 2 d88cdd2/caf830d and canonical SUMMARY a64c69f complete. Final 18/18 PASS, 405 unchanged inputs; bow 39 compiled/128 sustained cycles, work 240 rows/40 controls/71 Reset checks, source 56 members/17 components/16 actions. Original body/hub/item/data/theme/identity controls pass; scalar captured origin preserves 10 pure reflection tests without GodotSharp. Ten amended paths leave inventory 236. Native policy dcdc37a2 remains FAIL 604 and producer 49 inputs/32 surfaces remains unenrolled for 23/31. All actual acceptance remains pending.

- [Phase04]: 04-10 Task 1 dff9ec7/ac75206/6796377, Task 2 b594303/d2392ff and canonical SUMMARY 92017af complete. Final 20/20 PASS, 414 unchanged inputs; actual 600 owners, 2066 original crowd checks/166 wildlife samples/2189 corpse checks plus 80 definition controls. Twelve amended paths leave inventory 236; public identity authority is exactly 19. Native policy 9aef8ff9 remains FAIL 873 and evaluated producer 53 inputs/32 surfaces remains unenrolled for 23/31. Foreign 4127fd5/ca4b82b planning commits and their deleted checkpoint remain preserved. All actual acceptance remains pending.

- [Phase04]: Completed [04-12](phases/04-asset-production/04-12-SUMMARY.md): twenty-one of 37 local plans; wave 17 remains in progress with 04-15 next. Art02fe08e and Task2 5d593db/9a92af2, SUMMARY1a12a5a, supply six wall/tower tiers,46 lifecycle parts,nine footprint frames,124 retained ZIP members and three generated masters. Structural guards use11 parts/five split poses with independent1/2/3 sockets,22 samples,quiet previous-tier restoration and separate collision/work/release owners. Fresh27/27 selected cases pass on421 unchanged inputs in1,225,385ms;935 defense outcomes retain all929 original IDs/order plus six pixel controls, while original main17compiled/260native pass. Independent diagnosis proves exact alpha/visible RGB; only alpha-zero RGB differs on import, with exact raw source hashes retained. Original Task2 3/3 budget remains exhausted; R1 used1/2 corrective attempts. Eight planned paths leave inventory236; no public identity added. Latest policy e7b45d2f remains FAIL1006 operations (+133 Building),53 evaluated producer inputs/32 surfaces unenrolled. WINDOWS29/30/31,all ASSET and actual acceptance remain pending.

- [Phase04]: Completed04-15 source e7ccc86/9832318/54f7d77/14968cc and SUMMARYb9e65c5;33/33 executable cases on430 unchanged inputs,with two blocked Critical integration cases preserved separately. Inventory236,policy1189/producer54-input32-surface pending23/31. Wave17 complete,next13/wave18. All actual acceptance remains pending.

- [Phase04]: Completed04-13 source5c35024/1295455/726e6b6 and SUMMARY5572cd0. Fresh35/35 executable groups pass on439 unchanged inputs in1403558ms;two selected Critical provenance/publication cases remain blocked separately,with no full-phase pass. Map796/23,effects1393/31;WorldPreview adds239 observed ungranted operations,total1428;producer55inputs32surfaces pending23/31. Inventory236;wave18 complete,next27/wave19. All actual acceptance pending.

- [Phase04]: Completed04-27 Task1 5aa0a1e/tracer9c74a702,actual REDa2eb2b7,Task2/root447d0bd and SUMMARY94edbca. Final37/37 executable groups pass on441 unchanged inputs in1411546ms;two Critical integration cases remain blocked separately. Inspector531/replacement578+10compiled preserveoriginal IDs. Fresh bounded runtime reads/successful-only publication and merged pack/read diagnostics restore four unchanged regressions. Inventory236;policy1570/producer55-input32-surface pending23/31. Wave19 complete,next16then19/wave20;all actual acceptance pending.

- [Phase04]: Completed04-16 Task1 GREEN479cdc0/tracer3f74c966,Task2 genuineRED3a5f986/GREEN1f6a3f5,SUMMARY442915a. Final39/39 executable cases pass on448 unchanged inputs in1484920ms;two selected Critical integration cases remain blocked separately. Camp726/map2441native plus7compiled0skip. Exact authenticated mapnodes512 allowance retains generic256/authored128;deferred generation-fenced signals cleanly retire controls. Inventory236;policy1861/producer56inputs32surfaces pending23/31. Wave20 remains1/2 complete,next19;actual acceptance pending.

- [Phase04]: Completed04-19 Task1 015ee55/fresh committed tracer09592eb9,Task2 9f4f44e,SUMMARYffbe8d2. Final41/41 executable cases pass at ac9e172 on457 unchanged inputs in1502900ms;two selected Critical integration cases remain blocked separately. Delivered1764field IDs/eight paths;economy369fields324controls,world1395fields1089controls+five relationships. Eighteen old/current comparisons remain nonpassing23-owned. Foreign Phase07commit caused preserved2-pass scheduling interruption,then complete fresh-r1 passed. Inventory236;policy1861/producer56inputs32surfaces unchanged. Wave20 complete,next17wave21;actual acceptance pending.

- [Phase04]: Completed04-17 genuineREDs ec6102e/914676b/085c81f,Task1 GREEN2d7aa9f/fresh committed tracer1b0b110d,Task2 GREEN5b7978a,SUMMARY47ed5a9. Final43/43 executable cases pass at5b7978a on464 unchanged inputs in1517750ms;two selected Critical integration cases remain blocked separately. Session699/endpoints1708native plus4compiled0skip;944selfchecks pass. Original budgets and R1/R2/R3 checkpoints remain preserved. Inventory236;policy2130/producer57inputs32surfaces pending23/31. Wave21 complete,next20wave22;actual acceptance pending.

- [Phase04]: Completed04-20 original767490c/8f0eddc,checkpointd42bf89,prospectiveca6613d,repairs745ea75/ed8a79c,SUMMARY5c7a47b. Repaired committed tracerfe9bcd80 precedesR1.2. Fresh45/45 cases ated8a79c on473 unchanged inputs pass in1588583ms;633selfchecks and319exactold-fail/new-pass controls pass. All1855IDs,1515originalcontrolnames and80legalfixtures preserved. Old45diagnostic at8f0eddc remains nonacceptinghistory. Existing49comparisons remain23-owned. Inventory236;recorded2130policy/current57inputs32surfaces unchanged. Wave22 complete,next21wave23;actualacceptance pending.

- [Phase04]: Historical04-21 pre-approval checkpoint was incomplete at source318f288 after preservedab6826b. Forty donor sources/44candidate variants coverAU01-15 in56.655828seconds;all remain Not auditioned. Fresh committed audio.actions9a5b2af8-40af-4047-a676-f46a9755eb91 passes exact PCM/source/bundle reproduction,13negative controls and12restored positives,then fails onlyAUDIO_LISTENING_REQUIRED. Review: [source-only listening checkpoint](phases/04-asset-production/04-21-LISTENING-CHECKPOINT.md),with exact portableZIP and local prepared page. OriginalTask1 corrections3/3 preserved,no technical error remains;noGREEN/tracer/Task2/canonicalSUMMARY or category/ASSET acceptance. Wave23 remains incomplete;local28/37/global53/62 stay fixed. Real listener source/version/device/verdict is required;finalnative mixing/actual32/33 remain later. Inventory236,49existingconsumer comparisons,WINDOWS29/30/31,policy2130/current57-input32-surface producer and index0/180 remain pending.

- [Phase04]: Completed04-21 Task1GREEN3df8209/freshtraceraa09e941,Task2GREEN54059b7,SUMMARY8dae14a. Creatorverbatimapproval for40sources/44versions retained with null unspecifieddetails;27newversions remainNotauditioned. Fresh47/47cases at54059b7 on481 unchangedinputs pass in1628532ms(case)/1639745mswall;641closeoutchecks andsummaryselfcheck pass. Originalbudgets3/3+3/3,R1initial0/2,R2initial0/2 preserved; exactTask2publication nowpreservesexistingEVENTS/ZIP identities. Inventory236;wave23complete,next29wave24. RetainedZIP64MiB localexception requiresexact23/31consumer repair;49existingcomparisons/policy2130/current57inputs32surfaces/index/actualacceptance remainpending.

- [Phase04]: Completed04-29 originalTask1GREEN4f0583a/freshcommittedtracer716d7c95,originalTask2GREENf72e3be,partialstoprepair8d318f4,Rootstatusrepair ecc20cd,SUMMARY7dc1f83. Fresh49/49executablecases at ecc20cd on484unchangedinputs pass in1749413mscase/1769167mswall;687/807native+22compiled0skip,strict0/0. All oldbudgets,stopped20,failed47/2 and unattributedhistorical4ObjectDBwarnings preserved. R5initial+C1/2,R6initial0/2. Exactlyonefinalpolicy db114983 FAIL2259=historical2130+129Audio tuples; currentproducer58inputs32surfaces unenrolled. Wave24complete,30/37local,next22wave25;inventory236 and sourceintegration/49consumercomparisons/actualacceptance remainpending.

- [Phase04]: Completed04-22 Task1f7f735e/fresh committed tracer207a22ce,Task2 tested727faf5,SUMMARYb1bcae9. Fresh51/51 executable cases at727faf5 pass on492 unchanged inputs in1823596ms case/1844575ms wall;363messages,3615bindings,4603fields,82controller+11Hub outcomes and16backstops. OriginalTask2=3/3,R1.1initial0/2,R1.2=2/2,R2initial0/2,R3.1C1/2,R3.2initial0/2,R3.3C1/2 preserved with actual failed native evidence. Single finalpolicy749fcabe FAIL2349 adds90DataText tuples; currentproducer59inputs32surfaces unenrolled. Wave25complete,31/37local,next23wave26;inventory236 and all source/native/consumer/actualacceptance obligations remain pending.

- [Phase04 partial checkpoint,2026-11-19]: All180 source-ready/native-reached+4worldviews, currentpolicy2654/251, authenticated57input32emission producer, freshgovernance28 and current-binary358 pass. CURRENT67:67assertionPASS/66clean-qualified/1animationimportUnicodeFAIL.69localimplementationfiles copied immutably, uncommitted; formal04-23 remains0/2 andPhase04 remains31/37. No budget/debug reset, acceptance or phase advance.
- [Phase 08]: Context gathered on 2026-11-21 and ready for planning. See [08-CONTEXT.md](phases/08-zombie-campaign-and-outcomes/08-CONTEXT.md) and the [amended specification](phases/08-zombie-campaign-and-outcomes/08-SPEC.md). — Capture the creator-approved campaign interfaces and immediate retaliation without interrupting the current implementation session.
- [Phase 05]: Approved shared test preparation, focused checks and automatic scratch cleanup after durable evidence is saved. Exact builds are kept only for diagnosis or handoff. See [05-CONTEXT.md](phases/05-ci-and-repeatable-game-testing/05-CONTEXT.md). — Reduce the disk footprint and repeated setup measured in Phase 4 while retaining required verification.
- [Phase 05, 2026-11-23]: The creator approved the test-scope amendment. Phase 5 is reduced to a shared runner and catalog, three tiers, basic PR checks and the existing solo/LAN scenarios. Coverage certification with the eight IDs, full hosted runs, evidence reuse and exhaustive runner trials move to Phase 11 under the new TEST-12, and five cheaper testing rules apply to Phases 6–10. See the amended [05-SPEC.md](phases/05-ci-and-repeatable-game-testing/05-SPEC.md) and [05-CONTEXT.md](phases/05-ci-and-repeatable-game-testing/05-CONTEXT.md) D-35–D-46. Plan Phase 5 from the amended specification and context.
- [Phase 05, 2026-11-23]: After PR #6 moved the tools, the creator moved the renewal of the Phase 4 review-bound gates (`runner.prelaunch`, `runner.selection`, `acceptance.judgments`, `acceptance.artifacts`, `--verify-completion`) to Phase 11 under TEST-12. They stay expected-blocked without pass credit until then. Phase 5 still makes the Phase 4 checks it runs work in the relocated tree, including the recipes that assume the original `.phase4` folder. See [05-CONTEXT.md](phases/05-ci-and-repeatable-game-testing/05-CONTEXT.md) D-46.
- [Phase 06]: 06-16 closed F2, F4, F7 and R-67: fixtures copy FoundationPublicWorld.cs; the MTP pin names the current proof csproj; the suppression scan binds under the consumer's assembly name (creator option b); the current Godot producer replay may append inputs after the exact ordered historical ones and is derived only by current-replay.cjs (creator option A); historical replay fixture builds run concurrently with sequential restores, keeping R-67's 60 s limit (creator option 1). The ac-08 binding rows and the bindings tools test stay with 06-24's ac08-bindings.cjs --write.
- [Phase 06]: 06-17: F5 closes by renaming the 43 R-48 violations; R-48 and its checker stay unchanged, with no allowlist
- [Phase 06]: 06-18: Core defines DEBUG only in ExportDebug, mirroring the Godot SDK, so ExportDebug exports compile while ExportRelease and Release exclude fixture code (F8)
- [Phase 06]: 06-18: the LAN namespace control clones every authored partial of the checked type; production FoundationHud stays a two-file partial (F6)
- [Phase 06]: 06-18: the native permission census requires exactly 252 tuples; the evidence.cjs presenter derivation (372 policy vs 252 compiled) is deferred in deferred-items.md
- [Phase 06]: 06-19: F1 is repaired in runner preparation. Both inherited rendered runners start one run-owned imported copy whose KingdomZombies and Core assemblies must equal the build; production loading is unchanged.
- [Phase 06]: 06-19: Scenario drivers expose launched processes as state.peers or state.launches records with a pid; scenario groups report the maximum per-case count, and unrecorded report values are 0 marked not-recorded.
- [Phase 06]: 06-20: World help hiding lives in the HUD; FoundationRoot re-shows Hint after the HUD observes, so the guarded presenter FoundationHud.KeepHintClosed() re-hides it from VisibilityChanged while browsing
- [Phase 06]: 06-20: World help uses the HUD body font at (636, 7, 290, 97); the longest WorldHint needs four 24 px lines, so the backplate rises into the top safe margin rather than scrolling or clipping
- [Phase 06]: 06-20: Quick-food slots moved to content y 464 and workspace feedback to x 336 so eleven labeled equipment slots fit between y 44 and 448
- [Phase 06]: 06-20: After any game C# change, re-derive currentProducerReplay (current-replay.cjs --write) and rebind the two spans-registry hashes in required-cases.json
- [Phase 06]: 06-21: The run-1 split failure was on the driver side (press, moves and release in one burst; no drag ever began); the product split rule is unchanged
- [Phase 06]: 06-21: FoundationRoot._Input records every key receipt before workspace routing; handled keys still never reach world input
- [Phase 06]: 06-21: Rendered pictures require settledView(draw); resets follow the D-14 Escape order and fail with the missing step; ordinary-cleanup.json is written only after validated ordinary Quit records
- [Phase 06]: 06-22: F13 is a driver correlation defect (mechanism a): the watcher's place receipt is replaced 47-100 ms later by the workspace's own window request receipt; drivers now accept only the receipt whose kind matches, not replayed, with a later sequence, read from every frame since submission (20/20 consecutive lan-privacy passes on 1e897ba)
- [Phase 06]: 06-22: RunActionFeedback carries the receipt kind and runAction observes kind and replayed; FoundationRunReadback keeps its three-field Feedback; product publication unchanged
- [Phase 06]: 06-23: H16 expectations were right; CharacterPresentation.Sample lacked the 1e-8 boundary tolerance of Remaining, so the step to 0.08 + 0.16 = 0.24 s showed airborne-up (latent Phase 4 code, unchanged since b9aaa2b); Sample now uses the same rule
- [Phase 06]: 06-23: The run-1 inspection reset failed because a settle deadline abandoned an in-flight scene-tree request whose late response answered the reset; nativeObserver discards responses of abandoned requests, and the driver reset runs RELEASE, FIXTURE, BASELINE and names a failed stage
- [Phase 06]: 06-24: ac08-bindings --write now derives each caller's repository stages, overallMs and the ExemptionTests theory rows, because Phase 6 grows the ac-08 source stages from 15 to 19; the game-tests asset-pipeline group limit is 150 minutes (a passing content.native-permissions case takes about 65)
- [Phase 06]: 06-24: The gap-repair review is clean on reviewed source c2d24563389c22628deb301dda4f4d2a8e791997 after a full deep review and five re-reviews by fresh gsd-code-reviewer agents; .local/temp/phase06-review.json is written after the final planning commit because check.cjs --review requires revision === HEAD
- [Phase 06]: 06-25 D-49 (creator, 2026-11-28): rendered LAN on the development PC runs a host and one guest and `walkers` walks in turns under the unchanged focus gate; four-player rendered LAN tests, including the 250 ms four-player `timing` proof with per-peer delivery diagnostics, are planned Phase 11 cases (`rendered.admission` and the `.four-player` variants)
- [Phase 06]: 06-25 D-49 addendum (2026-11-29, repair round 6): Run 2c (`dfc8ed01`) showed the unresolved burst delivery with a host and one guest (`TIMING_OVER_LIMIT host/guest1/focus-stop`, 645.3 ms against 250 ms), so the two-player `lan-checks.rendered.timing` is also planned for Phase 11 (`deferredTo: 11`, like `rendered.admission`); the 250 ms limit and the case code are unchanged, and Phase 11 owns the per-peer delivery diagnostics, the root cause and both timing proofs
- [Phase 06]: 06-25 complete (2026-11-29): Run 2d passed the focused repair set on `336c8549b1beb8a26e67c6e2e487a010b5a054bd` (`--failed` `7f2e0db8` 55/55, `--case` `fc33997b` 1/1); diagnostic only, no Phase 6 credit; no required Phase 6 rendered case measures the 250 ms AC-07 limit; open items in [06-25-SUMMARY](phases/06-survivors-inventory-and-combat/06-25-SUMMARY.md)
- [Phase 06]: 06-15 complete (2026-11-29): Run 3 `31e62718` on `aa5682b` passed 155 of 164 (the 9 others are the 05-CONTEXT D-46 and deferred Phase 4 rows scoped out before the run); recorded as specifically blocked, not passed; no repair followed. D-49 rows (admission, two-player timing, eleven `.four-player` variants) were omitted as Phase 11-owned with no Phase 6 credit. Hosted Linux basic failed on `aa5682b` with an intermittent runner test; see [06-VERIFICATION](phases/06-survivors-inventory-and-combat/06-VERIFICATION.md)
- [Phase 06]: 06-26 D-50 (creator, 2026-11-30): A-05, A-22, A-23 and A-27 are carried by Phase 10 release acceptance with no Phase 6 credit; the catalog owner stays 6 because `acceptanceRows` derives it
- [Phase 06]: 06-26 complete (2026-11-30): the pager, spectator row, Close inventory and bag headers lay out from real control sizes; `settledView` rejects covered, escaping and unbuilt-appearance views; the review is clean after the re-review, with GR-01 (P3) carried forward as gate hardening; phase-end run `85473c2c` on `71fe736` passed 155 of 164 with the 9 expected failures; the creator accepted all 31 judgment items and keeps the inspection hub after release. See [06-26-SUMMARY](phases/06-survivors-inventory-and-combat/06-26-SUMMARY.md)
- [Phase 07]: 07-01: run snapshot stays Version 1 with required Camp and CampReceipts members; Phase06_E122 still rejects Version 2
- [Phase 07]: 07-01: camp commands commit only through FoundationSession.ApplyCampAction (per-binding receipt of generation, sequence, kind and status); feature plans edit only their section and action partial files
- [Phase 07]: 07-01: camp activity cargo and reservations use long RunInventory item IDs
- [Phase 07]: 07-02: every Phase 7 tunable is read from RunDefinitions.Camp (RunCampDefinitions); duplicates are equality-checked at load and never exposed; the opening record type is OpeningSettings
- [Phase 07]: 07-02: camp documents are read after the delivered six (time, jobs, map-sites, structures, towers), so delivered diagnostics and the 600 s / 64 KiB limits are unchanged
- [Phase 07]: 07-03: camp copy is served by FoundationCampCopy (Parse/Load/Text/Format/SurvivorName) over 165 TXT-01 camp.* rows; Argument exposes Whole/Real/Content because the factory names cannot be property names
- [Phase 07]: 07-03: R-67.positive fails on the phase1-baseline-mtp proof-project hash after the FoundationCampCopy.cs link until 07-30 C2 rebinds it; --pr passes
- [Phase 07]: 07-04: owner-7 handoff rows run in phase07.inspection without phaseEnd or a phase07 tag; later phases reselect them only via the inspection/asset-rendered tags, driver path or the phase06-inspection.cjs input (reversible)
- [Phase 07]: 07-05: RunStash.StashQuantity had not landed, so CampView uses a private RunProjections.StashStock fallback with 07-06's direct-stash rule; 07-26/07-29 fold it into RunStash.StashQuantity
- [Phase 07]: 07-05: Camp wire contract closed on protocol 3: Clock after CampRight, camp collections after the delivered five, private camp scope only via RequestRunCamp and ReadRunViews(includeCamp)
- [Phase 07]: 07-06: stash stock = direct StashCell items only (container contents excluded); sales judged only on submitted food, quantity and unit price vs current reach, price and stock (D-14)
- [Phase 07]: 07-06: RunCampPayment.Charge is the one payment entry; it spends only the lease payer's carried IT-01 in ID order via RunStash.TakeInIdOrder and never charges a rejected or candidate-less preparation
- [Phase 07]: 07-07: The fireside counts unleased ordinary survivors with InitialRole; population counts every ordinary survivor including controlled ones; FiresideLimit comes from the lowest-ID Main structure CompletedTier or Opening.InitialMainTier
- [Phase 07]: 07-07: Recruit check order OutOfReach, StaleQuote, PopulationLimit, FiresideFull, InsufficientMoney; camp-role rows use TargetId survivor/role with price 0 for the current role
- [Phase 07]: 07-08: portal barriers are a survivor-only RunWorld.SurvivorBarriers collection derived from the territory's Portal.Active on every RunPublication and never persisted (not RunWorld.Blockers)
- [Phase 07]: 07-08: one travel limit RunWorld.TravelLimitSubunits = 320000 (DT-09 edges) bounds locomotion, roster, snapshot, hostile placement and LAN evidence; session start rejects mismatched DT-09 edges with RUN_WORLD_EDGES
- [Phase 07]: 07-09: the camp clock saturates (a phase ending at long.MaxValue never ends; it stops before day int.MaxValue+1) and replays at most 128 whole cycles per step, jumping older cycles without events or dawn effects
- [Phase 07]: 07-09: a run's first Step processes day 1's opening dawn (six processed IDs, RefillPlants and IntroduceWildlife) without a Dawn event; Processed holds only the current day's dawn.{day}.{event} IDs
- [Phase 07]: 07-10: camp NPC autonomy runs only on an authored territory (RunCampTerritory.Authored); plain and Phase 6 fixture sessions keep stationary NPCs
- [Phase 07]: 07-10: a civilian interruption releases reservations and commits its one InterruptedDanger/InterruptedNightfall event only from a non-safety kind; Fleeing, Defending and Retreating transitions among themselves commit nothing
- [Phase 07]: 07-10: survivor barriers stop living non-hostile survivors at the near face via one per-call bound in walk, sprint and air (height ignored, barriers span every jump height); RunProjectiles Trace call site handed to 07-17
- [Phase 07]: 07-11: fixture-structure-attack is a camp-family capability; Phase 6 fixture modes return Unavailable and the trigger validates a living IT-07-holding hostile attacker and a living RunWorld.Defense target before the production attack fence, so a late retry is InvalidAction and damage never applies twice
- [Phase 07]: 07-11: camp stand-ins sit at content-derived x (camp -40000 facing +1, camp-breach +6000 facing -1, camp-portal +40000 facing -1); camp-portal destroys left.portal.1 through 07-08 destroyedPortals; Tier-1 InlineData strings stay ASCII and at most 50 characters for basic.pure name matching
- [Phase 07]: 07-12: only authored-map camps (non-empty territory portals) admit wildlife; plain sessions and DEBUG Phase 6 fixtures never mint meat or draw, narrowing 07-09's opening-dawn note
- [Phase 07]: 07-12: same-Step order is contacts on Step-start animals, dawn admission against animals alive at the start of the camp tick, then the resources slot applies hits and flight; animal arrow box assumed 500 x 1000 subunits (character box)
- [Phase 07]: 07-13: the camp window is the single camp scope requester for every living control epoch, so E routing, the UA-6 hint and access loss read one AtMainBuilding signal on host and guest
- [Phase 07]: 07-13: FoundationCampInteraction.Observe only reports the Closing; FoundationCampWindow closes the Stash workspace through CloseCamp (delivered Close), the layer and the model
- [Phase 07]: 07-14: a pending job change is the people-state marker JobChanges (ordinal survivor IDs), written only by the accepted ChangeRole commit and cleared only by Roles.Act; Survivor.Role stays the single role authority (B-10)
- [Phase 07]: 07-14: a completed deposit turns the record Idle in the same Step, so Depositing is published only while a deposit cannot complete; Returning, Depositing, WaitingForEquipment and Idle carry TargetId null and Guarding carries a camp wall site ID or null for the refuge
- [Phase 07]: 07-14: outside a pending change Roles claims only Idle, WaitingForEquipment and Guarding records and yields to 07-15's Equipment hook when the stash can supply every missing essential group
- [Phase 07]: 07-15: Survivor.FoodAvailableAt stays the single food-cooldown authority; NPC meals pass the DT-08 6 000 ms through RunFood.Prepare, controlled meals keep 2 000 ms
- [Phase 07]: 07-15: the calm rule reuses RestStartedAt and FlinchAt (5 s each); top-ups serve any calm NPC at the stash
- [Phase 07]: 07-15: a RestockingArrows trip starts only for a bow-role NPC that carries a usable bow; a missing bow stays with Roles (Waiting) or the Equipment acquisition
- [Phase 07]: 07-15: Upkeep.Equipment claims only Idle, WaitingForEquipment, Guarding and CollectingEquipment records, so it never interrupts a work duty
- [Phase 07]: 07-15: earlier Roles/Safety tests are isolated from upkeep test-side (NoUpgrades, NoFood, SeedWorker replaces rows); the weaponless nightfall warrior asserts the CollectingEquipment acquisition trip
- [Phase 07]: 07-16: plants are created by SeedPlants in the resources slot on the tick after the opening dawn; uncollected work is a Harvest row beside the plant; same-Step order is dawn refill, collection, then decisions
- [Phase 07]: 07-16: no new gathering trip starts at night (interior trips continue); a plant is open when its stock minus other gatherers targeting it is above 0; the PlantDay 0 half of PLANT_SET is handed to 07-26 because the 07-01/07-05 seam seeds hold plants at PlantDay 0
- [Phase 07]: 07-17: Upgrade orders may keep a null WorkTotal in Validate (07-07 MainTier seeds); the tick never advances an order without WorkTotal
- [Phase 07]: 07-17: a dead Defense row ends its order (OrderEnded, no refund) and drops CompletedTier to 0; only a dead never-completed frame loses its row
- [Phase 07]: 07-17: Defense gains only Maximum; kind, tiers and the order stay on the camp structure record with the same ID (B-10)
- [Phase 07]: 07-18: the Food feedback slot shows the sale result first, then one state line; the clamp line is not repeated under the stale line, which already names the current stock
- [Phase 07]: 07-18: the People header reason shows the recruit result first, then the host's current status line
- [Phase 07]: 07-18: FoundationCampInteraction.Observation members carry [JsonInclude] so frames.ndjson campWindow = camp serializes the record whole
- [Phase 07]: 07-18: one Submit method in FoundationCampWindow is the only path to SubmitRunAction; one request is in flight per window; 07-24 reuses Submit, the tracker and FoundationCampRoster.SiteLabel
- [Phase 07]: 07-19: hunters shoot from 12 u +/- 3 u on the camp side through RunCombat.Prepare with one arrow in flight; carcass meat is reserved by ID, collected under the hauling rules and delivered as Delivering
- [Phase 07]: 07-19: idle NPCs of any role haul corpse and pile items by ID in configured DT-07 order below the inclusive 16 kg threshold; corpse/pile reservations are released at reconcile once their holder is no longer Hunting or Hauling, and restore rejects PEOPLE_HAUL_STAGE, PEOPLE_RESERVED_REMAINS, PEOPLE_RESERVED_CARGO and PEOPLE_RESERVATION_OWNER
- [Phase 07]: 07-19: hunting and hauling decide and shoot nothing over a zero-length Step; six earlier-plan witnesses were isolated from real hauling under the standing authorization (07-26 hand-off)
- [Phase 07]: 07-20: Repair needs a living completed Defense with Maximum and CompletedTier >= 1; WorkDone counts worked worker-seconds, Contributors the counted workers; closure at Defense.Maximum with one OrderCompleted, no money path in the tick
- [Phase 07]: 07-20: RebuildBlock checks TierRequirement for the last completed tier then Access (trees, portals); the destroyed main is never repaired, upgraded or rebuilt
- [Phase 07]: 07-20: Destroyed public Sites rows report Tier = LastCompletedTier; frames keep Tier 0 with OrderTier the target
- [Phase 07]: 07-21: clearing reach is the DT-09 extent (6 u) inclusive; camp-clear refuses a clearing whose main-building route crosses an active portal (PortalBlocks via Passable); site unlocks stay with RunCampSites.Access
- [Phase 07]: 07-21: E087's seeded clearing order Contributors assertion now expects the workers counted in the latest tick (empty while the only worker flees); ORDER_KIND not relaxed (07-29 to review)
- [Phase 07]: 07-22: unassigned workers re-choose each decision; incumbents keep claims against lower-ID newcomers; Building tasks need a WorkTotal; clearing reach is 07-21's RunCampTerritory.ReachSubunits
- [Phase 07]: 07-22: structure Sites Waiting is projected in CampSites through Build.Waiting; clearing rows keep 07-21's Waiting
- [Phase 07]: 07-23: a guard slot's defended structure is its host (tower, or main for attachments); attacker pairs come from hostile Defense impacts
- [Phase 07]: 07-23: Reconcile prunes attackers only; slots are re-derived each guards slot so 07-05's seeded witness slot survives a publish
- [Phase 07]: 07-23: GUARD_SLOT_SOURCE applies the target and ReadyAt rules; the SlotId/ValidSource rule is handed to 07-26 with the 07-01/07-05 seed rename
- [Phase 07]: 07-24: FoundationCoordinator.WorldHint is unchanged; 07-13 already lets a non-null reach replace the stash sentence in both stash states
- [Phase 07]: 07-24: the site panel and the Main building tab share the Tab.Main request key; while the panel is open Accepts refuses every other tab
- [Phase 07]: 07-24: a Wall or Tower frame is in reach by the display-only 3 u frame rule (pinned to map-sites.json), so the panel opens and stays open on paid progress although a frame has no purchase row
- [Phase 07]: 07-24: Observation Site, SiteList and Reach are written only when set (JsonIgnore WhenWritingNull), so the delivered campWindow JSON is unchanged with no site open
- [Phase 07]: 07-25: an interruption cue starts on its first on-screen display while fresh; an event first seen 2000 ms or more after its At is handled silently; Shown gains one entry per event per session
- [Phase 07]: 07-25: the sound ledger keeps 07-09's freshness rule (skip only when Elapsed - At exceeds 2000 ms); E155's sound half is proven at 2001 ms; handed to 07-26
- [Phase 07]: 07-25: guard releases start for a new Arrows ID first seen within 2000 subunits (horizontal) of the post, per slot, bounded by 4096
- [Phase 07]: 07-25: a malformed camp row or pack hides the camp art layer and records fault:{code} in campArt instead of throwing into the frame
- [Phase 07]: 07-26: restore-time CLOCK_PROCESSED_ID (static KnownDawnEvents, own Day) and CLOCK_PHASE_END (null only unstepped; long.MaxValue end valid)
- [Phase 07]: 07-26: authored-only WILDLIFE_ZONE, WILDLIFE_ID, PLANT_REFILL_DAY, WILDLIFE_BATCH_DAY and the PlantDay 0 half of PLANT_SET; the converse animal-day rule is rejected (E045)
- [Phase 07]: 07-26: GUARD_SLOT_SOURCE rule (a) adopted; seam, wire and Population slot seeds renamed to left.tower.1.guard-0; 07-19 kept all PEOPLE_* rules
- [Phase 07]: 07-27: finding 4 fixed by an open-site reach hold: the site panel's open Wall or Tower stays in reach within the authored 3 u radius of the public position whatever its public state (guest private scope and public world arrive separately); E-open lists and clearings keep 07-24's rule
- [Phase 07]: 07-27: LAN headless caseAllowanceMs recalibrated from two clean runs (278e6f8c, 93a4dd06): races 60 s, orders 70 s, spectator 60 s; phase07.headless 15/15 twice
- [Phase 07]: 07-28: rendered phase07 rows carry no phaseEnd (OQ5); owner 7 selects them at the Phase 7 end and impact.phase07 later
- [Phase 07]: 07-28: rendered LAN runs a host and one guest; the three phase07.lan .four-player forms are planned owner-11 rows with no Phase 7 credit
- [Phase 07]: 07-28: hintFits accepts the hint sentence at a line start (host and solo append the rest sentence); stash bags are equipped by dragging onto equipment_backpack (no item-menu option)
- [Phase 07]: 07-32: restore bounds that read configuration use configuration-independent ceilings (Contributors 100, plant stock 10 000, gather progress 600 000 ms); Contributors restore ascending only; authored-map structures name DT-09 sites (STRUCTURE_SITE) and survivors configured roles (PEOPLE_ROLE); cargo captured in ID order
- [Phase 7]: 07-29: 07-REVIEW.md clean after five fresh rounds, bound to reviewed source 54f1965; D-30 and D-27 creator-decision changes traced as ledger rows K-27 and K-28
- [Phase 07]: 07-30: binding chain rederived once after the clean 07-29 review (C1-C6, CHAIN IN ORDER); only the 19 binding outputs changed after 54f1965
- [Phase 07]: 07-30: phase1-baseline-mtp rebound to the Phase 7 proof project (MTP REBIND SAFE links=+8); R-67.positive passes
- [Phase 07]: 07-30: ac-08 K=25 source stages; R-50.positive and rules.exemptions overallMs 1524000
- [Phase 07]: 07-31: Run 13 (4bdc0420-5a3a-4576-9b45-c2c2f13ff3af, revision 8910d73) is the final selected-set run: 187 passed, 9 declared rows failed with their signatures, 0 blocked of 196; all 32 required owner-7 rows pass
- [Phase 07]: 07-31: the creator accepted J1-J5 on Run 13's images on 2026-12-06 (reply "All good"; 14 images shown with notes, folders available), no repair and no deferral
- [Phase 07]: 07-31: PR readiness (local --pr, hosted checks, gh pr ready) and task-end cleanup wait for phase verification by orchestrator direction; draft PR #18 stays in draft
- [Phase 07]: 07 close-out D-45 (creator, 2026-12-07): the Phase 7 four-player tests (phase07.lan.*.four-player variants, B-18 three-guest convergence, E164 four-participant races, C-10 four-peer cost) belong to Phase 11, not Phase 10 as D-27 said; catalog owner 10 -> 11 (f3ff723); ROADMAP Phase 11 criterion 10; no Phase 7 credit changes (FINAL_ACCEPTED 196 owner7=32, RECONCILED 47)
- [Phase 07]: 07 close-out D-46 (creator, 2026-12-07): the D-36 gap (an idle specialist outside its work range never walks home) is ROADMAP backlog 999.5: decide the behaviour, prove with a test that the NightfallSlot night retreat ends the stall, fix it if not

### Pending Todos

No remaining Phase 1 closure gate under the current creator exception. Follow-up work is recorded in the [closure register](phases/01-code-rules-and-documentation/01-CLOSURE-FOLLOWUPS.md); it remains unperformed or unaccepted. The old restart checkpoint is historical and is not the next action.

Phase 3 has no blocking acceptance item. Its independent [UI audit](phases/03-four-player-lan-foundation/03-UI-REVIEW.md) retains eight advisory warnings (19/24, zero blockers), including focus styling, roster typography and full-text disclosure. No exact UI-contract compliance is claimed.

### Roadmap Evolution

- 2026-11-14 — Creator approved Phase 1 simplification. Revised remaining plans 01-14–17 and Phase 1/5 acceptance boundaries. Coverage targets remain 90% lines / 80% branches; measured coverage, exhaustive platform/report reconciliation and unfinished aggregate certification have explicit Phase 5 ownership. Ten phases, 133 requirement IDs, primary owners and all working enforcement/tests are preserved. This is a plan change, not a passed implementation or platform check.
- Phase 02 changed: Phase 5 discussion amended verification: basic build/repository-only PRs target about ten minutes per OS; dependency-aware focused groups and validated unchanged-group reuse replace mandatory full closure reruns. Complete case/environment evidence, eight handoff IDs and 90/80 coverage targets remain required. See phases/05-ci-and-repeatable-game-testing/05-CONTEXT.md and amended 05-SPEC.md.
- Phase 11 added: Nightly full regression testing (TEST-11) after Phase 10; immediate reduced local testing and saved scenario/run-group metadata are not deferred.
- Phase 05 edited: Creator local testing amendment: no VM, development OS/1280x720 only after whole implementation and review; Critical/new/changed/affected selection now; grouped repair checks followed by the full selected-set pass.
- Phase 12 added: Stash and inventory filtering deferred from Phase 6 by creator on 2026-11-16; INV-14 owns filtering, while INV-10 retains pages/access/transfers. Current scope: 135 requirements across 12 phases, 14 complete and 121 pending.
- Phase 05 and Phase 11 edited: Creator-approved test-scope amendment on 2026-11-23. Phase 5 delivers one shared runner and catalog, three tiers, basic PR checks and the existing solo/LAN scenarios. Measured coverage with the eight transferred IDs, full hosted Windows/Linux runs, evidence reuse validation, exhaustive runner trials, the other 17 Phase 4 rendered cases and the Phase 1 follow-ups move to Phase 11 under the new TEST-12. Five cheaper local testing rules apply to Phases 6–10. Current scope: 136 requirements across 12 phases, 19 complete and 117 pending. The Phase 7 plans needed a revision pass before execution; it landed as the 2026-12-01 replan (32 plans).

### Blockers/Concerns

- [Cleanup 2026-11-22, resolved 2026-12-18] The Phase 1-4 ignored artifacts were deleted (quick task 261122-ub4; see its [task summary](quick/261122-ub4-prepare-for-merge-pr-7/261122-ub4-SUMMARY.md)). The checks that read them (`export.profile`, `export.layout`, the `ContentNativePermissionTests` model tests and Phase 2 `--verify-completion`) were deleted by quick task 261218-h68, and every test now follows the [fresh-clone rule](../docs/workflow/local-testing.md#test-inputs-on-a-fresh-clone). The Phase 1 case manifest the PR 7 rows were meant for was removed on 2026-12-17; cases are found through test traits.
- [PR #6 relocation] Phase 5 repaired its selected relocated asset checks, including the retained export tracer and audio recipes. The historical Phase 4 review-bound gates retain their existing evidence and are renewed in Phase 11 under TEST-12. [Relocation summary](quick/261123-fsu-resolve-conflict-https-github-com-sebrei/261123-fsu-SUMMARY.md)
- [Phase 1 follow-ups] Full Linux execution and the original graph case remain unaccepted; fourteen individual human reviews remain Pending. See the [closure register](phases/01-code-rules-and-documentation/01-CLOSURE-FOLLOWUPS.md) for actual evidence limits and timing. These are disclosed follow-ups under the creator exception, not current closure gates.
- [Local VM] The guest is cleanly stopped and preserved. Hardware acceleration is not active in the current Windows session; a creator-chosen restart is needed before attempting the accelerated follow-up. No restart is required for this completed run. After the `.local/` folder change merges, the migration deletes the legacy VM folder, and the phase that next needs a VM recreates it under the shared `.local/tools/linux-vm/`.
- [Phase 11] Measured analyzer/production coverage, advanced reconciliation and eight certification cases remain pending at the unchanged inclusive 90% line / 80% branch targets. The 2026-11-23 amendment moved them from Phase 5 to Phase 11 under TEST-12. The executable catalog, register and rule matrix now assign the eight pending declarations to Phase 11. They are excluded by `--phase 5` and included by `--phase 11`.
- [Process history] WINDOWS item 1 retains the missing original bootstrap RED record; later successful evidence does not recreate it. All original plan reports and failed attempts remain historical records. One-shot refactoring/binding utilities must not be reapplied.
- [Release] Reference-PC hardware and required real mixed-OS LAN/endurance environments need actual recording and measurements before release acceptance.
- [Phase 3 diagnostics] The completion CLI reports six supposed missing file references in 03-01-SUMMARY: four are executable command strings, and two are phase-relative `tdd/03-01-task*-red.json` paths. Both actual phase-local RED files exist. Independent verification checked the real artifacts and source links; the generic summary-path diagnostic remains disclosed without changing immutable summary metadata.
- 06-26 complete: the phase-end run `85473c2c` on the reviewed `71fe736` passed 155 of 164; the 9 others are specifically blocked (05-CONTEXT D-46 and the eight deferred Phase 4 recipe cases). The creator accepted all 31 judgment items and recorded D-50. Open but not blocking: GR-01 gate hardening and the other items carried in [06-VERIFICATION](phases/06-survivors-inventory-and-combat/06-VERIFICATION.md). Next: phase 6 verification re-run.
- 07-09 --pr 11b0e347 basic.pure 361/363: Phase07CampSeamTests CampSeam_EveryPublication_CarriesTheCamp (line 28) and CampSeam_MalformedCampData_RejectsAtomically (null PhaseEndsAt now valid) contradict the live clock; 07-09 may not edit that file; orchestrator decision / 07-26 hand-off (WINDOWS 45)

### Quick Tasks Completed

| # | Description | Date | Commit | Status | Directory |
| --- | --- | --- | --- | --- | --- |
| 261114-we2 | Require phase feature branches and draft-to-ready PRs targeting dev | 2026-11-14 | 9a96240 | — | [261114-we2-define-phase-feature-branches-and-draft-](./quick/261114-we2-define-phase-feature-branches-and-draft-/261114-we2-SUMMARY.md) |
| 261116-k3u | Consolidate the game workspace; explain tooling and add the PR review entry point | 2026-11-16 | de5f40f | Verified | [261116-k3u-consolidate-the-game-workspace-and-docum](quick/261116-k3u-consolidate-the-game-workspace-and-docum/261116-k3u-SUMMARY.md) |
| 261116-m0w | Move all game-configured tools into purpose-based workspace folders | 2026-11-16 | 4ea92b5 | Verified | [261116-m0w-organize-game-specific-tools-by-purpose-](./quick/261116-m0w-organize-game-specific-tools-by-purpose-/261116-m0w-SUMMARY.md) |
| 261119-15c | Require task-end cleanup of ignored outputs and worktrees, with a dry-run-first cleanup command | 2026-11-20 | 855b177 | — | [261119-15c-agent-cleanup-rules](./quick/261119-15c-agent-cleanup-rules/261119-15c-SUMMARY.md) |
| 261120-09v | Fix intermittent Godot editor-import Unicode parsing errors (cwd race) | 2026-11-20 | 87c0b80 | — | [261120-09v-fix-intermittent-godot-editor-import-uni](./quick/261120-09v-fix-intermittent-godot-editor-import-uni/261120-09v-SUMMARY.md) |
| 261121-jmu | Refresh repository layout PR for Phase 4 | 2026-11-21 | 8832a16 | Verified | [261121-jmu-refresh-repository-layout-pr-for-phase-4](./quick/261121-jmu-refresh-repository-layout-pr-for-phase-4/261121-jmu-SUMMARY.md) |
| 261122-ub4 | Prepare PR 7 for merge: merge dev, fix cleanup data-loss paths, align docs; delete Phase 1-4 artifacts | 2026-11-22 | 6421770 | — | [261122-ub4-prepare-for-merge-pr-7](./quick/261122-ub4-prepare-for-merge-pr-7/261122-ub4-SUMMARY.md) |
| 261123-fsu | Resolve PR #6 conflicts: merge dev (Phase 4 and PR #7) into the relocated layout and rebind what the move breaks | 2026-11-23 | e7ec53d | Verified | [261123-fsu-resolve-conflict-https-github-com-sebrei](./quick/261123-fsu-resolve-conflict-https-github-com-sebrei/261123-fsu-SUMMARY.md) |
| 261123-ltj | Replace the ignored `.phaseN` folders with one `.local/` folder, share Node 24 and NuGet per repository, and fix the PR #11 contradictions | 2026-11-23 | cfbbb5f | Verified | [261123-ltj-replace-phasen-folders-with-one-ignored-](./quick/261123-ltj-replace-phasen-folders-with-one-ignored-/261123-ltj-SUMMARY.md) |
| 261130-nzg | Clean repository artefacts, worktrees and agent temp data; add a during-implementation disk cleanup rule | 2026-11-30 | f1fc73f | Verified 7/8; truth 7 wording superseded by review fix WR-01 (accepted) | [261130-nzg-clean-repository-artefacts-worktrees-and](./quick/261130-nzg-clean-repository-artefacts-worktrees-and/261130-nzg-SUMMARY.md) |
| 261203-j2s | Restore pinned Godot NuGet packages from nuget.org into .local/nuget/global-packages automatically; run agent hooks on the repository's shared Node | 2026-12-03 | 1f968b9 | Needs Review (8/8 verified; real-editor check pending) | [261203-j2s-download-pinned-nuget-packages-automatic](./quick/261203-j2s-download-pinned-nuget-packages-automatic/261203-j2s-SUMMARY.md) |
| 261205-vad | Add an unattended-decisions rule for /gsd-autonomous (decide and record non-critical questions, fix or file game bugs) | 2026-12-05 | 21d67fa | Verified | [261205-vad-add-an-unattended-decisions-rule-gsd-dec](./quick/261205-vad-add-an-unattended-decisions-rule-gsd-dec/261205-vad-SUMMARY.md) |
| 261207-kwt | Fix merge conflicts and prepare PR 21 for merge | 2026-12-07 | 64dccff0 | Verified | [261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo](./quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-SUMMARY.md) |
| 261207-jye | Solve merge conflict and prepare for merge PR 20 (feature/261203-j2s-nuget-auto-restore into dev) | 2026-12-07 | c0393d08 | Needs Review | [261207-jye-solve-merge-conflict-and-prepare-for-mer](./quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-SUMMARY.md) |
| 261208-1vt | Refactor runtime C# structure: feature folders, extracted nested types, split oversized types, new size and nesting rules; hand-maintained policy layer dropped (amendment 2026-12-15) | 2026-12-17 | 832263d4 | Verified; manifest-free runner (plans 114-115) proven; creator questions open | [261208-1vt-refactor-runtime-c-structure-feature-fol](./quick/261208-1vt-refactor-runtime-c-structure-feature-fol/261208-1vt-VERIFICATION.md) |
| 261217-sjc | Guard the verification case set: fail a shrinking set, tie groups to catalog rows, reselect a group when its test sources change (backlog 999.8, 999.9, 999.10) | 2026-12-17 | f2d55b36 | Verified by the runner, docs and pull-request gates; no rendered run needed | [261217-sjc-guard-the-verification-case-set-detect-a](./quick/261217-sjc-guard-the-verification-case-set-detect-a/261217-sjc-SUMMARY.md) |
| 261217-wdh | Add a focused first run (step 4: no-window tests of new/changed code, then new/changed game-window cases) before the full selected-set run in local-testing.md; retire backlog 999.6 | 2026-12-18 | 958b1abc | Verified | [261217-wdh-add-a-focused-first-run-of-new-game-wind](./quick/261217-wdh-add-a-focused-first-run-of-new-game-wind/261217-wdh-SUMMARY.md) |
| 261218-h68 | Make tests reproduce on a fresh clone: delete the 999.13 cases and every test or gate that read earlier-phase files, the source zips or a pinned commit; remove the 14 zips and their extractors; find Godot through KZ_GODOT or PATH with a version check; add the fresh-clone rule; retire backlog 999.13 | 2026-12-18 | f9abb185 | Verified | [261218-h68-fix-audio-feasibility-and-media-conversi](./quick/261218-h68-fix-audio-feasibility-and-media-conversi/261218-h68-05-SUMMARY.md) |
| 261219-m5e | Skeletal character rigs (Skeleton2D, AnimationPlayer, AnimationTree) for all eight humanoid bodies, code-generated vector character art, world drawn 2.5 times larger; pixel character pipeline removed; hub exit texture leak fixed | 2026-12-20 | 01a2734f | Verified | [261219-m5e-skeletal-character-rig](./quick/261219-m5e-skeletal-character-rig/261219-m5e-SUMMARY.md) |
| 261220-r7k | Four follow-ups to the skeletal rig: selection outline for a rig humanoid in the hub, nocked arrow hidden without a bow on the rig page, blocking collection when the game root exits, arrows leave from bow height (specification amendment 17.2) | 2026-12-20 | 1ca96fda | Verified | [261220-r7k-rig-followups](./quick/261220-r7k-rig-followups/261220-r7k-SUMMARY.md) |
| 261221-lln | Realistic world proportions: the main building is composed from its parts at half size (door about 2 m), the chest, crates and campfire at 0.35, archers at 0.75 on watch platforms, stumps, berry bushes, rabbits, deer and carcasses at real size; animal arrow boxes follow the drawn body and camp archer arrows leave the drawn bow (specification amendment 17.3) | 2026-12-21 | cf390723 | Needs Review | [261221-lln-world-proportions](./quick/261221-lln-world-proportions/261221-lln-SUMMARY.md) |
| 261221-lnw | Backlog cleanup: every phase-numbered identifier renamed by purpose (999.1), documentation leftovers fixed (999.17), 999.13, 999.2 and 999.4 removed, 999.18 added (analyzer review and lost diagnostic check); Phase 7 edge and territory tests lost in 261208-1vt restored | 2026-12-22 | 7d778904 | Verified | [261221-lnw-backlog-cleanup](./quick/261221-lnw-backlog-cleanup/261221-lnw-VERIFICATION.md) |
| 261221-xc4 | Item icons, starting stash and tower archers: one generated vector sheet with 24 item icons that match the character art, a starting stash with at least five of every item and 2000 money in stacks of 500, tower and main-building archers drawn with the survivor rig in a cap and coat (specification amendment 17.4) | 2026-12-22 | 3a4ffdc1 | Needs Review | [261221-xc4-icons-stash-archers](./quick/261221-xc4-icons-stash-archers/261221-xc4-SUMMARY.md) |
| 261222-q4v | Living characters: survivors face the mouse and walk backward, new motion for walking, running, exhaustion, turning, jumping and landing, different blows of each hand, a held bow draw with falling arrows, an opened backpack before the own inventory, generated sounds for every character action, music, and an in-run menu with sound settings on Escape (specification amendment 17.5) | 2026-12-22 | 9a747527 | Needs Review | [261222-q4v-living-characters](./quick/261222-q4v-living-characters/261222-q4v-SUMMARY.md) |
| 261222-i0x | Inventory redesign in the "Last camp" style, presentation only: full-screen inventory with survivor, carried storages and stash or loot side by side, rusted steel panels, taped titles, item tiles with name, count and condition; the camp tabs, building site panel, HUD and spectator panel have the same style (specification amendment 17.6) | 2026-12-23 | efd9d8c2 | Verified | [261222-i0x-redesign-inventory-ui-with-a-modern-tark](./quick/261222-i0x-redesign-inventory-ui-with-a-modern-tark/261222-i0x-SUMMARY.md) |
| 261223-0ji | Small visual flaws and a sound for blows on walls: the survivor shows from the first picture, survivors and names in front of the scenery, fruit and berries on their plants, readable respawn status and transfer message, the name of a joined player over the figure, whole bodies and clip names in the inspection hub, generated sounds for wooden and metal structures | 2026-12-23 | 39498d95 | Verified by the reviews, all headless cases and five window cases; full window run waived by the creator | [261223-0ji-visual-fixes](./quick/261223-0ji-visual-fixes/261223-0ji-SUMMARY.md) |

## Deferred Items

The [Phase 5 handoff](phases/05-ci-and-repeatable-game-testing/05-PHASE1-HANDOFF.md) retains measured analyzer/production coverage, advanced reconciliation and eight aggregate/coverage cases. The current manifest contains 686 declarations: 676 Phase 1 cases, two Phase 4 Windows export-layout proofs and eight separately pending Phase 11 cases. The original 684-declaration baseline and its Windows 676/focused both-OS evidence remain immutable and distinct from these new Phase 4 proofs and the limited composed Linux evidence. Under the 2026-11-23 amendment Phase 11 owns that handoff through TEST-12; the manifest now assigns the eight declarations to Phase 11 under AC-45.

Phase 1 is closed under its explicit [exception](phases/01-code-rules-and-documentation/01-CLOSURE-EXCEPTION.md). Its [follow-ups](phases/01-code-rules-and-documentation/01-CLOSURE-FOLLOWUPS.md) remain unperformed/unaccepted. Current routine local verification follows the development-OS-only, 1280×720, no-VM policy. Preserve immutable reports and distinct identities for changed code and metadata.

| Category | Item | Status | Deferred At | Milestone |
| --- | --- | --- | --- | --- |
| Certification (TEST-12) | Measured 90%/80% coverage, advanced platform reconciliation and eight pending aggregate/coverage cases | Required; implementation/acceptance pending | Creator-approved 2026-11-14 amendments; moved from Phase 5 by the creator-approved 2026-11-23 amendment | v0.1 Phase 11 |
| Phase 1 closure follow-ups | Full Linux suite, original graph-case capacity and fourteen individual human reviews | Unperformed/unaccepted; not passed | Creator no-restart exception, 2026-11-14 | v0.1; see closure register |
| Future platform work | PLAT-01 and PLAT-02 Steam/Epic implementations | Outside v0.1; no next-release commitment | Initial scope | v0.1 |

## Deferred Verification

The [rule for unattended runs](../docs/workflow/unattended-decisions.md#what-the-run-decides) asks for this table.

| Phase | Status | Open items | Deferred At | Resume with |
| --- | --- | --- | --- | --- |
| 8 | `verification_deferred_human` | `verification.rules` has no complete run (about 80 minutes), so AC-57 is open. A person has to look at the new screens, at a night and a portal in motion and at the older screens, listen to the new sounds, play to the first assault, and try other window shapes. The steps are in [08-VERIFICATION](phases/08-zombie-campaign-and-outcomes/08-VERIFICATION.md), "Human verification". Later phases need no change because of them | 2026-12-26 | `/gsd-verify-work 8` |

## Session Continuity

Last session: 2026-12-26T16:03:17.374Z
Stopped at: Phase 8: all 44 plans done; the verification waits for the creator
Resume file: None

Phase 8 works on branch `feature/08-zombie-campaign-and-outcomes` in the worktree `D:/GitWorktrees/KingdomZombies/kz-08-zombie-campaign`, created from `origin/dev` at `4ddfe37e`. Its draft pull request to `dev` is [PR #37](https://github.com/Sebreiro/kingdom-zombies-game/pull/37). The run is unattended; its choices are in the [decisions record](phases/08-zombie-campaign-and-outcomes/08-DECISIONS.md).

Phase 7 works on branch `feature/07-camp-economy-and-development` in the worktree `D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development`. The 32 plans are committed there; the independent plan check is in progress, and 07-01 records the baseline `check.cjs --pr` and opens the draft PR to `dev` when execution starts.

Phase 4 closed on the reviewed source `5c637da` (bound in `1e0fe27`, gates passing). The [closure exception](phases/04-asset-production/04-CLOSURE-EXCEPTION.md) records what was not performed and its new owners.

[Phase 5 pull request #15](https://github.com/Sebreiro/kingdom-zombies-game/pull/15) merged into `dev` as `b9aaa2b951e6f5dc128a17c7d58e0d17ffe10cb6`. Phase 6 work continues on `feature/06-survivors-inventory-and-combat` in `D:/GitWorktrees/KingdomZombies/kz-06-survivors-inventory-and-combat`.

Phase 6 implementation is published in [draft pull request #16](https://github.com/Sebreiro/kingdom-zombies-game/pull/16), targeting `dev`. Its first implementation commit is `6bd6750a1fc923bd15634574aee5e4bb1aa28803`.

Phase 6 baseline on Windows used the pinned Node and `node src/godot-game/tools/game-tests/check.cjs --pr` from the linked checkout. Invocation `87cbb73a-e93f-412c-b053-fa41b043f8df` exited 0 on `b9aaa2b951e6f5dc128a17c7d58e0d17ffe10cb6` with four passes, zero failures and zero blocked cases. Strict build, repository validation, pure tests and headless solo gameplay passed.

Repository layout continuation: [PR #6](https://github.com/Sebreiro/kingdom-zombies-game/pull/6) (`feature/quick-repository-layout`, quick tasks 261116-k3u, 261116-m0w and 261121-jmu) integrated `dev` (Phase 4 and PR #7) by quick task 261123-fsu, with every Phase 4 and PR #7 file at its [current layout location](../docs/architecture/repository-layout.md#historical-paths).

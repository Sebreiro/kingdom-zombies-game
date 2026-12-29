# KingdomZombies

**Current Phase 1 closure boundary (creator instruction, 2026-11-14):** The [one-time exception](phases/01-code-rules-and-documentation/01-CLOSURE-EXCEPTION.md) accepts the retained complete Windows baseline plus actual focused Linux strict/native/rule/state/graph evidence without a host restart. The narrow GODOT_LINUXBSD test correction passed separately on both OSes. A complete Linux suite, its original graph capacity failure and fourteen individually unreviewed human components remain explicit [follow-ups](phases/01-code-rules-and-documentation/01-CLOSURE-FOLLOWUPS.md), not passes. Historical evidence limits remain explicit; current routine local verification follows the development-OS-only strategy below.

**Current verification policy (creator instructions, 2026-11-15):** Follow the [local testing strategy](../docs/workflow/local-testing.md) immediately in every phase. Implement the whole phase and review/fix code before real game windows; use development OS only, no VM, 1280×720 and grouped scenarios. Select every active Critical case, every new/changed case and affected regressions. Collect failures, batch repairs, check failed/blocked/newly affected cases, then rerun the whole selected set. Every phase saves reusable scenarios with importance and ordered run groups. Phase 5 provides the framework and hosted Windows/Linux compatibility; Phase 11 adds nightly full testing (TEST-11). Basic PR checks remain build/repository-only, targeting about ten minutes per hosted OS. Separate release evidence and all eight Phase 5 certification IDs remain required.

## What This Is

**Filtering delivery amendment, creator instruction 2026-11-16:** Move stash and inventory filtering to Phase 12. Phase 6 delivers unfiltered inventories and stash pages with normal navigation/transfers. INV-14 separately tracks filtering; INV-10 retains paged stash/access/placement behavior. The current map has 135 requirements across twelve phases. This timing change supersedes earlier filtering delivery and complete-interface/release wording; it does not remove filtering from the final scope or claim it is already accepted.

**Respawn amendment, creator instruction 2026-11-17:** Post-death control waits for a Respawn button press, enabled one second after death. A valid request assigns an available eligible survivor immediately or queues for automatic completion in request order. Spectating follows other living players with Previous/Next and a teammate list; camera handover is smooth nearby and cuts when distant. Survivor state and belongings remain unchanged. This supersedes the earlier automatic-at-one-second handover wording without adding a requirement ID or changing phase ownership.

KingdomZombies is a side-view, pixel-art survival and camp-management game inspired by Kingdom Two Crowns, built with Godot and C#. It is for solo players and groups of up to four cooperative LAN players on Windows and Linux: recruit and equip survivors, develop one shared camp, survive zombie attacks, and destroy six portals. Version 0.1 is the complete playable, saveable game defined by the existing specifications, delivered through a sequence of working foundations and game features.

**Camp-work amendment, creator decisions 2026-11-17:** Phase 7 permits safe reachable daylight exterior work for all civilian jobs, requires an NPC back at the main building before role changes, and deposits collected cargo/obsolete gear before new duties. Basic warriors guard the nearest completed wall/refuge; roles and shared paid orders drive automatic work. Construction, rebuild and upgrade completion restores full health without extra price/time. A repair costs one fixed fee of 50% of current-tier full build valuation, independent of damage, and workers repair to full health including damage during that active order. No extra charge is made; the order closes at full health and later damage requires another purchase. Replacement builders retain the paid order/progress even if its buyer dies or disconnects. This supersedes bounded/extra-charge repairs and damage-preserving completion without changing requirement IDs, owners, pending status or the current implementation phase.

## Core Value

Players can build, equip, and defend a shared survivor camp through a complete solo or four-player LAN campaign, with consistent ownership of their survivors, items, and progress.

## Scope Authority

- [Version 0.1 game specification](../specs/0.1/initial-spec.md) defines mandatory behavior, exclusions, proposed balance, release gates, and acceptance scenarios A-01 through A-47.
- [Asset and resource production plan](../specs/0.1/assets-and-resources.md) defines required content, reusable donors, evidence levels, and production checks. It supplements the game specification; it does not override it.
- The creator confirmed on 2026-11-13 that the project must deliver the full specified version 0.1, use Godot and C#, and follow the first five phases recorded below. The creator then approved the proposed ten-phase direction and creation of this project definition.
- The creator subsequently approved all 133 version 0.1 requirements, working-increment phase planning, and the detailed ten-phase roadmap on 2026-11-13. The creator added TEST-11 and Phase 11 nightly full regression testing on 2026-11-15, bringing the current map to 134 requirements and eleven phases without changing the original IDs/owners. Each phase ends with a verifiable result. Phase 1 is complete under the focused Linux exception; Phase 2 is implementing.
- Confirmed behavior and exclusions are binding. Values and supporting rules labeled proposed in the specifications remain the working baseline to implement and evaluate; approval of this project does not turn untested balance into proven balance.
- GSD's initial-release requirements will describe version 0.1. A template heading such as `v1 Requirements` must not be interpreted as a separate version 1.0 release or a reduced game scope.

## Requirements

### Validated

- ✓ Enforced C# and architecture baseline, inherited rule register, scoped Godot compatibility and positive/negative proofs — Phase 1; RULE-01, RULE-02, RULE-03, RULE-05, RULE-06 and RULE-07. See [verification](phases/01-code-rules-and-documentation/01-VERIFICATION.md).
- ✓ Short canonical root AGENTS.md and checked focused documentation tree — Phase 1; RULE-04.

Acceptance retains Windows 676/676 plus the focused both-OS platform-test amendment and actual Linux strict/native/rule/state/graph evidence. The full Linux suite, original graph-case timeout and fourteen individual human judgments remain [unperformed or unaccepted follow-ups](phases/01-code-rules-and-documentation/01-CLOSURE-FOLLOWUPS.md). No playable game feature is claimed.

### Active

- [ ] Deliver an initial menu-to-game flow with a small scene, a few base assets, and one character moving left and right.
- [ ] Extend that same foundation to a host and up to three LAN guests, each independently controlling a character and observing consistent movement.
- [ ] Produce the required asset and resource pack by reusing suitable recovered Kingdom Two Crowns content first, adapting it where necessary, and generating the missing content.
- [ ] Establish GitHub Actions and matching local verification commands, including a stored test-case catalog and repeatable end-to-end testing that an AI agent can run and inspect after changes.
- [ ] Deliver one handcrafted map with six portals, exploration, shared minimap knowledge, day/night transitions, camp borders, and the specified daily events.
- [ ] Implement survivors, movement, health, stamina, recovery, load penalties, melee and bow combat, armor, durability, and actual ammunition consumption.
- [ ] Implement the shared item model: 24 baseline item definitions, grid inventories, equipment slots, stacking, rotation, nested containers, physical money, unlimited paged shared stash, and immediate inventory interactions.
- [ ] Keep actual belongings on corpses and loot piles, preserve nonempty loot indefinitely, and prevent item duplication or loss across transfers, death, hauling, multiplayer, and saving.
- [ ] Implement eight starting survivors, recruitment at the main building, four assigned NPC roles plus unassigned workers, equipment selection, safe work, hauling, food gathering, hunting, and the food-sale economy. *(Amended 2026-12-23, quick task 261223-m4l, [specification 17.9](../specs/0.1/initial-spec.md#179-camp-buildings-jobs-and-places-2026-12-23-quick-261223-m4l): six starting survivors; places of the main building and the barracks limit the people, in the place of the fireside limit; seven jobs, and only the worker job with a hammer builds, repairs and clears; a sawmill, a workshop and an alarm bell.)*
- [ ] Implement paid tree clearing, construction, upgrades, repairs, rebuilding, three main-building/wall/tower tiers, standalone tower guards, and the main building's two single-archer attachments.
- [ ] Implement all seven zombie archetypes with real inventories, legal generated equipment, independently configurable progression, scheduled attacks, portal defenses, retaliation, spawn queues, and dawn retreat.
- [ ] Implement warrior defense allocation, paid rally assaults, recall, and return behavior, without losing or teleporting survivors and equipment.
- [ ] Complete succession, spectating, both defeat conditions, immediate victory after the last portal, and continued play with remaining enemies.
- [ ] Complete Windows/Linux LAN discovery, manual joining, late join, reconnection, simultaneous-action resolution, and host-loss behavior under one authoritative host.
- [ ] Keep multiplayer service concerns separate from gameplay so later Steam/Epic discovery, identity, and connection services can be added without rewriting game rules.
- [ ] Implement coherent manual/dawn/exit saves, multiple saved runs, safe failure recovery, host configuration changes on start/load, and visible/removable legacy inventory layouts without silently deleting belongings.
- [ ] Ship separate, documented, validated configuration domains, including an independently editable zombie-progression file and complete stable content identifiers.
- [ ] Complete the specified interface, controls/remapping, equipment appearances, effects, sound and ambience, readable UI scaling, and English translation catalog.
- [ ] Verify complete solo and four-player campaigns, Windows/Linux runnable exports, default pacing, reference-PC performance, endurance, and all release acceptance scenarios.

### Out of Scope

- Additional maps/islands, map travel, procedural terrain, competing camps, external recruitment camps, and homeless recruitment encounters — version 0.1 has one authored camp/map and main-building recruitment.
- Online matchmaking, Steam/Epic integration, platform accounts, host migration, split-screen, controller support, PvP, and friendly damage — version 0.1 is keyboard/mouse cooperative LAN play, one computer per player; only the future service boundary is included.
- Firearms, crossbows, shields, parrying, combat rolls, mounts, character classes, experience levels, and skill trees — excluded by the specified combat and progression scope. *(Amended 2026-12-29, quick task 261229-h2s, [specification 17.14](../specs/0.1/initial-spec.md#1714-a-button-for-each-hand-a-shield-and-clearer-item-facts-2026-12-29-quick-261229-h2s): one wooden shield that stops arrows and spit is part of the game.)*
- Hunger, thirst, infection, detailed injuries, aging, reproduction, crafting, raw-material harvesting, clothing-to-rag conversion, cooking, equipment shops, and equipment repair — excluded by the specified economy and survivor rules. *(Amended 2026-12-23, quick task 261223-m4l, [specification 17.9](../specs/0.1/initial-spec.md#179-camp-buildings-jobs-and-places-2026-12-23-quick-261223-m4l): wood from the sawmill and from the ground, and the products of the workshop, are part of the game. Everything else on this line stays excluded.)*
- Recoverable fired arrows and gameplay acid hazards — arrows are spent; bloater acid is cosmetic.
- Tutorial sequences, voice acting, and additional shipped languages — readable labels, feedback, controls reference, effects/ambience, ambient music (specification 17.5), and translation readiness remain required.
- An in-game balance editor and live configuration reload — designers edit documented files, applied on new-run start or load.
- Copying LangProj's web-service/database architecture wholesale or retaining Unity-specific runtime dependencies — references must be adapted to Godot and this game's needs.
- Reducing version 0.1 to a movement demo or treating an isolated feature demonstration as a finished release — the early foundations are intermediate deliverables only.

## Context

### Current repository

- Workspace: `D:/Work/Games/KingdomZombies`.
- Game project: `src/godot-game/game/project.godot`; the pinned Godot 4.7.2 / .NET 10 / C# 14 combination has actual Windows and focused Linux native/build evidence.
- Five declared C# projects provide pure Core state, Godot integration, multiplayer-service boundaries, fifteen custom analyzers and a source-bound proof runner. The representative native scene proves development integration; menu, movement and other gameplay remain future work.
- Visual examples are under `src/godot-game/references/`, including three base references and zombie artwork. References guide style; written specifications control silhouettes and behavior.
- The canonical root `AGENTS.md` and focused rules, architecture, project, decision and workflow indexes are implemented and checked for exact path/anchor identities and portable casing.
- GSD planning includes approved context, workflow settings, research, 135 requirements, a twelve-phase roadmap, and current state. No completed gameplay capability is being migrated. The asset register describes production work still to do; it is not evidence that the pack has already been exported or integrated.

### LangProj inheritance

Reference repository: `D:/Work/SaaS/LangProj_monorepo`.

Inspected entry points and implementation resources:

- `AGENTS.md` and `src/backend/AGENTS.md`: short descriptions, focused indexes, lazy document loading, and separation between repository rules and tool instructions.
- `src/backend/docs/CodeRules/code-style.md` and `code-architecture.md`: style conventions, dependency discipline, type rules, documentation, and test expectations.
- `src/backend/docs/rule-matrix.md` and `docs/decisions/0003-enforcement-approach.md`: explicit enforcement, scoped exemptions, and tests proving both compliant and noncompliant cases.
- `src/backend/lang-proj-core/.editorconfig`, `Directory.Build.props`, `Directory.Build.targets`, and `BannedSymbols.txt`: build-time settings and analyzer integration.
- `packages/Sebreiro.CodeRules.Analyzers` and its tests: reusable Roslyn rules for named arguments, body comments, primary constructors, regions, null-forgiving operators, body/line length, member ordering, continuation indentation, using ordering, `this.` qualification, and local `new` declarations.
- `LangProject.Core.ArchitectureTests`: project/dependency, documentation/index, format, suppression, rule-matrix, and real-build proof patterns.

Inherit the applicable C# rules and the enforcement philosophy. Phase 1 records all 85 inherited rule dispositions and bounded exemptions, with actual compliant/violation proofs. Its verified compatibility covers Godot-generated partial code, engine callbacks, scene/resource construction and serialization, node lifetime, main-thread access, nullable initialization and the pinned toolchain. Do not import HTTP/EF-specific projects, constructors, test hosts, or registration rules simply because they exist in LangProj. Do not solve incompatibilities with blanket warning suppression or hidden exceptions.

### Recovered game content and logic

Reference root: `D:/Work/Games/KindomCrown/recovered`.

The creator expressly permits reuse of the supplied assets and game logic. Reuse suitable assets and algorithms as much as practical. The source includes Unity-based code and original-game rules, so any reused logic needs a Godot adaptation and comparison with this specification, including four-player support, physical inventories, recruitment, structural tower guards, permanently destroyed portals, and outcomes.

Preserve original recovered files. Track source identity, transformations, generated gaps, stable output identifiers, and validation evidence. The asset document distinguishes visual samples, decoded metadata, and catalog-only candidates; those evidence levels must not be represented as finished production validation. Its 180 resource obligations may share outputs and are not a count of individual image files.

### Agreed delivery direction

The first five phases and their order are creator requirements. The creator approved five further phases, the detailed ten-phase roadmap, and complete requirement mapping on 2026-11-13. The creator added Phase 11 nightly full regression testing on 2026-11-15 and deferred stash/inventory filtering to Phase 12 on 2026-11-16. See [ROADMAP.md](ROADMAP.md) for completion criteria and [REQUIREMENTS.md](REQUIREMENTS.md#traceability) for primary ownership.

| Phase | Working title | Intended outcome |
| --- | --- | --- |
| 1 | Code rules and documentation | Enforced Godot-compatible rules, proof tests, rule matrix, architecture decisions, and concise documentation indexes. |
| 2 | Playable foundation | Main menu starts a small scene with a few base assets and a character that moves left/right. |
| 3 | Four-player LAN foundation | Host and guests connect to that same scene and control independent synchronized characters. |
| 4 | Asset production | Required content is recovered/adapted/generated, identified, documented, imported, and inspectable in fixtures. |
| 5 | CI and repeatable game testing | GitHub Actions and local runners execute stored cases and provide results and diagnostic evidence an AI agent can use. |
| 6 | Survivors, inventory, and combat | Players manage real belongings, fight, die, and succeed to another survivor; ownership and persisted state are designed in. |
| 7 | Camp economy and development | Recruitment, jobs, food, wildlife, hauling, building, repair, upgrades, and safe territory form a working camp. |
| 8 | Zombie campaign and outcomes | Zombie roster, waves, progression, portals, retaliation, assaults, victory, and defeat complete the campaign loop. |
| 9 | Persistence and complete player experience | Full saves, configuration compatibility, session recovery, remaining interface, audio, and translation readiness work together. |
| 10 | Release validation and balancing | Full campaigns, cross-platform delivery, performance/endurance evidence, and pacing satisfy the specified release gates. |
| 11 | Nightly full regression testing | Scheduled full active-catalog runs retain evidence while routine phase-end tests use Critical/new/changed/affected selections. |

Phase 1 includes tests that prove the code rules. Phases 2 and 3 include basic launch, movement, and connection smoke checks; the full game-test infrastructure arrives in Phase 5. Network consistency, stable identities, serializable state, configuration, and verification are considered as each feature is built. Phase 9 completes the save/session experience rather than introducing persistence assumptions for the first time. Phase 4 produces the content and fixtures; later gameplay phases still integrate and verify that content in actual play.

### Agent-operated verification

Repeatable testing after changes is a primary development requirement, not an optional finishing task.

- Every phase stores readable scenarios and executable tests in the repository, with importance/rationale, reproducible actions/expected results and ordered game-run groups. Map the spec's A-01 through A-47 IDs to requirements, implementation phases, tests, and evidence; add foundation and regression cases without renumbering the source acceptance scenarios.
- Define a documented agent procedure to select relevant checks, execute them, inspect results/logs/images, reproduce failures, fix issues, and rerun required verification.
- Use testable gameplay rules, controlled setup/randomness/time where appropriate, scene/input tests, and real host-plus-three-client process tests. End-to-end cases must exercise production behavior, not merely assert test-only substitutes.
- Include visible menu/input/rendering checks alongside simulation and network assertions. A headless pass alone cannot establish correct artwork, input focus, readability, or rendering performance.
- Use consistent local and CI entry points, bounded waits, reliable cleanup, diagnostic artifacts, and clear process exit status. A missing engine, undiscovered test, skipped required case, timeout, or unavailable environment must not appear as a passing check.
- At Phase 5, register the full release case catalog and automate the foundations already implemented. Mark future feature cases as planned with an owning phase; activate them as features arrive. Before release, all required cases need their specified evidence.
- Ordinary Windows/Linux PRs run strict build/analyzers, current code/project boundaries and documentation/catalog validation, targeting about ten minutes per OS with dependencies cached. No game launch, exhaustive checker-defect proofs, full LAN, coverage certification or AI image review belongs in this basic selection. Focused/full entry points retain those capabilities.
- Phase 5 selects feature groups from changed folders plus consumers, transitive dependencies and shared inputs; uncertain impact blocks selection. Closure may reuse unchanged results after validating relevant code/assets, case/test definitions, tools and required environment. Completion accounts for the declared Critical/new/changed/affected selection and explicit omissions, distinguishing fresh, eligible reuse and missing/invalidated evidence. Reuse cannot replace the fresh final rendered selected-set pass after repairs. Broad changes may select the full suite; reuse must be proven before it supplies credit.
- Before/after screenshots are checkpoints within selected current-build scenarios, not old/new-build playthroughs for every small edit. Measure group/setup costs and reduce repeated process launches and isolated-build setup without deleting proofs.
- Hosted CI and four local processes provide useful checks but do not alone prove a real mixed Windows/Linux LAN session or the creator-PC rendering target. Retain repeatable procedures and evidence for those environments, including AI-operated visual checks where appropriate.
- Update cases, automation, and results alongside behavior changes; do not treat a one-time manual playthrough or code coverage alone as acceptance coverage.

## Constraints

- **Scope:** Complete version 0.1 from the supplied specifications; no silently dropped mandatory systems. Changes to confirmed behavior/exclusions require an explicit recorded scope decision.
- **Technology:** Godot with C#. Preserve the Phase 1 pinned and proven Godot/.NET/compiler/analyzer/testing baseline and its scoped compatibility records. Runnable release exports and export-template validation remain later delivery work.
- **Platforms/input:** Windows and Linux, keyboard/mouse, one computer per player, solo or up to four cooperative LAN participants including the host/spectators. No account service is required.
- **Architecture:** Host-authoritative outcomes, clear gameplay/engine/service boundaries, stable item/player/content identity, and replaceable multiplayer services. Phase 1 enforces the five-project boundaries; future service implementations must preserve them.
- **Ownership/persistence:** No item/money duplication, silent loss, double payment, duplicated daily/wave events, or resurrection through joining/loading. Nonempty corpses persist; incompatible saved layouts remain visible and removable.
- **Content:** One handcrafted map, six portals, seven zombie archetypes, 24 baseline items, two wildlife types, four assigned NPC roles, three main/wall/tower tiers, and all required presentation/resources.
- **Default run:** Eight starting survivors, 600-second days, 300-second nights, one scheduled-wave-free opening night, escalation every three days, and no player-count difficulty scaling. Unconfirmed baseline quantities remain configurable and subject to playtesting.
- **Performance:** Target approximately 100 survivors and 300 active zombies in four-player play at 1920x1080 on the creator's reference PC, with the specification's 30-FPS sampling and save/join responsiveness checks. Record actual hardware and measurements; no benchmark has been completed.
- **Endurance/pacing:** Evaluate approximately 2–3 hours and 8–12 days per successful default campaign. Run the specified three-hour saved/resumed endurance session with at least 200 nonempty corpses/loot piles represented over its course.
- **Presentation:** Side-view pixel art for the world and interface; the survivor and the seven zombie archetypes are skeletal vector rigs, and the camera shows 32 u across (amended 2026-12-19, [specification 17.1](../specs/0.1/initial-spec.md#171-skeletal-vector-characters-and-a-closer-camera-2026-12-19-quick-261219-m5e)); visible equipped items, English catalog with translation-ready layouts, remappable controls, readable 1280x720 and 1920x1080 UI, sound effects and ambience, and visible critical warnings when muted.
- **Configuration:** Separate documented domains with a complete baseline; zombie progression in its own file. Validate invalid values/references explicitly; apply host balance only on new-run start/load and preserve saved commitments.
- **Quality:** Strict rules must be executable and proven while permitting correct Godot development. GitHub Actions and local tests must support reliable AI-driven regression checking.
- **Dependencies:** External reference folders are source inputs, not permanent runtime or CI dependencies. Selected resources and reusable code must become reproducible, self-contained project inputs with documented origins.
- **Schedule/budget:** No deadline, budget, monetization plan, or exact reference-PC specification has been supplied; none is assumed by this initialization.

## Key Decisions

| Decision | Rationale | Outcome |
| --- | --- | --- |
| Deliver the full specified version 0.1 | The creator explicitly selected the complete game; early movement/network scenes are foundations. | — Pending implementation |
| Use Godot and C# | The chosen project and requested inheritance of C# rules establish the technical direction. | ✓ Phase 1 actual pinned Windows and focused Linux integration evidence |
| Preserve Phases 1–5 in the requested order | Rules, a visible foundation, LAN, assets, then comprehensive CI/testing precede the main gameplay build. | — Approved and mapped; pending delivery |
| Use five further phases, for ten total | The accepted direction separates survivors/combat, camp, campaign, persistence/experience, and release proof. | — Detailed roadmap approved; pending delivery |
| Plan phases as working increments | The creator selected a verifiable result per phase; the GSD mode is `mvp`, without reducing the complete version 0.1 release scope. | — Approved direction; pending delivery |
| Inherit applicable LangProj rules with documented Godot adaptations | Strong consistency and enforcement must coexist with the engine lifecycle and generated code. | ✓ Phase 1 rules and bounded compatibility proofs; measured coverage remains Phase 5 |
| Keep root `AGENTS.md` short and use a documentation index tree | Agents and developers should find focused rules without loading every document. | ✓ Phase 1 checked canonical indexes and exact link/casing rules |
| Reuse recovered assets and suitable logic first | The creator authorizes reuse; the asset plan identifies concrete donors and known gaps. | — Pending export/adaptation verification |
| Store acceptance cases and automate repeated verification | An AI agent must be able to test changes, reproduce failures, and inspect evidence. | — Pending Phase 5 framework |
| Start basic tests in the foundation phases | The rules and early playable/network foundations must be demonstrably usable before the full CI phase. | — Pending implementation |
| Simplify Phase 1 completion; move certification to Phase 5 | Preserve the working rules/tests and representative clean Windows/Linux checks; deliver measured 90%/80% coverage, exhaustive platform suites and unfinished aggregate runner certification with CI/testing. | — Creator approved 2026-11-14; [handoff](phases/05-ci-and-repeatable-game-testing/05-PHASE1-HANDOFF.md); implementation remains pending |
| Design authority, identity, and saveable state throughout | Later persistence and LAN correctness cannot rely on retrofitting incompatible gameplay state. | ✓ Phase 1 controlled state/snapshot/atomic-restore baseline; feature state and complete saves remain future work |
| Use development-OS-only grouped local tests after implementation and review | The creator requires no VM, 1280×720, immediate Critical/new/changed/affected selection and a final selected-set pass after repairs. | Current policy from 2026-11-15; hosted and release evidence remains distinct |
| Close Phase 1 after focused Linux checks without restarting Windows | Latest creator instruction permits the retained Windows baseline plus actual limited Linux assurance. | ✓ Phase 1 closed; full Linux, original graph timeout and fourteen individual reviews remain explicit follow-ups |
| Preserve spec precedence over reference-game behavior | Unity assumptions, two-player behaviors, and excluded mechanics must not leak into this game. | — Pending reuse reviews |
| Keep the inspection hub after release | The creator said on 2026-11-30 that the developer inspection hub helps build and test new features. It may be left out of player-facing menus but must stay buildable and usable. | Creator decision 2026-11-30; no phase may plan its removal |
| Keep proposed balance explicitly unproven | The supplied numbers are a reproducible baseline; playthroughs must establish pacing and viability. | — Pending playtesting |
| Animate humanoid characters with skeletal vector rigs and show the world 2.5× closer (quick 261219-m5e) | The creator found the stacked pixel poses clunky and too small; a skeleton with blended clips moves smoothly and leaves room for hand-drawn art on the same rig. | ✓ Rigs, generator and zoom delivered; the pixel character pipeline is removed |

## Evolution

This document evolves at phase transitions and milestone boundaries.

**After each phase transition:**
1. Move invalidated requirements to Out of Scope with a reason.
2. Move verified requirements to Validated with the phase and evidence reference.
3. Add newly agreed requirements to Active.
4. Record decisions and update their outcomes.
5. Update What This Is and current context if the project has changed.
6. Keep the specification/requirement/case mappings and the testing procedure consistent with implemented behavior.

**After each milestone:**
1. Review every section against the delivered game and its evidence.
2. Check whether the Core Value still expresses the highest priority.
3. Review Out of Scope and its reasons.
4. Update current repository, platform, content, test, and release context.
5. Record balance changes and explicitly distinguish confirmed scope changes from tuning.

---
*Last updated: 2026-11-14 after Phase 1 completion under the creator-authorized focused Linux exception*

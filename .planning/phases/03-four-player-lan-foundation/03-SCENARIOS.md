# Phase 3 saved scenarios

All 32 Phase 3 cases, all 16 inherited Phase 2 cases and 433 affected active Phase 1 cases are selected before real launch. [Selection](03-SELECTION.json) enumerates every selected ID, 243 individually explained active omissions and eight planned future declarations. Omitted cases receive no pass/skip/reuse credit. The [independent catalog](../../../src/godot-game/tools/lan-checks/required-cases.json) owns exact case/role/image sets; implementation dispatch does not infer required membership.

## Environment and execution contract

Windows development OS, 1280×720 only; no VM. Complete implementation and independently review/fix the whole phase before any game window. Run `node src/godot-game/tools/lan-checks/check.cjs --list`, the strict build and G0 non-window selection. After the source/tool/revision-bound review record exists, `node src/godot-game/tools/lan-checks/check.cjs --all` executes the saved groups. Use `--failed REPORT` for focused failed/blocked cases; retain the original and then execute the whole selected set on the repaired build. Current reports are immutable `.phase3/runs/<platform>/<nonce>/summary.json`; no evidence is reused or overwritten. Commands and exact review binding are in [LAN checks](../../../docs/workflow/lan-foundation-checks.md).

## Ordered run groups

**Amendment, creator-approved on 2026-11-28 ([06-CONTEXT D-49](../06-survivors-inventory-and-combat/06-CONTEXT.md)):** On the development PC, G3 and G4 run a host and guest1 only, and `rendered.browser` discovers the one discovery host. `rendered.walkers` walks the peers in turns: each focused peer holds D by physical input for at least one second while the others stay still, then every peer shows it at the host's stopped position. `rendered.guest-lifecycle` loses and replaces guest1. The four-player forms below, the four equally named hosts of `rendered.browser` and `rendered.admission` are planned Phase 11 cases (`<id>.four-player` and `rendered.admission`). Under the D-49 addendum of 2026-11-29 the two-player `rendered.timing` is also a planned Phase 11 case, with its steps and its 250 ms limit unchanged, because Run 2c showed the same unresolved burst delivery with a host and guest1. The headless G0 four-peer subjects are unchanged. Where the groups and cases below name more participants, this amendment governs.

- **G0**, order 0: ; Independent pure fixtures or fresh owned headless subjects.  Exit/cleanup: Release only owned processes and locks.
- **G1**, order 1: solo; Ordinary Escape/Start between the nine inherited rendered scenarios; Quit last.  Exit/cleanup: Normal menu Quit; bounded owned cleanup.
- **G2**, order 2: browser, discovery-host; Back/Cancel/Escape through ordinary menu; retain host/browser where usable. One actual profile restart is required to demonstrate persisted identity with a distinct PID; additional equal-name hosts only for discovery identity/overflow. Exit/cleanup: Close browser and unused diagnostic hosts through ordinary Quit.
- **G3**, order 3: host, guest1, guest2, guest3; Reuse exact four-peer set for movement, timing and focus; ordinary guest leave/rejoin and host end/rehost. Bounded fifth challengers for Full and duplicate identity; two concurrent contenders only after freeing one slot; one replacement after deliberate guest loss. Exit/cleanup: Retain the final intact four-peer set for G4.
- **G4**, order 4: host, guest1, guest2, guest3; Unexpected host loss is destructive and last; use the intact G3 set where available. Fresh four-peer setup only for an isolated focused host-loss rerun; reason recorded in launch manifest. Exit/cleanup: Unexpectedly terminate only the owned host; guests observe Connection lost and recover via ordinary solo/menu; Quit survivors.

G0 pure proofs use deterministic controlled time/independent state; native headless subjects use real separate processes without renderer/physical-input credit. G1 executes all nine inherited rendered scenarios in one process, with Quit last. G2 reuses host/browser; profile restart and browser overflow/equal-name hosts have explicit reasons. G3 preserves four actual participants and adds only stated challengers/replacement. G4 is destructive and last. One invocation owns isolated ports/profiles/evidence and the shared `.phase2/desktop.lock`; overlap refuses safely and an unknown owner is never deleted. Each native subject has bounded waits, logged exit and owned descendant cleanup.

Inherited assertion failures retain original report/process/log references while independent commands continue. Phase 2 core and runner use separate non-window commands; its nine rendered cases remain one shared G1 process. Phase 2 rendered and Phase 3 native groups depend on passing Phase 2 core and the exact selected source/generated/callsite/visibility/composition/format integrity IDs declared in [LAN checks](../../../docs/workflow/lan-foundation-checks.md). Unusable prerequisites produce named blocked outcomes with no execution/pass credit. The `runner.processes` control launches tiny owned Node children through the actual inherited path, forces an assertion failure before an independent success, checks missing-report/setup blockers, and exercises outer summary retention. Its native dependency is isolated; it supplies no rendered credit. `runner.integrity` also validates actual isolated Git metadata-finalization/review relations and original immutable report bytes; these controls supply no game execution credit.

## Exact cases

### `core.authority` — Identified intent and host stepping

Importance: **Critical** — Duplicate or foreign intent breaks ownership and movement. Status: required; owning phase 03; requirements LAN-02, LAN-03. Sources: AC-05, AC-09. Tags: authority, roster, protocol, connection. Group G0, order 1.

Setup/seed/process roles: Build the restored five-project solution with strict analyzers. No native window; isolated pure fixture.

Ordered actions and expected results: Execute named C# production-authority expectations with exact one-test report. Expected: Owned intent accepts without stepping; wrong owner, unready and replayed intent reject; solo/host/guest agree. Ordinary host publication advances after 15+1 ms; host and guest start/reverse/stop each publish a newer post-step state on the next update. Recurring complete state uses replaceable ordered delivery while baseline, intent and lifecycle traffic remains reliable. Drop an intermediate complete state, install the later state, then reject the late older state without rewinding revision or readiness.

Evidence: CTRF one-test report; nonce-bound subject log. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `network.tracer` — Host and one guest through ordinary main scene

Importance: **Critical** — Actual native transport and input composition must work together. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-01, AC-04, AC-05, AC-09. Tags: enet, native, input, baseline. Group G0, order 1.

Setup/seed/process roles: Two separate owned pinned Godot processes use --headless and the ordinary project/main scene, fresh profile IDs and allocated UDP port. Exact roles: host, guest.

Ordered actions and expected results: Synthetic native Enter activates Host session. Synthetic native input opens Join LAN, fills manual address and activates Join address. Wait for installed baseline and ready state. Synthetic D press and release pass through native _Input and physical polling. Observe guest movement and coherent matching publication on both peers. Escape and Quit through ordinary input. Expected: Two distinct ready player/actor/binding owners in same session. Guest cannot act before installed baseline; ack follows install. Movement affects only the guest at host and guest. Both owned processes exit zero within 60-second subject deadline.

Evidence: per-role frames.ndjson; per-role console.log; owned process identities; matching current revision snapshot. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh processes are required to prove independent host and guest native lifetimes; cleanup only owned children. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `core.permissions` — Exact LAN public and native permission boundaries

Importance: **Critical** — Expanded native or public permissions undermine architecture enforcement. Status: required; owning phase 03; requirements LAN-03, LAN-04. Sources: AC-09, AC-15. Tags: architecture, native, generated, visibility. Group G0, order 2.

Setup/seed/process roles: Build strict solution and authenticate emitted generated spans. No native window; isolated pure fixture.

Ordered actions and expected results: Compile exact positive subjects and adjacent unauthorized variants through the actual scanner. Expected: Each new native tuple and public type has valid positive and intended boundary rejection.

Evidence: CTRF one-test report; nonce-bound subject log. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `core.admission` — Bounded repeated admission and final-slot race

Importance: **Critical** — Duplicate or foreign intent breaks ownership and movement. Status: required; owning phase 03; requirements LAN-02, LAN-03. Sources: AC-05, AC-09. Tags: authority, roster, protocol, connection. Group G0, order 4.

Setup/seed/process roles: Strict build, controlled provider and actual coordinator wire mapping. No native window; isolated pure fixture.

Ordered actions and expected results: Bounded repeated admission and final-slot race. Retain selected session A, close it, and rehost B at the same endpoint through the actual coordinator. A-to-A selected joining succeeds; A-to-B selected joining fails visibly before reservation/readiness; intentional manual joining can enter B. A mismatched offered baseline is never installed or acknowledged and its reservation is cancelled. Deliver old baselines/refusals after cancellation and into a new attempt; they cannot close or enter the new attempt. Exact Unicode identities remain unchanged. Expected: no actor/control/slot/resource leak, usable fresh joining and the existing capacity/flood controls all pass.

Evidence: CTRF one-test report; nonce-bound subject log. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `core.ordering` — Owned input and sequence rejection

Importance: **Critical** — Duplicate or foreign intent breaks ownership and movement. Status: required; owning phase 03; requirements LAN-02, LAN-03. Sources: AC-05, AC-09. Tags: authority, roster, protocol, connection. Group G0, order 5.

Setup/seed/process roles: Strict build, controlled provider and actual coordinator wire mapping. No native window; isolated pure fixture.

Ordered actions and expected results: Owned input and sequence rejection Expected: Owned input and sequence rejection

Evidence: CTRF one-test report; nonce-bound subject log. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `core.protocol` — Detached atomic snapshot validation

Importance: **Critical** — Duplicate or foreign intent breaks ownership and movement. Status: required; owning phase 03; requirements LAN-02, LAN-03. Sources: AC-05, AC-09. Tags: authority, roster, protocol, connection. Group G0, order 6.

Setup/seed/process roles: Strict build, controlled provider and actual coordinator wire mapping. No native window; isolated pure fixture.

Ordered actions and expected results: Validate detached shape, ownership and revision through the production coordinator. Install late baselines with huge or fresh-zero elapsed origins, then send higher-revision candidates with backwards elapsed time for each continuing actor before and after readiness. Expected: exact installed snapshot, revision, readiness and acknowledgment count remain unchanged; a lower subsequent valid revision still installs, equal and huge advancing counters are accepted, and replacement actor identities can start at zero. Send a rejected candidate at 9999 ms and reach the original 10000 ms response deadline; rejection must not renew liveness. Repeat with a fresh session lifetime. Exercise the production native frame codec with seed 13037 four-player ordinary/Unicode snapshots: exact application bytes round-trip and each encoded frame is below 1392 bytes. Controls preserve exact bytes, tiny/incompressible payloads use raw fallback, maximum 32768-byte application payloads remain supported, and malformed headers/flags/lengths, truncation, compressed/raw trailing data, corruption and declared-output bombs are rejected before authority.

Evidence: CTRF one-test report; nonce-bound subject log. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `network.four-peer` — Four peers and simultaneous final-slot challengers

Importance: **Critical** — Duplicate or foreign intent breaks ownership and movement. Status: required; owning phase 03; requirements LAN-02, LAN-03. Sources: AC-05, AC-09. Tags: authority, roster, protocol, connection. Group G0, order 7.

Setup/seed/process roles: Five ordinary headless game processes; two challengers compete for the last slot. Exact roles: four-host, four-guest1, four-guest2, challenger1, challenger2.

Ordered actions and expected results: Join two guests while the host moves, then simultaneously join two fresh challengers. Expected: Exactly four ready distinct owners agree on a complete revision; loser receives Full.

Evidence: per-role frames.ndjson; per-role console.log; exact matching roster revisions. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `core.lifecycle` — Deterministic lifetime and exact deadline boundaries

Importance: **Critical** — Duplicate or foreign intent breaks ownership and movement. Status: required; owning phase 03; requirements LAN-02, LAN-03. Sources: AC-05, AC-09. Tags: authority, roster, protocol, connection. Group G0, order 8.

Setup/seed/process roles: Strict build; actual coordinator receives controlled monotonic time and wire values. No native window; isolated pure fixture.

Ordered actions and expected results: Deterministic lifetime and exact deadline boundaries Expected: All below/equal/above 30000/10000ms controls, valid boundary responses and stale-lifetime controls pass.

Evidence: CTRF one-test report; nonce-bound subject log. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `network.lifecycle` — Guest departure loss replacement and host rehosting

Importance: **Critical** — Duplicate or foreign intent breaks ownership and movement. Status: required; owning phase 03; requirements LAN-02, LAN-03. Sources: AC-05, AC-09. Tags: authority, roster, protocol, connection. Group G0, order 9.

Setup/seed/process roles: Ordinary headless pinned Godot processes with invocation-owned cleanup. Exact roles: life-host, life-guest1, life-guest2, life-replacement.

Ordered actions and expected results: Guest departure loss replacement and host rehosting Expected: Guest departure loss replacement and host rehosting

Evidence: per-role frames.ndjson; per-role console.log; owned identities and current state observations. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `network.idle-poll` — Bounded idle updates with actual native ENet provider

Importance: **Critical** — Duplicate or foreign intent breaks ownership and movement. Status: required; owning phase 03; requirements LAN-02, LAN-03. Sources: AC-05, AC-09. Tags: authority, roster, protocol, connection. Group G0, order 10.

Setup/seed/process roles: Ordinary headless pinned Godot processes with invocation-owned cleanup. Exact roles: idle-host.

Ordered actions and expected results: Bounded idle updates with actual native ENet provider Expected: Bounded idle updates with actual native ENet provider

Evidence: per-role frames.ndjson; per-role console.log; owned identities and current state observations. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `adapters.discovery` — Real two-host two-browser multicast and exact selection

Importance: **Critical** — Ordinary independent service ownership must survive failure and replacement. Status: required; owning phase 03; requirements LAN-01, LAN-04. Sources: AC-02, AC-14, AC-18. Tags: discovery, profiles. Group G0, order 11.

Setup/seed/process roles: Strict build; invocation-owned local sockets and profile root. No native window; isolated pure fixture.

Ordered actions and expected results: Run named production adapter assertions. Expected: Exact identity, multicast fanout and failure-safe publication pass.

Evidence: One-test CTRF; Nonce-bound production proof. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `adapters.profiles` — Atomic profile restart and recovery

Importance: **Critical** — Ordinary independent service ownership must survive failure and replacement. Status: required; owning phase 03; requirements LAN-01, LAN-04. Sources: AC-02, AC-14, AC-18. Tags: discovery, profiles. Group G0, order 12.

Setup/seed/process roles: Strict build; invocation-owned local sockets and profile root. No native window; isolated pure fixture.

Ordered actions and expected results: Run named production adapter assertions. Expected: Exact identity, multicast fanout and failure-safe publication pass.

Evidence: One-test CTRF; Nonce-bound production proof. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `network.discovery-profile` — Ordinary discovery join after exact profile process restart

Importance: **Critical** — Actual native transport and input composition must work together. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-01, AC-04, AC-05, AC-09. Tags: enet, native, input, baseline. Group G0, order 5.

Setup/seed/process roles: Two separate owned pinned Godot processes use --headless and the ordinary project/main scene, fresh profile IDs and allocated UDP port. Exact roles: discovery-host, profile-before-restart, profile-after-restart.

Ordered actions and expected results: Host through ordinary controls. Launch and quit a profile process; restart it with the same owned profile root. Select the actual multicast browser row and Join session. The native browser regression also invokes the production selected-row submission handler and checks its exact synchronous session/address request and subsequent clearing. Expected: Different PIDs retain the same opaque identity; real discovery joins the selected current host and installs two ready actors. Replacement-session refusal and stale-attempt ownership are exercised separately by `core.admission` without rendered credit.

The same nonce-scoped headless native regression calls actual production projection with position 1000 and elapsed `long.MaxValue → 0 → 0 → long.MaxValue - 1 → long.MaxValue`. World/camera and player transforms must stay finite at the initial snapped target, independently of hostile static or huge counters. It then injects a nonfinite prior camera transform and requires finite bounded recovery. At both world limits (-59000 and 59000 subunits), project four overlapping participants with each binding as the local actor; every actual marker rectangle must fit the logical viewport and preserve its exact P-number/You identity. Drive a guest through real baseline installation and readiness, tick the production menu while play hides the browser, return with the menu Escape action and browse again. Progress feedback must be empty after readiness and fresh entry; recoverable Full feedback must persist while idle and clear on explicit navigation. These native assertions supply no rendered, timing or physical-input credit. Existing `core.protocol`, `network.discovery-profile`, inherited Phase 2 camera/core/runner cases and all affected source/permission checks remain selected for the final run; no case IDs or omissions are removed.

Evidence: per-role frames.ndjson; per-role console.log; owned process identities; matching current revision snapshot. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh processes are required to prove independent host and guest native lifetimes; cleanup only owned children. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `core.input` — Screen-owned input and exact local projection

Importance: **Critical** — Duplicate or foreign intent breaks ownership and movement. Status: required; owning phase 03; requirements LAN-02, LAN-03. Sources: AC-01, AC-06, AC-08. Tags: input, focus, camera, projection. Group G0, order 8.

Setup/seed/process roles: Strict build; actual coordinator receives controlled monotonic time and wire values. No native window; isolated pure fixture.

Ordered actions and expected results: Exercise menu-held keys, aliases, repeat, opposition and release barriers. Select a ready local binding and actor-keyed label offsets across departure/replacement. Check the production horizontal marker placement at actor screen coordinates 0, 16, center, width-16 and width across 640/1280/1920-pixel viewports and 48/96/120-pixel label widths. Marker rectangles fit the viewport, center labels stay centered and offscreen actor labels retain their prior centered offset. Expected: Menu input never becomes gameplay movement; exact ready local binding alone chooses camera; reused slots do not reuse actors. The inherited rendered.world left/right limits and inward-edge checkpoints still require readable P1/You labels through actual image review, with actor/camera/movement assertions unchanged.

Evidence: CTRF one-test report; nonce-bound subject log. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `adapters.substitutions` — Three independent production service substitutions

Importance: **Critical** — Ordinary independent service ownership must survive failure and replacement. Status: required; owning phase 03; requirements LAN-01, LAN-04. Sources: AC-14, AC-15, AC-18. Tags: composition, identity, discovery, connection, permissions. Group G0, order 12.

Setup/seed/process roles: Strict build; invocation-owned local sockets and profile root. No native window; isolated pure fixture.

Ordered actions and expected results: Replace discovery alone and use its selected endpoint in actual coordinator admission. Replace identity alone and preserve persisted ownership across a changed endpoint and peer number. Replace connection alone and complete production baseline/ack/ready/intent/step publication. Reject unavailable identity, old provider generations and duplicate connected identity; retain equal-name distinct ownership. Expected: All three actual compositions reach ready movement without any Core source change; exact before/after Core hashes are recorded.

Evidence: CTRF one-test report; adapters.substitutions.core-hashes.json. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `runner.tracer` — Real headless observations reach strict evidence reconciliation

Importance: **Critical** — False evidence can hide broken ownership and visible controls. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-07, AC-16, AC-17. Tags: runner, evidence, timing. Group G0, order 20.

Setup/seed/process roles: Current strict build and isolated nonce-owned directories; no game window. Exact roles: host, guest.

Ordered actions and expected results: Run the actual named subject and validate strict evidence. Expected: Actual observations reconcile; wrong identity or any strictly over-limit timing fails.

Evidence: immutable subject logs; exact case-role report. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `runner.timing` — Inclusive external-clock rendered timing boundaries

Importance: **Critical** — False evidence can hide broken ownership and visible controls. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-07, AC-16, AC-17. Tags: runner, evidence, timing. Group G0, order 20.

Setup/seed/process roles: Current strict build and isolated nonce-owned directories; no game window. No native window; isolated pure fixture.

Ordered actions and expected results: Run the actual named subject and validate strict evidence. Expected: Actual observations reconcile; wrong identity or any strictly over-limit timing fails.

Evidence: immutable subject logs; exact case-role report. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Fresh test state or invocation-owned headless processes; release only owned children, ports and profile roots. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `runner.integrity` — Reject incomplete or forged exact evidence

Importance: **Critical** — False acceptance or unsafe cleanup can hide broken essential control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-16, AC-17, AC-18. Tags: runner, evidence, ownership. Group G0, order 22.

Setup/seed/process roles: Current compiled proof assembly; isolated control-only directories and child processes. No native window; isolated pure fixture.

Ordered actions and expected results: Execute the actual named control; preserve its real errors and reports. Expected: Every deliberately invalid case is rejected, valid reordering works and only owned processes are cleaned. Exercise real owned draw.request files under exclusive read locks and read-sharing locks that prohibit deletion. Each locked attempt returns no checkpoint with bytes retained; releasing the lock permits one validated consumption and no second capture. Wrong nonce, unsafe checkpoint, malformed JSON and unrelated access errors propagate without consuming the request. Atomic capture acknowledgment controls remain required, with existing capture deadlines unchanged.

Evidence: CTRF one-test result; control output and logs. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Each control owns a fresh directory and bounded children; no game window. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `runner.processes` — Actual failing children and bounded owned cleanup

Importance: **Critical** — False acceptance or unsafe cleanup can hide broken essential control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-16, AC-17, AC-18. Tags: runner, evidence, ownership. Group G0, order 22.

Setup/seed/process roles: Current compiled proof assembly; isolated control-only directories and child processes. No native window; isolated pure fixture.

Ordered actions and expected results: Execute the actual named control; preserve its real errors and reports. Expected: Every deliberately invalid case is rejected, valid reordering works and only owned processes are cleaned.

Evidence: CTRF one-test result; control output and logs. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Each control owns a fresh directory and bounded children; no game window. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `runner.repeatability` — Immutable fresh repeat and shared desktop exclusion

Importance: **Critical** — False acceptance or unsafe cleanup can hide broken essential control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-16, AC-17, AC-18. Tags: runner, evidence, ownership. Group G0, order 22.

Setup/seed/process roles: Current compiled proof assembly; isolated control-only directories and child processes. No native window; isolated pure fixture.

Ordered actions and expected results: Execute the actual named control; preserve its real errors and reports. Expected: Every deliberately invalid case is rejected, valid reordering works and only owned processes are cleaned.

Evidence: CTRF one-test result; control output and logs. Fresh subject report and real diagnostic log; no invented rendered credit.

Reset/recovery and exit: Each control owns a fresh directory and bounded children; no game window. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `rendered.entry` — Host/join/cancel/back production lifetime

Importance: **Critical** — Failure breaks session integrity or essential independent control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-01. Tags: native, input, rendering, profiles, lifetime. Group G2, order 1.

Setup/seed/process roles: Windows 1280x720 only; completed whole-phase review; nonce-owned profiles and port; ordinary menu entry. Exact roles: browser.

Ordered actions and expected results: From the main menu use Host; observe one immediate actor. In the browser enter an unused owned localhost port, Join address, Cancel join, Back and Join LAN again. Repeat Host/Join/Cancel/Back with fresh press, held Enter and keyboard Tab/Space. Expect exactly one lifetime/actor per ready profile, zero browser actors and usable focused Cancel/Back. Shared solo held-activation coverage stays in G1.

Evidence: actual per-role launch/PID/profile records; completed-draw state and PNG; native input acknowledgements; real process logs; hash-bound appearance review. Every required scene, pending, cancelled checkpoint per exact role requires decoded 1280×720 nonempty PNG, completed-draw state and immutable hashes. Actual appearance/readability judgment is recorded per image in 03-VISUAL-REVIEW.md, never inferred from pixels/state.

Reset/recovery and exit: Use ordinary Escape then Host/Join; release owned keys before transitions; stop only invocation-owned children on exit. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `rendered.browser` — Discovery and manual browser, Unicode and long detail

Importance: **High** — Failure blocks supported discovery and readable host selection. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-02. Tags: native, input, rendering, profiles, lifetime. Group G2, order 2.

Setup/seed/process roles: Windows 1280x720 only; completed whole-phase review; nonce-owned profiles and port; ordinary menu entry. Exact roles: browser.

Ordered actions and expected results: With a reusable real host, open Join LAN, Refresh, select its exact session row and Join session. Leave through Escape and reopen the browser; enter the same actual port for manual join. Exercise an empty list before hosting, equal-label distinct hosts, repeated advertisements, Unicode/long row names, focused full detail, scrolling overflow and refresh/reorder/expiry. Selection follows session identity or visibly clears; no row index/name becomes authority. Capture empty, populated, focused detail and manual feedback; inspect actual row count/status/text and footer readability.

Evidence: actual per-role launch/PID/profile records; completed-draw state and PNG; native input acknowledgements; real process logs; hash-bound appearance review. Every required scene, empty, populated, focused-detail, manual-ready checkpoint per exact role requires decoded 1280×720 nonempty PNG, completed-draw state and immutable hashes. Actual appearance/readability judgment is recorded per image in 03-VISUAL-REVIEW.md, never inferred from pixels/state.

Reset/recovery and exit: Use ordinary Escape then Host/Join; release owned keys before transitions; stop only invocation-owned children on exit. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `rendered.join-errors` — Invalid, closed, cancelled and timed out joining

Importance: **Critical** — Failure breaks session integrity or essential independent control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-04. Tags: native, input, rendering, profiles, lifetime. Group G2, order 3.

Setup/seed/process roles: Windows 1280x720 only; completed whole-phase review; nonce-owned profiles and port; ordinary menu entry. Exact roles: browser.

Ordered actions and expected results: Enter blank, malformed and port-zero addresses and press Join address. Then join an allocated unused localhost port; observe visible pending progress with Cancel focused, then an explicit timeout by the 30-second default. Cancel and retry through ordinary controls. Expect zero actor/reservation and visible recoverable feedback. Actual full/duplicate identity refusal belongs to G3; incompatible protocol/content and 29999/30000/30001ms are independently delivered through core.protocol/core.lifecycle.

Evidence: actual per-role launch/PID/profile records; completed-draw state and PNG; native input acknowledgements; real process logs; hash-bound appearance review. Every required scene, invalid-empty, invalid-malformed, invalid-port, pending, timeout checkpoint per exact role requires decoded 1280×720 nonempty PNG, completed-draw state and immutable hashes. Actual appearance/readability judgment is recorded per image in 03-VISUAL-REVIEW.md, never inferred from pixels/state.

Reset/recovery and exit: Use ordinary Escape then Host/Join; release owned keys before transitions; stop only invocation-owned children on exit. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `rendered.profiles` — Persisted opaque profiles, equal Unicode names and real restart

Importance: **Critical** — Failure breaks session integrity or essential independent control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-14. Tags: native, input, rendering, profiles, lifetime. Group G2, order 4.

Setup/seed/process roles: Windows 1280x720 only; completed whole-phase review; nonce-owned profiles and port; ordinary menu entry. Exact roles: browser, browser-restart.

Ordered actions and expected results: Commit a long Unicode name through the actual LineEdit and Enter; create a second distinct profile with the same name; choose the original through the native selector. Quit and launch a different PID using the exact retained owned profile directory. Expect full name and opaque identity to persist; no name/address/peer substitution. Multiple profile entries and selector popup/focus are appearance checkpoints. Failed/unreadable atomic storage and exact-case identity are independent adapters.profiles/substitutions controls.

Evidence: actual per-role launch/PID/profile records; completed-draw state and PNG; native input acknowledgements; real process logs; hash-bound appearance review. Every required scene checkpoint per exact role requires decoded 1280×720 nonempty PNG, completed-draw state and immutable hashes. Actual appearance/readability judgment is recorded per image in 03-VISUAL-REVIEW.md, never inferred from pixels/state.

Reset/recovery and exit: Use ordinary Escape then Host/Join; release owned keys before transitions; stop only invocation-owned children on exit. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `rendered.moving-join` — Current-state join while established players move

Importance: **Critical** — Failure breaks session integrity or essential independent control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-05. Tags: native, input, rendering, profiles, lifetime. Group G3, order 1.

Setup/seed/process roles: Windows 1280x720 only; completed whole-phase review; nonce-owned profiles and port; ordinary menu entry. Exact roles: host, guest1, guest2, guest3.

Ordered actions and expected results: Host immediately. Hold movement through the production native handler while each of three actual guests joins via browser address controls. Focus transfer clears physical holds, so the explicit synthetic native moving-join diagnostic re-presses/releases through the same ordinary handler, with separate provenance. Expect established actors to advance while a coherent current baseline installs before each guest is ready; four distinct profile/actor/binding identities and no extra placeholder.

Evidence: actual per-role launch/PID/profile records; completed-draw state and PNG; native input acknowledgements; real process logs; hash-bound appearance review. Every required scene checkpoint per exact role requires decoded 1280×720 nonempty PNG, completed-draw state and immutable hashes. Actual appearance/readability judgment is recorded per image in 03-VISUAL-REVIEW.md, never inferred from pixels/state.

Reset/recovery and exit: Use ordinary Escape then Host/Join; release owned keys before transitions; stop only invocation-owned children on exit. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `rendered.walkers` — Four independent simultaneous actors and local cameras

Importance: **Critical** — Failure breaks session integrity or essential independent control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-06, AC-09, AC-10. Tags: native, input, rendering, profiles, lifetime. Group G3, order 2.

Setup/seed/process roles: Windows 1280x720 only; completed whole-phase review; nonce-owned profiles and port; ordinary menu entry. Exact roles: host, guest1, guest2, guest3.

Ordered actions and expected results: Use the intact four-process set. Experimentally deliver targeted window-message D holds to all four and require real native-event, held-poll and authority acknowledgements. If background holds fail, preserve that failure and use nonce-scoped ParseInputEvent solely for simultaneous control. Observe all four actors in camera; after at least 1000ms authoritative elapsed compare displacement to elapsed*2.85..3.15 subunits/ms, finite bounds and facing. Exercise aliases/repeat/opposition and left direction with inherited G1 and core.input controls. Every process camera follows only its ready local binding. Explicitly record no physical simultaneous-input credit for messages/synthetic events.

Evidence: actual per-role launch/PID/profile records; completed-draw state and PNG; native input acknowledgements; real process logs; hash-bound appearance review. Every required scene checkpoint per exact role requires decoded 1280×720 nonempty PNG, completed-draw state and immutable hashes. Actual appearance/readability judgment is recorded per image in 03-VISUAL-REVIEW.md, never inferred from pixels/state.

Reset/recovery and exit: Use ordinary Escape then Host/Join; release owned keys before transitions; stop only invocation-owned children on exit. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `rendered.timing` — Every origin/observer rendered start/reversal/stop/focus stop

Importance: **Critical** — Failure breaks session integrity or essential independent control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-07. Tags: native, input, rendering, profiles, lifetime. Group G3, order 3.

Setup/seed/process roles: Windows 1280x720 only; completed whole-phase review; nonce-owned profiles and port; ordinary menu entry. Exact roles: host, guest1, guest2, guest3.

Ordered actions and expected results: Reset by ordinary host end/rehost and guest joins so every observed actor starts in every camera. For each host/guest origin, focus its real window and deliver physical scan-code D start, D release/A reversal, A stop, then D and actual owned focus-sink transfer. Concurrently observe the other three completed-draw streams and capture PNGs bound to the changed transform/current revision. Use external hrtime before driver delivery and after completed-draw PNG acknowledgement; include the whole polling/scheduling/capture interval plus 1ms clock allowance. Require all 48 origin/observer/action rows <=250000000ns and 16 stopped rows within 50 subunits by 500000000ns. Capture actor/session/revision and native-event/focus counters. Never accept unrelated clocks, synthetic physical credit, an offscreen actor or _Process-only state.

Evidence: actual per-role launch/PID/profile records; completed-draw state and PNG; native input acknowledgements; real process logs; hash-bound appearance review. Every required scene checkpoint per exact role requires decoded 1280×720 nonempty PNG, completed-draw state and immutable hashes. Actual appearance/readability judgment is recorded per image in 03-VISUAL-REVIEW.md, never inferred from pixels/state.

Reset/recovery and exit: Use ordinary Escape then Host/Join; release owned keys before transitions; stop only invocation-owned children on exit. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `rendered.focus` — Real focus loss and fresh physical input recovery

Importance: **Critical** — Failure breaks session integrity or essential independent control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-08. Tags: native, input, rendering, profiles, lifetime. Group G3, order 4.

Setup/seed/process roles: Windows 1280x720 only; completed whole-phase review; nonce-owned profiles and port; ordinary menu entry. Exact roles: host, guest1, guest2, guest3.

Ordered actions and expected results: For each actual peer, focus its window, physically hold D, transfer foreground to the owned helper sink, and require a real focus-loss callback and cleared input direction. Release the owned physical key, return focus, verify no retained motion, then fresh press/release. Timed remote focus-stop rows are independently mandatory in rendered.timing; screenshots retain each local marker/camera and roster.

Evidence: actual per-role launch/PID/profile records; completed-draw state and PNG; native input acknowledgements; real process logs; hash-bound appearance review. Every required scene checkpoint per exact role requires decoded 1280×720 nonempty PNG, completed-draw state and immutable hashes. Actual appearance/readability judgment is recorded per image in 03-VISUAL-REVIEW.md, never inferred from pixels/state.

Reset/recovery and exit: Use ordinary Escape then Host/Join; release owned keys before transitions; stop only invocation-owned children on exit. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `rendered.admission` — Exact capacity, last-slot race and duplicate identity refusal

Importance: **Critical** — Failure breaks session integrity or essential independent control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-03, AC-11, AC-14. Tags: native, input, rendering, profiles, lifetime. Group G3, order 5.

Setup/seed/process roles: Windows 1280x720 only; completed whole-phase review; nonce-owned profiles and port; ordinary menu entry. Exact roles: host, guest1, guest2, guest3.

Ordered actions and expected results: At four ready participants launch a fifth bounded challenger and use ordinary address joining; require Full and no actor/control change. Free the last guest slot, then launch two contenders and submit both actual join actions concurrently; exactly one becomes ready, the other sees Full, and host never exceeds four including pending. Leave the winner and rejoin the original guest. Free a slot and launch a challenger using an already connected profile root; require Duplicate profile and unchanged original ownership, then restore four. Challengers have their own PID/profile/launch/log and explicit reason; never count them as a missing required guest.

Evidence: actual per-role launch/PID/profile records; completed-draw state and PNG; native input acknowledgements; real process logs; hash-bound appearance review. Every required scene checkpoint per exact role requires decoded 1280×720 nonempty PNG, completed-draw state and immutable hashes. Actual appearance/readability judgment is recorded per image in 03-VISUAL-REVIEW.md, never inferred from pixels/state.

Reset/recovery and exit: Use ordinary Escape then Host/Join; release owned keys before transitions; stop only invocation-owned children on exit. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `rendered.guest-lifecycle` — Graceful departure, response loss and fresh slot replacement

Importance: **Critical** — Failure breaks session integrity or essential independent control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-12. Tags: native, input, rendering, profiles, lifetime. Group G3, order 6.

Setup/seed/process roles: Windows 1280x720 only; completed whole-phase review; nonce-owned profiles and port; ordinary menu entry. Exact roles: host, guest1, guest2, guest3.

Ordered actions and expected results: Escape one guest and require exact actor removal on surviving peers. Rejoin with the same profile and require a fresh actor/binding in the freed slot. Deliberately terminate one owned guest; after the 10-second response-loss default remove only that actor. Launch a fresh replacement in the guest2 expected role, join normally and retain all remaining actors/control. Controlled-time exact thresholds remain in core.lifecycle; actual native loss uses a bounded 13-second allowance for scheduling.

Evidence: actual per-role launch/PID/profile records; completed-draw state and PNG; native input acknowledgements; real process logs; hash-bound appearance review. Every required scene checkpoint per exact role requires decoded 1280×720 nonempty PNG, completed-draw state and immutable hashes. Actual appearance/readability judgment is recorded per image in 03-VISUAL-REVIEW.md, never inferred from pixels/state.

Reset/recovery and exit: Use ordinary Escape then Host/Join; release owned keys before transitions; stop only invocation-owned children on exit. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `rendered.host-end` — Graceful host end and fresh ordinary rehost

Importance: **Critical** — Failure breaks session integrity or essential independent control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-13. Tags: native, input, rendering, profiles, lifetime. Group G3, order 7.

Setup/seed/process roles: Windows 1280x720 only; completed whole-phase review; nonce-owned profiles and port; ordinary menu entry. Exact roles: host, guest1, guest2, guest3.

Ordered actions and expected results: Record current session, use host Escape and require The host ended feedback plus zero actors on all guests. Capture actual returned menu images for host and guests. Use Host and ordinary guest joins again; require a different session and fresh actors/input/lifetime. Keep this intact set for G4.

Evidence: actual per-role launch/PID/profile records; completed-draw state and PNG; native input acknowledgements; real process logs; hash-bound appearance review. Every required scene checkpoint per exact role requires decoded 1280×720 nonempty PNG, completed-draw state and immutable hashes. Actual appearance/readability judgment is recorded per image in 03-VISUAL-REVIEW.md, never inferred from pixels/state.

Reset/recovery and exit: Use ordinary Escape then Host/Join; release owned keys before transitions; stop only invocation-owned children on exit. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

### `rendered.host-loss` — Unexpected host loss last with usable guest menu

Importance: **Critical** — Failure breaks session integrity or essential independent control. Status: required; owning phase 03; requirements LAN-01, LAN-02, LAN-03, LAN-04. Sources: AC-13, AC-18. Tags: native, input, rendering, profiles, lifetime. Group G4, order 1.

Setup/seed/process roles: Windows 1280x720 only; completed whole-phase review; nonce-owned profiles and port; ordinary menu entry. Exact roles: host, guest1, guest2, guest3.

Ordered actions and expected results: Last, capture the host actual completed-draw pre-loss frame, then unexpectedly terminate only that owned host. Each surviving guest must see Connection lost, remove old actors, return to a usable menu and start/leave a fresh solo scene through ordinary controls. A dead host cannot supply a post-loss image: its required image is explicitly pre-loss; guest images are post-loss menu. Reuse G3 intact set; only an isolated focused G4 rerun needs a fresh four-process set.

Evidence: actual per-role launch/PID/profile records; completed-draw state and PNG; native input acknowledgements; real process logs; hash-bound appearance review. Every required scene checkpoint per exact role requires decoded 1280×720 nonempty PNG, completed-draw state and immutable hashes. Actual appearance/readability judgment is recorded per image in 03-VISUAL-REVIEW.md, never inferred from pixels/state.

Reset/recovery and exit: Use ordinary Escape then Host/Join; release owned keys before transitions; stop only invocation-owned children on exit. Preserve failures/partial logs, continue independent scenarios while usable; record process-dependent blockers. Batch repairs, run failed/blocked/newly affected scenarios, then the complete selected set.

## Acceptance mapping — 18/18

| Source | Required cases |
| --- | --- |
| AC-01 | `network.tracer`, `network.discovery-profile`, `core.input`, `rendered.entry` |
| AC-02 | `adapters.discovery`, `adapters.profiles`, `rendered.browser` |
| AC-03 | `rendered.admission` |
| AC-04 | `network.tracer`, `network.discovery-profile`, `rendered.join-errors` |
| AC-05 | `core.authority`, `network.tracer`, `core.admission`, `core.ordering`, `core.protocol`, `network.four-peer`, `core.lifecycle`, `network.lifecycle`, `network.idle-poll`, `network.discovery-profile`, `rendered.moving-join` |
| AC-06 | `core.input`, `rendered.walkers` |
| AC-07 | `runner.tracer`, `runner.timing`, `rendered.timing` |
| AC-08 | `core.input`, `rendered.focus` |
| AC-09 | `core.authority`, `network.tracer`, `core.permissions`, `core.admission`, `core.ordering`, `core.protocol`, `network.four-peer`, `core.lifecycle`, `network.lifecycle`, `network.idle-poll`, `network.discovery-profile`, `rendered.walkers` |
| AC-10 | `rendered.walkers` |
| AC-11 | `rendered.admission` |
| AC-12 | `rendered.guest-lifecycle` |
| AC-13 | `rendered.host-end`, `rendered.host-loss` |
| AC-14 | `adapters.discovery`, `adapters.profiles`, `adapters.substitutions`, `rendered.profiles`, `rendered.admission` |
| AC-15 | `core.permissions`, `adapters.substitutions` |
| AC-16 | `runner.tracer`, `runner.timing`, `runner.integrity`, `runner.processes`, `runner.repeatability` |
| AC-17 | `runner.tracer`, `runner.timing`, `runner.integrity`, `runner.processes`, `runner.repeatability` |
| AC-18 | `adapters.discovery`, `adapters.profiles`, `adapters.substitutions`, `runner.integrity`, `runner.processes`, `runner.repeatability`, `rendered.host-loss` |

## Resolved edge mapping — 20/20

| Edge | Original source | Required cases |
| --- | --- | --- |
| E01 | LAN-01 boundary | `core.admission` |
| E02 | LAN-01 adjacency | `adapters.discovery` |
| E03 | LAN-01 empty | `adapters.discovery` |
| E04 | LAN-01 encoding | `adapters.discovery` |
| E05 | LAN-01 ordering | `adapters.discovery` |
| E06 | LAN-01 precision | `core.admission` |
| E07 | LAN-01 idempotency | `core.lifecycle` |
| E08 | LAN-01 concurrency | `core.admission` |
| E09 | LAN-02 boundary | `core.authority` |
| E10 | LAN-02 precision | `core.authority` |
| E11 | LAN-02 idempotency | `core.ordering` |
| E12 | LAN-02 concurrency | `core.lifecycle` |
| E13 | LAN-03 idempotency | `core.authority` |
| E14 | LAN-03 concurrency | `core.ordering` |
| E15 | LAN-04 empty | `adapters.profiles` |
| E16 | LAN-04 encoding | `adapters.profiles` |
| E17 | LAN-04 idempotency | `adapters.profiles` |
| E18 | LAN-04 concurrency | `core.lifecycle` |
| E19 | LAN-03 ordering | `core.ordering` |
| E20 | LAN-04 adjacency | `adapters.profiles` |

## Inherited selected source IDs

All 16 [Phase 2 scenarios](../02-playable-foundation/02-SCENARIOS.md) keep their original IDs, importance, ordered actions, assertions and images: `core.authority`, `core.input`, `core.lifecycle`, `core.permissions`, `rendered.tracer`, `rendered.menu`, `rendered.directions`, `rendered.distance`, `rendered.world`, `rendered.lifecycle`, `rendered.focus`, `rendered.quit`, `rendered.resources`, `runner.integrity`, `runner.processes`, `runner.repeatability`. They are qualified by `phase2` in selection/evidence, so `core.input` or `runner.integrity` cannot substitute for the same spelling in phase3. G1 uses the original solo scenario implementation and ordinary resets.

Phase 1 selected IDs remain qualified by `phase1` in the selection file. Engine/state/graph/runner integrity groups are conservatively selected in full because their source catalog has no importance field; current navigation/portable/module/source-format/native-callsite/live binding cases are also selected. The complete phase diff changes BodyLengthAnalyzer, EngineGeneratedSyntax and exact generated/register inputs. Select all 31 `rules.body*`/`R-37.*` cases; every positive, negative, numeric boundary and generated-configuration case in the six analyzers that consume the shared permission table; analyzer source/input/boundary controls; generated origin/callsite/companion controls; all current register and bounded-exemption controls; and exact shared-source/test-fixture/xUnit producer consumers. This adds 309 cases to the original 124. The explicit [impact assessment](../../../src/godot-game/tools/lan-checks/selection-impact.cjs) requires these affected IDs before launch; a nonblank omission excuse cannot bypass it. Remaining isolated fixtures have explicit unaffected rationales. No pending Phase 5 declaration is upgraded or certified.

## Review repair regressions within the existing case IDs

- `network.discovery-profile`: before ordinary hosting, a nonce-scoped headless native subject runs the actual menu row handlers. Focus one real row, change occupancy, insert a row sorting before it, and check selected identity/focus plus stable node instance on an unchanged tick. Observe hidden and pending-join browsers with service/native row sets deliberately different. Corrupt a separate owned profile, observe its null/error state, then explicitly create a recovered profile. Project wire IDs containing slash, colon, parent segments, sanitizer collisions and canonically distinct Unicode through the actual native view twice; verify three distinct remotes and the untouched Menu node. This supplies native structural regression evidence, without completed-draw/image or physical-input acceptance credit.
- `core.admission`: deliver 160 duplicate-profile and 160 Full refusals, release a reservation, and admit a distinct legitimate guest. Verify closed attempts, 30-second replay-window expiry and same-sender reconnect tokens reject old queued packets while a fresh connection can join. Capacity and duplicate outcomes remain separate from refusal history.
- `core.protocol`: round-trip opaque path-shaped IDs without normalization and verify the internal name encoding remains injective and uses only safe hexadecimal characters.
- `runner.integrity`, `runner.timing`: run the actual C# atomic publication helper, delayed final-file consumer control, complete stopped-evidence reconciler and current-menu procedure. The stopped matrix derives positions/revisions from immutable samples reconciled to actual peer NDJSON draw frames, current origin identity, a native release acknowledgment and host-accepted zero intent. Reject stale/wrong subjects, substituted records, pre-release observations and uncertainty above 1 ms; retain inclusive 50-subunit/500-ms bounds.
- `runner.processes`: real owned Node children enter the same rendered-peer close/terminal lifecycle. Normal Quit and predeclared deliberate loss are valid controls. Nonzero exit after final capture, crash, failure during Quit, late expected-loss declaration and emergency cleanup must fail; every result using the failed process is invalidated. These fixtures supply rejection evidence only.
- Inherited `phase2/rendered.menu` and `phase2/rendered.quit`: observe actual focused control names. Tab through Start → Host → Join → Quit → Profiles → Name → NewProfile → Start and reverse all seven with Shift+Tab; Down follows Start → Host → Join → Quit and Up returns via Join/Host/Start. Preserve mouse hover/press, recoverable entry failure, fresh keyboard retry, all movement checks and final ordinary keyboard Space on Quit. All sixteen inherited IDs remain selected; actual native keyboard execution waits for Task 3.
- `rendered.admission`: keep all genuine foreground focus/click/text sequences serialized across independent helpers. Prepare the two ordinary Join address controls serially with physical click then Tab and retain actual focused-control draw frames. Dispatch Enter to both owned PIDs concurrently through native window messages and require both native callback acknowledgments and exact driver records. Observe one ready contender and one Full refusal; retain capacity and duplicate-profile controls. Record `window-message` provenance and no physical-input credit. Actual desktop event feasibility and the separate physical/focus tests remain Task 3 obligations.

## Remaining separate evidence

Actual mixed-computer/mixed-OS physical LAN, hosted Linux, complete A-38/A-45 campaign/persistence, packaging, reference hardware, supported-display release work and endurance remain unexecuted separate obligations. Synthetic native events and window messages cannot supply physical-input credit. Actual native background hold feasibility and conservative rendered responsiveness are tested only after review in Task 3; an unmet limit is a blocker, never an inferred pass.

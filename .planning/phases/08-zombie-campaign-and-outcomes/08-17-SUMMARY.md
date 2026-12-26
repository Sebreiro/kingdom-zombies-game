---
phase: 08-zombie-campaign-and-outcomes
plan: "17"
subsystem: campaign-core
status: complete
tags: [portals, waves, defenders, retaliation]
requires: ["08-06", "08-14", "08-15"]
provides: [PortalDefenders.Provoke, PortalRetaliation.Commit, PortalDefenseTests, RetaliationTests]
affects: ["08-18", "08-20", "08-24", "08-31", "08-33", "08-34"]
tech-stack:
  added: []
  patterns: [rules that only add waves to the queue]
key-files:
  created:
    - src/godot-game/tests/verification/PortalDefenseTests.cs
    - src/godot-game/tests/verification/RetaliationTests.cs
  modified:
    - src/godot-game/core/campaign/waves/PortalDefenders.cs
    - src/godot-game/core/campaign/waves/PortalRetaliation.cs
decisions: []
requirements-completed: [ZOMB-05, ZOMB-06]
metrics:
  completed: 2026-12-23
actuals:
  tokens: 15900
  tasks: 3
  commits: 3
plan_head_before: f30e324e954b9a843691fabde3e66ede61e2f6aa
plan_head_after: 28f203fd67f8628a0a13d34c3ed59198429b35c4
---

# Phase 8 Plan 17: Defenders and retaliation Summary

**A damaged portal sends its own defenders two silent seconds later. A destroyed portal makes the nearest living portal of each side send a wave in the same publication. Both rules only add waves to the queue of 08-15, and the queue needed no change.**

**One older test of this phase was red because of this plan: `PortalBarrierTests.Phase08_E011_NoPortalNoBarrier`. Its setup follows the new rule now (U-43).** See "Changed test".

| Commit | Content |
| --- | --- |
| `64196aa1` | Defenders |
| `f9c8542a` | Retaliation, the tracer, E065 to E071 |
| `28f203fd` | E072 to E079, stage and source tests, how a destruction is read |

## Rules

- **Defenders:** a portal gets one wave when it has a hit with damage above 0 in this moment, still lives, and its last defense is at least 30,000 ms ago. `LastDefenseAt` is the end of the moment, and `Defenses` numbers the wave.
- **Strength of the defenders:** the count of the portal, with weights and quality of the higher of the present stage and the lowest stage of the portal.
- **"Destroyed in this moment":** the portal has no `DestroyedAt` in `frame.Moment.Campaign`, which is the start of the moment, and has one in `frame.Campaign`. The time is never compared with now.
- **Sources:** `NearestPortals.Of` is asked once, after all destruction of the moment.
- **Trigger numbers of joint events:** first all defense waves in the order of the portal ID. Then the retaliation waves in the order of the destroyed portal, and for each the source, both by ID.
- **A retaliation ID that already exists** is skipped. In play this never happens. A changed save can hold one.
- **Silence:** no event, notice or public row. The comments of both classes say that this is intended.
- An unknown portal in a hit is ignored. No ID is parsed.

## Changed test

`PortalBarrierTests.Phase08_E011_NoPortalNoBarrier` (from 08-14) let `survivor-02` destroy six portals, one each second, and it stayed at the place of the last blow. Now the destroyed portals call zombies. At the third portal a zombie comes near, the warrior defends itself, and its next blow answers `Cooldown`. A temporary probe showed this: after the third second the activity is `Defending` and the next attack is possible 700 ms later.

- The rule is right, and only the setup of the test did not expect zombies. Decision U-43 allows the change.
- **The change:** another survivor strikes each portal, `survivor-02` to `survivor-07`. Every check of the test is the same. It is in its own commit `test(08-17): let a different survivor strike each portal`, after the commits of the plan. All 48 tests of the class pass.

## Checks

Debug, on `28f203fd`.

| Check | Result |
| --- | --- |
| `PortalDefenseTests`, `RetaliationTests` | 17 and 11 passed |
| `RegularWaveTests`, `ReleaseQueueTests`, `CampaignRootTests` | Passed, not edited |
| `PortalBarrierTests` | 47 passed, 1 failed; 48 passed after the change above |
| 91 classes that use a session, a root or tables, in one process | 1,337 tests, 1,332 passed, **5 failed**: the four of U-40 and the test above, which passes since its change |
| Digests of `CampaignCostTests`, full worlds | All 20 equal the list in `08-12-SUMMARY.md` |
| `basic.strict-build` | Passed |
| `basic.repository` | Passed, with this summary in the index |

- **Slowest new tests:** `Defense_DuringGraceAndNight_Works` with 0.97 s and E076 with 0.83 s. All others need 0.5 s or less.
- **17 changes that break a rule, one at a time, then restored.** Each time a test failed. Defenders: the exact cooldown; damage 0; a destroyed portal; no lowest stage; only the lowest stage; the delay; the stored time; a hit on another portal. Retaliation: portals destroyed before; the time instead of the start of the moment; the order of the sources; the existing ID; ready at once; the count and the stage; sources before the destruction. Also the order of both rules in `Settle`. Three of them ran again after the last change of the rule.
- Not broken on purpose: the silence (E079). It would need a new event kind.
- Not run: `ArchitectureRuleTests`, `NamespaceRuleTests`, `check.cjs --pr`, whole groups, any window. The step cost was not measured. Without a hit and without a destruction both rules return at once.

## Deviations from Plan

1. **The start of the moment instead of the last root.** The plan reads the destruction from `frame.Moment.Previous.Campaign`. `ReleaseQueueTests.Release_ForgedWaves_EndWithoutAnError` hands in a campaign with a portal that is already destroyed and expects no new wave, and the plan wants that class to pass without an edit. In play both ways are equal, because no caller of `TryPublish` changes a portal and only `PortalDamage.Apply` destroys one.
2. **Commits.** The tracer needs both rules, so its test class came with the retaliation. The tests of tasks 1 and 2 are in one commit with it. The rules passed the edge tests of tasks 2 and 3 without a repair. The changes that break a rule show that the tests can fail.
3. **E068** gets its 40 living defenders from a real wave of 40 and not from an edited snapshot.
4. **E070** uses twelve real blows in one session and a hand-built moment with eleven hits.

No defect was found in 08-14 or 08-15.

## For later plans

- **08-18, 08-19, 08-20, 08-31, 08-34:** each real blow on a portal calls zombies now, also in tests that only want damage. Two seconds later they are at the portal, and a warrior without a player fights them by itself. `PortalDefenseTests.Blow` lets a survivor strike once and takes it home again.
- **08-20:** the last destruction leaves no wave. `Phase08_E074` proves it with a real blow.
- **08-31:** a fixture must add a `PortalHit`. A campaign that is handed in with a destroyed portal gives no retaliation.
- **08-33:** the check of `Defenses` from U-32 is needed. With a waiting wave whose number is above `Defenses`, a later defense can get the same ID, and that run cannot be restored any more. `Defenses` also needs an upper limit, because the highest `int` makes the next defense throw.
- `PortalDefenseTests` has `Hit`, `Moment`, `Struck` (one step by hand with hits), `Blow`, `Portal`, `Sent`, `Strength`, `Weights` and `Restored` for other classes.

## Known Stubs

None. There is no new security surface outside the plan's threat model.

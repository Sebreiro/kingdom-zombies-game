---
phase: 07-camp-economy-and-development
plan: "06"
subsystem: core
tags: [csharp, camp, economy, payment, sale, minting, tier-1]

requires:
  - phase: 07-camp-economy-and-development
    provides: "07-01 receipt-fenced ApplyCampAction, RunCampActions.Submit router and eligibility rows; 07-02 Camp.Jobs.MoneyItemId and Camp.Food.SalePrices"
provides:
  - "RunCampPayment: CarriedMoney, Funds, Spend and Charge, the single payment entry for every paid camp handler"
  - "RunStash: StashQuantity (direct stash stock), RemoveFromStash, TakeInIdOrder, and the C-09 minting helpers DepositNew, PlaceNewCarried and EquipNew"
  - "camp-sell handler with the strict {Food, Quantity, UnitPrice} request, AtMainBuilding presence rule and per-food sale eligibility rows"
affects: [07-05, 07-07, 07-16, 07-17, 07-18, 07-20, 07-21, 07-26, 07-29]

actuals:
  tokens: 20600
  tasks: 3
  commits: 3
plan_head_before: 5a685d3654fdd04a314c2d405933d85af7d0d183
plan_head_after: 9076074b020962d3919ecd21d71a8284ef4c1ada

tech-stack:
  added: []
  patterns:
    - "Paid handlers run their own checks first and call RunCampPayment.Charge last over their Prepared result"
    - "Minting helpers return a candidate RunInventory or null and never publish; ValidInventory decides at commit"

key-files:
  created:
    - src/godot-game/core/RunCampPayment.cs
    - src/godot-game/tests/verification/Phase07SaleTests.cs
    - src/godot-game/tests/verification/Phase07PaymentTests.cs
    - src/godot-game/tests/verification/Phase07MintingTests.cs
  modified:
    - src/godot-game/core/RunStash.cs
    - src/godot-game/core/RunCampActions.Economy.cs
    - src/godot-game/tests/verification/Phase07CampSeamTests.cs

key-decisions:
  - "Stash stock is the sum over items located directly in a RunInventory.StashCell; food inside a container stored in the stash is not sellable stock (07-05, 07-18, 07-26 count the same way)"
  - "A sale is judged only against submitted food, quantity and unit price versus current reach, configured price and direct stash stock (D-14); the inventory view fence is never read"
  - "RunStash.TakeInIdOrder is the one ID-order draw used by both RemoveFromStash and RunCampPayment.Spend (whole stacks removed, last reduced in place)"

patterns-established:
  - "Charge returns a non-Accepted or candidate-less preparation unchanged, so a rejected command is never charged"

requirements-completed: [ECON-01, ECON-02]

duration: 17min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 06: Physical Payments and Stash Food Sales Summary

**Players sell actual direct stash food at the main building for exact physical IT-01 proceeds minted into the stash, judged against the quantity and unit price they saw (D-14). Every paid camp handler now has one payment entry, `RunCampPayment.Charge`, which spends exact integer prices only from the lease-resolved survivor's carried money in item-ID order and leaves change in the original stack.**

## Performance

- **Duration:** about 17 min (12:16Z to 12:33Z, 2026-12-01)
- **Tasks:** 3 of 3
- **Files:** 4 created, 3 modified (1357 insertions, 14 deletions)

## Accomplishments

- **Task 1, tracer (f27b94c):** `RunStash.StashQuantity`, `RemoveFromStash`, `TakeInIdOrder` and `DepositNew`; the `Sell` handler with `SellData`, `SaleTerms` and `SaleCandidate`; `AtMainBuilding`; the scoped seam-test edit; the sale tracer and E019, E021, E022 and E024. The tracer gate re-ran the automated verify commands and they passed before expansion.
- **Task 2 (e8f2971):** `RunCampPayment` and `Phase07PaymentTests` with E012 to E018, the B-10 HUD equality proof and the no-charge proof.
- **Task 3 (9076074):** `SaleEligibility` rows, `RunStash.PlaceNewCarried` and `EquipNew`, E020, E023, E025, the eligibility proof and `Phase07MintingTests`.

## Final names and signatures

- **RunCampPayment** (`internal static class`, core/RunCampPayment.cs):
  - `long CarriedMoney(RunInventory inventory, RunDefinitions definitions, string survivorId)`: checked sum over `inventory.CarriedBy(survivorId)` items whose DefinitionId equals `definitions.Camp.Jobs.MoneyItemId` ordinally.
  - `RunCamp.Status Funds(RunInventory inventory, RunDefinitions definitions, string survivorId, int price)`: InvalidAction for price below 1, InsufficientMoney when short, otherwise Accepted.
  - `RunInventory? Spend(RunInventory inventory, RunDefinitions definitions, string survivorId, int price)`: null unless Funds is Accepted; otherwise draws the payer's carried money stacks in ascending ID order.
  - `RunCamp.Prepared Charge(FoundationSession.RunPublication current, RunPopulation.Survivor payer, int price, RunCamp.Prepared prepared)`: returns `prepared` unchanged unless it is Accepted with a candidate; spends from the candidate inventory (or `current.Inventory`); on shortfall returns `Prepared(<Funds status>, null)`; on success keeps the candidate's population and world, swaps in the paid inventory and appends `Payment` with the payer's ID.
- **RunStash** (delivered members unchanged):
  - `int StashQuantity(RunInventory inventory, string definitionId)`
  - `RunInventory? RemoveFromStash(RunInventory inventory, string definitionId, int quantity)`
  - `RunInventory? TakeInIdOrder(RunInventory inventory, IEnumerable<RunInventory.Item> sources, int quantity)` (added, see Deviations)
  - `RunInventory? DepositNew(RunInventory inventory, RunDefinitions definitions, string definitionId, int quantity)`
  - `RunInventory? PlaceNewCarried(RunInventory inventory, RunDefinitions definitions, RunPopulation population, string survivorId, string definitionId, int quantity)`
  - `RunInventory? EquipNew(RunInventory inventory, RunDefinitions definitions, RunPopulation population, string survivorId, string slot, string definitionId)`
- **RunCampActions** (Economy partial): `internal static bool AtMainBuilding(FoundationSession.RunPublication root, RunPopulation.Survivor survivor)`; private `Sell`, `SaleTerms`, `SaleCandidate`, `SaleEligibility`, `SaleStatus` and `SellData`. `Recruit`, `ChangeRole` and the camp-recruit and camp-role rows are untouched for 07-07.
- **Wire request `camp-sell`:** exactly `{"Food": string, "Quantity": number, "UnitPrice": integer}`. Check order: strict parse (missing, extra, duplicate or mistyped member is InvalidAction), `RunCamp.ValidId(Food)` (InvalidAction), `AtMainBuilding` (OutOfReach), sale food (NotEligible), whole quantity 1 to `int.MaxValue` (InvalidQuantity), configured unit price and direct stash stock (StaleQuote), checked proceeds (overflow is InvalidAction), removal and minting (null is Rejected). Accepted appends one `SaleProceeds` with the seller's ID.
- **Eligibility rows:** `EconomyEligibility` returns camp-recruit Unavailable, camp-role Unavailable, then one `camp-sell` row per `SalePrices` key in ordinal order (IT-08 price 1, IT-09 price 2, IT-10 price 4). Status: OutOfReach for every row when away (checked first, so no stock is revealed), NotEligible at zero direct stock (D-13), otherwise Accepted. Rows carry no stock count.

## Stash-stock definition (for 07-05, 07-18 and 07-26)

Stash stock is the checked sum of Quantity over items whose `Location` is a `RunInventory.StashCell` and whose DefinitionId matches ordinally. These are the same placements `Deposit` merges into and `FindStashCell` fills. Food inside a container stored in the stash belongs to that container and is not sellable until moved out. 07-05's private `RunProjections.StashStock` fallback uses this exact rule; per the orchestrator note, this plan did not edit `RunProjections.Camp.cs`, and 07-26/07-29 fold the fallback into `RunStash.StashQuantity` (WINDOWS.md entry 39).

## Scoped edit to Phase07CampSeamTests

`Sell` now parses its request, so 07-01's "every kind submits as Unavailable" assertions no longer hold for camp-sell (`{}` is now InvalidAction). The edit adds a private `StubKinds` property (`RunCamp.ActionKinds` without camp-sell). `CampSeam_EveryActionKind_ReportsUnavailableWithoutEffect` loops over `StubKinds`, `CampSeam_Eligibilities_ListEveryKindUnavailable` asserts Unavailable rows only for `StubKinds`, and `CampSeam_InvalidSubmissions_RecordNothing` uses camp-repair as its sample kind. Nothing else changed and the class still has no edge methods. The file is in no other wave-2 plan's row, so wave disjointness holds. 07-07 removes camp-recruit and camp-role from `StubKinds` the same way.

## Plan-close verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `node src/godot-game/tools/workspace-cleanup.cjs` | 9076074 | n/a | 121.2 GiB on the checkout drive, 12.9 GiB on the profile drive |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | 9076074b020962d3919ecd21d71a8284ef4c1ada | `8f4abadc-b556-4389-a860-37c88f4aa2be` | exit 0, clean tree. PASS 4/4: basic.strict-build, basic.repository, basic.pure and basic.headless pass. `failures` empty |
| Task 3 partial edge census (`node -e ... edge-check.cjs 7`) | 9076074 | n/a | exit 0. E012 to E025 discovered; no unexpected or duplicate Phase 7 edge |

Per-task cadence:

- `check.cjs --case basic.strict-build` exited 0 after every task (final pass invocation `61072520-1bc6-405e-b6be-fb76fffc37e3` before the Task 3 commit).
- With `PHASE1_ROOT` set to the worktree root, the test DLL with `--filter-class`:
  - `*Phase07SaleTests`: 5/5 after Task 1, 9/9 after Task 3.
  - `*Phase07CampSeamTests`: 21/21.
  - `*Phase07PaymentTests`: 9/9.
  - `*Phase07MintingTests`: 5/5.
  - `*Phase06StashTests`: 9/9 after Tasks 1 and 3.
  - `*Phase07*`: 91/91 after Task 3.
- Nothing failed or was skipped. No game window opened. No rendered group, rule suite, full census or binding chain ran.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Shared correctness] One ID-order draw helper**
- **Found during:** Task 2.
- **Issue:** `RemoveFromStash` and `Spend` need the same "whole stacks in ascending ID order, reduce the last in place" walk. Two copies could drift apart.
- **Fix:** `RunStash.TakeInIdOrder(inventory, sources, quantity)` is internal and used by both. It never creates, splits off or merges an item, and it keeps NextItemId and StashPageCount.
- **Files modified:** RunStash.cs, RunCampPayment.cs.
- **Commits:** f27b94c, e8f2971.

**2. [Rule 1 - Correctness] Charge never reports Accepted without a candidate**
- If `Funds` were Accepted while `Spend` returned null, `Charge` maps the result to Rejected rather than an Accepted status with no candidate. The path is unreachable today; the guard keeps the no-effect-without-payment rule explicit.

**3. [Rule 3 - Blocking] Analyzer-driven shapes**
- Summaries were shortened to the 120-column limit.
- `SaleStatus` was split out for wrapped-argument indentation.
- `StubKinds` is a private property placed after the internal helpers, as member ordering requires.
- Ordinal comparers and explicit null-free patterns are used in tests.
- The 129-character food ID is built with `PadRight`.

**4. Test-scope additions**
- E023 also covers a null Food (InvalidAction).
- E016 also proves `Spend` directly for prices 1, 37, 100, 101, 236 and 237, with no non-positive quantity left, and shows that 238 returns null.
- `EquipNew_OccupiedWrongOrDeadTarget_ReturnsNull` also covers an unknown definition and a dead survivor at an empty boots slot.

### TDD note

The tasks carry `tdd="true"` on an `execute` plan. As in 07-01 and 07-05, each task's tests were written with its implementation and committed in the same task commit. The hooked strict build rejects test code that does not compile, so there is no separate RED commit. This is recorded in `.planning/WINDOWS.md` as a deviation (entry 41).

## Known Stubs

None added. `Recruit`, `ChangeRole` and the camp-recruit and camp-role eligibility rows stay as 07-01's stubs, which 07-07 owns. The 07-01 `Sell` stub and the camp-sell Unavailable row are resolved here.

## Threat surface

The plan's threat model covers every new surface:

- **T-07-26:** strict terms.
- **T-07-27:** the lease payer only.
- **T-07-28:** the receipt fence, proven by E017 and E024.
- **T-07-29:** checked arithmetic and null on overflow.
- **T-07-30:** OutOfReach checked first for every row and in `Sell`.

No other endpoint, file access or trust boundary was added.

## Hand-offs

- **07-07:** use `RunCampPayment.Charge` last in Recruit and ChangeRole. Use `AtMainBuilding` for recruit and target presence, and `RunStash.EquipNew` per outfit item with the item's own slot. Remove camp-recruit and camp-role from `Phase07CampSeamTests.StubKinds`.
- **07-16:** `RunStash.PlaceNewCarried` for gathered food. It is all-or-nothing and returns null for a dead survivor or when there is not enough room.
- **07-17, 07-20, 07-21:** charge through `RunCampPayment.Charge`, and use `Funds` for the eligibility reason.
- **07-26 / 07-29:** fold `RunProjections.StashStock` into `RunStash.StashQuantity`.

## Cleanup

Results were recorded above first. Then `node src/godot-game/tools/workspace-cleanup.cjs --apply --path .local/runs/game-tests/8f4abadc-b556-4389-a860-37c88f4aa2be/basic.headless/12ee3d17-c84d-44a3-99ba-585879bad00a/imported-game` deleted the only bulky payload. All reports and the strict-build runs stay until the phase ends.

## How to reproduce

From the worktree root `D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development` at 9076074, with `PHASE1_ROOT` set to that root for the DLL runs:

```
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07SaleTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07PaymentTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07MintingTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampSeamTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase06StashTests
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/edge-check.cjs 7
```

## Self-Check: PASSED

All four created files exist. Commits f27b94c, e8f2971 and 9076074 are on HEAD.

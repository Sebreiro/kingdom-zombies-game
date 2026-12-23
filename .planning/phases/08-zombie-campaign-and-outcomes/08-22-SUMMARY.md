---
phase: 08-zombie-campaign-and-outcomes
plan: "22"
subsystem: campaign-core
status: complete
tags: [rally, squads, recall, return, camp-actions]
requires: ["08-06", "08-14", "08-19", "08-20"]
provides: [AssaultProgress.Return, "working camp-recall", RallyState, RallyOffer.State, RallyOffer.Target, RallyOffer.Out, RallyOffer.OnTheWay]
affects: ["08-23", "08-24", "08-29", "08-33", "08-36", "08-37"]
tech-stack:
  added: []
  patterns: [one method that starts a return, for a recall and for a destroyed portal]
key-files:
  created:
    - src/godot-game/core/campaign/army/RallyState.cs
    - src/godot-game/tests/verification/AssaultReturnTests.cs
  modified:
    - src/godot-game/core/campaign/army/AssaultDuty.cs
    - src/godot-game/core/campaign/army/AssaultProgress.cs
    - src/godot-game/core/campaign/army/RallyActions.cs
    - src/godot-game/core/campaign/army/RallyOffer.cs
    - src/godot-game/tests/verification/RallyOrderTests.cs
decisions: []
requirements-completed: [ARMY-03]
metrics:
  completed: 2026-12-23
actuals:
  tokens: 16200
  tasks: 3
  commits: 4
plan_head_before: f7d6a84f0b77186251e42224e3965a3a503fc041
plan_head_after: e7533d25ef429adf767d62afb7acf2533b725911
---

# Phase 8 Plan 22: Recall, success and way home of a squad Summary

**A squad turns back once: after a free recall at its rally, or when its portal is destroyed by anybody. It walks home, and its side can send again in the publication in which the last living member is back.**

| Commit | Content |
| --- | --- |
| `d3746749` | `RallyOrderTests`: a working recall instead of the stub, shared helpers |
| `da4804a6` | Task 1: recall, way home, end of an order, new members of the offer |
| `be6e9dfa` | Task 2: a destroyed portal turns the squad back |
| `e7533d25` | Task 3: arrivals, losses, border (tests only) |

At `d3746749` two tests of `RallyOrderTests` are red. They are green from `da4804a6` on.

## Rules

- **Start of a return:** `AssaultProgress.Return(campaign, orderId)`. It is the only place that writes the phase. A returning or unknown order gives the same campaign.
- **Causes:** a recall, and a portal of an outbound order with `DestroyedAt`. `Settle` checks this in the moment of the damage, so it covers success, a destruction by somebody else and a target that is gone on the approach.
- **Order in `Settle`:** losses, destroyed portals, arrivals, then `Idle` for everybody without an order.
- **Back:** not `Defending`, and contact X at or inside the present `RunWorld.CampBorders` of the own side. Only the border of the own side counts, as task 3 says.
- **End:** all members are back, or nobody is left. A member that is back early waits at the post with `AssaultReturning`.
- **Way home:** to `SideAllocation.Post` of the side, with the 3 u reach of the guard duty. `TargetId` is the ID of the guarded wall, or null without a wall.

**Answers of `camp-recall`, in this order**

| Answer | When |
| --- | --- |
| `InvalidAction` | Wrong form or a name that is no rally |
| `NotEligible` | Run without a camp |
| `OutOfReach` | More than 3 u from the rally in the request |
| `SquadReturning` | No order on this side, another order ID, or a returning order |
| `Accepted` | Outbound order of this side. The candidate has only the changed campaign |

The row `camp-recall` has price 0. It is `Accepted` for an outbound order and `SquadReturning` for everything else, also without an order.

**Members of `RallyOffer`**

```csharp
string Id; SiteSide Side; long X; int Stationed; int Ready; int Needed; int Price; ImmutableArray<string> Squad;
int Melee; int Archers; int Unarmed; string? Next; AssaultOrder? Order; CampActionStatus Status;
// new, all read from Order
RallyState State;   // None, Out, Returning
string? Target;     // portal of the current order
int Out;            // members of an outbound order, else 0
int OnTheWay;       // members of a returning order, else 0; also the ones that wait at the post
```

`RunCampPolicy.cs` and `UpkeepDuty.cs` needed no change. Their rules for members already hold on the way home, and tests prove it: with a rule broken for returning members, food trips, arrow trips and the walk past a far zombie each fail a test.

## Changed tests

`RallyOrderTests` was created on this branch by 08-19 (U-43, and the plan names it).

| Test | Change |
| --- | --- |
| `Recall_BeforeSquadsCanReturn_AnswersOnly` | Now `Recall_WrongRallyOrOrder_ChangesNothing`. The first request has another order ID and answers `SquadReturning` instead of `Unavailable`. The other checks are the same |
| `Rows_AtTheRally_ReachThePrivateScope` | The recall row without an order is `SquadReturning` instead of `Unavailable` |
| Helpers `Marching`, `Fallen`, `Slay`, `Vanish`, `Fact`, `Offer`, `Ids` | Internal now, moved without a change. `Recall` has a default rally and takes a controller |

No test of `dev` changed. `CampSeamTests` passes without an edit.

## Checks

Debug, on the code of `e7533d25`.

| Check | Result |
| --- | --- |
| `basic.strict-build`, `basic.repository` | Passed, 2 of 2 |
| `AssaultReturnTests` | 36 passed. The slowest test takes 0.73 s; 34 of them took 4.5 s together |
| Class list of task 3, 8 classes | 226 passed in 12.4 s |
| 94 classes that use a session, a root or tables, in one process | 1,488 tests, 1,484 passed, **4 failed: exactly the four of U-40** |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests` | 19 passed, 5 min 16 s |
| `CampaignCostTests`, short form of Tier 1 | 36 passed |
| `CampaignCostTests`, full worlds | 36 passed, all 20 digests equal the present list (08-12 with the two values of 08-21) |

- **25 changes that break a rule, one at a time, then restored.** In the end a test failed for each. Four passed at first: a destroyed portal of the other side, the row of a returning squad, the wrong post, and the zombie far ahead. `e7533d25` has the checks for them.
- **Not run:** `basic.pure`, `check.cjs --pr`, whole groups, the headless cases, any window. The step cost with a squad on its way was not measured.

## Deviations from Plan

1. **A new file `RallyState.cs`.** The plan names the values of `State` but no type. The file list in `08-PLAN-OUTLINE.md` has it now.
2. **Four commits instead of three.** The change of `RallyOrderTests` is its own commit (U-43).
3. The full way out and back stays with 08-36, as planned. The tracer walks 28 u home.

No package was installed, and there is no new security surface outside the plan's threat model.

## For later plans

- **08-24, 08-29, 08-36, 08-37:** when all members are still inside the border, a recall ends the order in its own publication. `State` goes from `Out` to `None` and is never `Returning`. The 25 money is gone, as the rule "no refund" says. A scenario that wants to see `Returning` must wait until a member is outside.
- **08-24:** `Out` and `OnTheWay` count the member list. In a published root it has no dead and no controlled member.
- **08-23:** measure the step also with a squad on its way (still open from 08-19).
- **Respawn:** when a respawn takes the last member that is outside, the order ends in the next publication, as the plan says.
- **Not tested:** a left member that ends a fight beyond the right border counts as back. This comes from the rule of task 3; it needs a chase through the whole camp.
- **Test helpers, private:** `AssaultReturnTests` has `Cause`, `Strike` and `Shoot` for a destroyed portal.

## Known Stubs

None. The stub of 08-19 is gone.

## Self-Check: PASSED

All files above exist, and the commits are in the branch.

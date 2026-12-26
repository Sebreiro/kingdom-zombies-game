---
phase: 08-zombie-campaign-and-outcomes
plan: "19"
subsystem: campaign-core
status: complete
tags: [rally, squads, payment, siege, camp-actions]
requires: ["08-06", "08-11", "08-12", "08-14", "08-17", "08-18"]
provides: [RallyOffer.For, RallyActions, AssaultDuty, AssaultProgress.OrderOf, AssaultProgress.ReleaseControlled, camp-assault, camp-recall]
affects: ["08-22", "08-24", "08-29", "08-33", "08-37"]
tech-stack:
  added: []
  patterns: [one offer that the row, the command and the public row read, membership of an order asked from the order and never from the activity]
key-files:
  created:
    - src/godot-game/core/campaign/army/RallyOffer.cs
    - src/godot-game/core/campaign/army/RallyActions.cs
    - src/godot-game/core/campaign/army/AssaultDuty.cs
    - src/godot-game/tests/verification/RallyOrderTests.cs
  modified:
    - src/godot-game/core/campaign/army/AssaultProgress.cs
    - src/godot-game/core/camp/RunCamp.cs
    - src/godot-game/core/camp/RunCampPolicy.cs
    - src/godot-game/core/camp/CampActionPhase.cs
    - src/godot-game/core/camp/CampActionStatus.cs
    - src/godot-game/core/camp/actions/RunCampActions.cs
    - src/godot-game/core/camp/duty/UpkeepDuty.cs
    - src/godot-game/core/camp/people/CampActivityKind.cs
    - src/godot-game/core/projections/RunActionDispatch.cs
    - src/godot-game/game/foundation/camp/FoundationCampProtocol.cs
    - src/godot-game/game/foundation/camp/CampRosterReader.cs
    - src/godot-game/tests/verification/CampTabTests.cs
    - src/godot-game/tests/verification/CampSeamTests.cs
    - src/godot-game/tests/verification/CampAttachmentTests.cs
decisions: []
requirements-completed: [ARMY-02]
metrics:
  completed: 2026-12-23
actuals:
  tokens: 29700
  tasks: 4
  commits: 6
plan_head_before: 943fca32ca7331aa750ff8e572f4ef0a595e8dcc
plan_head_after: 77795d9ad6153a85a8ed2cf5d49c21cf50092887
---

# Phase 8 Plan 19: Paid squads that attack a portal Summary

**A player at a rally pays 25 carried money, and eight warriors of that side walk to the next known portal and fight there, also without arrows. The payment, the choice of the squad and the start of the order are one publication. A refused send costs nothing.**

| Commit | Content |
| --- | --- |
| `619e877b` | Task 1: offer, both actions, all shared lists, members that leave |
| `99664a8f` | Task 2: E101 to E107, one row for each refusal, choice of the squad |
| `371aaa3b` | Task 3: the march, the siege, food and arrows of a member |
| `eac9a426` | Task 4: restore, two sides, private view |
| `e288251c`, `77795d9a` | Two checks that were missing: the shot from 16,000, and an injured warrior when one kind is short |

## Signatures

```csharp
// RallyOffer: internal sealed record
string Id; SiteSide Side; long X; int Stationed; int Ready; int Needed; int Price; ImmutableArray<string> Squad;
int Melee; int Archers; int Unarmed; string? Next; AssaultOrder? Order; CampActionStatus Status;
const string LeftId = "left.rally", RightId = "right.rally";
static SiteSide? SideOf(string id)
static long PlaceOf(RunPublication root, SiteSide side)
static RallyOffer? For(RunPublication root, SiteSide side)
// RallyActions
static PreparedCampAction Assault(RunPublication current, RunSurvivor actor, JsonElement request)
static PreparedCampAction Recall(RunPublication current, RunSurvivor actor, JsonElement request)
static ImmutableArray<CampActionEligibility> Eligibility(RunPublication root, RunSurvivor actor)
// AssaultDuty
static CampPolicyOutcome? Decide(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
static CampBundle Act(RunPublication root, CampInterval interval)
// AssaultProgress
static CampaignFrame Settle(CampaignFrame frame)
static RunCampaign ReleaseControlled(RunCampaign campaign, RunPopulation population)
static AssaultOrder? OrderOf(RunCampaign? campaign, string survivorId)
static CampActivity Record(string survivorId, CampActivity? activity, CampActivityKind kind, string? targetId)
```

## Rules

- **Requests:** `{Rally, Price, Target}` and `{Rally, Order}`. `Target` must be there, and it can be null.
- **Order of the answers:** `InvalidAction`, `NotEligible` (no camp), `OutOfReach`, `SquadReturning`, `SquadOut`, `StaleQuote`, `NoTarget`, `NotEnoughReady`, `InsufficientMoney`. With an order on the side the terms are not compared.
- **An unknown portal stays secret:** `Next` is null while the next portal is unexplored. A guessed ID answers `StaleQuote`, like every wrong target.
- **Ready** is a stationed warrior without a player, not `Defending`, and without an open job change.
- **`Stationed` still counts a warrior with a player.** `Ready` does not.
- **Order ID:** `assault.left.N` or `assault.right.N`, with N from `RunCampaign.LastOrder`. Both sides share the counter.
- **Eating:** a carried meal is eaten in the step of the decision, so the published root shows `Idle` once and not `Eating`.

## Both calls of ReleaseControlled

`Member_TakenOverByRespawn_LeavesInOnePublication` has four cases: by command or by step, with eight members or with one.

- **`TryPublish`:** without the call, exactly the two command cases fail.
- **`FinishStep`:** without the call, exactly the two step cases fail.
- **Can a step give a member to a waiting player?** From reading the code: not in normal play. A request waits only when no survivor is free, and the command that frees one assigns it in the same publication. A saved run can have a waiting row beside free survivors, and the restore accepts it. The test uses such a changed save.

`SessionRevisions.cs` is unchanged; both breaks were restored.

## Changed tests

| Test file | Change | Allowed by |
| --- | --- | --- |
| `CampTabTests` | 19 activities become 21, with two more rows | U-15 |
| `CampAttachmentTests` | 8 action kinds become 10 | U-23 |
| `CampSeamTests` | 8 action kinds become 10, with two more request rows | U-23 |

`CampWireTests` and `CampRosterWording.cs` needed no change. No count of all rows failed, so there is no new decision entry.

## Checks

Debug build. The code under `core` and `game` is the same from `371aaa3b` on; later commits change only `RallyOrderTests.cs`.

| Check | Revision | Result |
| --- | --- | --- |
| `RallyOrderTests` | `77795d9a` | 46 passed in 5.6 s, the slowest test 0.75 s (measured on `e288251c`) |
| Class lists of task 3 and task 4 in one process, 20 classes | `e288251c` | 396 tests, 394 passed, 2 failed: both are in U-40 |
| 89 classes that use a session, a root or tables, in one process | `eac9a426` | 1,362 tests, 1,358 passed, 4 failed: exactly the four of U-40 |
| `ArchitectureRuleTests`, `NamespaceRuleTests` | `eac9a426` | 18 passed |
| `CampaignCostTests`, short form of Tier 1 | `eac9a426` | 36 passed |
| `CampaignCostTests`, full worlds | `eac9a426` | 36 passed, all 20 digests equal the list in `08-12-SUMMARY.md` |
| `basic.strict-build` | `77795d9a` | Passed, also after each task |
| `basic.repository` | the tree of `eac9a426`, and again with this summary | Passed |

- **Commands:** `check.cjs --case ...` for the two basic cases, and the verification DLL with `--filter-class` for the classes.
- **Rules broken one at a time, then restored:** 16 breaks (payment, reach, terms, unexplored portal, empty order, reach of the rows, mix, healthy before injured, food, restocking, weapon, night, attack, firing range, both calls above). A test failed for each. "Healthy before injured" passed at first; `77795d9a` adds the check.
- **Not run:** the whole suite, a whole tier, `basic.pure`, headless cases, any window. The step cost with a squad on its way was not measured.

## Deviations from Plan

1. **Six commits instead of four.** Two small test commits close gaps that I found at the end.
2. **Portal damage of an arrow is 22, not 10.** This is no change of a rule, only a wrong number in my first draft of the test.

No package was installed, and there is no new security surface outside the plan's threat model.

## For later plans

- **08-22:** when the target of an order is destroyed, the squad keeps its order, walks to the old place and does not attack. `AssaultDuty.Act` already skips orders that are not `Outbound`, but `Decide` treats every order as outbound. `AssaultReturning` is already free from the night rule in `RunCampPolicy.Apply`, and `AssaultProgress.Settle` already makes a survivor idle that has this activity without an order.
- **08-24:** the public row can read `RallyOffer.For`. It gives null for a run without a camp.
- **Tests:** `RallyOrderTests.Muster`, `Mixed`, `Ready`, `Send`, `Submit` and `Recall` are internal and can be used again.

## Known Stubs

| Stub | File | Until |
| --- | --- | --- |
| `camp-recall` answers `Unavailable` in reach and changes nothing | `RallyActions.Recall` and `Eligibility` | 08-22, as the plan says |

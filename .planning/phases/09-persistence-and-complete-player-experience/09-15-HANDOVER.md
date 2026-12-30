# Handover of plan 09-15

Tasks 1 and 2 are done. Tasks 3 and 4 are open. Nothing is half finished: the tree is clean and builds.

START of the plan is `7ff1e3f4`. The commit ledger is `<git dir>/gsd-plan-head-before-09-15`.

## Done

| Task | Commit | What works |
| --- | --- | --- |
| 1 | `c41b2639` | The host sends its 16 rule files behind the baseline. The guest checks them with `WithRules` and only then sends its `ack`. `RootResources.Rules`, `.Facts` and `.Names` follow the run |
| 2 | `b9b623b8` | `CampBuildingLoader`, `CampSiteFlow`, `SplashView`, `GameSound` and `FoundationAppearanceAssets` read through `RootResources.Rules` |

## Checks that really ran on `b9b623b8`

| Check | Result |
| --- | --- |
| `basic.strict-build` | passed |
| `persistence.headless.battle` | passed, 2 min 24 s |
| `persistence.headless.lan.host`, `.join` | passed, 1 min 49 s together |
| `campaign.headless.lan.outcomes`, `persistence.headless.lan.return` | passed, 2 min 42 s together. The new record names are no hidden facts |
| `campaign.headless.lan.waves`, `lan-checks.network.discovery-profile`, `lan-checks.network.lifecycle` | passed, 3 min 9 s together |
| `FoundationRunnerTests`, `SavedDaysTests`, `OldLayoutTests`, `OldLayoutItemTests`, `HandSaveTests` | 45 passed |
| `DocumentPartsTests`, `RuleSourceTests`, `CampSitePanelTests`, `HubResourceRetentionTests` | 69 passed |

The two long class lists of Task 1 ran before the last correction of two tests, on the code of `c41b2639`: 196 tests with one failure and 533 tests with two. The failures were `DocumentPartsTests.Host_ReceivesAPart_CountsIt` (the new test compared a number that rises in each update) and `RunPublicReadTests.LateGuest_InAFullCamp_StartsWithACompleteState` (it took the lowest revision of all messages, and a part has none). Both classes were repaired and passed, 34 tests. The lists were not run again as a whole. The two lists did not run on `b9b623b8`.

## Rows still owed

Run them once on the last code commit, when `hold-rows` is gone:

- All active `persistence.headless.*` rows with the new `persistence.headless.lan.loss`.
- `campaign.headless.lan.waves`, `campaign.headless.lan.outcomes`, `camp.headless.lan.races`, `survivors.headless.lan-privacy`. There are no rows `survivors.headless.lan.join` and `.lan.stash`. `lan-privacy` is the only LAN row of `survivors.headless`.
- `lan-checks.network.discovery-profile` after Task 3 and `lan-checks.network.lifecycle` after Task 4.
- `basic.repository`, one Release build when code stands inside `#if DEBUG`.
- Unit classes: all touched ones, `StatePaceTests`, `HostSilenceTests`, `FoundationRunnerTests`, `SavedDaysTests`, `OldLayoutTests`, `OldLayoutItemTests`, `HandSaveTests`.

## Notes for the summary

- Tests that hand on a join by hand and were repaired: `FoundationLanAuthorityTests.CheckDeliveryModes`, `FoundationLanProtocolTests.CheckActorTime`, `FoundationServiceSubstitutionProof.ReadyAndMove`, `RunPublicReadTests.LateGuest_InAFullCamp_StartsWithACompleteState`. New helpers: `RulesRoom`, `DocumentPartsTests.HandOn` and `.Crafted`.
- Deviations: `Rules.Use` and `Drop` stand in `RunStage` and not in `RunFlow` (U-81), so the key link of the plan points to `RunStage`. A wrong part passes the message check on purpose (U-82). The parsers of names and numbers are in the new `inventory/InventoryRules.cs`, because `InventoryDocuments` is not part of the test project. `RunDocuments.Embedded` is public now, because the guest needs the base object. The codes `INVENTORY_METADATA_READ`, `RUN_APPEARANCE_RESOURCE_READ` and `CAMPAIGN_ZOMBIES_READ` are gone; a file that ends early now gives the size code.
- The plan says protocol 9. It is 10 (U-79) and did not change.
- Reads of a rule file that stay packaged: `RootResources.Load` and `Files` (they make a new run), `RootResources.Session` (Rec-10). All other `FileAccess` lines in `game/foundation` read art, sound, text, the map, the content index, `presentation.json` or local preferences.
- `persistence.Rules` has `Version` and `Club`. `Club` is `"Damage 18"`, or null when the own file is broken.
- Lines now: `FoundationGuestReplica` 372, `FoundationHostAdmission` 458, `FoundationCoordinator` 442, `FoundationConnectionLifetime` 355, `RunFlow` 432, `RunStage` 97, `RunJoin` 124. Methods, fields and coupled types were not counted again. `FoundationDiagnostics.Observe` is full at 40 coupled types, so new record parts go into `RunFlow.Describe`.

## Ideas for Task 3, not tried

- `Stage` must not go back when the connection of a playing guest is lost, because then `RemoteWorld` and the readback are null. It needs a flag in `FoundationGuestReplica` that stays set after the first world together with the status view.
- `RunStage.Show` shows a world when `Ready` and a world are there. For a guest it must also wait until `Stage` is `None`. Stages before that: `Remote` null is `Connecting`, `Rules` null and not `Ready` is `Receiving`, the rest is `Ready`.
- The name `Stage` is a hidden campaign fact, so the record of a guest cannot have `persistence.Join.Stage`. `SaveObservation` uses `Progress` for the same reason. Take `persistence.Join.Progress`, write a decision, and tell plan 21.
- B-05: `FoundationMenu.Tick` and `Escape` ask `Coordinator.Ready`. Both must ask whether a join is still open (`Stage` is not `None`). Test Escape in the stage `Ready` without a world.
- B-08: `Recover` reads `button.Disabled` before `Rows()` runs again. Call `Rows()` first, then choose the focus: the list, or the address field when an address was used, or the pressed button after `Connected`.
- `FoundationMenu` has 20 of 20 methods and `FoundationNativeRegression` 495 lines. Move something out before you add.
- Places with the old cancel button: `FoundationDrawObserver` 74, `FoundationMenu` 64, 88 and 156, `MenuBrowserPane` 42, `Foundation.tscn` 349, `scenarios.cjs` 46 and 135. The old text stands in `FoundationMenu` 138 and `FoundationNativeRegression` 334.

## Ideas for Task 4, not tried

- `ReceiveHostEnd` drops an `end` before the baseline, because `IsCurrentHostMessage` needs `_remote`. A host sends `end` only to guests in `Link.Peers`.
- `RunFlow.Finish` decides by the visible `Browser`. After Task 3 this screen is hidden while joining, so the reason must decide.
- B-06: `FoundationRuntimeState.Enter` clears `DefeatDay` at a join. The new way `HostLost` while joining still needs its proof.

## Traps

- `docs/workflow/lan-foundation-checks.md` names message kinds. Look whether `document-part` belongs there.
- One build takes about a minute. The analyzers report one group of errors at a time.
- Python is not there. `<scratchpad>/p15/ed.cjs` makes exact replacements from a file, `ut.sh` runs classes, `commit.sh` commits with the guards.

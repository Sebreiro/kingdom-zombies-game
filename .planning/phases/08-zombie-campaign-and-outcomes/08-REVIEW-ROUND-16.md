# Review round 16: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `c2d1ae829338edcd9830663b421dd179cc5f48a4`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 16, lane L01: merge of dev 31d43a0a (pull request 54)

Commits: 09eff3db (merge), 02b4f955, c2d1ae82. Result: **accepted, no findings.**

#### 1. Is the merge right? Yes

- I compared the added and removed lines of `cf1eecf0..31d43a0a` (the change of dev) with those of `1817e42b..c2d1ae82` (what the branch received), without `.planning/`. They differ only in the hash values and in `FoundationAutomation.cs`. So nothing of dev is lost, and nothing of the branch is removed beyond what dev itself removes. This covers the files without a conflict too.
- `FoundationAutomation.cs:295-327`: `click-world` passes `double` on. `click-control` (`:242`) and `point-world` never set the mark. A request without the field gives `DoubleClick = false`, as before.
- Checksums: the specification has the hash `ed0a4730...`, and both schema files name it. I recalculated the chain schema -> text-data -> compatibility / delivery -> pack-index; it is right. No old hash is left in a tracked file outside `.planning/`. `asset-bindings.cjs --check`: 180 valid.
- Specification: 17.7 (ours) and 17.10 (dev) are both there, no number twice.

##### The double click and covered places

A double click needs three things (`InventoryInputRules.Doubled`): the mark of the system, a previous plain press on the same item, and a completed click for that press.

- First press on the item, release on the card: `Route` gives a point outside, `Clicked` is false, so no click is recorded and the next press is not doubled.
- First press on the card, second on the item below it (the card was dismissed): `OutcomeCard.Route` and `MapWindow.Route` return false, so the press reaches `FoundationInventoryWorkspace.Input`, and `StartClick` forgets the old press. Not doubled.
- First click on the item, second press on the card that came up: the item gets no press, and the release has no `_press`. Nothing opens.
- First press closes a bag window that covers an item: `StartClick` forgets the old press. Not doubled.
- `StartClick` does not run while the in-run menu, the site panel or another camp tab is open. I found no way to use this: the way there with the mouse is itself a single press that runs `StartClick`, and Escape closes the inventory before the menu can open.

#### 2. Do the scripts open or eat with one left click? No

Own search over `tests/scenarios`, `tools/` and `game/inspection` for `click`, `choose`, `activate`, `pointer`, `drag`, `click-world`, `click-control`, `mouse_event` and `MouseButton`, then every place with an item, a slot or a bag was read.

- Bags: `survivors-rendered.cjs:575` `bagWindow` (right click, "Open"), used by `survivors-solo.cjs:152,157` and `camp-solo.cjs:502,532`. `campaign-solo.cjs:759` uses a right click and Enter.
- Food: key 1 or the item menu: `campaign-window.cjs:1086` `foodInSlot`, `survivors-solo.cjs:164-166`, `camp-solo.cjs:496-498`, `campaign-solo.cjs:532`.
- Left clicks on items: only with Ctrl held: `camp-solo.cjs:307`, `survivors-solo.cjs:250`, `survivors-lan.cjs:154`, `campaign-window.cjs:1258`. All other left presses on items are drags.
- `survivors-packaged.cjs` sends keys only. The LAN and gameplay checks click menus and the browser. The hub has no inventory workspace; its clicks reach its own controls.
- The only plain left clicks on an item are in `survivors-headless.cjs:522-544` (from pull request 54), which sets the mark itself.

##### Can two quick single clicks become a double click by accident? No

- Window rows use real input (`tools/lan-checks/windows-input.ps1:252`), so Windows can mark a second quick click. The game acts only when both presses took the branch `drag` on the same item and the first was a completed click. No script makes even one such click.
- Ctrl + click, then a plain press: the first branch is `quick`. Not doubled.
- Repeated Ctrl + clicks on one cell (`depositMoney`): the mark does not change the branch, and each press still sends its move.
- A right click, or a drag, before a press: branch `menu`, or no completed click. Not doubled.
- A marked press can still start a drag, so `dragItem` and `drag` work as before.
- Headless rows: without the field `double` the mark is never set.

#### 3. Texts

- No row, recipe or judge compares a text of the hint row. `bandsKept` (`survivors-rendered.cjs:215`) judges only the places: inside the bottom row and not over each other. The gaps (5 and 11 px) are larger than its tolerance, and a hint that does not fit is left out whole.
- `campaign-window/draws.json` holds older hint texts as samples; no judge reads them.
- The names on the controls page did not change in the merge; pull request 54 changed only the inventory hints.
- The error texts did not change.

#### Checks that I ran

- `node --test tests/scenarios/*.test.cjs`: 946 passed, 0 failed.
- Built tests `SurvivorsInventoryClickTests`, `SurvivorsInventoryInteractionTests`, `ControlBindingsTests`, `OutcomeCardTests`: 57 passed, 0 failed.
- `asset-bindings.cjs --check`: 180 valid.

#### Not checked

- No game was started and no window row ran. That Godot marks two real presses is assumed from how it handles the Windows message, not measured. No row depends on it.
- The width of the hint row was not measured. If it were too wide, the last hint ("Rotate") would be missing; no row would become red.
- The author's runs of `check.cjs` were not repeated.
- The cases with the victory card and a double click are proven by reading the code, not by a test.

---
phase: quick-261222-i0x
plan: overview
subsystem: ui
tags: [inventory, camp-window, hud, theme, generated-art, specification]
status: complete
requires: [quick-261221-xc4, quick-261222-q4v]
provides:
  - "Full-screen inventory and camp window in the Last camp style"
  - "Style code without inventory types: StyleTheme, StylePalette, StylePainter, StyleDecor"
  - "Generated rust and blood sheet with a --write and --check tool"
  - "Specification amendment 17.6"
metrics:
  completed: 2026-12-23
---

# Quick task 261222-i0x: inventory redesign in the "Last camp" style, Summary

The inventory, the camp window and the other screens of a run have a new look: rusted steel panels, taped titles, an orange
hazard line and a little blood. The inventory now fills the screen, with the survivor, the carried storages and the stash
beside each other. Item rules, transfers, network messages and saves are unchanged. Three controls differ: the Open inventory
button is hidden while a full screen is open, the camp tabs are on the left, and the button for another nearby inventory is the
taped heading with a small triangle.

The approved picture is [261222-i0x-MOCKUP.png](261222-i0x-MOCKUP.png), the creator's decisions are in
[261222-i0x-CONTEXT.md](261222-i0x-CONTEXT.md). Pull request: [38](https://github.com/Sebreiro/kingdom-zombies-game/pull/38).

## What was built

| Part | Result |
| --- | --- |
| Inventory and Stash tab | Dark backdrop with the world faintly visible, three panels, 44 px cells. Health, stamina, load and the day clock stay visible and live |
| Item tiles | Short name, count or condition number with a coloured bar, tint by item type. The full data is in the details |
| Survivor | Full colour, wears the equipped clothing, armor and bags |
| Bags, item menu, split field, details, notices | Same style, inside the screen |
| People, Food sales, Main building, building site, HUD, spectator | Same style, old layout and wording |
| Nearby inventories | "Camp stash", "Survivor 7", "Corpse 1", "Loot pile 1" instead of internal ids |

Not changed, as agreed: start menu, lobby, inspection hub, in-run menu. No filter was added (Phase 12).

## Found and fixed on the way

- The scroll position of the inventory was lost after every move.
- An open item menu got under the inventory after a redraw, so a click could reach the item below it.
- "Open" in the item menu failed after a redraw.
- The keyboard focus did not scroll the inventory.
- The keyboard focus jumped back to an old item when the window lost the focus or changed its size.
- Small letters lost pixel rows in windows larger than 1280x720.

## Proof

The final commit is `efd9d8c2`, combined with PR 36 as the creator chose. Each of the 128 cases of the runner's selection has a
pass on exactly this commit. Two of them failed first and passed when repeated without a code change:

- `camp.solo.sales`: the test sold twice within the 100 ms cooldown of the sale sound.
- `survivors.packaged`: the test did not expect that a survivor may blink. It fails in about one run of five.

Both causes are proven from the recorded data, and the failing part of both tests is the same on `dev`. PR 40 repairs them. The code review ended clean after seven
passes. Run ids, picture comparison and hub judgments are in [261222-i0x-05-SUMMARY.md](261222-i0x-05-SUMMARY.md).

## Known flaws that stay

The full list is in the same file. The visible ones: the world behind the inventory is almost black,
the Main building tab shows its name twice, and the details of a focused item can cover the title of a bag window.

No saved test covers the scroll position, the item menu fix and the focus fix; all were tried in the real game without a window.

## Next

The in-run menu and the start menu still have the older look. The style code can be used there as it is.

## Records

| File | Content |
| --- | --- |
| [261222-i0x-PLAN.md](261222-i0x-PLAN.md) | order of the plans and the final gate |
| [01](261222-i0x-01-SUMMARY.md), [02](261222-i0x-02-SUMMARY.md), [03](261222-i0x-03-SUMMARY.md), [04](261222-i0x-04-SUMMARY.md), [05](261222-i0x-05-SUMMARY.md) | what each plan did |
| [261222-i0x-06-MERGE.md](261222-i0x-06-MERGE.md) | how PR 36 was combined |
| [261222-i0x-REVIEW.md](261222-i0x-REVIEW.md) | code review |
| [261222-i0x-VERIFICATION.md](261222-i0x-VERIFICATION.md) | independent check of the final commit; one question for the creator |

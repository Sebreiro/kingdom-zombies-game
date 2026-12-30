# Quick task 261230-0l7: how to refresh the pins

Many content files store the checksum of other files. After a later change (a merged branch, a repair, an edit of the
specification or of a guide) the checksums are stale, and `check.cjs --pr` still stays green. These steps bring all of
them up to date. Run every command from the root of the worktree, in this order. Run git commands alone.

## The commands

1. Finish all edits of content, code and documents first. Every later edit of a pinned file starts the steps again.
2. Only when a rig or a sound generator changed:
   - `node src/godot-game/tools/character-rig/generate.cjs --write`
   - `node src/godot-game/tools/character-audio/generate.cjs --write`
3. `node src/godot-game/tools/asset-pipeline/cases/data-campaign.cjs --author-schemas`
   - It writes `fields-zombies.json`, the `fieldDocumentation` of `presentation.json`, `local-preferences.json` and
     `session-save.json`, and `sourceSha256` in `fields-foundation.json` and `fields-items-combat.json`.
   - It stops with `SOURCE_BASELINE` when a value differs from the expected one in `data-campaign.cjs`. Change the
     expected value there first, when the new value is meant.
   - It prints `SOURCE_PINS <section> <checksum>` for each section of the specification that changed. Put these values
     into `SOURCE_PINS` in `data-campaign.cjs` and run the command again. It must print nothing.
4. `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author`
   - It writes `en.json`, `expanded.json`, `docs/content/fields.md` and `text-data.json`. When only numbers or the
     specification changed, `--author-documentation` is enough.
5. `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author-compat`
   - It writes `appearance-layout.json` and `compatibility.json`.
6. `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author-support`
   - It writes the checksums of the fixtures in `required-cases.json` and `delivery.json`, and that of the text pack.
7. Commit. The next command refuses a tree with other changes.
8. `node src/godot-game/tools/verification/asset-bindings.cjs --write`
   - It writes the catalog and the guides in `delivery.json`, and `pack-index.json`.
9. Commit `delivery.json` and `pack-index.json`.
10. `node src/godot-game/tools/verification/asset-bindings.cjs --check`

When nothing changed, every command leaves the tree as it is, so running all of them is always safe.

## Which change needs which steps

| Changed | Steps |
| --- | --- |
| `specs/0.1/initial-spec.md`, any sentence | 3 to 10 |
| A section that `fields-economy.json`, `fields-world.json` or `fields-buildings.json` quotes (3.1, 3.3, 3.4, 5.5, 6.1 to 6.4, 7.1 to 7.4, 8.1 to 8.3, 11.2, 17.7, 17.9) | Also `SOURCE_PINS` in `data-camp.cjs` and the copied section in these files, by hand, before step 4 |
| A number in a file of `game/content/config` | The expected value and the documented limit (see below), then 3 to 10 |
| A binding, a text or a page of the hub that the catalog reads | 3 to 10, with `--author` in step 4 |
| A rig, a clip, a body or a sound of a generator | 2 and 4 to 10 |
| `game/docs/README.md`, `docs/content/README.md` or `docs/content/windows-inspection.md` | 7 to 10 |
| Another file that `pack-index.json` lists | 4 to 10 |
| C# code, unit tests, `catalog.json` of the game tests, scenarios, `.planning` | None, unless step 10 says so |
| A merged branch | 3 to 10 |

A merge conflict in a file that these commands write: take either side, then run the steps.

## A new number

- A number of `zombies.json`, `zombie-loot.json`, `zombie-progression.json` or `portals-assaults.json`: the expected
  value in `data-campaign.cjs`, its limit in `campaign-limits.json`, its unit in `unit` and in `SEMANTIC_UNIT_GROUPS`,
  and `ZOMBIE_FIELD_COUNT` or `REMAINING_FIELD_COUNT`.
- A number of the block `blood` in `presentation.json`: the same, but the limit stands in `FIGHT_LIMITS` and the meaning
  in `FIGHT_MEANINGS`.
- A number of `combat.json`: a row in `fields-items-combat.json` by hand, and its comparison with the specification in
  `itemsSource` of `data-foundation.cjs`.
- Every new field also changes the count 5290 in `text-data.cjs` (four places).

`presentation.json` may have 2,097,152 bytes; `ContentPack.DocumentLimit` and `documentLimit` in `data-foundation.cjs`
hold this bound. All other documents of the configuration stay at 1,048,576 bytes.

## How to check the result

- `asset-bindings.cjs --check` says that all 180 outputs are valid.
- Strict build, then the unit test classes `CampaignTableLimitsTests`, `CampaignTableExtremesTests`,
  `FightNumbersTests`, `ImpactDefinitionTests` and `ContentInspectorTests`, with `KZ_PROOF_ROOT` set to the worktree.
- These game-test cases, one at a time, with `KZ_GODOT` set in the same command:
  `node src/godot-game/tools/game-tests/check.cjs --case <case>` for `basic.repository`,
  `asset-pipeline.data.foundation`, `asset-pipeline.data.items-combat`, `asset-pipeline.data.zombies`,
  `asset-pipeline.data.remaining`, `asset-pipeline.text.catalog`, `asset-pipeline.text.compatibility`,
  `asset-pipeline.text.support-catalog`, `asset-pipeline.text.support-native` and `asset-pipeline.content.census`.
- `basic.repository` stops at the first failing part. When its Node.js tests fail, run its second part directly too:
  the test assembly with `--filter-trait Check=repository`. It checks the documents, and it refuses
  `game/docs/README.md` when that page is larger than 16,384 bytes. Put details into `game/docs/hands-and-items.md`.

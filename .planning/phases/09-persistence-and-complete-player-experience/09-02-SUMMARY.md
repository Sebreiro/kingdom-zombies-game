---
phase: 09-persistence-and-complete-player-experience
plan: "02"
subsystem: configuration-and-documents
status: complete
tags: [specification, amendment, session-file, field-documentation, release-number, hash-chain, edge-table]
requires: []
provides: [specification 17.13, session-save.json contract, fields-session.json, currentSections, sessionSchema, SESSION_PURPOSES, HOST_RANGE, AUTOSAVE_TRIGGER, config/version, ReleaseVersionTests, edge rows E001 to E053]
affects: ["plan 03 reads session-save.json", "plans 04 and 12 read the release number", "plans 26, 25, 18 and 22 repeat the hash chain"]
tech-stack:
  added: []
  patterns: [a rule of the data scripts names its section of the specification, the documentation of a small table stands in its own schema file]
key-files:
  created:
    - src/godot-game/game/content/schema/fields-session.json
    - src/godot-game/tests/verification/ReleaseVersionTests.cs
  modified:
    - specs/0.1/initial-spec.md
    - specs/0.1/assets-and-resources.md
    - .planning/PROJECT.md
    - .planning/REQUIREMENTS.md
    - .planning/ROADMAP.md
    - .planning/phases/04-asset-production/04-CLOSURE-EXCEPTION.md
    - .planning/phases/09-persistence-and-complete-player-experience/09-SPEC.md
    - docs/content/fields.md
    - src/godot-game/core/content/CompletedIndexReader.cs
    - src/godot-game/game/project.godot
    - src/godot-game/game/content/config/session-save.json
    - src/godot-game/game/content/config/presentation.json
    - src/godot-game/game/content/schema/fields-world.json
    - src/godot-game/tools/README.md
    - src/godot-game/tools/asset-pipeline/campaign-limits.json
    - src/godot-game/tools/asset-pipeline/cases/data-foundation.cjs
    - src/godot-game/tools/asset-pipeline/cases/data-camp.cjs
    - src/godot-game/tools/asset-pipeline/cases/data-campaign.cjs
    - src/godot-game/tools/asset-pipeline/cases/text-data.cjs
    - src/godot-game/tools/asset-pipeline/cases/export-profile.cjs
decisions:
  - "09-02: the amendment is section 17.13; pull request 62 also planned 17.13 and takes the next free number when it lands"
  - "09-02: the two times of the session file are whole seconds, because the reader of plan 03 holds them as whole numbers"
requirements-completed: []
coverage:
  - id: D1
    description: "session-save.json holds 36 values, each proven by a sentence of the specification and documented"
    verification:
      - kind: other
        ref: "the data script `remaining`: PASS 1151"
        status: pass
    human_judgment: false
  - id: D2
    description: "The specification, REQUIREMENTS.md and ROADMAP.md say the decisions of 2026-12-28"
    verification:
      - kind: other
        ref: "text checks of task 2 and check.cjs --case basic.repository"
        status: pass
    human_judgment: false
  - id: D3
    description: "The game has one release number, 0.1.0"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/ReleaseVersionTests.cs"
        status: pass
    human_judgment: false
  - id: D4
    description: "Every stored hash fits the files"
    verification:
      - kind: other
        ref: "asset-bindings.cjs --check: PASS asset-bindings valid=180"
        status: pass
    human_judgment: false
  - id: D5
    description: "The edge census reads the phase and names 53 edges"
    verification:
      - kind: other
        ref: "edge-check.cjs 09: only EDGE_TEST_MISSING with E001 to E053, as wanted at this point"
        status: pass
    human_judgment: false
metrics:
  duration: about 27min
  completed: 2026-12-29
actuals:
  tokens: 308000
  tasks: 3
  commits: 4
plan_head_before: 32d9f964ffe7bf2ee150e76894fdbd65ed7aeab4
plan_head_after: 6b8443bc67606862419c4561ffb81e7a243081fa
---

# Phase 9 Plan 02: Specification, session file and release number Summary

**Specification section 17.13 freezes the configuration of a run, the session file is cut from 203,159 bytes to 36 documented values in 791 bytes, and the game has one release number, 0.1.0, held by a test.**

A player sees nothing new. SAVE-06, DATA-01 and DATA-02 stand in the plan, but no code reads the session file yet, so `requirements-completed` is empty. The number of tokens is high because the diff holds the 200 KB of removed text and the packed field page.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `dd9f60ec` | docs(09-02): add the amendment and cut the session file |
| 2 | `91e5694c` | docs(09-02): bring the documents to the decisions of phase 9 |
| 3 | `b7661f62` | feat(09-02): give the game one release number |
| 3 | `6b8443bc` | chore(09-02): write the bindings |

## Numbers

| What | Before | After |
| --- | --- | --- |
| Number of the amendment | 17.12 was the last | **17.13**. Nothing landed on `origin/dev`, looked at three times |
| Fields in total | 5,139 | 5,012 |
| Fields of `session-save` | 163 | 36 |
| `REMAINING_FIELD_COUNT` | 1,278 | 1,151 |
| Size of `session-save.json` | 203,159 bytes | 791 bytes |

## Repeat the chain

Plans 26, 25, 18 and 22 use it. The order counts.

1. Merge `origin/dev` when something landed. Note the commit before your first change as BASE.
2. A changed section of the specification: set its hash in `SOURCE_PINS` of `data-campaign.cjs` or `data-camp.cjs`. The scripts refuse a stale one and name the section.
3. Write the documentation again with a scratch script. `text` is the whole specification.
   - `schema/fields-session.json`: `sessionSchema({'session-save': table}, text)` of `data-campaign.cjs`. The check wants exactly this document, so plan 25 adds its two client files to this call and to the check.
   - `presentation.json` and `local-preferences.json`: delete `fieldDocumentation`, then `{...table, fieldDocumentation: remainingSchema(name, table, text)}`.
   - Form: `JSON.stringify(value, null, 2)` and a line end. `fields-world.json` has a compact layout, so replace only the changed text there.
4. A new number of fields: the total stands in **four** places of `text-data.cjs`, plus `REMAINING_FIELD_COUNT` and the unit groups in `data-campaign.cjs`.
5. `sourceSha256` in `fields-foundation.json` and `fields-items-combat.json` is the SHA-256 of `initial-spec.md`.
6. Run the script below, then `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author`. Repeat both until neither changes a file. Two rounds were enough.
7. Commit. `node src/godot-game/tools/verification/asset-bindings.cjs --write`, commit its two files alone, then `--check` prints `PASS asset-bindings valid=180`.

**The trap.** The script must remember the hash that it wrote last. My first form always started from BASE. After `--author` it said that nothing was left, but `compatibility.json` and `delivery.json` held a hash of `text-data.json` from the middle of the chain. A comparison of all stored rows with the files found both before the commit. The state file repairs this. Delete the state file only together with a new BASE.

```js
// node hashes.cjs <base commit> <state file>: gives every changed file its new SHA-256 in all tracked files, until a pass changes nothing.
// The state file remembers the last written hash, so a run after `--author` also finds a hash that the run before it wrote.
const fs=require('fs'),{createHash}=require('crypto'),{execFileSync}=require('child_process');const [,,BASE,STATE]=process.argv;
const git=(...a)=>execFileSync('git',a,{maxBuffer:1<<28}),list=b=>b.toString().split('\n').filter(Boolean),fact=b=>[createHash('sha256').update(b).digest('hex'),b.length];
const known=fs.existsSync(STATE)?JSON.parse(fs.readFileSync(STATE,'utf8')):{},atBase=new Set(list(git('ls-tree','-r','--name-only',BASE)));
const targets=list(git('ls-files')).filter(f=>/\.(json|md|cjs)$/.test(f)&&!f.startsWith('.planning/')&&!f.endsWith('/pack-index.json'));
for(let changes=1;changes;){changes=0;
 for(const f of list(git('diff','--name-only',BASE)).filter(f=>atBase.has(f)&&fs.existsSync(f)&&!f.startsWith('.planning/'))){
  const [old,size]=known[f]??=fact(git('show',BASE+':'+f)),now=fact(fs.readFileSync(f));if(now[0]===old)continue;known[f]=now;
  for(const t of targets){const x=fs.readFileSync(t,'utf8');if(!x.includes(old))continue;changes++;console.log(t,'<-',f);
   fs.writeFileSync(t,x.replace(/\{[^{}]*\}/g,o=>o.includes(old)?o.replace(new RegExp('("bytes"\\s*:\\s*)'+size+'\\b'),(m,k)=>k+now[1]):o).split(old).join(now[0]));}}}
fs.writeFileSync(STATE,JSON.stringify(known));
```

**Files that the script changed:** `docs/content/fields.md`, `content/fixtures/crowds.json`, `production/assets/export-profile.json`, `tools/asset-pipeline/required-cases.json` and in `content/packs/`: `compatibility`, `delivery`, `player-identities`, `text-data`, `ui-camp`, `ui-identity`, `ui-inventory`, `ui-legacy-stash`, `ui-map-warnings`. They fit the table of the plan. Three links are missing there: `crowds.json` stands in `required-cases.json`, `delivery.json` and `fields.md`, `required-cases.json` stands in `delivery.json`, and `fields.md` names most of the packs.

## What a later change of `project.godot` moves

- `packs/ui-identity.json`, and after it the six packs that hold its hash, `required-cases.json`, `crowds.json` and `fields.md`. The script follows all of them.
- `production/assets/export-profile.json`, `projectSha256`. The script changes it.
- `ordinaryProjectSha256` in `export-profile.json` **and** in `CONTRACT` of `cases/export-profile.cjs`. Set both by hand: the hash of the text without the line `run/main_scene.asset_inspection=...` and with the icon `res://icon.svg`.
- For a new release, `VersionPrefix` in `Directory.Build.props` too.

## Checks

| Check | Result |
| --- | --- |
| The six data scripts, after the last change of a table | 6 of 6 PASS, 59 s together |
| `asset-bindings.cjs --check`, at the end | `PASS asset-bindings valid=180` |
| Second run of the hash script and of `--author`, at the end | no file changed |
| `basic.strict-build`, before the commits of task 1 and task 3 | pass, 57 s the first time |
| `basic.repository`, at the end | pass, 85 s |
| `ReleaseVersionTests`, at the end | 2 of 2 |
| Seven test classes that read the packs, the schemas or the project file, tier 1 | 47 of 47, 5 s |
| `export.application-icon` | pass, 62 s |
| `export.profile-boundaries` | pass, 106 s |
| `edge-check.cjs 09` | only `EDGE_TEST_MISSING`, with 53 edges, as wanted |
| The text checks of task 2 | 53 rows, and all eight rules `false` |

**RED and GREEN of task 3.** Both tests ran before the change and failed on their own assertion, because `project.godot` had no `config/version`. The classifier answered `RED_EVIDENCE_OK` for both. After the change both passed. With `0.1.1` in the project file the first test failed with `0.1.0` against `0.1.1`, then the file was put back. The test and the change are one commit, as the plan lists it.

**New controls of the data scripts**, each refused for its own reason: `autosave-trigger`, `host-range-order`, `host-range-step`, and `document-size` and `documentation-in-the-table` for both files without room.

## Deviations from the plan

- **Four places, not three.** The total number of fields stands four times in `text-data.cjs`. All four are changed.
- **`git grep 5139 -- src` still finds text.** It finds the digits inside older hashes and inside one decimal number. No total of 5139 is left.
- **Two more rows in `assets-and-resources.md`** asked for interface scales (K24 and UI-01). Both name the two window sizes now.
- **One line in `PROJECT.md`** still said that configuration changes apply on load. It has a dated amendment. The plan does not list this file, but it says that no document may still require this.
- **The hash script has a state file**, see the trap above.
- **`--pr` was started once by mistake** in task 2. It ended with 0 of 4, because `KZ_GODOT` was not set, and proves nothing. The checks above are separate runs.

## Decisions taken without the creator

All are small, so `09-DECISIONS.md` has no new entry. The last one is still U-26.

- The two times of the session file are whole seconds. The plan names only their ranges, and plan 03 reads them as whole numbers.
- `fields-session.json` is checked as a whole document, with its identity and its list of sections.
- Two checks have names of their own: `HOST_RANGE` for the ranges and `AUTOSAVE_TRIGGER` for an unknown moment. The control is called `autosave-trigger`.
- Section 17.1 says that `camera.horizontalUnits` holds 32. Plan 25 makes this true; the file still holds 80.

## For later plans

- **Plan 03:** the ranges stand in the table `session-save.json` of `campaign-limits.json`. The reader and this table must stay equal.
- **Plan 25:** `participantLimit` must equal `playerLimit` of `run.json` until that field goes. The check is `SUPPORTED_PARTICIPANTS`, and the text about it stands in `campaign-limits.json`.
- **Pull request 62** also planned 17.13. When it lands, give its section the next free number, or change `SAVE_SECTION` in `data-foundation.cjs`, the pin and all links to `#1713-`.
- **A new rule** in `CURRENT_RULES` needs its section as fourth member when it is not 17.7. The title must be the exact bold start of the paragraph.
- **The field page** still has old generated sentences for the other tables. Plan 25 replaces them.

## Not proven yet

- Nothing in the game reads the session file. Plan 03 writes the reader.
- The slow content cases, `text.catalog` and `text.compatibility` among them, did not run. Plan 22 runs them once.
- The settings per profile, the frozen configuration and the run settings screen stand only in the documents.

## Self-Check: PASSED

All files of the front matter exist, and all four commits are ancestors of `HEAD`.

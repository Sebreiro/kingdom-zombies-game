# Game development tools

These programs prepare, inspect and test KingdomZombies. They are game-specific, so they live in the game workspace beside its code and tests. They stay outside `game/`, the Godot runtime resource root.

## Tools by purpose

| Location | Purpose |
| --- | --- |
| [game-tests](game-tests/check.cjs) | Run the shared three-tier catalog and report the selected test results |
| [verification](verification/check.cjs) | Code-rule, architecture, state, engine and documentation checks; the cases are found in the built test assembly (`Case` trait on the method, `Group` trait on the class), so `--list` needs a build |
| [verification/bootstrap.cjs](verification/bootstrap.cjs) | Verify pinned tool identities, prepare authentic Godot packages and run headless compatibility proofs |
| [godot-engine.cjs](godot-engine.cjs) | The one Godot locator of the Node tools: `KZ_GODOT` or `godot` on `PATH`, accepted by its `--version`, and the export templates file; see [setup](../../../docs/workflow/setup.md#godot). The `basic.repository` case runs its tests, [godot-engine.test.cjs](godot-engine.test.cjs), and a change to it selects every case that launches Godot at phase end |
| [gameplay-checks](gameplay-checks/check.cjs) | Menu, movement and local-game scenarios, input drivers, screenshots and report validation |
| [lan-checks](lan-checks/check.cjs) | Multiplayer scenarios, process coordination, timing, input and image evidence |
| [dotnet.cjs](dotnet.cjs) | Select the workspace SDK configuration while preserving explicit subject paths; an internal launch helper |
| [repository-layout.test.cjs](repository-layout.test.cjs) | Check workspace/tool ownership, project placement and command root discovery |
| [code-rules](code-rules/docs/README.md) | Fifteen C# syntax/style/structure analyzers; nine of them skip generated code; the page also states the CA1502, CA1505 and CA1506 complexity limits of the runtime `.editorconfig` section |
| [workspace-paths.cjs](workspace-paths.cjs) | The one resolver for the ignored `.local/` workspace root: shared and per-checkout locations, child-process isolation variables and the legacy `.phaseN` map |
| [workspace-cleanup.cjs](workspace-cleanup.cjs) | Task-end deletion of ignored outputs and finished worktrees, and `--path` deletion of named run payload during a task; see [workspace cleanup](../../../docs/workflow/cleanup.md) |
| [workspace-migrate.cjs](workspace-migrate.cjs) | One-time, dry-run-first move of a main checkout's legacy `.phase1/` caches into `.local/`; see [setup](../../../docs/workflow/setup.md#moving-a-checkout-to-the-local-folder) |
| [node-setup](node-setup/setup.sh) | Pinned Node download, verification and shared install, the agent SessionStart PATH hooks, and the [hook launcher](node-setup/hook.sh) that runs every agent hook on the shared Node; see [setup](../../../docs/workflow/setup.md#shared-node) |
| [character-audio](character-audio/docs/README.md) | Generate every character sound, the steps on each kind of ground, the camp sounds (bell, saw, workshop, digging), the music and the outdoor beds from code and seeds, and the document that lists them; `--check` proves the game holds the current output |
| [character-rig](character-rig/docs/README.md) | Generate the skeletal rigs of the eight humanoid bodies (vector sheets, rig scenes, clips, animation tree), the icons of all items and the content documents that deliver them; `--check` proves the game holds the current output |
| [interface-art](interface-art/docs/README.md) | Generate the sheet with the rust and blood shapes of the in-game interface style; `--check` proves the game holds the current output |
| [building-art](building-art/docs/README.md) | Generate the sheet and the pack with the pictures of the barracks, the sawmill and the workshop; `--check` proves the game holds the current output |
| [player-text](player-text/README.md) | Find texts for the player that stand in code or in a scene and not in the text catalog, and keys without a row |
| [ground-art](ground-art/docs/README.md) | Generate the sheet with the kinds of ground and the document that says which kind lies where on the map; `--check` proves the game holds the current output |
| [verification/asset-bindings.cjs](verification/asset-bindings.cjs) | Regenerate and check the delivery fixture catalog, the guide rows of the delivery packs and the pack index from the current bytes |
| [verification/rebind-gates.cjs](verification/rebind-gates.cjs) | Fail-closed gates for a repository-wide move: unchanged history, no new machine paths, legacy-literal residue, case lists, tools tests, roots, the strict build, bindings and the docs group |
| [verification/linux-vm/start-vm.cjs](verification/linux-vm/start-vm.cjs) | Launcher for the owned Linux VM in the shared `.local/tools/linux-vm/` |

The analyzer project lives here, in the game workspace's tools folder, and has no game assembly dependency. Game C# tests live in [tests/verification](../tests/verification/docs/README.md); Node self-tests stay beside their tools here. No current tool folder remains at the repository root.

## Commands

Run these from the checkout root. The three check entry points also resolve their catalogs correctly when launched by absolute path from another directory.

```sh
node src/godot-game/tools/verification/check.cjs --list
node src/godot-game/tools/verification/check.cjs --group docs
node src/godot-game/tools/gameplay-checks/check.cjs --list
node src/godot-game/tools/lan-checks/check.cjs --list
node --test src/godot-game/tools/repository-layout.test.cjs src/godot-game/tools/lan-checks/*.test.cjs
```

Use [setup](../../../docs/workflow/setup.md) for dependencies, [verification](../../../docs/workflow/verification.md) for selecting cases and interpreting reports, and [LAN checks](../../../docs/workflow/lan-foundation-checks.md) for multiplayer commands. Direct .NET commands still run from `src/godot-game`.

## Historical identities and output

Purpose names replace the old `tools/phase1`, `tools/phase2` and `tools/phase3` command paths. No compatibility wrappers remain. The protocol, variable and case names that carried phase numbers were renamed by purpose; the [renamed identifiers map](../../../docs/architecture/repository-layout.md#renamed-identifiers) resolves an old name found in old evidence. A name inside an original report does not describe a current tool directory.

Every tool writes its output under the ignored `.local/` root through [workspace-paths.cjs](workspace-paths.cjs): runs under `.local/runs/<tool>/` (`verification`, `gameplay-checks`, `lan-checks`, `asset-pipeline`), scratch under `.local/temp/<purpose>/`, both in the checkout that ran them. Toolchains, downloads and NuGet caches come from the repository's shared root. Original reports name the legacy `.phase1/`–`.phase4/` folders; the [historical path map](../../../docs/architecture/repository-layout.md#historical-paths) resolves them.

The asset binding tool regenerates bindings from the current bytes and checks them; it is not a replay of the one-shot refactoring or binding utilities that must not be reapplied. Run its `--check` mode after any change to a delivery guide or pack-index page, and its `--write` mode only for a deliberate rebind. `--write` refuses a tree with uncommitted changes other than its own output files and the `.planning`, `.claude`, `.codex` and `.agents` folders, so commit the edited code first, then write and commit the bindings alone.

The Phase 4 asset pipeline handles content validation and publication, saved inspection scenarios, and portable Windows exports. It lives in `asset-pipeline/` beside the other game tools. Its runs go to `.local/runs/asset-pipeline/` (acceptance records in `acceptance/` there) and its scratch to `.local/temp/asset-pipeline/`. Its checks read the published game assets under `game/`, which are the source of truth; `production/assets/` keeps only the export profile, the export toolchain pin and the tracer source. Phase 5 makes the Phase 4 checks it runs work in the relocated tree (05-CONTEXT D-46). Keep original reports intact and execute new checks after changing inputs. [Phase 4 integration guide](../../../docs/workflow/phase4-layout-integration.md) · [Historical paths](../../../docs/architecture/repository-layout.md#historical-paths)

[asset-pipeline/campaign-limits.json](asset-pipeline/campaign-limits.json) holds the lowest and the highest value of every number in the four campaign tables and in the session file, and names the other values that a limit depends on. The [field reference](../../../docs/content/fields.md) takes these limits from it. When a limit of a campaign table changes in the loader, `CampaignTableLimitsTests` fails and names the field: change the table, then generate the field documents again. The combat table has no generator: the limits of its campaign part (the spit, the number of zombies that can strike one target, and the gravity of the arrow) stand in [fields-items-combat.json](../game/content/schema/fields-items-combat.json), and the same test holds them.

[asset-pipeline/field-notes.json](asset-pipeline/field-notes.json) holds the purpose of every field of the 19 configuration files, and the range and the related fields of every number that the campaign limits do not cover. A star stands for each row of a list, and an entry with a row number adds to the entry with the star. The data scripts write these texts into the pages `fields-*.json` in `game/content/schema/`, and the [field reference](../../../docs/content/fields.md) shows them. The ranges are measured with the reader of the game: `ConfigurationFieldTests` fails and names the field when a range or a relationship differs. A new field needs an entry here first. A text takes only its shipped value there, unless the entry has the list `choices`, or `"text":"any"`. Then `known` names the only texts that have an effect. `ConfigurationTextTests` tries another text for each field and fails when the entry differs.

[asset-pipeline/content-chain.cjs](asset-pipeline/content-chain.cjs) renews everything that follows from a changed text, configuration file, guide or section of the specification: the pages with the fields, the pins of the sections, the packaged guides, both text catalogs and every stored SHA-256 with its size. Run it after such a change, before the commit:

1. `node src/godot-game/tools/asset-pipeline/content-chain.cjs`. The changes are compared with the last commit. When they are already committed, name the commit before them: `--base <commit>`. A merge has several, with commas between them. It repeats itself until nothing changes and takes about a minute.
2. Commit the changes.
3. `node src/godot-game/tools/verification/asset-bindings.cjs --write`, and commit its two files alone. With `--check` it then prints `valid=180`.

The number of all fields stands in four places of `cases/text-data.cjs` and in `cases/data-campaign.cjs`. A new field changes them by hand.

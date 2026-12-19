# Known Godot engine defects

This page lists confirmed defects in the pinned Godot engine that affect this project. For each one it gives the symptom, the cause, the workaround in this repository and what must be true before the workaround can be removed. Read it before you change how a harness starts Godot, change import settings or upgrade the engine.

Add an entry only when engine source or traced evidence confirms the defect. Keep the full investigation in its `.planning` debug record and link that record from the entry.

| Defect | Engine | Workaround | Status |
| --- | --- | --- | --- |
| [Windows editor import working-directory race](#windows-editor-import-working-directory-race) | Godot 4.7.2 .NET, Windows | The Phase 4 harness forces single-threaded editor import | Worked around in the Phase 4 harness. Still present in the engine and in developer editor sessions. |
| [Item preview managed handle failure](#item-preview-managed-handle-failure) | Godot 4.7.2 .NET, Windows | The inspection hub retains the managed wrapper of every resource it loads for the whole hub session | Workaround implemented in Phase 5 for the two item preview scenes; extended in Phase 7 to every hub load site after a recurrence |

## Windows editor import working-directory race

**Symptom.** An editor import, such as a headless `--import`, sometimes prints blocks of lines like these on stderr and still exits 0:

```text
Unicode parsing error: Unpaired trail surrogate (4897 [lead?] df01)
Unicode parsing error: Unpaired surrogate (df01)
```

The values change from run to run, and most imports print nothing. A batch of 64 threaded imports of one failing fixture printed nothing at all. In Phase 4 the errors failed the clean-import checks of `animation.replacement`, `audio.heldout`, `world.inspector` and `text.support-native`.

**Affected.**

- The pinned engine in [toolchain.json](../../src/godot-game/tools/verification/toolchain.json): Godot 4.7.2 .NET, official Windows x64 build, source commit `ed1daf0bf001b61586d9930840f2f1394092c079`.
- Windows only. The defect is in `DirAccessWindows`. Linux was not checked.
- Imports that use worker threads. The project setting `editor/import/use_multiple_threads` defaults to `true`, and fonts import on worker threads because `ResourceImporterDynamicFont::can_import_threaded()` returns true.

**Cause.**

1. The `DirAccessWindows` constructor in `drivers/windows/dir_access_windows.cpp` reads the process working directory without a lock, in two calls. `GetCurrentDirectoryW(0)` returns the size, the buffer is resized without being initialized, and `GetCurrentDirectoryW(n)` fills it. The result of the second call is not checked.
2. `DirAccessWindows::change_dir()` changes the process working directory for a moment under `GLOBAL_LOCK_FUNCTION`. The constructor does not take that lock.
3. If an import worker thread makes the working directory longer between the two calls, the second call fails and writes nothing. The constructor then decodes the uninitialized heap bytes as UTF-16 in `String::utf16()`, which prints the first block of errors. Its own `change_dir(".")` converts the string twice more, which prints two more blocks.
4. In every failing run the garbage bytes were the tail of a `.fontdata` file that the same import had just written.

**Evidence.** A Frida trace recorded every `GetCurrentDirectoryW` and `SetCurrentDirectoryW` call by thread on the original failing animation fixture. It only observed calls and did not change timing, arguments or results. Each mode ran four times.

| Import mode | Threads touching the working directory | Failed `GetCurrentDirectoryW` fills per run |
| --- | --- | --- |
| Threaded (engine default) | 13 | 4, 4, 3, 0 |
| `use_multiple_threads=false` | 1 | 0, 0, 0, 0 |

Both modes made the same 6912 calls and 1142 size/fill pairs. The 44 imported files were byte-identical across threaded runs, single-threaded runs and the original failing run. Identical output does not make the errors harmless, because the affected `DirAccess` works from a corrupt directory string.

**Workaround.** In [src/godot-game/tools/asset-pipeline/check.cjs](../../src/godot-game/tools/asset-pipeline/check.cjs), `command()` starts every Phase 4 harness process. For each command that contains `--import`, it calls `editorImportPolicy()` before it creates the environment or spawns anything:

- `--path` must name one run-owned project below the run directory that contains `project.godot`. These are rejected with `EDITOR_IMPORT_PROJECT`: a missing, unowned or file-less `--path`, a `project.binary` (Godot would load it instead of `project.godot`), a hard-linked `project.godot`, `--main-pack` and a positional project file.
- It appends `[editor]` with `import/use_multiple_threads=false` as the last block of that `project.godot`. Godot keeps the last value it reads, so this block wins. A file that already ends with the block is left unchanged, so importing the same project twice changes nothing.
- It reads keys the way Godot's `VariantParser` does. Any assignment of the setting that is not `false` is rejected with `EDITOR_IMPORT_THREADED`, including feature-tag overrides such as `.windows` and `.editor`, which beat the base key.
- Commands without `--import` are not changed.

`override.cfg` cannot carry the setting because the editor ignores it. The engine binary stays official and unpatched.

Run `node src/godot-game/tools/asset-pipeline/check.cjs --self-test-editor-import` to test the policy. It uses a Node stand-in for Godot and does not need the engine. With the policy in place, all four affected cases passed with empty import stderr.

**Not covered.**

- Developer editor sessions on the game project still use threaded import and can still print these errors. Changing [project.godot](../../src/godot-game/game/project.godot) needs separate approval.
- Any other harness that starts a Godot import must apply the same setting itself. Today only the Phase 4 harness runs `--import`.
- The defect has not been reported to Godot.

**Removing the workaround.** Keep the policy until an engine upgrade changes the `DirAccessWindows` constructor so that it takes the working-directory lock or checks the result of `GetCurrentDirectoryW`. Confirm the change in the new engine's source. Clean runs alone cannot prove the fix, because the race is intermittent and 64 threaded imports in a row passed while the defect was present.

**Records.**

- Investigation and evidence: [debug record](../../.planning/debug/phase04-import-surrogates.md).
- Fix plan, review and verification: [quick task 261120-09v](../../.planning/quick/261120-09v-fix-intermittent-godot-editor-import-uni/261120-09v-SUMMARY.md).
- Raw traces and logs were local, in the ignored `.phase4/temp/animation-import-unicode/` folder, and are deleted by [workspace cleanup](cleanup.md). The results above and the debug record remain; the original trace cannot be replayed from the repository.

## Item preview managed handle failure

**Symptom.** The Phase 4 `world.replacement` run on `5c637da` emitted `InvalidOperationException: Handle is not initialized` from `ScriptManagerBridge.SwapGCHandleForType` while `ResourceLoader.Load<PackedScene>` loaded an item preview scene. The Windows runner recorded the diagnostic on stderr even though the native assertions passed. Five fresh reruns passed with empty stderr.

**Recurrence (Phase 7).** The Phase 7 full selected-set run, Run 10 (`89725833-3c18-49db-8b4c-bd3d7da5686c`, revision `b835899`), failed `asset-pipeline.content.census` with `CENSUS_NATIVE_CONTENT en-0 []`. Every census outcome passed, but the `en-0` cohort's stderr held the same `InvalidOperationException: Handle is not initialized` from `ScriptManagerBridge.SwapGCHandleForType`. It was raised inside `ResourceLoader.Load<Texture2D>` of `res://assets/world/environment.png` in `WorldPreview.Attach()`, called from `IdentityKit.ResourceView.BuildWorld()` and `InspectionRoot.Selection()`. The Phase 5 workaround did not cover that load site. The case had passed in Runs 1 and 8 on the same game code. The record is F60 in the [Phase 7 rendered evidence](../../.planning/phases/07-camp-economy-and-development/07-RENDERED-EVIDENCE.md), and the creator's decision to extend the workaround is D-42 in the [Phase 7 context](../../.planning/phases/07-camp-economy-and-development/07-CONTEXT.md).

**Working diagnosis.** The exception appeared while Godot was reusing a native scene across item selections. The former local variable let its managed wrapper become eligible for finalization before the next selection. The stack trace is consistent with a race between finalization of the wrapper and reuse of the native scene. The order of those operations was not traced. The Phase 7 recurrence is consistent with the same pattern. Each world preview held its atlas texture wrapper in a field. While the preview's nodes and `AtlasTexture`s still referenced the atlas, the bridge held the wrapper with a strong handle. The wrapper could become collectable only after those native users were freed, while the resource cache could still return the same native texture to the next selection's load. Its order was not traced either.

**Workaround.** [InspectionRoot](../../src/godot-game/game/inspection/InspectionRoot.cs) keeps resource wrappers alive for the lifetime of its inspection hub in two ways:

- It retains the weapons and wearables [scene wrappers](../../src/godot-game/game/inspection/WorldPreview.cs) (`WorldPreview.ItemScenes`, Phase 5). Individual selections still authenticate the scene before instantiating it. Replacing or resetting a preview retires its child nodes while the hub keeps the two scene wrappers alive.
- It opens a hub session in [HubResources](../../src/godot-game/game/inspection/HubResources.cs) when it becomes ready and closes it when it leaves the tree (Phase 7). Every other `ResourceLoader.Load` in the inspection hub passes its result to `HubResources.Keep`, which returns it unchanged and holds it until the session closes. When the last session closes, `HubResources` disposes each held wrapper on the main thread before it drops it ([hub exit texture leak](#hub-exit-texture-leak)). This covers the world and effect atlases in `WorldPreview.Attach`, the building and guard atlases, the character, corpse, crowd, identity, inventory and camp textures, the inspection theme and the typography fonts. Each load still runs on every selection, so what is loaded and shown does not change. The wrappers' lifetime changes, and with it the lifetime of the native textures, themes and fonts they reference, which stay loaded and decoded for the whole hub session. A wrapper of a cached resource is held once, so the held set is bounded by the number of distinct resources. All the PNGs under `game/assets` together are about 55 MiB of decoded image data (RGBA8; mipmaps are not confirmed, because no `.import` file is tracked for the PNGs), reached only if a session visits every atlas, and the themes and fonts are small. The hub scene already held the inspection theme and its 21.6 MiB `donor-kit.png` atlas before the extension, so it adds at most about 34 MiB. The creator accepted this residency in D-43 in the [Phase 7 context](../../.planning/phases/07-camp-economy-and-development/07-CONTEXT.md). Outside a hub session, for example when gameplay uses a class the hub also uses, `Keep` holds nothing.

**Known limits of the hub session.** None of these happens in any current harness or player path. Every harness creates one hub per process and frees it before quitting, and no player path hosts the hub.

- `HubResources.Close()` is the last statement of `InspectionRoot._ExitTree`. An exception earlier in that teardown leaves the session open until the process exits, and any later `Keep` in that process, including one reached from gameplay, then retains too.
- Removing the same `InspectionRoot` and adding it again closes the session without reopening it, because `_Ready` does not run again.
- A hub created in the same process after an earlier hub has closed loads its resources anew: the earlier session disposed its wrappers when it closed. Two hubs that exist at the same time share one counted session and stay protected until the last one closes.
- Closing the last session disposes every held wrapper. Godot hands one managed wrapper per native resource to every caller, so code outside the hub that still holds a resource the hub also loaded would find its wrapper disposed. No such code exists: no process runs the hub and gameplay together.
- A `Close` without an `Open` is silently ignored.

**Verification.** Run `node src/godot-game/tools/asset-pipeline/check.cjs --case world.replacement` with the pinned Windows toolchain. The existing case exercises rapid replacement, error and recovery through the native hub and requires clean stderr. `asset-pipeline.content.census` also requires clean stderr from every hub cohort. The Tier 1 `HubResourceRetentionTests` prove, without the engine, that the compiled holder keeps a wrapper reachable while a session is open and releases it after the last close, that it holds nothing outside a session, that every `ResourceLoader.Load` in the inspection hub except the item preview scene passes its result to `HubResources.Keep`, and that `InspectionRoot` opens the session before any selection and closes it on exit. They do not prove that retention removes the failure. Neither does a passing `world.replacement` or census run: the failure is intermittent, five `world.replacement` reruns passed in Phase 4 and the census passed in Phase 7 Runs 1 and 8 at the unextended code. Keep the workaround until engine source or a targeted trace establishes safe wrapper reuse. A passing rerun alone cannot resolve the intermittent failure.

**Not covered.** Gameplay resource loads outside the inspection hub, such as `FoundationAppearanceAssets` and `FoundationInventoryArt`, are not retained. The failure has not been seen there.

The original invocation and the five reruns are recorded in the [Phase 4 review summary](../../.planning/phases/04-asset-production/04-24-SUMMARY.md) and the [closure exception](../../.planning/phases/04-asset-production/04-CLOSURE-EXCEPTION.md).

## Hub exit texture leak

**Symptom.** On `748dc228` (quick task 261219-m5e), `asset-pipeline.content.census` failed with `CENSUS_NATIVE_CONTENT fx-0 []` in two runs out of two. Every census outcome passed and the hub process exited with code 0, but Godot printed at exit:

```text
ERROR: 1 RID allocations of type 'PN13RendererDummy14TextureStorage12DummyTextureE' were leaked at exit.
WARNING: 1 ObjectDB instance was leaked at exit (run with `--verbose` for details).
```

With `--verbose` the leaked instance is an `Image` with reference count 1: the image a texture holds. The census requires clean output from every hub cohort, so the case fails.

**Evidence.** The `fx-0` cohort driver was run repeatedly on one imported project copy; each run visits FX-01 to FX-12 in one hub and quits.

| Run | Leaked at exit |
| --- | --- |
| Unchanged, 12 effect rows | 4 of 6 and 5 of 8 runs |
| Without the fire light gradient texture the page builds in code | 7 of 10 runs |
| Unchanged, any 1, 3 or 6 of the rows | 0 of 66 runs |
| `DOTNET_GCgen0size=0x20000000` (no collection during the run) | 0 of 8 runs |
| `DOTNET_gcConcurrent=0` | 0 of 8 runs |
| `HubResources` never drops its wrappers | 8 of 10 runs |
| `HubResources.Close` disposes its wrappers | 0 of 12 runs |

A listing of the managed wrappers alive at the end of `InspectionRoot._ExitTree` showed three, all textures the hub had loaded and kept: `main-tiers.png` and `environment.png` with a native reference count of 1 (only the wrapper held them) and `effects.png`, still used by the page's nodes.

**Working diagnosis.** After the session closed, nothing reachable held those wrappers, so the garbage collector could finalize them. The finalizer thread then releases the last reference and deletes the texture on that thread. A rendering resource freed from a thread other than the main one is queued until the next drawn frame; when the process quits first, the queue is never run and the engine reports the texture as leaked. Whether a collection falls into that window depends on how much the process has allocated, which is why only the long cohort leaked and why any change to allocation moves the failure. The order of these operations inside the engine was not traced. The code involved predates the task; `dev` was not measured.

Keeping the wrappers for the whole process did not help: they are then disposed while the engine unloads the .NET runtime, which is also too late for the rendering queue.

**Workaround.** `HubResources.Close` disposes every held wrapper when the last hub session ends, in `InspectionRoot._ExitTree` on the main thread. A texture nobody else uses is freed at once; one that nodes still use loses only the wrapper's reference and is freed with those nodes, also on the main thread. The engine binary stays official and unpatched.

**Verification.** Run `node src/godot-game/tools/asset-pipeline/check.cjs --case content.census` with the pinned Windows toolchain. The Tier 1 `HubResourceRetentionTests` prove that the last close disposes a kept wrapper and that an earlier close does not. Like the handle failure above, the leak is intermittent, so one passing run does not prove its absence; the table above is the evidence.

**Not covered.** Gameplay drops the wrappers of cached resources without disposing them, because other holders share them (`RigLibrary`, `FoundationInventoryArt`). The same leak report at exit is possible there. It has not been seen in the headless game checks.

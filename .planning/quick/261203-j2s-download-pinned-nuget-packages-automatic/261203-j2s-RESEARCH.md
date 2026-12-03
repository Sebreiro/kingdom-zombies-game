# Quick Task 261203-j2s: Pinned Godot NuGet packages from nuget.org - Research

**Researched:** 2026-12-03
**Confidence:** HIGH (NuGet behavior and byte identity proved by scratch restores); MEDIUM (provenance cascade extent)

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
**Package source**
- The four Godot packages come from nuget.org (signed by the reserved Godot owner), at exact version 4.7.2, like every other dependency.
- Lock files keep `RestorePackagesWithLockFile`; regenerate the five `packages.lock.json` so their `contentHash` values are the nuget.org bytes. Lock hashes stay the integrity pin.

**Package folder** (creator answer, verbatim intent: "By default .local/nuget but env var as an option - so AI could use it in some cases")
- Default: `src/godot-game/NuGet.config` sets `globalPackagesFolder` to the checkout's own `.local/nuget/...` packages folder (relative to the config file), and clears `fallbackPackageFolders`, so editor restores never read or write `%USERPROFILE%\.nuget\packages`.
- Option: an environment variable overrides the folder. NuGet's standard `NUGET_PACKAGES` already takes precedence over `globalPackagesFolder`; the runners' existing `isolationEnv` (workspace-paths.cjs) sets it to the shared root, so agents and runners keep using the one shared copy across worktrees. Document this override for agents.
- The default folder in the main checkout must be the same folder the runners use (shared root = main checkout `.local/nuget/packages` or whatever workspace-paths.cjs resolves), so the editor and runners share one copy there.

**Old verified-archive feed**
- Remove it: the `godot-verified-archive` package source and its source mapping, the bootstrap step that verifies/copies the four archive nupkgs into `.local/nuget/feed`, and `toolchain.json` `managedPackages` / `managedPackageArchive` / package-signature notes that only serve it. Update tests that assert the feed, setup/verification/cleanup/layout docs that describe it.
- The engine archive itself (native Godot executable, GodotSharp directory) remains pinned and verified by the bootstrap; only the nupkg feed goes.

**One-time migration**
- The shared packages folder currently holds the archive bytes for the four Godot packages; they must be removed once so restore downloads the nuget.org bytes (otherwise NU1403 again). Prefer an automatic, safe step (e.g., bootstrap or a documented command) over a manual instruction; at minimum document it.

### Claude's Discretion
- Exact folder name under `.local/nuget/` (reuse the existing runner packages folder name).
- Whether generated-source provenance hashes or other recorded DLL hashes need refreshing — verify whether nuget.org DLLs differ from the archive ones and update records if so.
- How the env var override is documented (setup.md and AGENTS-facing docs).

### Deferred Ideas (OUT OF SCOPE)
None listed in CONTEXT.md.
</user_constraints>

## Summary

Every payload file is byte-identical between the nuget.org packages and the archive packages: the three DLLs, the XML docs and the SDK props/targets. The nupkg files differ only in packaging metadata (`_rels/.rels`, the `.psmdcp` core-properties file) and in the nuget.org `.signature.p7s`. So **no DLL or generated-source hash changes**. Only the **package-file identities** change: nupkg SHA-256 values and lock `contentHash` values.

Only **one** of the five lock files pins Godot packages: `src/godot-game/game/packages.lock.json` (Godot.SourceGenerators, GodotSharp, GodotSharpEditor). The other four contain no Godot entry. Godot.NET.Sdk is an MSBuild SDK, so no lock pins it.

The biggest planning risk is the **generated-source provenance cascade**. More than 500 rows in `docs/code/*.json` point at `.phase1/feed/Godot.SourceGenerators.4.7.2.nupkg` with archive SHA-256 `ce2beb...`, three C# tests read that file, and `tools/verification/required-cases.json` stores hashes of those JSON files. Removing the feed therefore requires retargeting the rows to the packages-folder nupkg (the xunit rows already follow that pattern) and regenerating the bindings.

**Primary recommendation:**
1. In `NuGet.config`, add `globalPackagesFolder=../../.local/nuget/packages`, `<fallbackPackageFolders><clear/>` and a single nuget.org source.
2. Pin the four nuget.org `contentHash` values in `toolchain.json`.
3. Have the bootstrap evict every `<pkgs>/<id>/4.7.2` whose `.nupkg.metadata` `contentHash` differs from the pin. Use the `.nupkg.metadata` value, not `.nupkg.sha512`.
4. Evict **before** regenerating the game lock.

## Verified facts from this session

### Byte identity: nuget.org vs Windows-archive nupkgs
The packages were downloaded from `https://api.nuget.org/v3-flatcontainer/<id>/4.7.2/<id>.4.7.2.nupkg` into an isolated scratch folder and compared entry by entry against `D:/Work/Games/KingdomZombies/.local/nuget/feed/*.nupkg`. All comparisons were read-only, and nothing in the downloads was executed. [VERIFIED: scratch compare, PowerShell ZipFile + SHA-256]

| Entry | Result |
|---|---|
| `analyzers/dotnet/cs/Godot.SourceGenerators.dll` | SAME `17008ad2a53a7752f590d0c95be74c6995eae753e1dda89f9bca4837023a459f` |
| `lib/net8.0/GodotSharp.dll` | SAME `2afe2686aacfefac36da6601b59aeb05e560f06e4970cd5036100acd2ca4249d` |
| `lib/net8.0/GodotSharpEditor.dll` | SAME `195c81c1ccb7c05559fc79b4acbb9025154a74ad99ecb9bb3747b5fbfc2ed1d1` |
| `lib/net8.0/*.xml`, `build/Godot.SourceGenerators.props`, `Sdk/*.props`, `Sdk/*.targets`, `*.nuspec`, `[Content_Types].xml` | SAME |
| `_rels/.rels` | DIFF (packaging metadata) |
| `package/services/metadata/core-properties/<guid>.psmdcp` | different random file name in each |
| `.signature.p7s` | nuget.org only |

Signatures: `dotnet nuget verify --all` reports `Signature type: Repository`, `Owners: godotengine` and `Successfully verified package` for all four packages. These are **repository signatures from nuget.org, not author signatures**. [VERIFIED: dotnet nuget verify, SDK 10.0.404]

### Hash table (old archive vs new nuget.org)

| Package | Archive nupkg SHA-256 (toolchain.json today) | nuget.org nupkg SHA-256 | Archive lock contentHash (today) | **nuget.org lock contentHash (new)** |
|---|---|---|---|---|
| Godot.NET.Sdk | `75aad61e...707118` | `679fe9c6736ca1943b06732ac5113f50c248ea0280593ff7db08814b72057acb` | (not in a lock; `.nupkg.metadata` `fbiNlGGG...`) | `ZzETraZAWcCaNiuUtrYPt1Ud4C9VdSaDyUewr88uGjqYE4irALsGzbs+0ecTZzxtL1Co4QdkVjhOSqaN7MDgGw==` (from `.nupkg.metadata`; no lock) |
| Godot.SourceGenerators | `ce2beb0b...e0ca4e` | `d6f51b66fa17550bcfcbc38aae340e71f1c7298b24236df0935e4edcd67454be` | `Utbu3S+af5/...7a4ZMA==` | `PeYESFlRxlmeClrPhlMINhVvt2HiKnx2Ux/FYA10rimDevHljji3/jmRZOMo9XDNQsZzPH4uQmDyPgQgzTFvAg==` |
| GodotSharp | `3d1ed30c...147e71` | `fa2c16e6ce6b8d3c8901bbcaff159565dc73267ef840687d201521e08f65e0e9` | `7lbJgYB1o96H...k2y7Fw==` | `EPvfayB7b7MrBNdASvy86jRS5AbM9dprkVivcRD80g+ngn2M8KAIrBQH4NhyQL+pwxni0xVnuqhD9AFpZeNQpw==` |
| GodotSharpEditor | `16b6ca68...744afee` | `5f6f6bc263de6c343cc174364e828ef3d13ba845dd14e049fa83677b6a075acb` | `Pl2L2ppnXyDu...8/DtQ==` | `Fuf2rNvajla9N8Z+ksxsSIt326wsjpB2F2uZCtxkdfWIsApabCHy5fsE2EKxOlQ4NaINGdgMIv62D0n583qe1A==` |

How the hashes were obtained:
- The new `contentHash` values are copied from a real `dotnet restore` in scratch, which printed `Installed GodotSharp 4.7.2 from https://api.nuget.org/v3/index.json ... with content hash EPvf...`. [VERIFIED: scratch restore]
- The nupkg SHA-256 values come from `sha256sum` of the nupkg that NuGet stored in the packages folder. This file is byte-identical to the download.

**Pitfall: signed packages.** For a signed package, the lock `contentHash` equals the `.nupkg.metadata` `contentHash`, which is computed **without the signature**. It does **not** equal `.nupkg.sha512`, the base64 SHA-512 of the whole file. For example, GodotSharp's whole-file hash is `ZTXrsCl9...` but its contentHash is `EPvf...`. [VERIFIED: compared files in the scratch packages folder and the shared folder]

### Current lock and toolchain values (read this session)

`src/godot-game/game/packages.lock.json:5-24` [VERIFIED: read]:
```
"Godot.SourceGenerators": { "type": "Direct", "requested": "[4.7.2, )", "resolved": "4.7.2",
  "contentHash": "Utbu3S+af5/+SVRUlSZZJb2M52mcL3RbHl5sW6lmvRkG2klS/KFjZ+6ldAmOlp1mTqvxZ+5QsEvl/Dis7a4ZMA==" },
"GodotSharp": { ... "contentHash": "7lbJgYB1o96H23sX0idzwhnY0DbRx0oJucYKP9xGQv5IcghlXUuxUv/xTMV+I1mW3Wh9uDdtuwtpwNurk2y7Fw==" },
"GodotSharpEditor": { ... "contentHash": "Pl2L2ppnXyDuiQ5tqp208/yFsdFUF3x+e81GOhZNLoaudaSOQ6p/Lf12/cUiDj2g/flI3Kdf+LYz+2MDs8/DtQ==",
  "dependencies": { "GodotSharp": "4.7.2" } },
```
`grep -c -i godot`: core 0, game 4, multiplayer-abstractions 0, tests/verification 0, tools/code-rules 0. [VERIFIED]

`src/godot-game/tools/verification/toolchain.json:14,38-49` [VERIFIED: read]:
```
"feeds": ["https://api.nuget.org/v3/index.json", "../../.local/nuget/feed"],
"managedPackageArchive": "win32-x64",
"godotPackages": [
  { "id": "Godot.NET.Sdk", "version": "4.7.2", "sha256": "75aad61e35072f903a800032caf361e7010e44bfa290be3e44dcde3453707118" },
  { "id": "Godot.SourceGenerators", "version": "4.7.2", "sha256": "ce2beb0b75bfb81b94982bdaf7234fc681edd4cf024606c6baf6e40625e0ca4e" },
  { "id": "GodotSharp", "version": "4.7.2", "sha256": "3d1ed30c7cd261e86fa4d3217baf65f9d4f6b48be9c702933e8e4ef180147e71" },
  { "id": "GodotSharpEditor", "version": "4.7.2", "sha256": "16b6ca688ef589617e658b825d189fb70909bba8d2a81acb4f1c7942a744afee" }
],
"packageSignature": "Archive nupkgs are unsigned; authenticity derives from verified official archive SHA-512 and exact payload SHA-256, not a NuGet signature claim.",
```
toolchain.json has no `managedPackages` key. It has `managedPackageArchive`, `godotPackages` and `feeds`.

`src/godot-game/tools/workspace-paths.cjs:91-96,120-123` [VERIFIED: read]:
```
nuget: {
  packages: path.join(shared, 'nuget', 'packages'),
  http: path.join(shared, 'nuget', 'http'),
  scratch: path.join(shared, 'nuget', 'scratch'),
  feed: path.join(local, 'nuget', 'feed'),
},
...
NUGET_PACKAGES: process.env.PHASE1_PACKAGE_CACHE ?? where.nuget.packages,
NUGET_HTTP_CACHE_PATH: where.nuget.http,
NUGET_SCRATCH: where.nuget.scratch,
```
The shared packages folder is `<shared>/nuget/packages`. For the main checkout, `shared` is `<main>/.local` (lines 52-79: KZ_SHARED_LOCAL, then the parent of the git common dir plus `.local`, then a standalone checkout). The relative path `../../.local/nuget/packages` from `src/godot-game/NuGet.config` therefore names the **same folder** in the main checkout. In a linked worktree it names that worktree's own `.local/nuget/packages`.

### NuGet behavior, proved in scratch (`.../scratchpad/nuget-research/exp`)
1. **A relative `globalPackagesFolder` resolves from the config file's folder.** The config at `repo/src/cfg/NuGet.config` contained `value="../../.local/nuget/packages"`, and the restore installed into `repo/.local/nuget/packages`. [VERIFIED: scratch restore] Docs: "A relative path can be used in project-specific `nuget.config` files. This setting is overridden by the `NUGET_PACKAGES` environment variable, which takes precedence." [CITED: learn.microsoft.com/en-us/nuget/reference/nuget-config-file]
2. **`NUGET_PACKAGES` takes precedence over `globalPackagesFolder`.** A restore with `NUGET_PACKAGES=pkgs2` used `pkgs2`. [VERIFIED: scratch] [CITED: learn.microsoft.com/en-us/nuget/consume-packages/managing-the-global-packages-and-cache-folders: "The environment variable takes precedence over the configuration setting."]
3. **The MSBuild SDK resolver for `Sdk="Godot.NET.Sdk/4.7.2"` uses the same NuGet.config and the same `globalPackagesFolder`.** `godot.net.sdk/4.7.2` landed in `repo/.local/nuget/packages`, its `.nupkg.metadata` had `"source": "https://api.nuget.org/v3/index.json"`, and `%USERPROFILE%\.nuget\packages` was not touched (its mtime is unchanged at 2026-12-01 20:05). [VERIFIED: scratch] The resolver reads the NuGet.config found from the project folder and ignores `--configfile` (NuGet/Home#7855). It does apply package source mapping (NuGet/Home#13471). [CITED: github issues, MEDIUM]
4. **Stale bytes in the packages folder fail with NU1403 and are never re-downloaded.** This holds in both normal and `--locked-mode` restore: `error NU1403: Package content hash validation failed for GodotSharp.4.7.2. The package is different than the last restore.` After the `godotsharp/4.7.2` folder was deleted, `--locked-mode` re-downloaded the package from nuget.org and passed. [VERIFIED: scratch]
5. **`--force-evaluate` silently re-pins stale cached bytes.** With archive GodotSharp in the folder, `dotnet restore --force-evaluate` succeeded and wrote `7lbJ...` (the archive hash) into the lock. **Evict before regenerating.** [VERIFIED: scratch]
6. **The Godot 4.7.2 editor build command** (`modules/mono/editor/GodotTools/GodotTools/Build/BuildSystem.cs` at the pinned commit `ed1daf0bf`) is `dotnet build <res://...csproj> -c <cfg> -p:GodotTargetPlatform=...`. It inherits the editor's environment and sets only `DOTNET_CLI_UI_LANGUAGE`. It adds no NuGet fallback folder or source; this machine has no `%APPDATA%\NuGet\config\*.config` and no Godot `GodotNuGetFallbackFolder`. As a result, NuGet.config discovery runs from `src/godot-game/game/` upward and finds `src/godot-game/NuGet.config`, and an editor started from a shell where `NUGET_PACKAGES` is set uses that variable. [VERIFIED: gh api source at the pinned commit, local filesystem]
7. **A user-level config still merges.** The restore listed `C:\Users\User\AppData\Roaming\NuGet\NuGet.Config` among the configs used. `<packageSources><clear/>` and `<fallbackPackageFolders><clear/>` neutralize its sources and fallback folders. [VERIFIED: scratch -v n output]

### Current cache state (read-only)
- In the shared folder `D:/Work/Games/KingdomZombies/.local/nuget/packages`, `godot.sourcegenerators`, `godotsharp` and `godotsharpeditor` hold **archive** bytes (metadata source `D:\Work\Games\KingdomZombies\.phase1\feed`). `godot.net.sdk` **already holds nuget.org bytes**: `ZzET...`, source nuget.org, with `.signature.p7s`. Eviction therefore has to remove three folders; the SDK folder already passes.
- `%USERPROFILE%\.nuget\packages` holds archive bytes for all four packages, written 2026-12-01 from the `kz-07` worktree feed. Once `globalPackagesFolder` is set the repository never reads this folder, so leave it alone.

## Inventory: every place the feed is wired (excluding `.planning`)

| File:line | What it does | Required change |
|---|---|---|
| `src/godot-game/NuGet.config:5,9-14` | `godot-verified-archive` source `../../.local/nuget/feed` and its 4-ID mapping | Remove the source and mapping. Add `<config><add key="globalPackagesFolder" value="../../.local/nuget/packages"/></config>` and `<fallbackPackageFolders><clear/></fallbackPackageFolders>`. Keep nuget.org with mapping `*` |
| `tools/verification/toolchain.json:14` | `feeds` lists 2 sources | `["https://api.nuget.org/v3/index.json"]` |
| `toolchain.json:38` | `managedPackageArchive: "win32-x64"` | Remove |
| `toolchain.json:39-44` | `godotPackages[].sha256` = archive nupkg | Replace with the nuget.org `sha256` and add `contentHash` (table above) |
| `toolchain.json:49` | `provenance.packageSignature` (unsigned archive note) | Rewrite: nuget.org repository signature, owner `godotengine`, lock contentHash pin |
| `tools/verification/bootstrap.cjs:139,153` | `validateManifest` requires `managedPackageArchive` | Drop the requirement and its check |
| `bootstrap.cjs:180` | `declarations` requires exactly 2 sources including the feed | Require 1 source (nuget.org). Optionally assert `globalPackagesFolder` and the fallback `<clear/>` |
| `bootstrap.cjs:291-301` | Acquires the **Windows archive even on Linux**, then hash-checks and copies 4 nupkgs to `nuget.feed` | Delete. Linux no longer downloads the Windows archive. Replace with the eviction step (below) |
| `bootstrap.cjs:366-373` | Copies NuGet.config to the run folder and rewrites the feed path (`NUGET_FEED_REWRITE`) | Delete the rewrite. Restoring with the repository config is fine; `NUGET_PACKAGES` from `environment()` (line 89) wins over the relative folder |
| `bootstrap.cjs:399-400` | `ensure(... at.nuget.feed ...)` | Remove `feed` |
| `bootstrap.cjs:350-361` | `validateEnginePackages` uses `godotPackages` ids/versions | Unchanged (it reads ids and versions only) |
| `tools/workspace-paths.cjs:5,95,260` | `nuget.feed` location; `printEnv` creates it | Remove `feed` from `locations` and from `ensure` |
| `workspace-paths.cjs:141` and `tests/verification/WorkspacePaths.cs:174` | LEGACY_MAP `.phase1/feed -> local nuget/feed` | **Keep** (historical identity map; the rebind-gates history and residue gates depend on it) unless provenance rows stop using the identity |
| `tests/verification/WorkspacePaths.cs:14,38-39` | `NuGetFeed` property | Remove after the callers change |
| `tests/verification/ConfigurationTests.cs:339-342` | ac-01 clean-root restore rewrites the feed path in the copied config | Delete the rewrite. `Dotnet()` sets `NUGET_PACKAGES` (WorkspacePaths.cs:118), so the copied relative `globalPackagesFolder` is overridden |
| `ConfigurationTests.cs:370-372` (case `pins.generated-report`) | Hashes `NuGetFeed/Godot.SourceGenerators.4.7.2.nupkg` against `ce2beb...` | Point at `NuGetPackages/godot.sourcegenerators/4.7.2/godot.sourcegenerators.4.7.2.nupkg` = `d6f51b66...`, or at the DLL `17008ad2...` |
| `tests/verification/PinsTests.cs:70-78` (case `pins.observed-generator`) | Node mutation reads `.local/nuget/feed/Godot.SourceGenerators.4.7.2.nupkg` | Read the packages-folder nupkg (resolve through `workspace-paths` because the folder is shared) |
| `tests/verification/PinEdgeTests.cs:55,68` | Permutes `godotPackages`; location text "project/feed" | Wording only |
| `tests/verification/EngineGeneratedTests.cs:393-395,876-879` (case `engine.generated-origin`) | Reads row `package` (`.phase1/feed/...`) and expects `ce2beb...`; producer `packageSha256` | See the provenance cascade |
| `tests/verification/ExemptionValidator.cs:541,629-630` | Hard-coded `.phase1/feed/Godot.SourceGenerators.4.7.2.nupkg` and `ce2beb...` | See the provenance cascade |
| `tools/asset-pipeline/export.cjs:17-22,535-536` | `feedConfig()` rewrites the feed in the export source copy and fails on `NUGET_FEED_REWRITE` | Remove. The publish already passes `RestorePackagesPath`/`NuGetPackageRoot` = shared packages (lines 544-547) |
| `tools/asset-pipeline/content.cjs:43` | `feedPath()` | Remove |
| `tools/asset-pipeline/scenarios.cjs:353-358,374-379,455-458` | Rendered-source proof copies the 4 feed nupkgs, records `godotFeed`, builds with `-p:RestoreSources=<copied feed>` | Rework: drop `godotFeed` and the feed `RestoreSources` (shared `RestorePackagesPath` already has the packages), or record the packages-folder nupkgs by the new sha256 |
| `tools/asset-pipeline/cases/export-layout.cjs:115`, `asset-pipeline/required-cases.json:24,65`, `game-tests/catalog.cjs:151`, `game-tests/catalog.json:788` | "pinned local Godot feed/cache" and "verified/authenticated feed" setup text | Wording. These are catalog data, so check whether their hashes are bound (asset-bindings.cjs) |
| `tools/workspace-migrate.cjs:126-130` | Legacy `.phase1/feed` move, verified by `toolchain.godotPackages[].sha256` | After the sha256 values change, the verifier would refuse the archive bytes. Turn it into `delete` (the feed is obsolete) or keep its own archive hashes |
| `tools/workspace-migrate.test.cjs:118,139,147,157,228-232,259-262,321,394` | Fixture feed move | Update with the row above |
| `tools/workspace-cleanup.cjs:15` | `LEGACY_DURABLE` contains `feed` (legacy `.phase1/feed`) | Optional; `.local/nuget` stays kept wholesale (line 12) |
| `tools/workspace-cleanup.test.cjs:257,273` | Asserts `.local/nuget/feed/f.nupkg` is kept | Drop the feed fixture or keep it (still under `nuget`) |
| `tools/workspace-paths.test.cjs:74` | Asserts `where.nuget.feed` | Remove |
| `docs/workflow/setup.md:76,96,103,119` | Describes the feed, the Windows-archive packages on Linux, unsigned provenance, and migration | Rewrite. Document the `NUGET_PACKAGES` override and the one-time eviction |
| `docs/architecture/repository-layout.md:25,60` | Layout row `nuget/feed/` | Update (keep the legacy row if LEGACY_MAP stays) |
| `docs/workflow/cleanup.md:76,79,88` | Mentions the feed | Update (linked worktrees can now hold an editor-populated `.local/nuget/packages`) |
| `docs/workflow/verification.md:47` | "authenticated engine feed" | Update |
| `docs/workflow/platform-proof.md:98` | Historical proof text | Leave it (historical record) |
| `src/godot-game/README.md:22` | "verified local Godot feed" | Update |

No GitHub workflow references the feed (`.github` grep found nothing).

## The provenance cascade (largest planning item)

Rows quoted from `docs/code/engine-generated-spans.json:15-17` [VERIFIED: read]:
```
"producer": "Godot.SourceGenerators/4.7.2",
"package": ".phase1/feed/Godot.SourceGenerators.4.7.2.nupkg",
"packageSha256": "ce2beb0b75bfb81b94982bdaf7234fc681edd4cf024606c6baf6e40625e0ca4e",
```
Occurrence counts: `engine-generated-spans.json` has 448 `package` values and 449 `packageSha256` values; `generated-callsite-adaptations.json` 46/47; `generated-layout-adaptations.json` 5/5; `generated-syntax-adaptations.json` 2/2; `engine-adaptations.json` 0/1. A precedent exists: the xunit rows already use packages-folder identities such as `".phase1/packages/xunit.v3.core.mtp-v2/4.0.2/xunit.v3.core.mtp-v2.4.0.2.nupkg"`.

Recommended retarget: `package` becomes `.phase1/packages/godot.sourcegenerators/4.7.2/godot.sourcegenerators.4.7.2.nupkg` (LEGACY_MAP: `.phase1/packages` -> shared `nuget/packages`), and `packageSha256` becomes `d6f51b66fa17550bcfcbc38aae340e71f1c7298b24236df0935e4edcd67454be`. The generator DLL is unchanged, so `generatedSourceSha256`, `textSha256` and the spans stay valid.

Dependent hashes: `tools/verification/required-cases.json` binds the SHA-256 of each register file at lines 6212-6224, 18636, 19104, 19697, 20165 and 21959, and has `sourceSetSha256` values that cover the changed test sources. Regenerate them with the repository tools rather than by hand:
- `node src/godot-game/tools/verification/ac08-bindings.cjs --write`. It derives from HEAD and refuses a dirty tree, so commit the source changes first.
- `node src/godot-game/tools/verification/asset-bindings.cjs --write`, if asset catalogs change.
- Then check with `ac08-bindings.cjs --check`, `current-replay.cjs --check` and `rebind-gates.cjs` (`ac08`, `residue` and `history` gates).

The hash of `required-cases.json` itself is not recorded anywhere (grep found nothing). [VERIFIED: grep]

## Architecture Patterns

### Target NuGet.config
```xml
<configuration>
  <config>
    <add key="globalPackagesFolder" value="../../.local/nuget/packages" />
  </config>
  <fallbackPackageFolders>
    <clear />
  </fallbackPackageFolders>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
```
This exact file restored the Godot SDK and all three packages in scratch. [VERIFIED: scratch]

### Eviction step (bootstrap, under the existing toolchain lock)
For each `godotPackages` item, with `dir = <NUGET_PACKAGES or where().nuget.packages>/<id.toLowerCase()>/<version>`:
- If `dir/.nupkg.metadata` exists and its JSON `contentHash` differs from `item.contentHash`, delete `.nupkg.metadata` **first**, then delete `dir` recursively. NuGet docs recommend deleting `.nupkg.metadata` first because restore uses it "to check if a package has been extracted successfully". [CITED: managing-the-global-packages-and-cache-folders]
- If `.nupkg.metadata` is missing but `dir` exists, the extraction is incomplete; delete `dir`.
- After the engine-probe restore, verify that each folder's `.nupkg.metadata` `contentHash` equals the pin. This also gives Godot.NET.Sdk an integrity pin, which no lock can provide.

Run the step from `bootstrap --prepare` and from the start of the probes, before any restore. Optionally also delete the per-checkout `.local/nuget/feed/` leftover.

### Lock regeneration sequence (Git Bash, checkout root, Node on PATH)
```sh
eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)"   # sets NUGET_PACKAGES etc. (workspace-paths.cjs:257-266)
node src/godot-game/tools/verification/bootstrap.cjs --prepare         # after the change: evicts the 3 archive folders
dotnet restore src/godot-game/KingdomZombies.slnx --force-evaluate -p:NuGetAudit=false
git diff --stat   # expect ONLY src/godot-game/game/packages.lock.json, 3 contentHash lines
dotnet restore src/godot-game/KingdomZombies.slnx --locked-mode -p:NuGetAudit=false
```
PowerShell: `node src/godot-game/tools/workspace-paths.cjs --print-env powershell | Out-String | Invoke-Expression` (setup.md:81). `KingdomZombies.slnx` lists all five projects. [VERIFIED: read]

Central package management (`Directory.Packages.props`: `ManagePackageVersionsCentrally`, `CentralPackageTransitivePinningEnabled`, three `GlobalPackageReference`) is unaffected. The Godot packages are implicit `PackageReference`s from `Godot.NET.Sdk/Sdk/Sdk.targets:33-37` with `IsImplicitlyDefined="true"` and are already accepted. The lock stays `"version": 2` (CPM). A scratch project without CPM wrote version 1, so do not compare formats against it.

### Anti-patterns
- Evicting by `.nupkg.sha512`: for signed nuget.org packages it never equals the lock contentHash, so eviction would loop or delete good packages.
- Regenerating locks before eviction, which re-pins the archive hashes (fact 5).
- Copying NuGet.config elsewhere and restoring **without** `NUGET_PACKAGES`: the relative `globalPackagesFolder` then resolves next to the copy (bootstrap run folder, ac-01 clean root, export source copy). All current copy sites set `NUGET_PACKAGES` or `RestorePackagesPath`; keep it that way.
- Hand-editing `required-cases.json` binding hashes. Use the `--write` tools.

## Common Pitfalls

1. **Branches that have not merged this change, including Phase 7 in `kz-07`, break after eviction.** Their locks still pin the archive hashes, their runners use the same shared `NUGET_PACKAGES`, and after eviction the folder holds nuget.org bytes, so they hit NU1403 in reverse. Their bootstrap also re-copies the archive feed, which does not help. Mitigations: merge this change and then merge dev into Phase 7 before running Phase 7 runners again; or temporarily point `PHASE1_PACKAGE_CACHE` at a separate folder on the old branch. State this in the PR and in STATE.md.
2. **Editor and runners use different `NUGET_SCRATCH` folders but the same packages folder.** The editor without the isolation env uses `%TEMP%\NuGetScratch` and `%LOCALAPPDATA%\NuGet\v3-cache`; NuGet.config cannot redirect either (environment variables only). NuGet warns: "If different processes use different temp directories, but the same global-packages ... various errors might occur." [CITED: managing-the-global-packages-and-cache-folders] Document "do not build in the editor while a runner restores", or launch the editor from a `--print-env` shell.
3. **The editor in a linked worktree without the env** downloads into that worktree's own `.local/nuget/packages`. This is safe because `/.local/` is in `.gitignore:6` and cleanup keeps `.local/nuget`, but it contradicts cleanup.md:88 ("in a linked worktree ... `.local/nuget/` normally stay empty"). Update that doc.
4. **Godot.NET.Sdk had no lock pin before and has none now.** Its integrity used to come only from the feed copy's sha256. Keep a pin through the bootstrap `.nupkg.metadata` check, or accept nuget.org repository-signature validation alone. The planner decides.
5. **`signatureValidationMode=require` plus `trustedSigners` is optional hardening.** It would apply to every package (Meziantou, Roslynator, xunit...) and needs a nuget.org repository trust entry with an owners list. Out of scope unless the creator asks.

## Environment Availability

| Dependency | Available | Version |
|---|---|---|
| .NET SDK | yes | 10.0.404 (`C:\Program Files\dotnet\sdk`) |
| Node | yes | 24.22.1 (shared `.local/tools/node`) |
| nuget.org reachability | yes | restore and flatcontainer downloads OK |
| gh CLI | yes | used for the Godot source fetch |
| Python | no (Store alias only) | not needed |

## Validation Architecture

| Need | Command |
|---|---|
| Node unit tests touched | `node --test src/godot-game/tools/workspace-paths.test.cjs src/godot-game/tools/workspace-cleanup.test.cjs src/godot-game/tools/workspace-migrate.test.cjs src/godot-game/tools/asset-pipeline/export-guards.test.cjs src/godot-game/tools/verification/bindings.test.cjs` |
| Pins and feed cases | `node src/godot-game/tools/verification/check.cjs --cases pins.observed-generator,pins.generated-report,pins.generator,pins.permutation,edge.rule-01.ordering,ac-01.complete,engine.generated-origin` |
| Bootstrap probes | `node src/godot-game/tools/verification/bootstrap.cjs --probe pins` and `--probe engine` |
| Bindings | `node src/godot-game/tools/verification/ac08-bindings.cjs --check`, `current-replay.cjs --check`, `rebind-gates.cjs --base origin/dev ac08 residue history` |
| Editor-path proof (the actual goal) | In a scratch copy or a fresh clone, with **no** `NUGET_PACKAGES` set: `dotnet build src/godot-game/game/KingdomZombies.csproj -c Debug -p:GodotTargetPlatform=windows`. This is what the 4.7.2 editor runs. Expect `.local/nuget/packages` to fill and `%USERPROFILE%\.nuget\packages` mtimes to stay unchanged |
| Negative proof | Put archive bytes into a scratch `NUGET_PACKAGES` and expect NU1403; then run the eviction and expect a pass |

Follow `docs/workflow/local-testing.md` for group selection.

## Security Domain
- V14 Configuration/supply chain: the lock `contentHash` (pins exact bytes) plus nuget.org repository signatures with owner `godotengine` replace "archive SHA-512 + payload SHA-256". The bootstrap still verifies the native engine archive (`archives.*.sha512`, `executableSha256`).
- Threat: substituted package bytes in the shared folder, e.g. from a stale branch. Mitigation: NU1403 fails closed (fact 4), plus the bootstrap contentHash check.
- Downloads in this research went to an isolated scratch folder and were never executed. The only MSBuild evaluation of the downloaded SDK props/targets was a restore, and those files are byte-identical to the archive SDK the project already uses.

## Assumptions Log

| # | Claim | Risk if wrong |
|---|---|---|
| A1 | The SDK resolver honors `NUGET_PACKAGES` the same way as `globalPackagesFolder`. Only the `globalPackagesFolder` case was isolated; the env case was not isolated for the SDK | Low: runners already resolve the SDK into the shared folder today (`godot.net.sdk` metadata source is nuget.org) |
| A2 | `ac08-bindings.cjs --write` regenerates every `required-cases.json` hash affected by the register edits | Medium: some bindings may need `asset-bindings.cjs` or manual cohort work. Run `--check` and the rebind gates |
| A3 | The rendered-source and export Phase 4 proofs can drop `godotFeed` without invalidating closed evidence | Medium: these are historical proofs; the planner may only adjust the live code paths |

## Open Questions
1. **Should the provenance rows move to the packages-folder nupkg (`d6f51b66...`) or to the generator DLL (`17008ad2...`)?** The nupkg option matches the xunit precedent and keeps the field semantics; the DLL option is immune to repackaging. Recommendation: the nupkg, following the precedent.
2. **What happens to the Windows archive download on Linux?** Removing it saves one archive download, but `platform-proof.md` describes the old flow historically. Recommendation: remove it from code and leave the historical text.
3. **Where should eviction run?** Recommendation: in `bootstrap --prepare` and the probes, plus one documented line for the creator ("after pulling, run bootstrap --prepare once before opening the editor"). Nothing runs before the editor's first `dotnet build`, so the main checkout needs that step once.

## Sources
- learn.microsoft.com/en-us/nuget/reference/nuget-config-file: globalPackagesFolder relative path and precedence, fallbackPackageFolders, packageSourceMapping
- learn.microsoft.com/en-us/nuget/consume-packages/managing-the-global-packages-and-cache-folders: NUGET_PACKAGES precedence, scratch-sharing warning, `.nupkg.metadata` deletion order
- github.com/godotengine/godot @ ed1daf0bf: `modules/mono/editor/GodotTools/GodotTools/Build/BuildSystem.cs`, `BuildManager.cs`, `BuildInfo.cs`
- [NuGet/Home#7855](https://github.com/NuGet/Home/issues/7855) (the SDK resolver reads the project-adjacent config); [NuGet/Home#13471](https://github-users.yhajoa.workers.dev/NuGet/Home/issues/13471) (the SDK resolver applies source mapping)
- Scratch experiments: `C:/Users/User/AppData/Local/Temp/claude/s/512949082982/scratchpad/nuget-research/` (`compare.txt`, `exp/`)

**Valid until:** 2027-01-03. The figures are stable as long as 4.7.2 stays pinned.

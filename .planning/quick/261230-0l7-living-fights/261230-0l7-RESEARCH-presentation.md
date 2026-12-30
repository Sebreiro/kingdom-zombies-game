# Quick task 261230-0l7: research on the fight presentation

Paths: `F/` = `src/godot-game/game/foundation`, `T/` = `src/godot-game/tools`, `C/` = `src/godot-game/core`, `I/` = `src/godot-game/game/inspection`. This comes from reading only; nothing was run.

## Main facts
- **The public state has no damage amount, attacker, blow style, health or stagger.** Actors publish `FlinchAt`, `StrikeAt/Until`, `Strike`, `StrikeHand` and `StrikeTurn` (`C/projections/ViewProjections.cs` ~136-165). Zombies send even less (`HostileProjections.cs:94,167`; `HostileEntry`).
- **Armour sounds already exist and play:** `hit.armor.light`, `hit.armor.plate`, `hit.cloth` (`F/sound/characters/SoundStrikes.cs:184,191-205`).

## 1. Rig generator
- **Clip format:** keys `[time, {joint: value}]` through `timeline()`. Examples: `T/character-rig/lib/strikes.cjs:31+`, `falls.cjs:26` (`death`). Poses are authored once and `solve.cjs` fits all 8 bodies.
- **Add a clip:** `add(name, length, loop, pose, {fps, solved, additive})` in `lib/clips.cjs:42-87`, then list it in `UPPER`/`FULL` (:31-32).
- **Tree:**
  - `actions()` wires every UPPER/FULL entry automatically (`tree.cjs:73,113,118`).
  - New additive layers go in `ADDITIVE` (`tree.cjs:22`, `falls.cjs:140`), and need a new blend in `F/rig/RigActor.cs:152,203`.
  - A walking limp needs a gait blend point (`tree.cjs:19`) or an additive layer.
- **Metadata:** contact times and lengths come from `facts()` (`clips.cjs:96`).
- **Regenerate:** `node src/godot-game/tools/character-rig/generate.cjs --write`, then `node src/godot-game/tools/verification/asset-bindings.cjs --write`. The second refuses a tree with other uncommitted changes.
- **Checks that pin the output:**
  - `T/character-rig/generate.test.cjs:30-50` (clip and node lists), :131 (current output), :392 (hashes).
  - `T/asset-pipeline/cases/animation.cjs:206-262`: exact strike table (any extra `strike_*` clip fails, so name a kick or heavy differently or extend it), exact tree inputs, `FLINCH` timing. Negative control at :293.
  - `bow-work.cjs` also refers to the rig.
  - `lib/documents.cjs:165` writes `FLINCH`.

## 2. Runtime rig
- **Flow:** `EquipmentProjectionSubject` → `RigMotion.Advance` (`F/rig/RigMotion.cs:30`) → `RigFrame` → `RigActor.Show` (:125).

| Need | Hook |
|---|---|
| Reaction variants | `RigMotion.Flinch` :228, 300 ms, peak at 70 ms; one additive pose |
| Wind-up (zombie), heavy, kick | `RigHands.Choose` :20, `Strike` :89; `RigStrike.Seek` ~:104 starts with the arm already drawn back (`DrawnBack`) and lands at 50 ms |
| Knockdown (fall, lie, get up) | new highest-priority `RigAct` in `RigHands.Choose`; `RigMix.Advance` :17 must force `Full` even when not idle; also exclude it in `RigActor.Act` :287 |
| Limp, hold side | beside `Tired` (`RigMotion.cs:122`) or in `RigLegs`/`RigGait` |
| Pain face | `RigMotion.Face` :209 |

- **Subject fields:** `F/inventory/EquipmentProjectionSubject.cs:90-163`. A new field also needs `Moved()` (:169), or interpolation drops it.
- **Parsers:** `FoundationEquipmentProjection.cs` `Live`; for zombies `HostileRows` → `EquipmentProjectionZombies.cs:20`.
- **Hostiles have no `StrikeHand`,** so their blow follows the strike count.

## 3. Ragdolls
- **Takeover:** `DiedAt` → `RigMotion.Fall` :165 → `FoundationActorArt.cs:111-122` → `RigActor.Fall` :92 → `RigRagdoll.Fall` (:39). The push comes from `F/world/DeathBlow.cs:21`.
- **Blockers for living use:**
  - `_ragdoll` is never cleared, and `Show` returns before the tree (`RigActor.cs:135-140`).
  - Hands drop their items (`Lie` :245, `RigLayers.Drop` :113).
  - `Rest` marks the figure settled, so it skips turns.
  - Fallen rigs are not pooled (`CrowdBudget.cs` ~:82).
  - Physics starts from the local pose, so machines could show different lying poses.
- **Recommendation:** authored fall/lie/get-up clips keyed to a host timestamp and variant number. `death` (`falls.cjs`) already holds forward and backward falls to split. A physics fall would need a pose capture and a blend into the get-up clip; no such blend exists.

## 4. Effects
- **Pattern to copy:** the pure `EffectLedger` (`F/campaign/EffectLedger.cs`) lists pictures from drawn state and time; `SplashView` (`F/campaign/surfaces/SplashView.cs`) keeps one sprite per picture. There is no pool and no particle system in the game; the hub has particles (`I/world/WorldEffectScene.cs:138`).
- **Limits:** 4 of a kind, 24 together (`EffectLedger.cs:61,64`).
- **Bloater stain:** 0.5 alpha, 3 s fade (:30,51). Lifetime comes from `zombies.json` `bloater.lifetimeSeconds` (:69). It derives from the corpse row, so late joiners see it. Flinches are transient, so **blood drops need a local memory** (like `PortalFlash`) and a late joiner misses them.
- **Stuck arrows:** `F/world/FoundationStuckArrows.cs`, `StuckArrows.cs`. Flying arrows: `FoundationAppearance.cs:155`. Portals: `PortalStage`/`PortalFlash`/`PortalView`.
- **`presentation.json` effects:** I found no runtime reader. `T/asset-pipeline/cases/data-campaign.cjs:157` pins `bloodParticles:0, dismemberment:false`.
- **`effects-portals.json`:** SplashView reads parts, colours and `splashFrames`. `T/asset-pipeline/cases/world.cjs:262-275` pins 51 effect IDs, 176 parts and `bloodParticles:0`; a `blood` negative control is at :277.
- **Existing FX-08 rows:** `character.hit`, `character.death`, `recovery.*`. SplashView does not use them.
- **Spec:** FX-08 says "blood detail optional" and must not obscure equipment or corpse selection (`assets-and-resources.md:393`). Blood fades separately from loot (`initial-spec.md:394`). `hub-smoke.cjs:102` asks for restrained blood, no dismemberment.

## 5. Stains on layers
- Layers are skinned `Polygon2D`s sharing one sheet per body. `RigLayers.Wear` (:68-83) sets `SelfModulate` for broken items and resets it on every wear change.
- **Tint:** easy, but colours the whole piece. **Shader:** possible (`SplashView.TintCode`, `portalShader`); there are no `.gdshader` files. **Overlay:** generate hidden stain layers in `lib/layers.cjs` with a new slot; exclude it in `RigLayers.cs:87`.
- Clear stains in `RigActor.Enter` (:61), because rigs are reused.

## 6. Camera and time
- There is no camera node. The world node moves: `F/session/FoundationView.cs:104-134` (0.15 s smoothing), `F/hud/WorldCamera.cs`. No shake exists.
- `world.Position.X` is read back by smoothing (:117), crowd culling (`FoundationAppearanceCrowd.cs:122`), sound and map (`RootScene.cs`, `RootCampaign.cs:113`). Keep a kick separate from the stored camera.
- **Drawn time:** `AppearanceTimeline.Next` (`F/world/AppearanceTimeline.cs:26`); guests run slightly behind. Rigs seek by `frame.Elapsed`.
- **Hit pause:** hold only the `elapsed` passed to `art.Apply` (`FoundationAppearanceCrowd.cs:90`) for attacker and victim, starting at `StrikeAt + 50 ms`. Keep `At` moving, or freeze it visually for a few frames. Never touch the timeline.
- The attacker must be guessed as sound does (`SoundStrikes.Attacker` :207), or published by the host.

## 7. Sound
- **Add a cue:** a function and `cues` row in `T/character-audio/lib/effects/*.cjs` → `node src/godot-game/tools/character-audio/generate.cjs --write` → asset-bindings → `SoundCues.All` (`F/sound/library/SoundCues.cs:22`; a test keeps it equal to the document) → `SoundRank` (:34; unknown families rank 1) → a playing rule in `SoundStrikes`.
- **Tests:** `T/character-audio/generate.test.cjs:58-124`; `SoundCatalogTests`, `SoundMixTests`.
- **Timing:** contact is in `SoundHands` and must match `RigStrike`. `FallMilliseconds` = 340 (`SoundStrikes.cs:117`).
- **Reusable:** `death.fall`, `effort.strike`, `hit.armor.*`, `hit.cloth`. **Missing:** get-up effort, heavy swing, kick, blood splat.
- **Approval:** the creator's checksum (`T/asset-pipeline/cases/audio.cjs:9,52-57`) covers the recorded AU-01–15 bank, not `generated.json`. U-17 of 261229-h2s says "every sound file" is covered; the code does not support that. Do not edit `audio-actions.json`.

## 8. HUD
- Hand tiles: `F/hud/HudPaneActions.cs:37-38,120`. The cooldown shade (:138,180) uses `LeftShade/RightShade` (`FoundationHudState.cs` ~:137). A charge bar fits beside `Condition` (:136).
- Damage: `ShowsDamage` (`FoundationHudState.cs:209`) → 250 ms red edge pulse (`HudRunScene.cs:83`, `HudPaneVitals.cs:77`).

## 9. Inspection hub

| Page | New content |
|---|---|
| Rig: clips, body, slots | Automatic (`I/rig/RigPanel.cs:50-66`); a clip missing from the JSON fails. Opening pose is manual (`RigDefaults.cs:34`) |
| World effects | Automatic from `effects-portals.json`, so blood drawn only in game code will not appear |
| Audio | Only the two recorded packs (`I/AudioPreview.cs:259`); **generated cues are not listed** |
| Ragdoll, hit pause, reactions in motion | No page; needs a manual scenario |

## 10. Crowd limits (`F/campaign/CrowdBudget.cs`)
- Rigs exist only within 28-30 u; 3 ms build time per frame; 16 pooled per body.
- Above 60 rigs they move every 2nd frame, above 120 every 3rd (`Every`).
- `Always` (~:97) gives strikers and flinchers every frame. **Add knockdown, reaction and wind-up there**, but a large melee then removes the saving.
- `RigMotion` clamps a step to 250 ms (:53).
- Sound: 24 voices, 4 per cue.

## Traps
1. (b), (c), (e), (f), (g) need new host fields: blow kind, direction, wounded step, wind-up start, knockdown start and variant. That touches core, snapshot, protocol and parsers.
2. Damage counts at `StrikeAt`, before the drawn blow. A true wind-up needs a host-side delay or an announced start.
3. `FlinchAt` is set only when health drops (`C/combat/RunDamage.cs:38-41`), so fully blocked hits give no signal.
4. Zombie flinches are published for 300 ms only; longer reactions need local memory or a longer window.
5. A camera kick written into `world.Position` drifts smoothing and may shift aim.
6. `bloodParticles:0` is pinned in two pipeline checks and their controls. Change them deliberately, or draw blood outside those packs.
7. Rig scenes are already 0.8-1.0 MB each, and every clip is multiplied by 8 bodies. I did not check for a size limit.
8. Sound, `RigStrike`, `SoundHands` and `animation.cjs` duplicate timings; heavy and kick must change all of them.

**Open questions:** Should stains survive for late joiners? Is a limp public for players, or only for zombies?

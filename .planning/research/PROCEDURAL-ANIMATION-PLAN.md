# Procedural skeletal animation plan

Status: proposal for creator review (2026-12-18). Replaces the sprite-sheet character animation. Written from the Godot documentation and the 0.1 specification only; the current animation implementation was not used as input and is not reused.

## 1. Goal and hard rules

- Every character pose is computed in C# each frame from the character's state. No `Animation` resources, no `AnimationPlayer`, no keyframe tracks, no frame sheets for character motion.
- One rig standard per body type, reused by every character of that type. A new character is a new skin and a motion profile, never new motion code.
- Animation is presentation only. It never drives gameplay: hit timing, reach and movement come from gameplay, and the pose follows them.
- Scale target: about 300 zombies, 100 survivors and wildlife in a run; 4 LAN peers; 1280×720.
- Pinned engine: Godot .NET 4.7.2. Docs read: 4.8 `stable`. Every engine assumption below is checked on 4.7.2 in the spike (step 0).

## 2. Engine facts and the decisions they force

| Documented fact | Decision |
| --- | --- |
| `AnimationTree` plays only `Animation` clips from an `AnimationPlayer`/library; every leaf is a clip. | Do not use `AnimationTree` or `AnimationPlayer` for characters. Its state machine, blend spaces and `OneShot` are rebuilt as a small C# layer (§3) that blends parametric poses instead of clips. |
| `SkeletonModificationStack2D` and every `SkeletonModification2D*` (TwoBoneIK, LookAt, Jiggle, FABRIK, CCDIK) are marked **Experimental**; their execution order relative to animation output and the `execution_mode` values are undocumented. | Do not use modification stacks. Two-bone IK, look-at and jiggle are a few lines of math each; implement them in C# with known order and tests. |
| `Bone2D` is a `Node2D`; any `Node2D` child follows it. `Bone2D.Rest` is the reset pose, `ApplyRest()` restores it. `Skeleton2D` holds the bone list (`GetBoneCount()`, `GetBone(i)`, depth-first order) and "Overwrite Rest Pose". | Rig = `Skeleton2D` + `Bone2D` hierarchy with rigid `Sprite2D` parts as children of bones (cutout rig). Code writes `Bone2D.Rotation` (and `Position` for the root only). |
| `Polygon2D` skinning needs manual weight painting in the UV editor, "Sync Bones to Polygon" after each bone change, and extra internal vertices to bend well. | Rigid parts are the default. Skinned `Polygon2D` only for a part that must bend (e.g. bloater belly), decided per part. |
| `Skeleton2D.SetBoneLocalPoseOverride` exists. | Not used. One writer per bone: the motion system. |
| The 2D skeletons tutorial is flagged "not yet updated for 4.8, may be outdated". | Spike verifies rest pose, flip and write cost on 4.7.2 before any production work. |
| AnimationTree advice that still applies: shared node resources must not hold per-instance state; transitions need cross-fades; blend inputs must define every channel (`RESET`). | Profiles and actions are shared read-only resources; per-character state lives in the runtime instance. Every layer outputs a full pose or a masked pose with explicit weights; transitions are spring-damped (§3.4). |

## 3. Runtime architecture

### 3.1 Per-frame pipeline (one character)

```
gameplay state ──► MotionInput ──► controller (states + layer weights)
                                        │
            ┌───────────────────────────┼─────────────────────────┐
            ▼                           ▼                         ▼
     base layer                   action layer              additive layer
 (idle/walk/run/jump/fall)   (swing, draw, chop, carry…)  (hit, breathing, noise)
            └──────────────► blend (masks, weights) ◄─────────────┘
                                        │
                       post: leg IK → arm IK → look-at → secondary springs
                                        │
                              write Bone2D rotations
```

1. **MotionInput** (read-only snapshot, built from presentation state): ground velocity, facing, grounded/airborne, vertical velocity, aim point, current action id + normalized progress taken from the gameplay timer, carried load, equipped item kinds, last hit (direction, strength, time), dead flag, stable entity id.
2. **Controller**: a C# state machine per character with these states: `Locomotion`, `Airborne`, `Action`, `Stagger`, `Dying`, `Dead`. It outputs layer weights, never bone values.
3. **Generators** write a `Pose` (bone-indexed local rotations + root offset):
   - Gait: phase advances with **distance travelled** (`phase += |dx| / strideLength`), not time, so feet do not slide. Stance foot stays at its planted world x; swing foot follows a lift arc. Hip bob, spine lean, arm counter-swing and head stabilisation are functions of phase. Idle → walk → run is one parametric gait whose stride, cadence, lean and arm amplitude are interpolated by speed from the profile.
   - Action: a few **target poses** (anticipation, strike, follow-through, recover) with per-phase timing taken from the gameplay action timer. Bones move to targets through critically damped springs, so changing the gameplay duration changes the motion without new data.
   - Additive: hit flinch (impulse into spine/head springs along the hit direction), idle breathing, per-archetype noise (zombie head wobble, limp).
4. **Blend**: base pose, then action pose through a bone mask (upper body for attacks while walking, full body for work and death), then additive layers. Layer weights move through springs; no instant pops.
5. **Post-process** in fixed order: leg two-bone IK to the ground (ground height at the foot x from the world's terrain query, not physics raycasts), arm IK to grip points (two-handed tools, bow string), head look-at toward aim with angle limits, secondary springs (hair, cloth, belly).
6. **Apply**: write only changed bone rotations (skip below an epsilon). Facing is a horizontal flip of the visual root (`Scale.X = -1`), never of the physics body; all motion math runs in facing-local space.

### 3.2 One system, not one script per character

A single `MotionSystem` node owns all rigs and iterates them in one `_Process`. Reasons: explicit order after gameplay-state sync (`ProcessPriority`), one managed loop instead of hundreds of callbacks, central LOD and frame budget. Rigs register on spawn and unregister on despawn; rig scenes are pooled for zombie waves.

### 3.3 Time and stability

- Animation runs in `_Process` on render frames and reads interpolated gameplay state, so motion is smooth at any frame rate.
- Springs and IK use fixed substeps (1/120 s) with a clamped frame delta (≤ 0.1 s), so frame hitches cannot explode springs.
- No randomness at runtime except from a seed derived from the entity id: the same zombie looks and moves the same on every peer.

### 3.4 Pose data

- `RigDefinition`: bone ids in `Skeleton2D` depth-first order, parent index, length, rest angle, limb chains (thigh–shin–foot, upper arm–forearm–hand), sockets.
- `Pose`: `float[]` local rotation per bone + root offset. Allocated once per character; blending works in place. No allocation per frame.
- Profiles and actions are converted once at load from Godot resources into plain immutable C# data that the solvers use.

### 3.5 Level of detail

| Tier | Condition | Work |
| --- | --- | --- |
| Full | On screen, near the local camera | Every layer, IK, springs, every frame |
| Crowd | On screen, beyond a distance or above a character count | Gait + action only, no IK/secondary, update every 2nd or 3rd frame, staggered by entity id |
| Off | Off screen (camera rect test with a margin) | Phase still advances (cheap arithmetic); no bone writes |

Fallback if the spike shows `Bone2D` writes too slow at 400 characters: drive part transforms through `RenderingServer` canvas items directly, keeping the same pose pipeline.

### 3.6 Multiplayer

Nothing animation-specific is replicated. Every peer animates locally from the replicated gameplay state. Actions need a replicated start tick (or progress) so a swing lines up with its hit on every peer; the audit in step 4 lists any action that lacks one.

## 4. Rig standards

### 4.1 Humanoid (survivors, players, zombies, tower archers)

Side view, so limbs are **near** and **far**, not left and right. Rest pose: neutral standing, facing right. Lengths come from the rig scene, not from code, so a brute and a runner share the solvers.

```
hips (root)
├─ spine ─ chest ─ neck ─ head
│          ├─ arm_near_upper ─ arm_near_lower ─ hand_near ─ [socket_hand_near]
│          ├─ arm_far_upper  ─ arm_far_lower  ─ hand_far  ─ [socket_hand_far]
│          └─ [socket_back]
├─ leg_near_upper ─ leg_near_lower ─ foot_near
└─ leg_far_upper  ─ leg_far_lower  ─ foot_far
head ─ [socket_head]
```

- 16 bones. Sockets are `Marker2D` children used to attach weapons, tools, carried loads and headgear.
- Draw order: far limbs behind the torso, near limbs in front, set by `ZIndex` on parts. An action may swap one part's draw order (e.g. bow arm) through its definition, not through code.
- Layered appearance: each body part has slots for body, clothing and armor sprites on the same bone, so equipment appearance is a texture swap.

### 4.2 Quadruped (deer) and hopper (rabbit)

- Quadruped: `hips` root, spine chain (2), neck, head, four legs of 3 bones (near/far front/back), tail. Gait: walk, trot, flee gallop from the same phase model with per-leg phase offsets.
- Hopper: body, head, ears, front legs (1 bone each), hind legs (2 bones each). Gait is a hop cycle driven by distance.

### 4.3 Coverage of the 0.1 roster

| Character | Rig | Motion beyond shared locomotion |
| --- | --- | --- |
| Player survivor, unassigned NPC | Humanoid | Jump/fall, melee swing, bow draw/release, build/repair hammering, tree clearing, carry/haul, hit, death |
| Gatherer | Humanoid | Gather (crouch, reach, stow) |
| Hunter, warrior archer | Humanoid | Bow aim with arm IK to the string and head look-at to target |
| Melee warrior | Humanoid | Per-weapon swing profiles (knife stab, bat/club/machete swing) |
| Tower archer, tower guard | Humanoid | Upper body only; legs fixed in rest pose |
| Shambler, runner, brute, armored | Humanoid | Profile only: stride, cadence, lean, limp asymmetry, reaching arms, wobble, scale |
| Spitter | Humanoid | Spit action (torso pump, head thrust) |
| Zombie archer | Humanoid | Bow actions shared with survivors, zombie profile on top |
| Acid bloater | Humanoid, skinned belly | Belly jiggle spring; death splash timing from gameplay |
| Deer | Quadruped | Graze idle, walk, flee |
| Rabbit | Hopper | Hop, idle twitch |
| Corpses | Owner's rig | Final settled death pose, computed from seed, facing and archetype; not updated per frame, so loading or late join shows the same pose without replaying the death |

## 5. Files and folders

C# folder names follow the [layout policy](../../docs/architecture/repository-layout.md#runtime-folders-and-namespaces): one lowercase word, no GodotSharp type name. That rules out `animation` (`Godot.Animation`); `skeleton` is avoided as too close to `Skeleton2D`. The feature is called **motion**, assets **rigs**.

```
src/godot-game/
├─ core/motion/                      pure C#, no Godot; unit-tested without a game window
│  ├─ pose/          Pose, RigDefinition, BoneMask, blending
│  ├─ gait/          phase model, stride and foot planting, quadruped/hopper gaits
│  ├─ solvers/       two-bone IK, look-at with limits, damped springs, jiggle
│  ├─ layers/        controller states, layer weights, action phase timing
│  └─ profiles/      immutable profile and action data used by the solvers
├─ game/foundation/motion/           Godot adapter
│  ├─ MotionSystem.cs                the single per-frame loop, LOD, budget
│  ├─ RigBinding.cs                  Skeleton2D → bone index map, writes
│  ├─ MotionInputSource.cs           gameplay/presentation state → MotionInput
│  └─ resources/     [GlobalClass] MotionProfile, ActionMotion, RigSpec (Resource) → core data
├─ game/inspection/motion/           motion lab in the inspection hub
├─ game/assets/rigs/<rig>/           humanoid, quadruped, hopper
│  ├─ <rig>.tscn                     Skeleton2D, Bone2D tree, sockets, placeholder parts
│  └─ <rig>.rig.tres                 RigSpec: bone ids, chains, masks, limits
├─ game/assets/characters/<character>/   one folder per character
│  ├─ <character>.tscn               inherited scene of the rig; part textures only
│  ├─ <character>.motion.tres        MotionProfile
│  └─ parts/<part>.png               cutout textures
└─ game/assets/motion/actions/<action>.tres   shared ActionMotion definitions (melee-swing, bow-draw, chop, hammer, carry, spit, …)
```

Rules:

- Character scenes inherit the rig scene and change textures, `ZIndex` and part offsets only. Bones and sockets are edited in the rig scene.
- File and folder names are lowercase kebab-case (`zombie-brute`, `bow-draw.tres`). Bone names are snake_case and identical across characters of a rig.
- Core holds math and data shapes; the game project holds Godot types and conversion; nothing in Core references Godot.
- Equipment sprites live with equipment assets and attach to sockets; the character folder never copies them.

### 5.1 Adding a character

1. Create `assets/characters/<id>/` with an inherited scene of the right rig.
2. Draw or place part textures in `parts/`; set offsets so each part's pivot sits on its bone origin.
3. Create `<id>.motion.tres` from the closest existing profile and tune it in the motion lab.
4. Register the id in content; the rig check (§6) must pass.

### 5.2 Adding an action

1. Create `assets/motion/actions/<action>.tres`: target poses per phase, bone mask, optional IK targets (socket or world point), draw-order swaps.
2. Map the gameplay action id to it in the profile (profiles may override timing curves per archetype).
3. No new C# unless the action needs a new solver.

## 6. Verification

No-window tests (Core and resource checks):

- Gait: phase advances with distance; planted foot drifts < 0.5 px over a stance at every profile speed; speed 0 settles to idle.
- IK: reaches reachable targets within 0.5 px, keeps bone lengths, respects the bend side; unreachable targets extend fully without NaN.
- Springs: stable for delta 0 to 0.25 s; layer weights stay in [0, 1].
- Actions: strike phase starts at the gameplay hit time for any configured duration.
- Rig check: every character scene inherits a known rig, bone names and order match `RigSpec`, sockets exist, rest pose is set, every profile and action loads and references valid bones.
- Determinism: same seed and inputs give the same pose sequence.

Rendered scenarios (per the [local testing strategy](../../docs/workflow/local-testing.md)):

- Motion lab capture per character × state/action at fixed progress points for visual review.
- Crowd run: 300 zombies + 100 survivors on screen edge cases, frame time recorded; LOD tiers visible in the inspection hub.
- LAN: two peers show the same swing at the same hit.

## 7. Delivery steps

| Step | Work | Done when |
| --- | --- | --- |
| 0. Spike | On 4.7.2: rig scene with placeholder parts, rest pose from editor and code, flip by visual-root scale, write cost of `Bone2D.Rotation` from C# for 400 × 16 bones. | Numbers recorded; rig and write path confirmed or the `RenderingServer` fallback chosen. |
| 1. Core motion | `core/motion/*` with the tests of §6. | Tests pass without a game window. |
| 2. Humanoid rig + system | Rig scene, `RigSpec`, `RigBinding`, `MotionSystem`, motion lab. | One placeholder humanoid idles and walks in the lab. |
| 3. Locomotion | Idle, walk, run, jump, fall, stagger, death for survivors and players. | Lab and in-game walk without foot slide. |
| 4. Actions | Melee per weapon, bow, hammer, chop, gather, carry, spit; replicated start-tick audit. | Hits line up with gameplay on host and guest. |
| 5. Zombies | Seven profiles, bloater belly. | All archetypes readable by silhouette and gait alone. |
| 6. Wildlife | Quadruped and hopper rigs and gaits. | Deer and rabbit graze, move and flee. |
| 7. Appearance | Part textures, clothing/armor layers, equipment on sockets. | Every equipment appearance in the spec shows on the rig. |
| 8. Switch-over | Replace the sprite-sheet presentation in game and inspection; retire its content, asset-pipeline cases and tests (§8). | No consumer of the old animation data remains; catalog and scenarios updated. |
| 9. Performance | LOD tiers, pooling, crowd run. | Crowd scenario within the frame budget set in step 0. |

Placeholder parts (simple shapes) unblock steps 1–6; final art only lands in step 7.

## 8. Replacement surface

Found by search; listed only so the switch-over removes them. None of it is reused.

- Content: `game/content/animation/*.json`, the animation entries of `content/pack-index.json` and `content/packs/delivery.json`, related fields in `content/schema/`.
- Assets: whole-body sheets in `game/assets/characters/` (`bodies-*.png`, `identity-wildlife.png`, `structural-guard.png`, `work-special.png`).
- Code: `game/foundation/world/FoundationAppearanceAssets.cs`, `game/inspection/CharacterPreview.cs`, `game/inspection/CorpsePreview.cs`, `game/inspection/character/*`, `game/inspection/data/DataTextSource.cs`, `core/population/CharacterDefinitionCheck.cs`, `core/content/ObligationSources.cs`, `core/content/CompletedIndexReader.cs`.
- Tools and tests: asset-pipeline cases `animation`, `bodies-a`, `bodies-b`, `bow-work`, `corpses`, `census`, `data-foundation` and `required-cases.json`; `tools/game-tests/catalog.cjs`; `CharacterPresentationTests`, `CharacterBowTests`, `CharacterFitTests`, `FoundationLanInputTests`; `tests/scenarios/phase06-*`.
- Specification: the character sections of [assets-and-resources.md](../../specs/0.1/assets-and-resources.md) must change from frame sheets to cutout parts.

## 9. Creator decisions needed

1. Roadmap placement: a new phase, or an inserted phase before the remaining content phases.
2. Part art source: who produces the cutout textures for step 7, and whether placeholders may ship meanwhile.
3. Approval to amend the asset specification (§8) from frame sheets to cutout parts.

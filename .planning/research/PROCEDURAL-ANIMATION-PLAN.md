# Procedural skeletal animation plan

Status: plan only (2026-12-18). It changes no roadmap, specification, code or asset; the specification changes it needs are listed in §10. Replaces the sprite-sheet character animation. Written from the Godot documentation and the 0.1 specification only; the current animation implementation was not used as input and is not reused.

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

Draw cost: all parts of a character layer share one atlas texture (§8.1), so characters of the same archetype batch together instead of breaking the batch on every part.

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
head ─ [socket_head], [socket_mouth]
```

- 16 bones. Sockets are `Marker2D` children used to attach weapons, tools, carried loads and headgear.
- Draw order: far limbs behind the torso, near limbs in front, set by `ZIndex` on parts. An action may swap one part's draw order (e.g. bow arm) through its definition, not through code.
- Layered appearance: each body part has slots for body, clothing and armor sprites on the same bone, so equipment appearance is a texture swap.

### 4.2 Quadruped (deer) and hopper (rabbit)

- Quadruped: `hips` root, spine chain (2), neck, head, four legs of 3 bones (near/far front/back), tail. Gait: walk, trot, flee gallop from the same phase model with per-leg phase offsets.
- Hopper: body, head, ears, front legs (1 bone each), hind legs (2 bones each). Gait is a hop cycle driven by distance.

### 4.3 Coverage of the 0.1 roster

Characters (IDs from [assets-and-resources.md §5.1](../../specs/0.1/assets-and-resources.md#51-required-character-families)):

| Character | Rig | Specific to this character |
| --- | --- | --- |
| CH-01 survivor body (players and every NPC role) | Humanoid | Roles differ by equipment and actions only |
| CH-02–CH-05 shambler, runner, brute, armored | Humanoid | Profile only: proportions, stride, cadence, lean, limp asymmetry, reaching arms, wobble |
| CH-06 spitter | Humanoid | `socket_mouth` for the projectile origin |
| CH-07 zombie archer | Humanoid | Survivor bow actions under a zombie profile |
| CH-08 acid bloater | Humanoid, skinned belly | Belly jiggle spring |
| CH-09 structural tower archer | Humanoid | Upper body only; legs fixed; one rig instance per guard anchor |
| CH-10 rabbit | Hopper | — |
| CH-11 deer | Quadruped | — |
| CH-13 corpses | Owner's rig | Final settled death pose computed from seed, facing and archetype; drawn once, not updated per frame, so loading or late join shows the same pose without replaying the death; looting updates only part layers |

Actions and states (IDs from [§5.2](../../specs/0.1/assets-and-resources.md#52-actionstate-matrix)):

| ID | Procedural realisation |
| --- | --- |
| AN-01 idle, combat idle, turning | Base layer idle with breathing; combat idle = profile pose offset; turning = visual-root flip with a short spring squash on the spine |
| AN-02 walk, faster movement | Distance-driven gait; speed selects stride/cadence/lean from the profile |
| AN-03 jump, airborne, landing | `Airborne` state: takeoff crouch, tuck by vertical velocity, landing compression spring |
| AN-04 fist strike | Action `fist-strike`, free hand chosen by equipment state |
| AN-05 one-handed melee | Actions per weapon class (`knife-thrust`, `knife-slash`, `club-swing`, `machete-slash`); weapon sprite on the hand socket keeps its real size and grip point |
| AN-06 two weapons | Both arm chains run the action with a per-arm phase offset; interval from the slower weapon comes from gameplay |
| AN-07 bow prepare, aim, release, recover | Arm IK: bow hand to the aim line, string hand to the nock; aim angle from mouse/AI target, unrestricted within joint limits |
| AN-08 empty arrow hand, broken weapon | Attachment state only: socket shows the actual item or nothing; no motion data |
| AN-09 hit, death, final pose | Additive flinch impulse; `Dying` springs to a seeded death pose with gravity on the root until ground contact |
| AN-10 sit near fire, stand | `Seated` pose layer with spring transitions; fireside placement from gameplay |
| AN-11 gather | Action `gather`: crouch, reach IK to the plant point, stow toward `socket_back` |
| AN-12 build, hammer, chop | Actions `hammer` and `chop`; strike phase on the gameplay work tick; tool prop on the hand socket |
| AN-13 pick up, carry, deliver | Action `pick-up` (reach IK to the item); carry = upper-body mask with arms holding the load socket |
| AN-14 eat | Action `eat`: short hand-to-mouth, never delays the gameplay consumption |
| AN-15 spit | Action `spit`: torso pump, head thrust, release at gameplay fire time from `socket_mouth` |
| AN-16 bloater burst | Death variant: belly spring overshoot, then the corpse settle; splash is an effect, not motion |
| AN-17 prey states | Quadruped/hopper gaits, graze idle, flee speed, death settle |
| AN-18 guard idle, aim, fire | CH-09 upper body with the AN-07 bow actions |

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
│  ├─ <character>.tscn               inherited scene of the rig; part textures and offsets, written by the art pipeline
│  ├─ <character>.motion.tres        MotionProfile
│  └─ parts/<layer>.png              one atlas of cutout parts per layer (body, clothing, armor)
├─ game/assets/motion/actions/<action>.tres   shared ActionMotion definitions (club-swing, bow-draw, chop, hammer, carry, spit, …)
├─ production/rig-art/               art pipeline inputs and records (tracked, not shipped)
│  ├─ templates/<rig>/               generated slot layout guides per rig and layer
│  ├─ styles/                        the shared style brief (§8.4)
│  └─ characters/<character>/        brief, prompts, selected generations, manifest.json, approval
└─ tools/rig-art/                    art pipeline program and its self-tests (§8)
```

Rules:

- Character scenes inherit the rig scene and change textures, `ZIndex` and part offsets only. Bones and sockets are edited in the rig scene.
- File and folder names are lowercase kebab-case (`zombie-brute`, `bow-draw.tres`). Bone names are snake_case and identical across characters of a rig.
- Core holds math and data shapes; the game project holds Godot types and conversion; nothing in Core references Godot.
- Equipment sprites live with equipment assets and attach to sockets; the character folder never copies them.

### 5.1 Adding a character

1. Write `production/rig-art/characters/<id>/brief.md` (rig, silhouette, palette notes, spec ID).
2. Run the art pipeline (§8): it generates, cuts out and checks the parts, then writes `assets/characters/<id>/` with the inherited scene and `parts/`.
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
| 0. Spike | On 4.7.2: rig scene with placeholder parts, rest pose from editor and code, flip by visual-root scale, write cost of `Bone2D.Rotation` from C# for 400 × 16 bones; one Codex part sheet for the humanoid cut out by a throwaway script and rotated through the joint limits and viewed at the on-screen sizes of §8.4. | Numbers recorded; rig and write path confirmed or the `RenderingServer` fallback chosen; survivor height in u fixed and the §8.4 sizes confirmed on screen. |
| A. Art pipeline | `tools/rig-art` with templates, cutout, checks and scene writer (§8); runs in parallel with steps 1–6. | The CH-01 survivor body passes the checks and the creator approves its contact sheet. |
| 1. Core motion | `core/motion/*` with the tests of §6. | Tests pass without a game window. |
| 2. Humanoid rig + system | Rig scene, `RigSpec`, `RigBinding`, `MotionSystem`, motion lab. | One placeholder humanoid idles and walks in the lab. |
| 3. Locomotion | Idle, walk, run, jump, fall, stagger, death for survivors and players. | Lab and in-game walk without foot slide. |
| 4. Actions | Melee per weapon, bow, hammer, chop, gather, carry, spit; replicated start-tick audit. | Hits line up with gameplay on host and guest. |
| 5. Zombies | Seven profiles, bloater belly. | All archetypes readable by silhouette and gait alone. |
| 6. Wildlife | Quadruped and hopper rigs and gaits. | Deer and rabbit graze, move and flee. |
| 7. Appearance | Run the art pipeline for every character and clothing/armor layer; equipment on sockets. | Every CH row and equipment appearance in the spec shows on its rig. |
| 8. Switch-over | Replace the sprite-sheet presentation in game and inspection; retire its content, asset-pipeline cases and tests (§9). | No consumer of the old animation data remains; catalog and scenarios updated. |
| 9. Performance | LOD tiers, pooling, crowd run. | Crowd scenario within the frame budget set in step 0. |

Placeholder parts (simple shapes) unblock steps 1–6; final art only lands in step 7.

## 8. Art pipeline: Codex generation and code cutout

Part images are generated with Codex and cut out by code in a separate pipeline, `tools/rig-art`. It is independent of the existing `asset-pipeline` tool. Generation is the only manual step; everything after the selected image is deterministic and repeatable.

### 8.1 Flow

```
rig template ─► prompt package ─► Codex generation ─► select ─► cutout ─► checks ─► scene writer ─► contact sheet ─► creator approval
 (code)            (code)            (Codex)          (human)   (code)    (code)      (code)          (Godot, headless)    (manifest)
```

1. **Template** (`rig-art template <rig> --layer body|clothing|armor`): from `RigSpec`, draw a slot-layout guide: one box per part on a flat key-color background, every part upright with the proximal joint at the top, joint dots, proportion boxes. Far limbs have no slot: they reuse the near limb's texture (step 7). The template is 1024×1536 and sized so every part meets the source density of §8.4.
2. **Prompt package** (`rig-art prompt <character>`): the character brief, the shared style brief, the template and, for derived characters, the approved base sheet. The pipeline prints it with the image files to attach.
3. **Generation**, two stages in a Codex session, several candidates each:
   - **Concept:** the whole character, side view facing right, neutral standing pose, 1024×1536. The creator approves the look here, before any cutting.
   - **Part sheet:** an image edit of the approved concept onto the template. Rules in the prompt: one part per slot, flat even lighting, no cast shadows, rounded overlapping ends at joints, key-color background, nothing outside the slots.

   Zombie archetypes and clothing/armor layers are image edits of an approved base sheet, so look and slot layout stay aligned. Whether Codex's non-interactive mode can run this step automatically is checked in step 0.
4. **Select**: the chosen candidates go to `production/rig-art/characters/<id>/generations/`. The manifest records the prompt, attached inputs, tool and model, date, and SHA-256 of every candidate.
5. **Cutout** (`rig-art cut <character>`):
   - Matte: key-color removal with edge despill; semi-transparent halo pixels below a threshold are removed.
   - Segment: connected components, merged per slot. Each component is matched to its slot by nearest centre and expected aspect ratio. The model's placement is not trusted; an ambiguous match fails and asks for a new generation.
   - Joints: the part's principal axis (PCA of the alpha mask), oriented by the template's proximal-up rule. Pivot = proximal end inset by the cap radius, distal joint = the same at the far end.
   - Scale: one uniform downscale per character (Lanczos) from the source to the runtime density of §8.4, set by the torso reference length; each part is then compared with its bone length.
   - Pack: all parts of one layer into one atlas per character, 8 px padding, colour bled into the transparent border so mipmaps and linear filtering leave no dark fringe.
6. **Checks** (`rig-art check <character>`; §8.3).
7. **Scene writer**: writes `assets/characters/<id>/<id>.tscn` as an inherited scene of the rig, plus `parts/<layer>.png`. Each part is a `Sprite2D` region of the atlas; its `Offset` puts the pivot on the bone origin; `ZIndex` comes from the template. Far limbs use the near limb's region with a darker `Modulate`. Same inputs give the same bytes.
8. **Contact sheet** (`rig-art preview <character>`): headless Godot renders the rig in rest pose and six sample procedural poses (walk phases, strike, death) for both facings into `.local/runs/rig-art/`, each enlarged and at its real on-screen size at 1920×1080.
9. **Approval**: the creator approves the contact sheet. The manifest records the approval against the hashes of the selected sources; changing a source voids it.

### 8.2 Implementation

- Python on the pinned shared CPython with hash-locked Pillow and NumPy wheels, self-tests beside the tool, invoked like the other tools from the repository root.
- The new `.local/runs/rig-art` and `.local/temp/rig-art` locations go through `workspace-paths.cjs`, `.gitignore` and the cleanup command together, as the [cleanup rules](../../docs/workflow/cleanup.md#what-to-delete-and-keep) require.
- Selected generations are tracked in `production/rig-art`, because regeneration is not reproducible. Rejected candidates are not committed.

### 8.3 Checks

| Check | Fails when |
| --- | --- |
| Completeness | A part of the rig, or of a layer the character declares, is missing |
| Matte | Key-color pixels remain, or the halo of partial alpha is wider than 1 px |
| Resolution | A part's source density is below 1.5× the runtime density (it would be upscaled or barely downscaled) |
| Proportion | A part's length differs from its bone length by more than the rig's tolerance (profiles may widen it, e.g. brute arms) |
| Pivot | A pivot or distal joint falls outside the opaque area |
| Joint cover | Rotating the child part through the joint limits uncovers any pixel of the joint disk (no gaps at bends) |
| Layer registration | A clothing or armor pixel lies more than N px outside its body part's mask |
| Determinism | Cutting the same sources twice gives different bytes |

### 8.4 Art size and look (creator decision, 2026-12-18)

Characters are high-resolution, smoothly filtered 2D art with a realistic look. No pixel-art style and no fixed house style for now.

**What sets the size.** The camera shows 80 u across the screen ([specification §13.2](../../specs/0.1/initial-spec.md#132-proposed-default-controls)), and the project stretches the canvas (`canvas_items`), so textures are drawn at the display's real resolution. A character is therefore small on screen whatever the art size:

| Display | Screen px per u | Survivor on screen (3.75 u tall) |
| --- | ---: | ---: |
| 1280×720 | 16 | 60 px |
| 1920×1080 (target) | 24 | 90 px |
| 2560×1440 | 32 | 120 px |
| 3840×2160 | 48 | 180 px |

The survivor height in u (3.5–4 u for realistic proportions when 1 u is a body width) is fixed in step 0 against walls and towers; 3.75 u is used here.

**Sizes.**

| Stage | Density | Survivor | Why |
| --- | ---: | --- | --- |
| Runtime texture | **96 px per u** | about 360 px tall; one 512×512 atlas per layer | 2× the 4K on-screen size and 4× the 1080p size: enough oversampling for clean rotation and a 2× camera zoom at 4K, and an exact mip level at 1080p and 4K |
| Codex part sheet (source) | **≥ 192 px per u** | parts of a 720 px tall figure, spread over one 1024×1536 sheet | 2× the runtime density: downscaling hides generation noise and gives clean cutout edges |
| Codex concept | free | figure about 1300 px tall in 1024×1536 | Look approval and identity reference only; never cut |

- Larger runtime textures add nothing visible: at 1080p the character is 90 px tall, and 128 px per u costs 1.8× the memory for detail no display in the table can show.
- Memory at 96 px per u: about 1.4 MB per atlas with mipmaps, an estimated 50 MB or less for all bodies and layers of the roster, uncompressed.
- Big characters (brute, bloater) use a 1024×512 atlas, and two source sheets if their parts do not fit one at 192 px per u.
- Import settings, set by the pipeline: mipmaps on, alpha border fix on, lossless; the rig root sets `TextureFilter` to linear with mipmaps.
- The rig scene is authored in texture pixels at 96 px per u and scaled once at the visual root to the world scale.

**Look rules for the style brief**, because of the small on-screen size: readable silhouette at 90 px tall; no detail thinner than 4 px at runtime density (8 px in the source); large value contrast between body, clothing and equipment; lighting flat enough that a part looks right at any rotation.

**Consequence outside this plan:** the environment, buildings and items stay at their current pixel-art density (8 px per u). Realistic high-resolution characters will not match them until that art is redone; this plan covers characters only.

## 9. Replacement surface

Found by search; listed only so the switch-over removes them. None of it is reused.

- Content: `game/content/animation/*.json`, the animation entries of `content/pack-index.json` and `content/packs/delivery.json`, related fields in `content/schema/`.
- Assets: whole-body sheets in `game/assets/characters/` (`bodies-*.png`, `identity-wildlife.png`, `structural-guard.png`, `work-special.png`).
- Code: `game/foundation/world/FoundationAppearanceAssets.cs`, `game/inspection/CharacterPreview.cs`, `game/inspection/CorpsePreview.cs`, `game/inspection/character/*`, `game/inspection/data/DataTextSource.cs`, `core/population/CharacterDefinitionCheck.cs`, `core/content/ObligationSources.cs`, `core/content/CompletedIndexReader.cs`.
- Tools and tests: asset-pipeline cases `animation`, `bodies-a`, `bodies-b`, `bow-work`, `corpses`, `census`, `data-foundation` and `required-cases.json`; `tools/game-tests/catalog.cjs`; `CharacterPresentationTests`, `CharacterBowTests`, `CharacterFitTests`, `FoundationLanInputTests`; `tests/scenarios/phase06-*`.
- Specification: see §10.

## 10. Specification amendment (to apply when the work is scheduled)

Changes to [assets-and-resources.md](../../specs/0.1/assets-and-resources.md), plus two lines of the [game specification](../../specs/0.1/initial-spec.md). Requirement IDs CH-xx and AN-xx stay unchanged, so traceability to acceptance holds.

| Section | Change |
| --- | --- |
| Game specification §13.3, §15.2 | "Pixel-art materials, proportions, palette" and the zombie reference's "pixel-art treatment" no longer apply to characters: they are high-resolution realistic 2D art (§8.4). |
| Purpose, §1 | Character art is cutout parts generated with Codex and cut out by code (§8). Donors K12–K19 and the local zombie frames become motion references only. |
| §3.5 step 3 | Clip and frame resolution no longer applies to characters. |
| §4.1 | For character parts, replace frame metadata (frame rectangles, loop, frame timing, events) with part metadata: rig, bone, layer, atlas region, pivot, distal joint, cap radius, draw order. Character density is 96 px per u with linear filtering and mipmaps (§8.4); the 32 px human frame and the "do not smooth pixel art" rule apply only to non-character sprites. |
| §4.2 | Fitting is by sockets: each held or worn item defines a grip point and attachment offset; mirroring is the visual-root flip. Two-hand and bow poses come from arm IK, not drawn frames. |
| §4.3 | Recipes and provenance for character parts live in `production/rig-art` manifests. |
| §5.1 | "Reuse route" for CH-01–CH-11 becomes a Codex concept and part sheet (zombie archetypes and layers as edits of the base sheet). CH-13 corpses: final pose of the owner's rig. |
| §5.2 | Opening sentence: every AN row is realised procedurally; the "Reuse / missing work" column is replaced by the realisation in §4.3 of this plan. Synchronisation rule (visuals follow accepted actions) stays. |
| §5.3 | Zombie walk and attack frames: reference only, not production input. |

## 11. Decisions

| Decision | Source |
| --- | --- |
| Plan only: no roadmap, specification or code change now | Creator, 2026-12-18 |
| Part art is generated with Codex and cut out by code in a separate pipeline (§8) | Creator, 2026-12-18 |
| The specification amendment is recorded in this plan (§10) and applied when the work is scheduled | Creator, 2026-12-18 |
| Characters are high-resolution, smoothly filtered art with a realistic 2D look; no pixel art and no fixed house style for now. Sizes: 96 px per u at runtime, ≥ 192 px per u in the 1024×1536 Codex sheet (§8.4) | Creator, 2026-12-18; sizes proposed here and confirmed on screen in step 0 |

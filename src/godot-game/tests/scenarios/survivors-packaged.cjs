'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {spawn} = require('node:child_process');
const {randomUUID} = require('node:crypto');
const delivery = require('../../tools/asset-pipeline/export.cjs');
const content = require('../../tools/asset-pipeline/content.cjs');
const network = require('../../tools/lan-checks/network.cjs');
const terminal = require('../../tools/lan-checks/terminal.cjs');
const {inTurn} = require('../../tools/lan-checks/evidence.cjs');
const {lines} = require('../../tools/lan-checks/rendered.cjs');
const {LEAVE_STEPS} = require('../../tools/gameplay-checks/run-menu.cjs');

const id = 'survivors.packaged';
const leaveKeys = LEAVE_STEPS.map(step => 'KEY_' + step.key.toUpperCase()).join(', ');
const packName = 'KingdomZombies.pck';
const runPath = 'content/config/run.json';
const combatPath = 'content/config/combat.json';
const buildingsPath = 'content/config/buildings.json';
const fixtureName = 'fixture.request';
const expectedConfig = {
  [runPath]: 'DT-01', 'content/config/items.json': 'DT-04',
  'content/config/survivors.json': 'DT-03', 'content/config/combat.json': 'DT-05',
  'content/config/food-wildlife.json': 'DT-08', 'content/config/inventory.json': 'DT-06',
  [buildingsPath]: 'buildings',
  'content/config/zombies.json': 'DT-12', 'content/config/zombie-loot.json': 'DT-13',
  'content/config/zombie-progression.json': 'DT-14', 'content/config/portals-assaults.json': 'DT-15',
};
const rigFolder = 'assets/characters/rig/';
const bodyPacks = ['bodies-a', 'bodies-b', 'bodies-c'].map(name => 'content/packs/' + name + '.json');
const fitsPath = 'content/animation/fits-a.json';
const clipPaths = ['content/animation/locomotion-melee.json', 'content/animation/bow.json'];
// The generated rig files of the eight bodies, the flying and the stuck arrow and the item icons: each source file is
// packaged beside the remap or import member Godot loads it through (export.cjs completePack).
const rigPaths = [...Array.from({length: 8}, (_, index) => rigFolder + 'ch0' + (index + 1)).flatMap(rig =>
  [rig + '.tscn', rig + '.tscn.remap', rig + '.svg', rig + '.svg.import']),
...['arrow.svg', 'arrow-stuck.svg', 'icons.svg'].flatMap(sheet =>
    [rigFolder + sheet, rigFolder + sheet + '.import'])];
const assetPaths = [...clipPaths, fitsPath, ...bodyPacks, 'content/packs/corpses-wildlife.json',
  'content/packs/items-01-10.json', 'content/packs/items-11-24.json', 'content/packs/items-25-30.json',
  'content/packs/camp-buildings.json', 'content/packs/common.json',
  ...rigPaths, 'assets/buildings/camp-buildings.svg', 'assets/buildings/camp-buildings.svg.import',
  'content/world/ground.json', 'assets/world/ground.svg', 'assets/world/ground.svg.import',
  'assets/common/donor-kit.png.import',
  'assets/equipment/items-01-10.png.import', 'assets/equipment/items-11-24.png.import',
  'assets/ui/InspectionTheme.tres.remap', 'foundation/Foundation.tscn.remap'];
// Every survivor wears the survivor rig (RigBodies.Survivor).
const survivorBody = 'CH-01';

// The survivors of a new run, the player among them (specification 17.9, Start).
const {startingSurvivors} = JSON.parse(fs.readFileSync(path.join(__dirname, '../../game', runPath), 'utf8'));
// Four of them blink at once in about one frame of 80000, so more shut eyes than that do not open again.
const shutEyes = 4;

const gameplayProbe = `extends Node

func _ready() -> void:
    run_probe.call_deferred()

func press(key: Key, down: bool) -> void:
    var event := InputEventKey.new()
    event.keycode = key
    event.physical_keycode = key
    event.pressed = down
    Input.parse_input_event(event)

func fail(reason: String) -> void:
    print("PACKAGED_PROBE_FAILED " + reason)
    get_tree().quit(3)

func crop(texture: AtlasTexture) -> Dictionary:
    if not texture or not texture.atlas or not texture.region.has_area():
        return {}
    var box := texture.region
    return {"atlas": texture.atlas.resource_path, "rect": [box.position.x, box.position.y, box.size.x, box.size.y]}

func region(layer: Polygon2D) -> Array:
    var points := layer.uv
    if points.is_empty():
        return []
    var low := points[0]
    var high := points[0]
    for point in points:
        low = Vector2(minf(low.x, point.x), minf(low.y, point.y))
        high = Vector2(maxf(high.x, point.x), maxf(high.y, point.y))
    return [low.x, low.y, high.x - low.x, high.y - low.y]

func observe_rig(actor: Node) -> Dictionary:
    var rig := actor.get_node_or_null("Rig") as Node2D
    if not rig:
        return {}
    var skeleton := rig.get_node_or_null("Skeleton") as Skeleton2D
    var art := rig.get_node_or_null("Art") as Node2D
    var clips := rig.get_node_or_null("Clips") as AnimationPlayer
    var tree := rig.get_node_or_null("Tree") as AnimationTree
    if not skeleton or not art or not clips or not tree or tree.get_node_or_null(tree.anim_player) != clips:
        return {}
    var layers: Array[String] = []
    var shown: Array[String] = []
    var regions: Dictionary = {}
    var sheet: Array = []
    var crowned := false
    for child in art.get_children():
        var layer := child as Polygon2D
        if not layer or not layer.texture or layer.get_node_or_null(layer.skeleton) != skeleton:
            return {}
        var size := [layer.texture.get_width(), layer.texture.get_height()]
        if not sheet.is_empty() and sheet != size:
            return {}
        sheet = size
        layers.append(String(layer.name))
        regions[String(layer.name)] = region(layer)
        if layer.visible:
            shown.append(String(layer.name))
            crowned = crowned or layer.get_meta("slot", "") == "crown"
    var bones: Array[String] = []
    for bone in skeleton.find_children("*", "Bone2D", true, false):
        bones.append(String(bone.name))
    return {"body": rig.get_meta("body", ""), "scene": rig.scene_file_path, "tree": tree.active, "shown": shown,
        "crowned": crowned, "bones": bones, "layers": layers, "clips": Array(clips.get_animation_list()),
        "sheet": sheet, "regions": regions}

func observe_gameplay_assets(scene: Node) -> bool:
    var appearance := scene.get_node_or_null("World/RunAppearance") as Node2D
    var workspace := scene.get_node_or_null("InventoryWorkspace") as Control
    if not appearance or not appearance.visible or appearance.get_child_count() != ${startingSurvivors}:
        return false
    if not workspace or not workspace.theme:
        return false
    var icons: Dictionary = {}
    for slot in ["torso-clothing", "legs", "boots"]:
        var node := workspace.get_node_or_null("InventoryPanels/equipment_" + slot + "/Icon") as TextureRect
        var icon := node.texture as AtlasTexture if node else null
        icons[slot] = crop(icon)
        if icons[slot].is_empty():
            return false
    var rigs: Array[Dictionary] = []
    var crowned: Array[Dictionary] = []
    for survivor in appearance.get_children():
        var rig := observe_rig(survivor)
        if rig.is_empty():
            return false
        rigs.append({"body": rig["body"], "scene": rig["scene"], "tree": rig["tree"], "shown": rig["shown"]})
        if rig["crowned"]:
            crowned.append({"bones": rig["bones"], "layers": rig["layers"], "clips": rig["clips"],
                "sheet": rig["sheet"], "regions": rig["regions"]})
    print("PACKAGED_GAMEPLAY_RESOURCES " + JSON.stringify({"actors": appearance.get_child_count(),
        "theme": workspace.theme.resource_name, "icons": icons, "rigs": rigs, "crowned": crowned}))
    return true

# The first picture of the world has the player's own figure in it, which alone wears the crown, and nothing that
# stands in for one.
func first_picture(scene: Node) -> bool:
    for frame in range(60):
        var world := scene.get_node_or_null("World")
        if world:
            var appearance := world.get_node_or_null("RunAppearance") as Node2D
            var figures := appearance.get_child_count() if appearance and appearance.is_visible_in_tree() else 0
            var player := world.get_node("Player") as Node2D
            var shapes := player.find_children("*", "Polygon2D", true, false).size()
            var figure := appearance.get_child(0) as Node2D if figures > 0 else null
            var apart := figure.global_position.distance_to(player.global_position) if figure else INF
            var crowned := figure != null and bool(observe_rig(figure).get("crowned", false))
            print("PACKAGED_FIRST_PICTURE " + JSON.stringify({"figures": figures, "shapes": shapes, "apart": apart,
                "crowned": crowned}))
            return crowned and shapes == 0 and apart < 1.0
        await get_tree().process_frame
    return false

# The inventory window follows the opening of the pack, so its key press shows it after about half a second.
func wait_for_inventory(scene: Node) -> void:
    var limit := Time.get_ticks_msec() + 3_000
    while Time.get_ticks_msec() < limit:
        var workspace := scene.get_node_or_null("InventoryWorkspace") as Control
        if workspace and workspace.is_visible_in_tree():
            return
        await get_tree().process_frame

func wait_until(ready: Callable, limit_ms: int) -> bool:
    var limit := Time.get_ticks_msec() + limit_ms
    while Time.get_ticks_msec() < limit:
        if ready.call():
            return true
        await get_tree().process_frame
    return false

func shows(scene: Node, path: String) -> bool:
    var control := scene.get_node_or_null(path) as Control
    return control != null and control.is_visible_in_tree()

# The names of the exit saves of all runs in the private folder of this process.
func exit_saves() -> Array[String]:
    var found: Array[String] = []
    var root := OS.get_user_data_dir().path_join("saves")
    for run_id in DirAccess.get_directories_at(root):
        for file in DirAccess.get_files_at(root.path_join(run_id)):
            if file.ends_with("-exit.kzsave"):
                found.append(file)
    return found

# Leaves the run with the keys of the menu. It saves itself first, so the main menu may take a moment.
func leave_run(scene: Node) -> bool:
    for key: Key in [${leaveKeys}]:
        press(key, true)
        await get_tree().process_frame
        press(key, false)
        await get_tree().process_frame
    if not await wait_until(func() -> bool: return shows(scene, "Menu"), 5_000):
        return false
    var saves := exit_saves()
    print("PACKAGED_EXIT_SAVES " + JSON.stringify(saves))
    return saves.size() == 1

# Loads the only save of this process, alone. The locked settings of its run show first.
func load_run(scene: Node) -> bool:
    (scene.get_node("Menu/Load") as Button).pressed.emit()
    if not await wait_until(func() -> bool: return shows(scene, "Load/Saves/Rows/0"), 5_000):
        return false
    var solo := scene.get_node("Load/Solo") as Button
    if solo.disabled:
        return false
    solo.pressed.emit()
    if not await wait_until(func() -> bool: return shows(scene, "Setup/Start"), 5_000):
        return false
    (scene.get_node("Setup/Start") as Button).pressed.emit()
    return await wait_until(func() -> bool: return shows_world(scene), 5_000)

# A start that failed stays on the settings with its error, and no run opens. Back leads to the main menu. Start is off
# from the frame of its press until the start has ended.
func leave_failed_start(scene: Node) -> bool:
    await get_tree().process_frame
    var ended := func() -> bool: return shows(scene, "Setup/Side/Error") \\
            and not (scene.get_node("Setup/Start") as Button).disabled
    if not await wait_until(ended, 5_000) or scene.has_node("World"):
        return false
    (scene.get_node("Setup/Back") as Button).pressed.emit()
    return await wait_until(func() -> bool: return shows(scene, "Menu") and not shows(scene, "Setup"), 5_000)

func shows_world(scene: Node) -> bool:
    var appearance := scene.get_node_or_null("World/RunAppearance") as Node2D
    return appearance != null and appearance.is_visible_in_tree() and appearance.get_child_count() > 0

func run_probe() -> void:
    var expected := "res://foundation/Foundation.tscn"
    if DisplayServer.get_name() != "headless" or ProjectSettings.get_setting("application/run/main_scene") != expected:
        fail("release scene or provider")
        return
    var tree := get_tree()
    var scene := tree.current_scene
    for frame in range(60):
        if scene:
            break
        await tree.process_frame
        scene = tree.current_scene
    if not scene or scene.scene_file_path != expected:
        fail("production main scene")
        return
    await tree.process_frame
    var menu := scene.get_node("Menu")
    menu.get_node("Start").pressed.emit()
    # The settings of the run open in the same frame, if there are any, and the run starts from there.
    var settings_start := scene.get_node_or_null("Setup/Start") as Button
    if settings_start and settings_start.is_visible_in_tree():
        settings_start.pressed.emit()
    if OS.get_environment("KZ_PACKAGE_VARIANT") in ["normal", "upper"]:
        if not await first_picture(scene):
            fail("first picture without the character")
            return
        await tree.create_timer(0.25).timeout
        press(KEY_D, true)
        await tree.create_timer(0.40).timeout
        press(KEY_D, false)
        press(KEY_I, true)
        await tree.process_frame
        press(KEY_I, false)
        await wait_for_inventory(scene)
        await tree.create_timer(0.15).timeout
        if not observe_gameplay_assets(scene):
            fail("live native gameplay art")
            return
        press(KEY_I, true)
        await tree.process_frame
        press(KEY_I, false)
        await tree.process_frame
        if not await leave_run(scene):
            fail("the run did not save itself before the menu")
            return
        if not await load_run(scene):
            fail("the exit save did not load")
            return
        await tree.create_timer(0.25).timeout
        if not await leave_run(scene):
            fail("the loaded run did not save itself before the menu")
            return
    elif not await leave_failed_start(scene):
        fail("required resource rejection was not visible")
        return
    var output := OS.get_environment("KZ_LAN_OUTPUT")
    var nonce := OS.get_environment("KZ_LAN_NONCE")
    var next := Time.get_ticks_msec() + 10_000
    while Time.get_ticks_msec() < next:
        var file := FileAccess.open(output.path_join("quit.request"), FileAccess.READ)
        if file and file.get_as_text() == nonce:
            if not menu.get_node("Quit").is_visible_in_tree():
                fail("ordinary Quit unavailable")
                return
            menu.get_node("Quit").pressed.emit()
            return
        await tree.process_frame
    fail("owned quit request deadline")
`;

const source = (state, file) => path.join(state.root, 'src/godot-game/game', file);
const write = (state, file, data) => {
  const destination = path.join(state.directory, file);
  fs.writeFileSync(destination, JSON.stringify(data, null, 2), {flag: 'wx'});
  return destination;
};

function json(files, name) {
  const member = files.get(name);
  assert(member, name + ' missing from the release package');
  return JSON.parse(member.data);
}

function verifyResources(state, files) {
  const receipts = [];
  for (const [name, identity] of Object.entries(expectedConfig)) {
    const packaged = json(files, name);
    assert.equal(packaged.id, identity, name);
    assert.equal(packaged.version, 1, name);
  }
  for (const name of [...Object.keys(expectedConfig), ...assetPaths]) {
    const member = files.get(name);
    assert(member, name + ' missing from the release package');
    if (/\.(?:json|tscn|svg)$/.test(name)) assert.deepEqual(member.data, fs.readFileSync(source(state, name)), name);
    receipts.push({path: name, sha256: member.sha256, bytes: member.bytes});
  }
  const configs = json(files, 'content/config/items.json').definitions;
  assert.deepEqual(configs.map(row => row.id), Array.from({length: 30}, (_, index) =>
    'IT-' + String(index + 1).padStart(2, '0')));
  // The body documents deliver the rigs: each of the eight bodies names its packaged scene and sheet by their bytes,
  // carries the crown layer, and the fits document covers every body.
  const bodies = bodyPacks.flatMap(name => json(files, name).bodies).sort((a, b) => a.id.localeCompare(b.id));
  assert.deepEqual(bodies.map(row => row.id), Array.from({length: 8}, (_, index) => 'CH-0' + (index + 1)));
  for (const body of bodies) {
    for (const [part, extension] of [[body.scene, '.tscn'], [body.sheet, '.svg']]) {
      const name = part.path.replace(/^res:\/\//, '');
      assert(rigPaths.includes(name) && name.endsWith(extension), body.id + ' rig file ' + part.path);
      assert.equal(content.hash(files.get(name).data), part.sha256, body.id + ' packaged ' + name);
    }
    assert.equal(body.layers.filter(layer => layer.slot === 'crown').length, 1, body.id + ' crown layer');
  }
  assert.deepEqual([...json(files, fitsPath).bodies].sort(), bodies.map(row => row.id), 'fits cover every body');
  const common = json(files, 'content/packs/common.json');
  assert(common.resources.some(row => row.id === 'common.s0.7985'), 'authored crown resource');
  const {icons} = json(files, fitsPath);
  assert.equal(content.hash(files.get(icons.sheet.path.replace(/^res:\/\//, '')).data), icons.sheet.sha256,
    'packaged icon sheet');
  for (const item of configs) {
    assert(icons.items.some(icon => icon.id === item.id && icon.key === item.appearance.canonicalIcon),
      item.id + ' canonical icon');
  }
  return receipts;
}

// The generator writes the places on a sheet in hundredths of a pixel, and the engine keeps them as 32-bit numbers. So
// both sides are rounded to the hundredths of the scene before they are compared.
const hundredths = values => values.map(value => Math.round(value * 100) / 100);

// The sheet rectangle [x, y, width, height] each rig layer draws: the bounds of its uv points in the generated scene
// source. A piece of clothing draws only those cells of the grid of its body that its art touches, so its rectangle can
// begin and end between two pixels.
function layerRegions(scene) {
  const regions = {};
  const layers = /^\[node name="([^"]+)" type="Polygon2D" parent="Art"\]\n((?:(?!\[).*\n)*)/gm;
  for (const [, name, body] of scene.matchAll(layers)) {
    const points = body.match(/^uv = PackedVector2Array\(([^)]*)\)$/m)[1].split(',').map(Number);
    const xs = points.filter((_, index) => index % 2 === 0), ys = points.filter((_, index) => index % 2 === 1);
    assert(points.length >= 6 && String(points) === String(hundredths(points)), 'sheet points of ' + name);
    regions[name] = hundredths([Math.min(...xs), Math.min(...ys), Math.max(...xs) - Math.min(...xs),
      Math.max(...ys) - Math.min(...ys)]);
  }
  return regions;
}

const document = (state, name) => JSON.parse(fs.readFileSync(source(state, name)));
const survivorDocument = state => bodyPacks.flatMap(name => document(state, name).bodies)
  .find(row => row.id === survivorBody);

// What the packaged game must show after Start: the starting outfit icons, and the rigs of the starting survivors built
// from the generated documents, each with its body layers and the layers of the starting outfit shown, the crown layer
// on the controlled survivor alone, and that survivor's bones, layers, clips, sheet size and layer regions.
function expectedArt(state) {
  const read = name => document(state, name);
  const fits = read(fitsPath);
  const starting = read(runPath).startingOutfit;
  const icons = {};
  for (const {id, slot} of read('content/config/items.json').definitions) {
    if (starting.includes(id)) {
      icons[slot] = {atlas: fits.icons.sheet.path, rect: fits.icons.items.find(icon => icon.id === id).rect};
    }
  }
  const body = survivorDocument(state);
  const worn = new Set(starting.flatMap(id => fits.items.find(item => item.id === id).layers));
  const shown = crowned => body.layers.filter(layer => !layer.slot || worn.has(layer.name)
    || (crowned && layer.slot === 'crown')).map(layer => layer.name);
  const rig = crowned => ({body: body.id, scene: body.scene.path, tree: true, shown: shown(crowned)});
  const scenePath = body.scene.path.replace(/^res:\/\//, ''), sheetPath = body.sheet.path.replace(/^res:\/\//, '');
  const sheet = fs.readFileSync(source(state, sheetPath), 'utf8').match(/^<svg [^>]*\bwidth="(\d+)" height="(\d+)"/);
  const regions = layerRegions(fs.readFileSync(source(state, scenePath), 'utf8'));
  assert.deepEqual(Object.keys(regions), body.layers.map(layer => layer.name), 'the scene holds the documented layers');
  assert(shown(true).length === shown(false).length + 1 && worn.size > 0, 'a dressed survivor and one crown layer');
  return {actors: startingSurvivors, theme: 'LastCamp', icons,
    rigs: [...Array.from({length: startingSurvivors - 1}, () => rig(false)), rig(true)],
    crowned: [{bones: [...body.bones].sort(), layers: body.layers.map(layer => layer.name),
      clips: clipPaths.flatMap(name => Object.keys(read(name).clips)).sort(),
      sheet: [Number(sheet[1]), Number(sheet[2])], regions}]};
}

// The observation in a fixed order: the crowned rig last, and the bone and clip names sorted. RESET is the rest pose
// every generated clip library carries beside the documented clips. The shut eyes are left out: a survivor blinks for a
// tenth of a second every few seconds, so any of them may do it in the observed frame.
function ordered(assets, blink) {
  const rigs = assets.rigs.map(rig => ({...rig, shown: rig.shown.filter(name => name !== blink)}));
  return {...assets, rigs: rigs.sort((a, b) => a.shown.length - b.shown.length),
    crowned: assets.crowned.map(rig => ({...rig, bones: [...rig.bones].sort(),
      clips: rig.clips.filter(name => name !== 'RESET').sort(),
      regions: Object.fromEntries(Object.entries(rig.regions).map(([name, region]) => [name, hundredths(region)]))}))};
}

function verifyArt(state, assets) {
  const expected = expectedArt(state);
  const face = item => survivorDocument(state).layers
    .find(layer => layer.slot === 'expression' && layer.item === item).name;
  const exact = observed => {
    const shut = observed.rigs.filter(rig => rig.shown.includes(face('blink'))).length;
    assert(shut < shutEyes, 'the eyes of ' + shut + ' survivors stay shut');
    assert.deepEqual(ordered(observed, face('blink')), expected, 'exact generated live gameplay rigs');
  };
  exact(assets);
  const faced = (item, count) => {
    const observed = ordered(structuredClone(assets), face('blink'));
    for (const rig of observed.rigs.slice(0, count)) rig.shown.push(face(item));
    return observed;
  };
  exact(faced('blink', shutEyes - 1));
  for (const wrong of [faced('blink', shutEyes), faced('pain', 1)]) {
    assert.throws(() => exact(wrong), {code: 'ERR_ASSERTION'});
  }
  const regions = expected.crowned[0].regions, [first] = Object.keys(regions);
  const second = Object.keys(regions).find(name => String(regions[name]) !== String(regions[first]));
  for (const change of [
    unrelated => { unrelated.crowned[0].regions[first] = assets.crowned[0].regions[second]; },
    unrelated => { unrelated.rigs.at(-1).shown = unrelated.rigs[0].shown; },
    unrelated => { unrelated.rigs[0].shown = unrelated.rigs[0].shown.slice(1); },
    unrelated => { unrelated.crowned[0].clips = unrelated.crowned[0].clips.slice(1); },
  ]) {
    const unrelated = ordered(structuredClone(assets), face('blink'));
    change(unrelated);
    assert.throws(() => exact(unrelated), {code: 'ERR_ASSERTION'});
  }
}

function portableEnvironment(state, role) {
  const out = path.join(state.directory, role);
  fs.mkdirSync(out);
  const startsGame = role === 'normal' || role === 'upper';
  if (startsGame) fs.writeFileSync(path.join(out, fixtureName), 'field', {flag: 'wx'});
  const attest = randomUUID();
  const marker = path.join(out, 'assembly-observation');
  fs.mkdirSync(marker);
  fs.writeFileSync(path.join(marker, 'owner'), attest);
  const nativeRole = startsGame ? 'solo' : role;
  const env = delivery.runtimeEnvironment({...delivery.cleanEnvironment(out),
    COREHOST_TRACE: '1', COREHOST_TRACEFILE: path.join(state.directory, role + '-host.log'),
    KZ_LAN_NONCE: state.nonce, KZ_LAN_OUTPUT: out, KZ_LAN_RUN_ROOT: state.directory, KZ_LAN_ROLE: nativeRole,
    KZ_LAN_INPUT_DRIVER: role === 'release-boot' ? 'no-input' : 'owned-headless-package-probe',
    KZ_ATTEST_ID: attest, KZ_FIXTURE_OWNER: state.nonce, KZ_PACKAGE_VARIANT: role});
  return {env, out, nativeRole, attest};
}

function portableProcess(state, role, directory) {
  const {env, out, nativeRole, attest} = portableEnvironment(state, role);
  const executable = path.join(directory, 'KingdomZombies.exe');
  const launchedAt = String(process.hrtime.bigint());
  const child = spawn(executable, ['--headless'], {cwd: directory, env, windowsHide: true,
    stdio: ['ignore', 'pipe', 'pipe']});
  const peer = {role: nativeRole, directory: out, pid: child.pid, launchedAt, child, exit: null, output: '', attest};
  state.launches.push(peer);
  for (const stream of [child.stdout, child.stderr]) stream.on('data', bytes => { peer.output += bytes; });
  child.once('error', error => { peer.error = error; });
  terminal.track(peer, state);
  return peer;
}

const wait = (peer, check, label) => network.waitFor([peer], Date.now() + 8000,
  () => lines(path.join(peer.directory, 'frames.ndjson')).find(check), peer.role + ' ' + label);

function validateLoaded(peer, directory) {
  const loaded = lines(path.join(peer.directory, 'assembly-observation', 'loaded-assemblies.ndjson'));
  assert.equal(loaded.length, 3);
  const runtime = delivery.inventory(directory);
  for (const row of loaded) {
    assert.equal(row.pid, peer.pid);
    assert.equal(row.launch, peer.attest);
    const member = runtime.find(file => path.basename(file.path) === row.name + '.dll');
    assert(member, row.name);
    assert.equal(path.resolve(row.file).toLowerCase(), path.resolve(directory, member.path).toLowerCase());
    assert.equal(row.mvid, require('../../tools/asset-pipeline/rendered-process.cjs')
      .managedMvid(fs.readFileSync(row.file)));
  }
  return loaded;
}

async function bootUnmodified(state, directory) {
  const role = 'release-boot';
  const {env, out, attest} = portableEnvironment(state, role);
  const launchedAt = String(process.hrtime.bigint());
  const command = await require('../../tools/asset-pipeline/check.cjs').command(state, role,
    path.join(directory, 'KingdomZombies.exe'), ['--headless', '--quit-after', '60'], {env, cwd: directory});
  state.launches.push({role, pid: command.pid, launchedAt, exit: {observedAt: String(process.hrtime.bigint())}});
  assert(!/ERROR:|SCRIPT ERROR:|Unhandled exception|FATAL/.test(command.stdout + command.stderr));
  const frames = lines(path.join(out, 'frames.ndjson'));
  assert(frames.length >= 8);
  assert(frames.every(row => row.pid === command.pid && row.nonce === state.nonce && row.profile?.PlayerId
    && !row.ready && row.snapshot === null && row.survivors === null), 'unmodified package booted into Foundation menu');
  const loaded = validateLoaded({pid: command.pid, attest, directory: out, nonce: state.nonce}, directory);
  return {pid: command.pid, menu: frames.at(-1), loaded, resolution: delivery.hostTrace(state, role, directory)};
}

const inMenu = row => row.profile?.PlayerId && !row.ready;

// The exit saves that the probe found after each leave. The last piece is no whole line yet.
const savesMark = 'PACKAGED_EXIT_SAVES ';
const exitSaves = output => output.split(/\r?\n/).slice(0, -1).filter(line => line.startsWith(savesMark))
  .map(line => JSON.parse(line.slice(savesMark.length)));
// The record shows the menu one frame before the probe looks for the saves, so the end needs both.
const leftAgain = (peer, continued) => row => row.frame > continued.frame && inMenu(row)
  && exitSaves(peer.output).length > 1;

// The probe presses Start in its first frame, so a role that plays shows its menu only after the run. Each wait follows
// the order of the probe and has its own limit; bootUnmodified proves the menu before a run.
async function launchScenario(state, role, directory, diagnostic) {
  const peer = portableProcess(state, role, directory);
  const fixture = path.join(peer.directory, fixtureName);
  let failure, report;
  try {
    let menu, started, inventory, moved, assets, continued;
    if (diagnostic) {
      menu = await wait(peer, inMenu, 'actual packaged menu');
      started = await wait(peer, row => row.frame > menu.frame && peer.output.split(/\r?\n/).includes(diagnostic),
        'explicit packaged resource diagnostic');
      assert.equal(started.ready, false);
      assert.equal(started.snapshot, null);
      assert.equal(started.runPose, null);
    } else {
      started = await wait(peer, row => row.ready && row.runPose && row.hud?.slots === 4,
        'current gameplay authority and composed appearance');
      assert.equal(started.survivors, null, 'release cannot enable debug fixture state');
      assert.equal(fs.readFileSync(fixture, 'utf8'), 'field', 'release never consumed the debug request');
      const player = started.profile.PlayerId, position = network.actor(started, player).PositionSubunits;
      moved = await wait(peer, row => row.ready && network.actor(row, player)?.PositionSubunits > position + 300,
        'actual packaged movement');
      inventory = await wait(peer, row => row.inventoryOpen && row.inventorySlots === 12,
        'authored theme and actual starting outfit icons');
      menu = await wait(peer, row => row.frame > inventory.frame && inMenu(row), 'ordinary menu return');
      assert.equal(menu.profile.PlayerId, player, 'the menu shows another profile after the run');
      continued = await wait(peer, row => row.frame > menu.frame && row.ready && row.persistence.Screen === 'World',
        'the exit save loaded without debug code');
      assert(started.persistence.RunId, 'a packaged run has an ID');
      assert.equal(continued.persistence.RunId, started.persistence.RunId, 'the loaded run is the same one');
      menu = await wait(peer, leftAgain(peer, continued), 'menu and exit saves after the loaded run');
      assert.deepEqual(exitSaves(peer.output), [['00000001-exit.kzsave'], ['00000002-exit.kzsave']],
        'one exit save after each leave');
      const marker = peer.output.split(/\r?\n/).find(line => line.startsWith('PACKAGED_GAMEPLAY_RESOURCES '));
      assert(marker, 'missing native asset observation');
      assets = JSON.parse(marker.slice('PACKAGED_GAMEPLAY_RESOURCES '.length));
      verifyArt(state, assets);
    }
    assert.equal(menu.pid, peer.pid);
    assert.equal(menu.nonce, state.nonce);
    const loaded = validateLoaded(peer, directory);
    report = {role, pid: peer.pid, menu, started, inventory, moved, continued, loaded, assets, diagnostic};
    terminal.requestQuit(peer);
    fs.writeFileSync(path.join(peer.directory, 'quit.request'), state.nonce, {flag: 'wx'});
  } catch (error) { failure = error; }
  finally {
    try { await network.cleanup(peer); } catch (error) { failure ??= error; }
  }
  if (failure) throw failure;
  assert(!/ERROR:|SCRIPT ERROR:|Unhandled exception|FATAL/.test(peer.output), peer.output.slice(-1500));
  report.resolution = delivery.hostTrace(state, role, directory);
  return report;
}

function altered(state, built, original, role, replacements) {
  const destination = delivery.cloneOutput(state, role + '-package', built.output, built.closure.rows);
  const members = new Map([...delivery.pack(original)].map(([name, row]) => [name, row.data]));
  for (const [name, data] of replacements) {
    if (data) members.set(name, data);
    else members.delete(name);
  }
  const changed = delivery.packBytes(original, members);
  const verified = delivery.pack(changed);
  const originalFiles = delivery.pack(original);
  const differences = [...originalFiles].filter(([name, row]) => verified.get(name)?.sha256 !== row.sha256)
    .map(([name]) => name);
  assert.deepEqual(differences.sort(), [...replacements.keys()].sort());
  fs.writeFileSync(path.join(destination, packName), changed);
  return {destination, differences, sha256: content.hash(changed)};
}

function combatVariant(files, seconds) {
  const combat = json(files, combatPath);
  combat.attacks.find(attack => attack.itemRef === 'IT-07').intervalSeconds = seconds;
  const data = Buffer.from(JSON.stringify(combat));
  const replacements = new Map([[combatPath, data]]);
  for (const name of ['content/animation/locomotion-melee.json', 'content/animation/bow.json']) {
    const manifest = json(files, name);
    const binding = manifest.bindings.find(row => row.path === 'src/godot-game/' + combatPath);
    assert.equal(binding.sha256, content.hash(files.get(combatPath).data), name + ' original source binding');
    binding.sha256 = content.hash(data);
    replacements.set(name, Buffer.from(JSON.stringify(manifest)));
  }
  return replacements;
}

async function open(context) {
  assert.equal(process.platform + '-' + process.arch, 'win32-x64');
  const nonce = path.basename(context.directory);
  assert.match(nonce, /^[a-f0-9-]{36}$/);
  fs.writeFileSync(path.join(context.directory, 'observation.owner'), nonce, {flag: 'wx'});
  return {...context, nonce, caseId: id, launches: []};
}

async function packaged(state) {
  const built = await delivery.buildPackage(state, {gameplay: true});
  const original = fs.readFileSync(path.join(built.clean, packName));
  const files = delivery.pack(original);
  const resources = verifyResources(state, files);
  const boot = await bootUnmodified(state, built.clean);
  const diagnostic = 'Recoverable scene entry: RUN_DEFINITION_INVALID ' + runPath + ': ';
  const probe = path.join(state.directory, 'portable-probe.gd');
  fs.writeFileSync(probe, gameplayProbe, {flag: 'wx'});
  const proof = await delivery.buildGameplayProbe(state, built, gameplayProbe);
  const probePack = fs.readFileSync(path.join(proof.output, packName));
  const missing = altered(state, proof, probePack, 'missing', new Map([[runPath, null]]));
  const malformed = altered(state, proof, probePack, 'invalid',
    new Map([[runPath, Buffer.from('{"id":"DT-01","id":"DT-01","version":1}')]]));
  const upper = altered(state, proof, probePack, 'upper', combatVariant(files, 600));
  const outside = altered(state, proof, probePack, 'above-upper', combatVariant(files, 600.001));
  const normal = await launchScenario(state, 'normal', proof.output);
  const absent = await launchScenario(state, 'missing', missing.destination, diagnostic + 'bytes');
  const invalid = await launchScenario(state, 'invalid', malformed.destination, diagnostic + 'id');
  const maximum = await launchScenario(state, 'upper', upper.destination);
  const rejected = await launchScenario(state, 'above-upper', outside.destination,
    'Recoverable scene entry: RUN_DEFINITION_INVALID ' + combatPath + ': intervalSeconds');
  assert.deepEqual(state.launches.map(launch => launch.pid),
    [boot, normal, absent, invalid, maximum, rejected].map(result => result.pid), 'six launches');
  assert(inTurn(state.launches.map(terminal.span)), 'each process ended before the next one began');
  assert.deepEqual(fs.readFileSync(path.join(built.clean, packName)), original);
  delivery.verifyInputs(built);
  const report = write(state, id + '.json', {id, revision: state.revision, nonce: state.nonce,
    packagedSha256: content.hash(original), releaseTemplate: await delivery.digest(built.binary),
    resources, boot, missing, malformed, upper, outside, cases: [normal, absent, invalid, maximum, rejected]});
  return [report, probe, 'pck-runtime-closure.json', 'project-inputs.json', 'templates.json',
    'managed-publish.command.json', 'native-export.command.json', 'proof-build/probe-binding.json',
    'proof-build/native-proof-export.command.json', 'release-boot.command.json', 'release-boot-host.log',
    'release-boot/frames.ndjson', 'release-boot/assembly-observation/loaded-assemblies.ndjson',
    ...['normal', 'missing', 'invalid', 'upper', 'above-upper'].flatMap(role => [role + '/frames.ndjson', role + '/console.log',
      role + '/terminal.json', role + '-host.log', role + '/assembly-observation/loaded-assemblies.ndjson'])];
}

module.exports = {open, reset() {}, close() {}, cases: {[id]: packaged},
  helpers: {expectedArt, verifyArt, gameplayProbe, assetPaths, expectedConfig, exitSaves, leftAgain}};


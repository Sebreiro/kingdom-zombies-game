'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {isDeepStrictEqual:equal}=require('node:util');
const zlib=require('node:zlib');
const runner=require('../check.cjs'),c=require('../content.cjs'),foundation=require('./data-foundation.cjs');
const {ROOT,inside,bytes,document,write,hash,need}=c,BASE='src/godot-game/';
const EN=BASE+'content/text/en.json',EXPANDED=BASE+'content/text/expanded.json',PACK=BASE+'content/packs/text-data.json',DOC='docs/content/fields.md';
function jsonFiles(directory){return fs.readdirSync(inside(ROOT,directory),{withFileTypes:true}).flatMap(x=>x.isDirectory()?jsonFiles(directory+'/'+x.name):x.name.endsWith('.json')?[directory+'/'+x.name]:[]).sort();}
function sources(){return [...jsonFiles(BASE+'content/config'),...jsonFiles(BASE+'content/ui'),...jsonFiles(BASE+'content/schema'),BASE+'content/audio/events.json',BASE+'content/world/map.json'];}
function fingerprint(files){return files.map(file=>({file,sha256:hash(bytes(ROOT,file))}));}
function pointer(value,p){for(const key of p.split('/').slice(1))value=value[key.replaceAll('~1','/').replaceAll('~0','~')];return value;}
function walk(value,visit,p=''){visit(value,p);if(value&&typeof value==='object')for(const [k,v]of Object.entries(value))walk(v,visit,p+'/'+k.replaceAll('~','~0').replaceAll('/','~1'));}
function fields(){const out=[];for(const file of jsonFiles(BASE+'content/schema'))for(const item of document(ROOT,file).files)for(const field of item.fields)out.push({file:item.path,...field});
 return out;}
function textSources(){const rows=[];for(const file of sources().filter(x=>!x.includes('/schema/')))walk(document(ROOT,file),(v,p)=>{if(typeof v==='string'&&!p.includes('/fieldDocumentation/')&&/(?:name|label|title|text|reason|warning|message|description|purpose|notice|context|help)$/i.test(p)&&v.length>0)rows.push({file,path:p,text:v});});return rows;}
const COPY={
 'hub.title':'Resource inspection','hub.register':'Register','hub.issues':'Known issues','hub.search':'Search by ID or name','hub.status':'All statuses',
 'hub.empty.heading':'No resources match','hub.empty.body':'Clear the filter or choose another category.',
 'hub.missing':'No packaged resources found. Check the content report and restore the listed files.',
 'hub.loading':'Loading {id}…','hub.error':'Cannot load {id} at {path}: {reason}. Restore or correct this resource, then choose Recheck resources.',
 'hub.invalid':'{id}: {file}, field {field}, value {value} — {reason}.','hub.coverage':'{completed}/180 obligations · Pack incomplete',
 'hub.copy':'Copy details','hub.recheck':'Recheck resources','preview.play':'Play preview','preview.pause':'Pause preview','preview.step':'Step frame','preview.reset':'Reset preview','preview.speed':'Playback speed',
 'details.show':'Show details','details.hide':'Hide details','fixture.scope':'Layout example — gameplay actions are not active.',
 'audio.play':'Play sound','audio.stop':'Stop sound','audio.stop-all':'Stop all audio','audio.loop':'Loop preview','audio.playing':'Playing','audio.stopped':'Stopped','audio.muted':'Muted','audio.unheard':'Not auditioned',
 'menu.active':'World continues while this menu is open.','layout.legacy':'Saved layout differs from current rules. Existing contents are shown in their saved positions.',
 'action.unavailable':'{action} unavailable: {reason}.','shared.conflict':'Contents changed before the action completed. Review the current items and try again.',
 'outcome.victory':'Victory recorded. Living zombies can still threaten the camp.','outcome.defeat':'The camp has fallen. Load a save, start a new run, or return to the main menu.',
 'session.guest-leave':'Leave session? Other players can continue.','session.leave':'Leave session','session.stay':'Stay in session','session.host-exit':'End session for everyone?','session.save-end':'Save and end session','session.return':'Return to play',
 'save.failure':'The latest save failed: {reason}. Retry saving, return to play, or end the session without the latest save.','save.retry':'Retry save','save.end-unsaved':'End without latest save',
 'save.confirm-unsaved':'End the session without the latest save? Progress since the last successful save will be lost.',
 'controls.confirm-reset':'Reset controls to defaults?','controls.reset':'Reset controls','controls.keep':'Keep current controls','controls.unbound':'Unbound','controls.conflict':'Binding conflict: {action} uses {binding}. Choose a different binding.',
 'controls.prompt':'Press {binding} to {action}.','warning.muted':'{warning} · Sound muted','data.host':'Host balance — shared by the run','data.local':'Local preferences — this player only',
 'data.progression':'Zombie progression — independently editable','data.read-only':'Read-only data inspection; edits belong in the authored resources.',
 'data.empty':'No fields available. Choose another definition.','data.loading':'Loading field documentation…','data.partial':'Partial data: {count} fields available; missing definitions remain visible.',
 'data.missing':'Missing definition {id}: {file}, field {field}. Restore the exact definition; no substitute is used.',
 'count.results':'{count} results','count.items':'{count} items','count.players':'{count} players','count.days':'{count} days','count.seconds':'{count} seconds',
 'save.saving':'Saving…','save.success':'Save completed.','save.incompatible':'Save schema {version} is incompatible with this content version.','save.missing-definition':'Cannot load save: missing definition {id}.',
 'outcome.continue':'Continue','outcome.main-menu':'Main menu','outcome.load':'Load save','outcome.new':'New run',
 'warning.night':'Nightfall: civilians return to safe reachable work.','warning.damage':'Main building damaged. Paid repair is required.','warning.money':'Insufficient personal carried money.','warning.equipment':'Waiting for equipment.','warning.full':'Inventory full. No item moved.','warning.target':'Target unavailable.','warning.disconnect':'Connection lost. Reconnect to the same run.'
 ,'game.day':'Day {day}','game.player':'Player {player}','game.item-cost':'{item}: {cost} crowns','game.target':'Target: {target}',
 'category.characters':'Characters','category.items':'Items','category.world':'Buildings/world','category.ui':'UI','category.data':'Data/text','category.audio':'Audio'
};
// Quick task 261223-m4l: the text of the camp buildings, the three new jobs and the job list of the People tab.
// The ten rows that the task rewords stay in CAMP_COPY below and are edited there; BUILDINGS_REWORDED names them.
const BUILDINGS_SOURCE={file:'.planning/quick/261223-m4l-camp-buildings/261223-m4l-CONTEXT.md',path:'Implementation Decisions'};
const BUILDINGS_TYPES={wood:'integer',stock:'integer',percent:'integer',fact:'text'};
const BUILDINGS_REWORDED=['camp.people.population','camp.people.recruit-blocked.population','camp.people.recruit-note','camp.wait.worker','camp.success.order','camp.explain.clearing','camp.food.empty.body','camp.activity.delivering','camp.activity.building','camp.activity.repairing'];
const BUILDINGS_COPY={
 'camp.role.worker':'Worker','camp.role.lumberjack':'Lumberjack','camp.role.workshop-master':'Workshop master',
 'camp.people.requirement-item.hammer':'a usable hammer','camp.people.requirement-item.axe':'a usable axe','camp.activity.sleeping':'Sheltering for the night',
 'camp.activity.sawing':'Working at the sawmill','camp.activity.crafting':'Working at the workshop','camp.activity.foraging':'Searching the ground','camp.activity.alarm':'Defending the camp',
 'camp.activity.carrying-wood':'Carrying wood to the stash','camp.structure.barracks':'Barracks','camp.structure.sawmill':'Sawmill','camp.structure.workshop':'Workshop','camp.site.places':'Places {places}',
 'camp.site.inside':'People inside {count}','camp.site.lumberjacks':'Lumberjacks {workers} / {maxWorkers}','camp.site.store':'Wood {count} / {limit}','camp.bell.ring':'Ring the bell',
 'camp.bell.active':'Alarm. Everyone who is not a guard defends the camp.','camp.bell.ended':'The alarm is over.','camp.workshop.queue':'Queue {count} / {limit}',
 'camp.workshop.add':'Make {count} × {name} · {wood} wood','camp.workshop.queue-full':'The queue is full. Take a product back or wait.','camp.workshop.no-wood':'Waiting for wood. The master fetches it as soon as the stash has some.',
 'camp.workshop.no-master':'No workshop master. Give a survivor this job in the People tab.','camp.workshop.product':'Ready: {count} × {name}','camp.people.unemployed':'Unemployed',
 'camp.people.players':'Players','camp.people.job-count':'{role} · {count}','camp.people.job-count-limit':'{role} · {count} / {limit}','camp.people.job-note':'{price} money',
 'camp.people.job-note.tool':'{price} money · Needs {requirement} · {stock} in the stash',
 'camp.people.job-note.wait':'{price} money · Needs {requirement} · None in the stash: will wait',
 'camp.people.unemployed-note':'By day, people without a job haul loot or wait at the fireside.','camp.people.players-note':'Survivors that players control. Their jobs cannot be changed.',
 'camp.people.plus-blocked.building':'No working {structure}. Build or rebuild one first.','camp.people.plus-blocked.full':'This job is full.','camp.people.plus-blocked.nobody':'Nobody is unemployed.',
 'camp.people.plus-blocked.money':'This job costs {price} money; you carry {money}. Withdraw money from the stash first.','camp.people.job-plus':'Give this job to one unemployed survivor',
 'camp.people.job-minus':'Make one survivor of this job unemployed','camp.people.list-empty':'Nobody has this job.','camp.people.person-controlled':'{role} · Controlled by P{slot}',
 'camp.site.status.building':'{structure} · Tier {tier}',
 'camp.site.frame.building':'Under construction. It gives nothing until it is finished.',
 'camp.explain.rebuild.building':'Rebuilds directly at tier {tier}. It gives nothing until it is finished.',
 'camp.money.need.stash':'Need {price} carried money; you carry {money}. Withdraw money from the stash first.',
 'camp.barracks.about':'People sleep inside at night. Each place lets the camp hold one more person.',
 'camp.barracks.gives':'Tier {tier} gives {places} places.',
 'camp.barracks.day':'Empty by day. People sleep here at night.',
 'camp.barracks.night':'Night. People sleep inside until morning.',
 'camp.barracks.alarm':'Alarm. The people are out to defend the camp.',
 'camp.sawmill.about':'Lumberjacks with an axe saw wood here by day and carry it to the stash in the evening.',
 'camp.sawmill.gives':'Tier {tier} gives work for {workers} lumberjacks and a store for {limit} wood.',
 'camp.sawmill.working':'Sawing wood.',
 'camp.sawmill.none':'No lumberjack. Give a survivor this job in the People tab.',
 'camp.sawmill.night':'Night. The saw starts again in the morning.',
 'camp.sawmill.alarm':'Alarm. The lumberjacks defend the camp.',
 'camp.sawmill.full':'The store is full. The wood goes to the stash in the evening.',
 'camp.sawmill.no-axe':'A lumberjack waits for an axe. Put one in the stash; the workshop makes axes.',
 'camp.sawmill.no-room':'A lumberjack has no room for the wood. Put clothes with pockets or a backpack in the stash.',
 'camp.sawmill.away':'No lumberjack is inside. They are on their way or carry wood to the stash.',
 'camp.sawmill.lost':'The wood in its store was lost.',
 'camp.workshop.about':'The workshop master makes tools and weapons from wood. You choose what to make.',
 'camp.workshop.empty':'Nothing to make. Choose a product below.',
 'camp.workshop.working':'The workshop master is at work.',
 'camp.workshop.night':'Night. Work goes on in the morning.',
 'camp.workshop.alarm':'Alarm. The workshop master defends the camp.',
 'camp.workshop.store-full':'The product store is full. The master carries the products to the stash.',
 'camp.workshop.away':'The workshop master is on the way or busy with something else.',
 'camp.workshop.lost':'Its wood, its queue and its finished products were lost.',
 'camp.workshop.queue.full':'Queue {count} / {limit} · Full',
 'camp.workshop.ready-note':'Finished products go to the stash in the evening, or sooner when the store is full.',
 'camp.workshop.added':'{count} × {name} added to the queue.',
 'camp.workshop.removed':'{count} × {name} taken out of the queue. Its wood stays on the bench.',
 'camp.workshop.moved':'The queue changed. Nothing was taken back.',
 'camp.workshop.blocked.product':'This product cannot be made here.',
 'camp.workshop.add.fact':'Make {count} × {name} · {wood} wood · {fact}',
 'camp.pending.craft':'Adding…',
 'camp.pending.uncraft':'Taking back…',
 'camp.bell.on':'Alarm is on',
 'camp.bell.state.calm':'Calls everyone who is not a guard to defend the camp.',
 'camp.bell.state.alarm':'Alarm. Everyone who is not a guard defends the camp. It ends by itself when no zombie is near.',
 'camp.bell.state.destroyed':'The main building is destroyed. Its bell cannot ring.',
 'camp.pending.bell':'Ringing…',
 'camp.workshop.hint':'Add a product, or take a queued one back.',
 'camp.workshop.take':'Take {count} × {name} out of the queue',
 'camp.workshop.slot.empty':'Free place in the queue.',
 'camp.workshop.slot.percent':'{percent} %',
 'camp.workshop.tile.wood':'{wood} wood',
 'camp.workshop.shelf.count':'× {count}',
 'camp.workshop.label.ready':'Ready',
 'camp.barracks.night-empty':'Night. Nobody sleeps here now.',
 'camp.workshop.gives':'It gives work for {workers} workshop master and a queue for {limit} products.',
 'camp.wait.alarm':'Paused by the alarm. Work goes on when it is over.',
 'camp.wait.hammer':'The workers wait for a hammer. Put one in the stash; the workshop makes hammers.',
 'camp.wait.busy':'The workers are on their way or busy elsewhere.',
 'camp.site.controlled':'Everyone with this job is controlled by a player. Nobody works here now.',
 'camp.workshop.stash-wood':'Wood in the stash {stock}',
 'camp.people.job-changed':'The job of {name} changed a moment ago.',
 'camp.activity.staying-inside':'Staying inside: danger nearby',
 'camp.barracks.danger':'The people stay inside: danger nearby. The bell calls them out to defend.',
 'camp.workshop.no-room':'The workshop master has no room for the goods. Put clothes with pockets or a backpack in the stash.',
 'camp.people.pick-hint.plus':'Select who gets the next job.',
 'camp.people.pick.plus':'{name} gets the next job.',
 'camp.people.pick-hint.minus':'Select who leaves this job next.',
 'camp.people.pick.minus':'{name} leaves this job next.',
 'camp.people.minus-symbol':'−',
 'camp.people.plus-symbol':'+',
 'camp.people.job-refused':'The job of {name} cannot be changed now.',
 'camp.activity.no-room':'Waiting: no room for the goods',
 'camp.activity.no-way':'Waiting until the way is clear',
};
// The kinds of a placeholder that the reader of the game accepts (CampCopyFormat). Any other kind stops the screen that shows the text.
const READER_KINDS=new Set(['integer','nonnegative-number','text','countdown']);
function buildingRows(rows){const taken=new Set(rows.map(x=>x.id));
 for(const [id,text]of Object.entries(BUILDINGS_COPY)){need(!taken.has(id),'TEXT_BUILDINGS_ID',id);const types=Object.fromEntries(placeholders(text).map(x=>[x,BUILDINGS_TYPES[x]??TYPES[x]]));
  need(Object.values(types).every(x=>READER_KINDS.has(x)),'TEXT_BUILDINGS_PLACEHOLDER',id);rows.push({id,text,placeholders:types,sources:[BUILDINGS_SOURCE]});}
 for(const id of BUILDINGS_REWORDED){const row=rows.find(x=>x.id===id);need(row,'TEXT_BUILDINGS_REWORDED',id);row.sources.push(BUILDINGS_SOURCE);}}
// Phase 9: the texts of saves, run settings, loading, joining and notices. A text, or an object with the text and its own singular for a count of one.
const PERSISTENCE_SOURCE={file:'.planning/phases/09-persistence-and-complete-player-experience/09-UI-SPEC.md',path:'Copywriting Contract'};
const PERSISTENCE_TYPES={run:'text',save:'text',release:'text',hostRelease:'text',address:'text',status:'text',outcome:'text',expected:'text',value:'text',file:'text',field:'text',name:'text',reason:'text',
 day:'integer',count:'integer',version:'integer',hostVersion:'integer',minimum:'nonnegative-number',maximum:'nonnegative-number',current:'nonnegative-number',step:'nonnegative-number'};
// Some limits of the files are negative, and the reader refuses a negative number. So the reasons take their limits as text.
const PERSISTENCE_REASON_TYPES={...PERSISTENCE_TYPES,minimum:'text',maximum:'text',step:'text'};
const PERSISTENCE_COPY={
 'menu.main.title':'KingdomZombies','menu.main.profile':'Local profile','menu.main.name':'Display name','menu.main.new-profile':'New profile','menu.main.new-solo':'New solo run',
 'menu.main.new-hosted':'New hosted run','menu.main.load':'Load game','menu.main.join':'Join LAN','menu.main.settings':'Settings','menu.main.quit':'Quit',
 'menu.recovery.text':'"{run}" did not end normally. Its last save is from day {day}.','menu.recovery.load':'Load last save','menu.recovery.dismiss':'Dismiss',
 'menu.settings.title':'Settings','menu.settings.note':'These settings belong to the profile "{name}".',
 'run-settings.title.new-solo':'New solo run','run-settings.title.new-hosted':'New hosted run','run-settings.title.load-solo':'Load solo','run-settings.title.load-hosted':'Load hosted',
 'run-settings.name':'Run name','run-settings.name.default':'{name}\'s camp','run-settings.hosted':'Players on your LAN see this name after Start.','run-settings.group.start':'First attack',
 'run-settings.group.day':'Day and night','run-settings.group.zombies':'Zombie numbers','run-settings.start-night':'Zombie start night','run-settings.day-length':'Day length',
 'run-settings.night-length':'Night length','run-settings.stage-days':'Days between stages','run-settings.night-waves':'Night waves','run-settings.retaliation-waves':'Retaliation waves',
 'run-settings.unit.minutes':'min','run-settings.unit.days':'days','run-settings.unit.percent':'%','run-settings.range':'{minimum} to {maximum}',
 'run-settings.changed':'Changed, default {value}','run-settings.decrease':'−','run-settings.increase':'+','run-settings.decrease-name':'Decrease: {name}',
 'run-settings.increase-name':'Increase: {name}','run-settings.reset':'Reset to defaults','run-settings.start':'Start','run-settings.starting':'Starting…','run-settings.back':'Back',
 'run-settings.error.network':'The session could not start. Check your network, then press Start again.','run-settings.error.start':'The world could not be opened. Press Start to try again.',
 'run-settings.help.title':'About this value','run-settings.help.name':'The name of the run in your saves. In a hosted run it is also the session name.',
 'run-settings.help.start-night':'The first night with a night wave. An attacked portal still sends zombies before it.',
 'run-settings.help.day-length':'How long daylight lasts. A longer day gives more time to work before night.','run-settings.help.night-length':'How long each night lasts.',
 'run-settings.help.steps':'Change it in steps of {step} minutes.','run-settings.help.stage-days':'After this many days the waves grow to the next stage.',
 'run-settings.help.night-waves':'The size of the waves that come at night.','run-settings.help.retaliation-waves':'The size of the waves that come after a portal is destroyed.',
 'run-settings.help.counts':'Zombies per portal, by stage: {value}','run-settings.locked.title':'Saved values',
 'run-settings.locked.note':'These values were set when the run started. They cannot be changed.','run-settings.locked.save':'You are loading: {save}',
 'config.error.title':'The run cannot start','config.error.saved-title':'This save cannot start','config.error.input-title':'Check this value','config.error.file':'File',
 'config.error.field':'Field','config.error.value':'Value','config.error.reason':'Reason','config.error.no-value':'missing',
 'config.error.files-note':'Correct the file, then press Start again.','config.reason.whole-range':'Must be a whole number from {minimum} to {maximum}.',
 'config.reason.range':'Must be a number from {minimum} to {maximum}.','config.reason.step':'Must be a multiple of {step}.','config.reason.empty':'A value is needed.',
 'config.reason.number':'Must be a number.','config.reason.name-empty':'Enter a run name.','config.reason.name-long':'This name is too long. Use at most 40 characters.',
 'config.reason.scaled':'A wave would have {value} zombies. The most is {maximum}.','config.reason.missing-file':'The file is missing.','config.reason.empty-file':'The file is empty.',
 'config.reason.format':'The file cannot be read.','config.reason.relation':'Does not fit the value of {field}.','config.reason.unknown':'This name is not known.',
 'config.reason.other':'This value is not allowed.',
 'load.title':'Load game','load.runs':'Runs','load.saves':'Saves of "{run}"','load.empty':'No saved runs','load.empty-note':'A run appears here after its first save.',
 'load.reading':'Reading saves…','load.unreadable':'Your saves cannot be read: {reason}',
 'load.run.facts':{text:'Day {day} · {count} saves · {value}',one:'Day {day} · {count} save · {value}'},
 'load.run.facts-unknown':{text:'Day unknown · {count} saves · {value}',one:'Day unknown · {count} save · {value}'},'load.run.unknown':'Unknown run',
 'load.row.facts':'{run} · {outcome} · {status}','load.solo':'Load solo','load.hosted':'Load hosted','load.delete-save':'Delete save','load.delete-run':'Delete run','load.back':'Back',
 'load.status.ok':'Compatible','load.status.damaged':'Damaged','load.status.incompatible':'Incompatible',
 'load.reason.release':'This save is from release {release}. This game cannot load it.','load.reason.damaged':'This save is damaged: {reason}','load.failed':'{save} was not loaded: {reason}',
 'load.delete-save.title':'Delete this save?','load.delete-save.text':'{save} of "{run}" is deleted for good.','load.delete-run.title':'Delete this run?',
 'load.delete-run.text':{text:'"{run}" and its {count} saves are deleted for good.',one:'"{run}" and its {count} save are deleted for good.'},'load.delete.keep':'Keep',
 'load.delete.failed':'Not deleted: {reason}',
 'save.label.autosave':'Autosave · Day {day}','save.label.manual':'Manual save · Day {day}','save.label.manual-night':'Manual save · Day {day} night',
 'save.label.exit':'Exit save · Day {day}','save.label.exit-night':'Exit save · Day {day} night','save.label.unknown':'Damaged save','save.outcome.progress':'In progress',
 'save.outcome.victory':'Victory','save.outcome.unknown':'Result unknown','save.action':'Save game','save.busy':'Saving in progress. Try again in a moment.','save.done':'Saved',
 'save.auto-done':'Autosaved','save.failed':'Not saved: {reason}','save.auto-failed':'Autosave failed: {reason}','save.failed-short':'Not saved','save.auto-failed-short':'Autosave failed',
 'save.dismiss':'Dismiss','save.reason.space':'The disk is full.','save.reason.access':'The save folder cannot be written.','save.reason.write':'The file could not be written.',
 'save.reason.read':'The file cannot be opened.','save.reason.cut':'The file is incomplete.','save.reason.empty':'The file is empty.',
 'save.reason.changed':'The content of the file is wrong.','save.reason.unknown-content':'It needs content that this game does not have.','save.reason.gone':'The file no longer exists.',
 'save.reason.delete':'The file is in use or protected.','exit.saving.title':'Saving the run…','exit.saving.note':'The game goes on until the save is done.',
 'exit.failed.title':'The run was not saved','exit.failed.last':'Last good save: {save}','exit.failed.none':'This run has no save.','exit.leave-unsaved':'Leave without saving',
 'menu.run.address':'Address for manual join: {address}','menu.leave.solo.title':'Leave this run?','menu.leave.solo.note':'The run is saved first.',
 'menu.leave.host.title':'End this session?','menu.leave.host.note':'The run is saved first. Then the session ends for every player.','menu.leave.guest.title':'Leave this session?',
 'menu.leave.guest.note':'The others keep playing. Your survivor returns to camp work with its belongings.',
 'menu.leave.waiting.note':'The host does not answer right now. Your part in the session ends.','menu.leave.solo.confirm':'Save and leave','menu.leave.host.confirm':'Save and end session',
 'menu.leave.guest.confirm':'Leave the session','menu.quit.title':'Quit the game?','menu.quit.confirm-save':'Save and quit','menu.quit.confirm':'Quit game',
 'menu.sound.note':'The volumes belong to the profile "{name}".',
 'lan.players':'{current}/{maximum} players','lan.progress':'In progress','lan.state.open':'Can join','lan.state.full':'Full','lan.state.ended':'The camp has fallen',
 'lan.state.protocol':'Incompatible: host has network version {hostVersion}','lan.state.release':'Incompatible: host has release {hostRelease}',
 'lan.state.content':'Incompatible: other game content','lan.address.empty':'Enter a host address first.','lan.address.invalid':'This is not a valid address. Example: 192.168.1.20',
 'join.title':'Joining','join.connecting':'Connecting','join.receiving':'Receiving the world','join.ready':'Ready',
 'join.wait':{text:'This can take up to {count} seconds.',one:'This can take up to {count} second.'},'join.cancel':'Cancel','join.refused.full':'This session is full.',
 'join.refused.protocol':'The host has network version {hostVersion}, you have {version}. Use the same game build as the host.',
 'join.refused.release':'The host has game release {hostRelease}, you have {release}. Use the same game build as the host.',
 'join.refused.content':'The host has different game content. Use the same game build as the host.',
 'join.refused.connected':'This profile is still connected to the session. Try again in a few seconds, or choose another profile.',
 'join.refused.ended':'The camp has fallen. Only the host can start a new run.',
 'join.timeout':{text:'The host did not answer within {count} seconds. Check the address and try again.',one:'The host did not answer within {count} second. Check the address and try again.'},
 'join.closed':'This attempt has ended. Join again.','join.gone':'This session is no longer available. Refresh the list or enter a host address.',
 'join.network':'The LAN connection is not available. Check your network and try again.','join.host-lost':'The connection to the host was lost.',
 'join.host-ended':'The host ended the session.',
 'notice.joined':'{name} joined','notice.left':'{name} left','notice.lost':'{name} lost connection','notice.host-silent':'The host does not answer. Waiting…','notice.world-stopped':'The world has stopped. Load an earlier save.',
 'entry.back':'You are back as {name}.','entry.control':'You now control {name}.','entry.control-dead':'You now control {name}. Your old survivor is dead.',
 'entry.control-taken':'You now control {name}. Another player has your old survivor.','entry.spectate':'No free survivor. You are spectating.',
 'spectator.waiting':'Waiting for a survivor','spectator.waiting-note':'You get the next free survivor.',
 'target.title':'Choose what to use','target.camp':'Main building','target.nearby':'People and items nearby ({count})',
 'target.hint':{text:'{count} things in reach (E).',one:'{count} thing in reach (E).'},
 'config.error.line':'{file}, {field}: {reason}','config.reason.fixed':'Must be {expected}.','config.reason.entries':'The entries of this list do not fit.',
 'config.reason.twice':'This name is used twice.','config.reason.text':'Must be a text of 1 to 128 characters.','config.reason.retired':'This field is not used any more. Remove it.',
 'config.reason.large-file':'The file is too large. The most is {maximum} bytes.'
};
function persistenceRows(rows,copy=PERSISTENCE_COPY){const taken=new Set(rows.map(x=>x.id));
 for(const entry of Object.entries(copy)){need(!taken.has(entry[0]),'TEXT_PERSISTENCE_ID',entry[0]);const row=countedRow(entry,PERSISTENCE_SOURCE,entry[0].startsWith('config.reason.')?PERSISTENCE_REASON_TYPES:PERSISTENCE_TYPES);
  need(Object.values(row.placeholders).every(x=>READER_KINDS.has(x)),'TEXT_PERSISTENCE_PLACEHOLDER',entry[0]);rows.push(row);}}
// Phase 9: the texts that stood in the code of the game. An entry is a text, or an object with the text and its own singular.
const PLAYER_TYPES={label:'text',shown:'text',state:'text',button:'text',buttons:'text',action:'text',actions:'text',speed:'text',drain:'text',number:'integer',limit:'integer',total:'integer',rest:'integer'};
const PLAYER_COPY={
 // Controls.
 'controls.action.cancel-shot':'Cancel shot','controls.action.food1':'Quick food 1','controls.action.food2':'Quick food 2','controls.action.food3':'Quick food 3',
 'controls.action.food4':'Quick food 4','controls.action.heavy-blow':'Heavy blow (hold + hand)','controls.action.interact':'Interact','controls.action.inventory':'Inventory','controls.action.jump':'Jump','controls.action.left-hand':'Left hand',
 'controls.action.map':'Expand / close map','controls.action.move-left':'Move left','controls.action.move-right':'Move right','controls.action.quick-move':'Quick move (hold + click)',
 'controls.action.right-hand':'Right hand','controls.action.rotate':'Rotate dragged item','controls.action.shove':'Shove',
 'controls.action.split':'Split stack (hold + drag)','controls.action.sprint':'Sprint',
 'controls.idle':'Choose a field, then press a key or a mouse button.','controls.save-failed':'These controls could not be saved. They stay in use until you close the game.',
 'controls.field':'{action}, first button: {button}','controls.field-second':'{action}, second button: {button}','controls.not-set':'not set','controls.unset':'Not set: {actions}.',
 'controls.listen':'Press a key or a mouse button for {action}. Esc cancels.','controls.listen.not-left':'Press a key or a mouse button (not left) for {action}. Esc cancels.',
 'controls.listen.not-left-right':'Press a key or a mouse button (not left or right) for {action}. Esc cancels.','controls.mouse.left':'Left mouse','controls.mouse.right':'Right mouse',
 'controls.mouse.middle':'Middle mouse','controls.mouse.four':'Mouse 4','controls.mouse.five':'Mouse 5','controls.or':' or ','controls.world.move':'Move: {buttons}.',
 'controls.world.left':'Move left: {buttons}.','controls.world.right':'Move right: {buttons}.','controls.world.arrows':'{buttons} arrows','controls.world.map':'{button}: Map.',
 'controls.world.menu':'Esc: Menu.','controls.hint.use':'Use','controls.hint.double-click':'Double click','controls.hint.move':'Move','controls.hint.click':'{button}+click',
 'controls.hint.menu':'Menu','controls.hint.right-click':'Right click','controls.hint.split':'Split','controls.hint.drag':'{button}+drag','controls.hint.rotate':'Rotate',
 'controls.open-inventory':'Open inventory','controls.press':'press {button} to','controls.interact':'interact to',
 // Run menu.
 'menu.run.title':'Menu','menu.run.note':'The world keeps running while this menu is open.','menu.run.resume':'Resume','menu.run.sound':'Sound','menu.run.controls':'Controls',
 'menu.run.leave':'Leave to main menu','menu.run.quit':'Quit game','menu.run.stay':'Keep playing','menu.keys.main':'Up / Down: choose. Enter: select. Esc: resume.',
 'menu.keys.sound':'Up / Down: choose. Left / Right: change. Esc: back.','menu.keys.controls':'Arrows: choose. Enter: change. Delete: clear. Esc: back.',
 'menu.keys.back':'Up / Down: choose. Enter: select. Esc: back.','menu.keys.exit-failed':'Up / Down: choose. Enter: select. Esc: return to play.','menu.sound.title':'Sound',
 'menu.sound.master':'Master','menu.sound.effects':'Effects','menu.sound.ambience':'Ambience','menu.sound.music':'Music','menu.sound.mute-on':'Mute all: On',
 'menu.sound.mute-off':'Mute all: Off','menu.sound.save-failed':'These volumes could not be saved. They stay in use until you close the game.','menu.controls.title':'Controls',
 'menu.run.picture':'Picture','menu.picture.title':'Picture','menu.picture.note':'These switches belong to the profile "{name}".','menu.picture.blood-on':'Blood: On',
 'menu.picture.blood-off':'Blood: Off','menu.picture.shock-on':'Hit pause and camera kick: On','menu.picture.shock-off':'Hit pause and camera kick: Off',
 'menu.picture.save-failed':'These settings could not be saved. They stay in use until you close the game.','menu.keys.picture':'Up / Down: choose. Enter: change. Esc: back.',
 'menu.reset':'Reset to defaults','menu.back':'Back',
 // Start menu and LAN.
 'menu.profile.row':'Profile {number} · {name}','menu.profile.choose':'Choose a local profile',
 'menu.profile.playing':'Playing as {name} · Profile {number}','menu.profile.default':'Player {number}',
 'menu.profile.name-needed':'Enter a display name to continue.','menu.profile.load-failed':'Could not load this profile. Choose another profile or create a new profile.',
 'menu.profile.save-failed':'Could not save this profile. Try again or choose another profile.','menu.join.cancelled':'Join cancelled. Choose a session or enter a host address.',
 'campaign.defeat.session-over':'The camp fell on day {day}. The session is over.','lan.title':'LAN sessions','lan.available':'Available sessions',
 'lan.searching':'Searching for LAN sessions…','lan.gone':'This session is no longer available. Refresh or enter a host address.',
 'lan.none':'No LAN sessions found\nRefresh to search again, or enter a host address.','lan.count':{text:'{count} sessions',one:'{count} session'},
 'lan.unavailable':'LAN discovery is unavailable. Refresh to try again, or enter a host address.','lan.refresh':'Refresh','lan.address.label':'Host address','lan.join-address':'Join address',
 'lan.join':'Join session','lan.host':'Host: {name} · {address}',
 // HUD.
 'hud.health':'Health','hud.stamina':'Stamina','hud.load':'Load','hud.health.value':'Health {shown}','hud.stamina.value':'Stamina {shown}','hud.money':'Money {number}',
 'hud.weight':'Load {shown} kg · {state}','hud.load.short':'Load · {state}','hud.load.value':'{shown} kg','hud.speed':'Move speed {speed}% · Stamina cost {drain}%','hud.load.normal':'Normal',
 'hud.load.heavy':'Heavy','hud.load.overloaded':'Overloaded','hud.rest.unsafe':'Unsafe','hud.rest.resting':'Resting','hud.rest.recovering':'Recovering','hud.slot.left-hand':'Left hand',
 'hud.slot.right-hand':'Right hand','hud.slot.ready-arrows':'Ready arrows','hud.slot.food':'Slot {number}','hud.slot.empty':'{label} empty','hud.slot.none':'empty',
 'hud.slot.broken':'× Broken','hud.slot.condition':'Durability {shown}','hud.arrows.count':'Ready arrows {number}','hud.arrows.none':'Ready arrows inactive',
 'hud.slot.shove':'Shove','hud.slot.shove.button':'Shove {shown}','hud.slot.heavy':'Heavy','hud.slot.staggered':'Staggered','hud.slot.down':'Down',
 'hud.blocked.shove.cooldown':'Shove cooling down.','hud.blocked.shove.stamina':'Not enough stamina to shove.','hud.blocked.staggered':'Staggered. Wait a moment.',
 'hud.blocked.down':'Knocked down. Wait until you stand.',
 'hud.blocked.attack.cooldown':'Attack cooling down.','hud.blocked.attack.stamina':'Not enough stamina to attack.',
 'hud.blocked.attack.broken':'Weapon broken. Free that hand or change weapons.','hud.blocked.attack.hands':'That hand holds no weapon.','hud.blocked.food.cooldown':'Food cooling down.',
 'hud.blocked.food.stale':'Food stack unavailable. Assign carried food.','hud.blocked.jump.load':'Too much weight to jump.','hud.blocked.jump.stamina':'Not enough stamina to jump.',
 'hud.blocked.sprint.load':'Too much weight to sprint.','hud.blocked.sprint.stamina':'Not enough stamina to sprint.','hud.roster.hosting':'Hosting · {number}/{limit} players',
 'hud.roster.connected':'Connected · {number}/{limit} players','hud.you':'P{number} (You) · {name}','hud.player':'P{number} · {name}','hud.stash.near':'Shared stash in reach.',
 'hud.stash.far':'Shared stash out of reach.','hud.rest.enemy':'Rest is unsafe with an enemy nearby.','hud.rest.safe':'Safe to rest.','hud.rest.outside':'Rest is unsafe outside camp.',
 // Spectator card.
 'spectator.title':'Spectating','spectator.respawn':'Respawn','spectator.requesting':'Requesting survivor…','spectator.shortly':'Respawn available shortly',
 'spectator.previous':'Previous teammate','spectator.next':'Next teammate','spectator.none':'No living teammates to follow','spectator.choose':'Choose a living teammate',
 'spectator.following':'Following {name}','spectator.gone':'{name} is no longer available to follow. Choose a living teammate.',
 // Inventory, which plan 09-19 takes into use.
 'inventory.title':'Inventory','inventory.close':'Close inventory','inventory.opening':'Opening inventory…','inventory.unavailable':'Inventory unavailable. Reopen it to try again.',
 'inventory.survivor':'Survivor','inventory.carried.title':'Carried storage','inventory.carried.count':{text:'{count} storages',one:'{count} storage'},
 'inventory.carried.none':'No storage equipped.\nEquip clothing, a belt or a backpack with storage.','inventory.equipment.title':'Equipment','inventory.equipment.none':'No items equipped.',
 'inventory.corpse.none':'Empty corpse','inventory.pile.none':'Empty loot pile','inventory.ground.drop':'Drop on the ground','inventory.nearby.title':'Nearby inventories',
 'inventory.nearby.shared':'Shared','inventory.nearby.choose':'Choose a nearby inventory','inventory.nearby.change':'{name}. Choose another inventory.',
 'inventory.nearby.none':'No nearby inventories.\nMove closer to a reachable stash, survivor or loot.','inventory.nearby.opening':'Opening inventories…',
 'inventory.nearby.more':{text:'{count} more pages affected.',one:'{count} more page affected.'},'inventory.page.previous':'Previous','inventory.page.next':'Next',
 'inventory.page.of':'{number} of {total}','inventory.page.total':'of {total}','inventory.page.number':'Page number','inventory.page.go':'Go to page',
 'inventory.page.invalid':'Enter a whole page number from 1 to {total}.','inventory.page.empty':'Empty stash page','inventory.bag.move':'Move {name}','inventory.bag.close':'Close bag',
 'inventory.bag.nearby':'Nearby / {name} · Depth {number}','inventory.bag.carried':'Carried / {name} · Depth {number}','inventory.bag.empty':'Empty container',
 'inventory.bag.limit':'Close a bag to see this inventory.','inventory.bag.limit-open':'Close a bag before opening another.','inventory.slot.empty':'{label} empty',
 'inventory.slot.none':'Empty','inventory.slot.filled':'{label} · {name}','inventory.slot.broken':'× Broken','inventory.slot.name.headwear':'Headwear','inventory.slot.name.face':'Face',
 'inventory.slot.name.torso-clothing':'Torso clothing','inventory.slot.name.legs':'Legs','inventory.slot.name.body-armor':'Body armor','inventory.slot.name.gloves':'Gloves',
 'inventory.slot.name.boots':'Boots','inventory.slot.name.backpack':'Backpack','inventory.slot.name.belt':'Belt','inventory.slot.name.cloak':'Cloak',
 'inventory.slot.name.left-hand':'Left hand','inventory.slot.name.right-hand':'Right hand','inventory.quick.title':'Quick','inventory.quick.slot':'Slot {number}',
 'inventory.quick.assigned':'Slot {number} assigned','inventory.quick.empty':'Slot {number} empty. Drag carried food here.','inventory.menu.open':'Open',
 'inventory.menu.assign':'Assign to quick slot','inventory.menu.consume':'Consume','inventory.menu.consume-one':'Consume one {name}','inventory.menu.quantity':'Quantity {number}',
 'inventory.menu.drop':'Drop','inventory.menu.close':'Close','inventory.split.title':'Split stack','inventory.split.field':'Quantity to move','inventory.split.half':'Half',
 'inventory.split.move':'Move quantity','inventory.split.cancel':'Cancel split','inventory.split.preview':'Moving {number} · Remaining {rest}',
 'inventory.split.invalid':'Enter a whole number from 1 to {total}.','inventory.send.browse':'Opening stash page…','inventory.send.food':'Consuming food…',
 'inventory.send.move':'Moving item…','inventory.blocked.moved':'That item moved. Choose an item from the updated inventory.',
 'inventory.blocked.access':'Move closer to a reachable inventory.','inventory.blocked.occupied':'Unequip the current item before replacing it.',
 'inventory.blocked.capacity':'No room in this storage. Make space or choose another stack.',
 'inventory.blocked.page':'That stash page is unavailable. Choose a page from the updated inventory.','inventory.blocked.cycle':'A container cannot hold itself. Choose another container.',
 'inventory.blocked.nesting':'Container nesting limit reached. Choose a shallower grid.','inventory.blocked.cooldown':'Food cooling down.',
 'inventory.blocked.no-slot':'No free slot for this item.','inventory.blocked.no-destination':'Nothing to move this item to.',
 'inventory.blocked.fit':'Item does not fit. Rotate it or choose another grid.','inventory.target.stash':'Camp stash','inventory.target.survivor':'Survivor',
 'inventory.target.pile':'Loot pile','inventory.target.corpse':'Corpse','inventory.target.numbered':'{name} {number}',
 'inventory.target.gone':'{name} is no longer available. Choose another nearby target.','inventory.target.far':'{name} is out of reach. Move closer to reopen.',
 'inventory.fact.damage':'Damage {shown}','inventory.fact.stamina.strike':'Stamina {shown} per strike','inventory.fact.stamina.shot':'Stamina {shown} per shot',
 'inventory.fact.armor':'Armor {shown}%','inventory.fact.food.health':'Health +{shown}','inventory.fact.food.stamina':'Stamina +{shown}','inventory.fact.weight':'Weight {shown} kg',
 'inventory.fact.quantity':'Quantity {number} / {total}','inventory.fact.condition':'Durability {shown}','inventory.fact.storage':'Storage {shown}','inventory.fact.broken':'Broken',
 'inventory.fact.holds':'Holds {shown}','inventory.value.nothing':'nothing','inventory.value.items':{text:'{count} items',one:'{count} item'},
 'inventory.short.IT-04':'Club','inventory.short.IT-06':'Bat','inventory.short.IT-11':'Shirt','inventory.short.IT-15':'Mask','inventory.short.IT-18':'Helmet',
 'inventory.short.IT-19':'Light armor','inventory.short.IT-20':'Plated armor','inventory.short.IT-21':'Belt','inventory.short.IT-22':'Pouch','inventory.short.IT-23':'Small pack',
 'inventory.short.IT-24':'Field pack','inventory.short.IT-28':'Potato','inventory.short.IT-29':'Scraps'
};
function playerRow(entry){const row=countedRow(entry,PERSISTENCE_SOURCE,{...PERSISTENCE_TYPES,...PLAYER_TYPES});need(Object.values(row.placeholders).every(x=>READER_KINDS.has(x)),'TEXT_PLAYER_PLACEHOLDER',row.id);return row;}
// A text that a file of the content has too keeps one row: the new one, with both sources.
function playerRows(rows,copy=PLAYER_COPY){const taken=new Set(rows.map(x=>x.id));
 for(const entry of Object.entries(copy)){need(!taken.has(entry[0]),'TEXT_PLAYER_ID',entry[0]);const row=playerRow(entry),same=rows.findIndex(x=>x.id.startsWith('source.')&&x.text===row.text);if(same>=0)row.sources.push(...rows.splice(same,1)[0].sources);rows.push(row);}}
const CAMP_COPY={
 'camp.tab.stash':'Stash','camp.tab.people':'People','camp.tab.food':'Food sales','camp.tab.main':'Main building','camp.close':'Close camp','camp.site.close':'Close site',
 'camp.pending.opening':'Opening camp…','camp.pending.recruiting':'Recruiting…','camp.pending.job':'Changing job…','camp.pending.selling':'Selling…','camp.pending.order':'Placing order…',
 'camp.people.recruit':'Buy recruit · {price} money','camp.people.population':'People {population} / {places} places','camp.people.money':'Your money {money}',
 'camp.people.recruit-note':'Recruits arrive unemployed with a shirt, trousers and boots.',
 'camp.people.recruit-blocked.population':'No free place ({population} / {places}). Upgrade the main building, or build, rebuild or upgrade a barracks.',
 'camp.people.recruit-blocked.money':'Need {price} carried money; you carry {money}. Withdraw money from the stash first.',
 'camp.people.job-blocked.controlled':'Controlled by P{slot}. Player-controlled survivors cannot change jobs.',
 'camp.money.need':'Need {price} carried money; you carry {money}.',
 'camp.people.requirement-item.bow':'a usable bow and arrows','camp.people.requirement-item.melee':'a usable one-handed melee weapon',
 'camp.people.name-suffix':'{name} · {suffix}',
 'camp.survivor.name':'Survivor {ordinal}',
 'camp.role.gatherer':'Gatherer','camp.role.hunter':'Hunter','camp.role.melee-warrior':'Melee warrior','camp.role.warrior-archer':'Warrior archer',
 'camp.activity.idle':'Idle at the fireside','camp.activity.returning':'Returning to the main building','camp.activity.depositing':'Depositing cargo',
 'camp.activity.waiting-equipment':'Waiting for equipment','camp.activity.collecting-equipment':'Collecting equipment','camp.activity.restocking-food':'Restocking food',
 'camp.activity.restocking-arrows':'Restocking arrows','camp.activity.eating':'Eating','camp.activity.gathering':'Gathering {food}','camp.activity.hunting':'Hunting',
 'camp.activity.delivering':'Carrying goods to the stash','camp.activity.hauling':'Hauling loot','camp.activity.building':'Construction: {site}','camp.activity.repairing':'Repair: {site}',
 'camp.activity.clearing':'Clearing trees','camp.activity.guarding':'Guarding {post}','camp.guard.refuge':'the main refuge','camp.activity.fleeing':'Fleeing danger',
 'camp.activity.defending':'Defending: escape blocked','camp.activity.retreating':'Retreating for the night',
 'camp.activity.assaulting':'Out with the squad','camp.activity.assault-returning':'Returning from the assault',
 'camp.food.heading':'Shared stash food','camp.food.stash-money':'Stash money {money}','camp.food.row':'{count} in stash · {price} money each','camp.food.sell-heading':'Sell {food}',
 'camp.food.in-stash':'In stash {count}','camp.food.quantity':'Quantity','camp.food.unit-price':'Unit price {price} money','camp.food.proceeds':'Proceeds {proceeds} money',
 'camp.food.after':'Stash money after sale {result}','camp.food.note':'Proceeds go to the shared stash, not your carried money.','camp.food.sell':'Sell {count} × {food} · {proceeds} money',
 'camp.food.decrease':'Decrease quantity','camp.food.decrease-symbol':'−','camp.food.increase':'Increase quantity','camp.food.increase-symbol':'+','camp.food.max':'Max',
 'camp.food.max-tooltip':'Select all {count} in stash','camp.food.clamped':'Stash stock changed to {count}. Quantity reduced to {count}.',
 'camp.food.empty.heading':'No food in the shared stash.','camp.food.empty.body':'Deposit berries, fruit, meat or potatoes in the stash, then sell them here.',
 'camp.food.empty.selected':'No {food} in the stash.','camp.food.invalid':'Enter a whole number from 1 to {count}.',
 'camp.food.stale':'Sale not completed: the stash now has {count} × {food}. No food or money moved. Check the new quote and press Sell again.',
 'camp.food.sold':'Sold {count} × {food} for {proceeds} money. Proceeds are in the stash.',
 'camp.order.build':'Build {structure} · {price} money','camp.order.upgrade':'Upgrade to tier {tier} · {price} money','camp.order.repair':'Repair to full health · {fee} money',
 'camp.order.rebuild':'Rebuild at tier {tier} · {price} money','camp.order.clear':'Clear trees · {price} money','camp.site.status':'{structure} · Tier {tier} · {tierName}',
 'camp.site.health':'Health {current} / {maximum}','camp.site.frame':'Unfinished frame: no border, archers or capacity until complete.','camp.site.archers':'Archers {archers}',
 'camp.site.attached':'Attached archers {archers} (share the main building\'s health)','camp.site.stash-pages':'Stash pages: unlimited',
 'camp.site.workers':'Workers {workers} / {maxWorkers}','camp.work.heading':'Paid work','camp.orders.heading':'Orders',
 'camp.work.construction':'Paid construction · {done} / {total} worker-seconds','camp.work.upgrade':'Paid upgrade to tier {tier} · {done} / {total} worker-seconds',
 'camp.work.rebuild':'Paid rebuild at tier {tier} · {done} / {total} worker-seconds','camp.work.clearing':'Paid clearing · {done} / {total} worker-seconds',
 'camp.work.repair':'Paid repair · Health {current} / {maximum}',
 'camp.explain.upgrade':'Tier {old} stays active until the upgrade finishes. Completion restores full health.',
 'camp.explain.repair':'Fixed fee, paid once. Workers repair to full health, including new damage, at no extra charge.',
 'camp.explain.rebuild':'Rebuilds directly at tier {tier}. No border or archers until finished.',
 'camp.explain.clearing':'Opens the building sites behind these trees. Clearing gives no wood; food plants stay.',
 'camp.wait.worker':'Waiting for a worker. Give a survivor the Worker job in the People tab.','camp.wait.danger':'Paused: danger nearby.','camp.wait.night':'Paused for the night.','camp.wait.route':'Paused: no safe route.',
 'camp.blocked.main-tier':'Requires a completed main building at tier {tier}.','camp.blocked.trees':'Trees block this site. Clear them first.',
 'camp.blocked.portal':'Unreachable: an active portal blocks the route.','camp.blocked.order':'A paid order is already in progress here.','camp.blocked.full-health':'Already at full health.',
 'camp.blocked.highest-tier':'Highest tier reached.','camp.blocked.destroyed':'Destroyed. Rebuild it first.','camp.work.none':'No paid work order.',
 'camp.orders.none':'Full health at the highest tier. Nothing to buy here now.',
 'camp.structure.main':'Main building','camp.structure.wall':'Wall','camp.structure.tower':'Tower','camp.structure.clearing':'Trees','camp.site.name':'{structure} {number} ({side})',
 'camp.side.left':'left','camp.side.right':'right',
 'camp.cue.building':'Building','camp.cue.upgrading':'Upgrading','camp.cue.rebuilding':'Rebuilding','camp.cue.clearing':'Clearing','camp.cue.repair':'Paid repair','camp.cue.waiting':'Waiting',
 'camp.cue.danger':'Danger','camp.cue.nightfall':'Nightfall',
 'camp.clock.day':'Day {day} · Daylight · Stage {stage}','camp.clock.night':'Day {day} · Night · Stage {stage}','camp.hint.main':'Main building in reach (E).','camp.hint.site':'{site} in reach (E).',
 'camp.hud.close-camp-first':'Close the camp first (I).','camp.hud.close-site-first':'Close the site first (I).',
 'camp.success.recruit':'{name} joined the camp.','camp.success.job':'{name}: job set to {role}.','camp.success.order':'Order placed. Workers start when it is safe.',
 'camp.success.tier':'{structure} tier {tier} complete. Full health restored.','camp.success.repair':'Repair complete. Full health.',
 'camp.error.not-completed':'{action} not completed: {reason}. No money was spent.','camp.error.destroyed':'Destroyed. The paid order ended without a refund.',
 'camp.error.unavailable':'Camp unavailable. Reopen it to try again.','camp.action.recruit':'Recruitment','camp.action.job':'Job change','camp.action.order':'Order',
 'camp.access.main':'Main building out of reach. Move closer and press E to reopen the camp.','camp.access.site':'{site} is out of reach. Move closer to reopen.',
 'camp.access.survivor':'{name} is no longer in the camp. Choose another survivor.'
};
// A text of the campaign, or an object with the text and its own singular for a count of one.
const CAMPAIGN_COPY={
 'campaign.clock.night-close':'Day {day} · Night is close · Stage {stage}','campaign.hud.close-map-first':'Close the map first (M).',
 'campaign.map.title':'Camp map','campaign.map.close':'Close map','campaign.map.loading':'Loading the map…',
 'campaign.map.unavailable':'Map unavailable. Close it and press M to try again.','campaign.map.note':'Only explored places are shown. Zombies never appear on the map.',
 'campaign.map.you':'P{slot} · You','campaign.map.player':'P{slot} · {name}',
 'campaign.map.legend.you':'You','campaign.map.legend.teammate':'Teammate','campaign.map.legend.camp':'Camp','campaign.map.legend.portal':'Portal',
 'campaign.map.legend.ruin':'Destroyed portal','campaign.map.legend.wall':'Wall','campaign.map.legend.tower':'Tower','campaign.map.legend.border':'Camp border',
 'campaign.map.legend.unexplored':'Unexplored','campaign.portal.name':'Portal {number} ({side})',
 'campaign.rally.name':'Rally point ({side})','campaign.rally.next':'Next: {portal}','campaign.rally.next-none':'Next: no known portal','campaign.rally.target':'Target: {portal}',
 'campaign.rally.counts':'Stationed {stationed} · Ready {count}','campaign.rally.squad':{text:'Squad: {melee} melee · {count} archers',one:'Squad: {melee} melee · {count} archer'},
 'campaign.rally.squad-unarmed':{text:'Squad: {melee} melee · {count} archers · {unarmed} unarmed',one:'Squad: {melee} melee · {count} archer · {unarmed} unarmed'},
 'campaign.rally.out':{text:'Squad out: {count} warriors',one:'Squad out: {count} warrior'},
 'campaign.rally.send':'E: Send squad · {price} money','campaign.rally.send-blocked':'Send squad · {price} money',
 'campaign.rally.recall':'E: Recall squad · free','campaign.rally.recall-wait':'Recall squad · free',
 'campaign.rally.returning':{text:'Returning · {count} warriors on the way',one:'Returning · {count} warrior on the way'},
 'campaign.rally.sending':'Sending squad…','campaign.rally.recalling':'Recalling squad…','campaign.rally.sent':'Squad sent to {portal}.',
 'campaign.rally.recalled':{text:'Squad recalled. {count} warriors are returning.',one:'Squad recalled. {count} warrior is returning.'},
 'campaign.rally.blocked.ready':{text:'Only {count} of {needed} warriors are ready.',one:'Only {count} of {needed} warriors is ready.'},
 'campaign.rally.blocked.none':'No warriors are ready. A squad needs {needed}.','campaign.rally.blocked.target':'No known portal on this side.',
 'campaign.rally.blocked.out':'A squad is already out on this side.','campaign.rally.blocked.returning':'The last squad is still returning.',
 'campaign.rally.blocked.changed':'The offer changed.','campaign.rally.blocked.reach':'You are out of reach.','campaign.rally.blocked.unavailable':'The rally point is unavailable.',
 'campaign.rally.send-failed':'Squad not sent: {reason}. No money was spent.','campaign.rally.recall-failed':'Squad not recalled: {reason}.',
 'campaign.rally.recall-late':'The squad is already returning.',
 'campaign.victory.title':'Victory','campaign.victory.day':'All portals destroyed on day {day}.','campaign.victory.host-note':'Main menu ends the session for every player.',
 'campaign.victory.guest-note':'Only the host can continue. You can keep playing.',
 'campaign.defeat.title':'The camp has fallen','campaign.defeat.day':'Day {day}','campaign.defeat.main':'The main building was destroyed.',
 'campaign.defeat.survivors':'No living survivors are left.','campaign.defeat.earlier-victory':'Victory on day {day} stays recorded.',
 'campaign.defeat.next':'Load a save, start a new run or return to the main menu.','campaign.defeat.host-note':'Each choice ends this session for every player.',
 'campaign.defeat.guest-note':'Only the host can start a new run.','campaign.defeat.host-left':'The camp fell on day {day}. The host ended the session.'
};
const CAMPAIGN_SOURCE={file:'.planning/phases/08-zombie-campaign-and-outcomes/08-UI-SPEC.md',path:'Copywriting Contract'};
const CAMP_SOURCE={file:'.planning/phases/07-camp-economy-and-development/07-UI-SPEC.md',path:'Copywriting Contract'};
const CAMP_ASSAULT=new Set(['camp.activity.assaulting','camp.activity.assault-returning']);
const CAMP_DERIVED=new Set(['camp.people.requirement-item.bow','camp.people.requirement-item.melee','camp.structure.wall','camp.structure.tower','camp.structure.clearing','camp.site.name','camp.side.left','camp.side.right','camp.action.recruit','camp.action.job','camp.action.order']);
const TYPES={price:'integer',money:'integer',proceeds:'integer',limit:'integer',population:'integer',cap:'integer',fee:'integer',tier:'integer',old:'integer',archers:'integer',places:'integer',workers:'integer',maxWorkers:'integer',slot:'integer',suffix:'integer',number:'integer',result:'integer',
 stage:'integer',stationed:'integer',needed:'integer',melee:'integer',unarmed:'integer',portal:'text',
 current:'nonnegative-number',maximum:'nonnegative-number',done:'nonnegative-number',total:'nonnegative-number',
 food:'text',role:'text',structure:'text',site:'text',name:'text',group:'text',requirement:'text',tierName:'text',post:'text',side:'text',
 ordinal:'integer',day:'integer',player:'player-id',item:'item-id',cost:'nonnegative-number',target:'content-id',count:'integer',completed:'integer',version:'integer',id:'content-id',path:'resource-path',file:'resource-path',field:'json-pointer',value:'display-value',reason:'text',action:'text',binding:'current-binding',warning:'text'};
function placeholders(text){return [...new Set([...text.matchAll(/\{([a-zA-Z][a-zA-Z0-9]*)\}/g)].map(x=>x[1]))].sort();}
// Counted texts that are the same for one and for many. Every other text with {count} has its own singular.
const SAME_FOR_ONE=new Set(['campaign.rally.counts','target.nearby']);
// One row of a table whose counted texts carry their own singular. `types` gives the kind of each placeholder.
function countedRow([id,entry],source,types){const {text,one}=typeof entry==='string'?{text:entry,one:entry}:entry,names=placeholders(text),counted=names.includes('count');
 need(equal(placeholders(one),names)&&(counted||one===text),'TEXT_PLACEHOLDERS',id);
 need(!counted||(one===text)===SAME_FOR_ONE.has(id),'TEXT_SINGULAR',id);
 return {id,text,placeholders:Object.fromEntries(names.map(x=>[x,types[x]])),sources:[source],...(counted?{plural:{zero:text,one,other:text}}:{})};}
function campaignRow(entry){return countedRow(entry,CAMPAIGN_SOURCE,TYPES);}
function catalogRows(){const rows=Object.entries(COPY).map(([id,text])=>({id,text,placeholders:Object.fromEntries(placeholders(text).map(x=>[x,TYPES[x]])),sources:[{file:'.planning/phases/04-asset-production/04-UI-SPEC.md',path:'Copywriting Contract'}]}));
 for(const [id,text]of Object.entries(CAMP_COPY))rows.push({id,text,placeholders:Object.fromEntries(placeholders(text).map(x=>[x,TYPES[x]])),sources:[CAMP_ASSAULT.has(id)?CAMPAIGN_SOURCE:CAMP_SOURCE,...(CAMP_DERIVED.has(id)?[{file:'.planning/phases/07-camp-economy-and-development/07-CONTEXT.md',path:'Planning discretion'}]:[])]});
 rows.push(...Object.entries(CAMPAIGN_COPY).map(campaignRow));
 const known=new Map(rows.map(x=>[x.text,x]));for(const source of textSources()){let row=known.get(source.text);if(!row){row={id:'source.'+hash(Buffer.from(source.text)).slice(0,20),text:source.text,placeholders:{},sources:[]};rows.push(row);known.set(source.text,row);}row.sources.push({file:source.file,path:source.path});}
 const items=document(ROOT,BASE+'content/config/items.json').definitions,roster=foundation.roster(fs.readFileSync(inside(ROOT,'specs/0.1/initial-spec.md'),'utf8'));
 for(const item of items)for(const key of ['name','description'])rows.push({id:'item.'+item.id+'.'+key,text:key==='name'?item.name:roster.find(x=>x.id===item.id).purpose,placeholders:{},sources:[{file:BASE+'content/config/items.json',path:'/definitions/'+items.indexOf(item)+'/'+(key==='name'?key:'descriptionKey')},{file:'specs/0.1/initial-spec.md',path:'5.3/'+item.id}]});
 for(const [i,tier]of document(ROOT,BASE+'content/config/structures.json').tiers.entries())rows.push({id:'structure.'+tier.structureId+'.name',text:tier.appearance,placeholders:{},sources:[{file:BASE+'content/config/structures.json',path:'/tiers/'+i+'/appearance'}]});
 buildingRows(rows);
 persistenceRows(rows);
 playerRows(rows);
 for(const row of rows){if(row.id.startsWith('count.')){row.plural={zero:row.text,one:row.text.replace(/results|items|players|days|seconds/g,x=>x.slice(0,-1)),other:row.text};}else if(row.id.startsWith('camp.')&&Object.hasOwn(row.placeholders,'count')){row.plural={zero:row.text,one:row.text,other:row.text};}}
 const bindings=document(ROOT,BASE+'content/config/local-preferences.json').bindings;for(const b of bindings)rows.push({id:'binding.'+b.action,text:'{binding} — '+b.action.replaceAll('-',' '),placeholders:{binding:'current-binding'},bindingRef:b.action,sources:[{file:BASE+'content/config/local-preferences.json',path:'/bindings/'+bindings.indexOf(b)}]});
 return rows.sort((a,b)=>a.id<b.id?-1:1);}
function cell(v){return JSON.stringify(v).replaceAll('|','&#124;').replaceAll('\n','\\n');}
function allowedCell(a){return a.text==='any'?'any text'+(a.known?'; only these have an effect: '+a.known.join(', '):''):cell(a);}
function fieldRow(f){const value=f.default&&typeof f.default==='object'?'children below; exact container SHA256 '+hash(Buffer.from(JSON.stringify(f.default))):cell(f.default);return '| `'+f.path+'` | '+f.type+' | '+f.meaning+' | '+f.unit+' | '+value+' | '+allowedCell(f.allowed)+' | '+cell(f.dependencies)+' | '+cell(f.source)+' |';}
function docs({index,delivery}={}){const all=fields(),lines=['# Authored content field reference','','This document is packaged verbatim inside content/packs/text-data.json as documentation.gzipBase64. The source SHA256 and exact source path are retained. Runtime inspection reads the packaged bytes; it does not require repository or donor access. Content integration and portable export adoption remain owned by Plans 23/31.','','## Editing and authority','','Host balance is authoritative for a run. DT-25 display/audio/bindings are player-local and never override host balance. Defaults below are proposed balance, not playtest certification. Every container default is the exact ordered union of its child rows; its SHA256 authenticates the full canonical JSON value. No omitted field has a hidden fallback. Paths are exact JSON pointers; units, bounds, dependencies and source evidence are copied from the actual field schemas. Metadata source snapshots are evidence, not another balance authority.','','A list of choices names every text that the game takes at this field while the other fields stay as shipped. Rows that belong together must change together; the dependencies name them. The two files of one computer list every button, and a button that another action has is refused. Any text means 1 to 128 characters. Such a text is a name or a note.','','## Representative edits','','- Item: content/config/items.json /definitions/0/weightKilograms changes IT-01 Money from 0.001 to 0.002 kg/item; preserve stable ID and canonical image/text references. Validate with data.items-combat.','- Cost: content/config/structures.json /tiers/1/price changes main tier2 price from200 to220 crowns; keep fullValuation and repairFee consistent with the chosen designer valuation. Repair valuation remains independently documented as 50% of the full tier cost; never bill proportional missing health. Validate with data.map-structures and ui.camp.','- Zombie: content/config/zombies.json /archetypes/0/health changes Shambler health from65 to70; this changes only that archetype; keep loot/content references. Validate with data.zombies.','- Independent progression: content/config/zombie-progression.json /stages/0/regularPerPortal changes stage0 regular wave count from6 to7 independently of the archetypes file; preserve stage order, six portal relationships, positive counts and unchanged living zombie stats. Validate with data.zombies and data.campaign.','- Sound: content/audio/events.json event bindings retain their AU IDs and exact current sample/bank IDs; change /events/0/routes/0/gainLinear (footstep.walk) from0.85 to0.75 linear amplitude, a finite nonnegative number, never invent a path or use a donor absolute locator at runtime. Validate audio lifecycle and held-out cases.','- Map: content/config/map-sites.json /portals/0/x changes left.portal.1 from-100 to-102 world units, synchronizing its content/world/map.json position and ordering; retain six authored locations and references to content/world/map.json; edit a coordinate with strict path/site/edge validation and no procedural generation. Validate data.map-structures and world.inspector.','','## Baseline field inventory',''];
 for(const file of [...new Set(all.map(x=>x.file))]){lines.push('### '+file,'','Scope: '+(file.endsWith('/local-preferences.json')?'player-local preferences':'host balance / shared authored definitions'),'', '| JSON pointer | Type | Meaning | Unit | Shipped default | Allowed | Dependencies | Source |','| --- | --- | --- | --- | --- | --- | --- | --- |');for(const f of all.filter(x=>x.file===file))lines.push(fieldRow(f));lines.push('');}
 lines.push('## Support schema inventory','','Each row identifies a structural field in the actual support resource. Array indices are represented by *; each current scalar value is retained in the authenticated source and native read-only inspector. These are resource/schema constraints, not shared gameplay balance defaults. Payload byte arrays/base64 are content, not editable numeric balance fields.','');
 for(const file of jsonFiles(BASE+'content').filter(x=>!x.includes('/config/')&&!x.includes('/schema/')&&!x.includes('/text/')&&!x.endsWith('/packs/text-data.json')&&!x.includes('/compatibility/')&&!x.endsWith('/packs/compatibility.json'))){const publication=[BASE+'content/pack-index.json',BASE+'content/packs/delivery.json'].includes(file),seen=new Map();walk(file===BASE+'content/pack-index.json'&&index?index:file===BASE+'content/packs/delivery.json'&&delivery?delivery:document(ROOT,file),(v,p)=>{const shape=p.replace(/\/\d+(?=\/|$)/g,'/*');if(!seen.has(shape))seen.set(shape,{type:v===null?'null':Array.isArray(v)?'array':typeof v,value:v});});lines.push('### '+file,'',publication?'Publication instance: actual bytes, paths, hashes, versions and obligations are independently authenticated by the content census and publisher. Field shapes/types are documented here; dynamic publication values do not participate in the documentation payload identity.':'Source SHA256: `'+hash(bytes(ROOT,file))+'`. Root field dependencies: stable IDs, packaged project paths and current content version; no network/donor dependency.','','| Field shape | Type | Default/example and allowed representation |','| --- | --- | --- |');for(const [p,x]of seen){const v=publication?'Current publication value; validate with content census/publication':x.value&&typeof x.value==='object'?'complete children below':cell(x.value);lines.push('| `'+p+'` | '+x.type+' | '+(v.length>200?v.slice(0,200)+' (full value in authenticated source)':v)+' |');}lines.push('');}
 lines.push('## Text schema and DT-18','','TXT-01 is English; rows have stable id, text, typed placeholders, optional zero/one/other plural forms, exact source bindings and optional bindingRef. Counts are nonnegative integers. Current bindings come from DT-25 by action identity, never fixed key art. TXT-02 is replacement test data, not an additional shipped locale; placeholders and IDs are identical and every label has at least twice its original length. Accented names, multiline errors, long unbroken identities and unsupported glyph diagnostics are explicit. A missing glyph remains an unavailable diagnostic even when a fallback renders another glyph.','','DT-18 points to this entire field inventory, catalog and independently editable DT-14. Text/data pack schemaVersion and version are positive stable integers. documentation includes sourcePath, sha256, encoding UTF-8 and full text. bindings list exact packaged paths and hashes. No actual save transaction or gameplay editor is supplied.','','## Packaging and compatibility','','Include content/packs/text-data.json, both text resources and their declared bindings explicitly in the portable content closure; documentation.gzipBase64 is the bundled copy of this file. TXT-02 is an inspection replacement fixture, never an advertised locale. DT-24 compatibility is metadata only: IDs, versions, saved geometry, equipment, exploration, ruins, paid work, queues and current loops; there are no duplicated image/audio payloads. Plans 23/31 retain final index/export reconciliation.','');return lines.join('\n');}
function authorWrite(file,value){need([EN,EXPANDED,PACK,DOC].includes(file),'AUTHOR_SCOPE');fs.mkdirSync(path.dirname(inside(ROOT,file)),{recursive:true});fs.writeFileSync(inside(ROOT,file),Buffer.isBuffer(value)?value:JSON.stringify(value,null,2)+'\n');}
function author(){const rows=catalogRows();const en={schemaVersion:1,id:'TXT-01',version:1,locale:'en',rows};authorWrite(EN,en);authorWrite(EXPANDED,{schemaVersion:1,id:'TXT-02',version:1,testReplacementOnly:true,shippedLocale:false,rows:rows.map(x=>({...x,text:x.text+' — Extended inspection label: '+x.text, ...(x.plural?{plural:Object.fromEntries(Object.entries(x.plural).map(([k,v])=>[k,v+' — Extended inspection label: '+v]))}:{})})),fixtures:{accentedNames:['Élodie','Jérôme','İpek','Zoë'],multiline:'Cannot load resource.\nRestore the exact definition, then choose Recheck resources.',longId:'content/'+('long-identity-'.repeat(24))+'definition.json',unsupportedGlyph:'\u0378',glyphStatus:'Unavailable — unsupported glyph U+0378'}});const text=docs();authorWrite(DOC,Buffer.from(text));authorWrite(PACK,{schemaVersion:1,id:'text-data',version:1,obligations:['TXT-01','TXT-02','DT-18'],acceptance:'pending-04-32',documentation:{sourcePath:DOC,encoding:'UTF-8+gzip/base64',sha256:hash(Buffer.from(text)),uncompressedBytes:Buffer.byteLength(text),gzipBase64:zlib.gzipSync(Buffer.from(text),{level:9}).toString('base64')},bindings:[EN,EXPANDED,...sources()].map(file=>({path:file.slice(BASE.length),sha256:hash(bytes(ROOT,file))}))});}
function unpackDocumentation(pack){return zlib.gunzipSync(Buffer.from(pack.documentation.gzipBase64,'base64'),{maxOutputLength:16777216}).toString('utf8');}
function authorDocumentation(){const before=fingerprint([EN,EXPANDED]),text=docs(),pack=document(ROOT,PACK);
 pack.documentation={sourcePath:DOC,encoding:'UTF-8+gzip/base64',sha256:hash(Buffer.from(text)),uncompressedBytes:Buffer.byteLength(text),gzipBase64:zlib.gzipSync(Buffer.from(text),{level:9}).toString('base64')};
 pack.bindings=[EN,EXPANDED,...sources()].map(file=>({path:file.slice(BASE.length),sha256:hash(bytes(ROOT,file))}));
 authorWrite(DOC,Buffer.from(text));authorWrite(PACK,pack);need(equal(before,fingerprint([EN,EXPANDED])),'TEXT_CATALOG_MUTATED');}
function campaignRowControls(){const controls=[],id='campaign.rally.out',{text,one}=CAMPAIGN_COPY[id];
 for(const [name,entry,reason]of [['plain-counted-text',[id,text],/TEXT_SINGULAR/],['singular-like-the-plural',[id,{text,one:text}],/TEXT_SINGULAR/],['singular-without-the-count',[id,{text,one:one.replace('{count}','1')}],/TEXT_PLACEHOLDERS/],['singular-of-an-uncounted-text',['campaign.other',{text:'Squad',one:'One squad'}],/TEXT_PLACEHOLDERS/],['needless-exception',['campaign.rally.counts',{text,one}],/TEXT_SINGULAR/]]){assert.throws(()=>campaignRow(entry),reason);controls.push({id:name,rejected:true});}
 campaignRow([id,{text,one}]);return controls;}
function persistenceRowControls(){const controls=[],taken=[{id:'save.retry'}];
 for(const [name,copy,reason]of [['taken-key',{'save.retry':'Retry'},/TEXT_PERSISTENCE_ID/],['unknown-placeholder',{'save.other':'Kept in {folder}'},/TEXT_PERSISTENCE_PLACEHOLDER/],['counted-text-without-a-singular',{'load.other':'{count} saves'},/TEXT_SINGULAR/]]){assert.throws(()=>persistenceRows([...taken],copy),reason);controls.push({id:'persistence-'+name,rejected:true});}
 const rows=[...taken];persistenceRows(rows,{'save.other':'Not saved: {reason}'});need(rows.length===2,'TEXT_PERSISTENCE_CONTROL');return controls;}
function playerRowControls(){const controls=[],taken=[{id:'hud.load'}];
 for(const [name,copy,reason]of [['taken-key',{'hud.load':'Load'},/TEXT_PLAYER_ID/],['unknown-placeholder',{'hud.other':'Kept in {folder}'},/TEXT_PLAYER_PLACEHOLDER/],['counted-text-without-a-singular',{'hud.other':'{count} slots'},/TEXT_SINGULAR/]]){assert.throws(()=>playerRows([...taken],copy),reason);controls.push({id:'player-'+name,rejected:true});}
 const rows=[...taken,{id:'source.1',text:'Empty',sources:[{file:'a'}]}];playerRows(rows,{'hud.empty':'Empty'});need(rows.length===2&&rows[1].id==='hud.empty'&&rows[1].sources.length===2,'TEXT_PLAYER_CONTROL');return controls;}
function documentationControls(en,expanded,pack){const controls=[],index=document(ROOT,c.INDEX),changed=structuredClone(index),original=docs({index});
 changed.version+=1;if(changed.model==='completed-shards-v1')changed.files.find(x=>x.id===changed.outputs[0].file).sha256='0'.repeat(64);else changed.outputs[0].sha256='0'.repeat(64);need(docs({index:changed})===original,'TEXT_PUBLICATION_INSTANCE_CYCLE');
 const invalid=c.validate(ROOT,changed);need(invalid.diagnostics.some(x=>x.code==='OUTPUT_INVALID'&&x.id===changed.outputs[0].id&&x.message.includes('FILE_HASH_MISMATCH')),'TEXT_INDEX_TAMPER_ACCEPTED');
 controls.push({id:'publication-instance-independent-docs',stableDocumentation:true,indexTamperRejected:true});
 const schema=structuredClone(index);schema.schemaVersion='unsupported';need(docs({index:schema})!==original,'TEXT_INDEX_SCHEMA_HIDDEN');
 assert.throws(()=>c.validate(ROOT,schema),/INDEX_INVALID/);controls.push({id:'publication-schema-retained',rejected:true});
 const actual=fields(),field=actual.find(x=>x.type==='number');need(field,'TEXT_CONTROL_NUMERIC_FIELD');field.default+=1;
 assert.throws(()=>fieldUnion(actual),/TEXT_FIELD_DEFAULT/);controls.push({id:'authored-default-independent',rejected:true});
 const rebound=structuredClone(pack);rebound.bindings.find(x=>x.path==='content/config/run.json').sha256='0'.repeat(64);
 assert.throws(()=>validateCatalog(en,expanded,rebound),/TEXT_BINDING_HASH/);controls.push({id:'non-index-source-binding',rejected:true});
 validateCatalog(en,expanded,pack);fieldUnion();need(docs({index})===original,'TEXT_DOC_RESTORATION');
 controls.push({id:'current-text-source-restored-positive',passed:true});return controls;}
function fieldUnion(actual=fields()){const keys=new Set(),documents=new Map(),coverage=[];for(const f of actual){const key=f.file+'#'+f.path;need(!keys.has(key),'TEXT_FIELD_DUPLICATE',key);keys.add(key);if(!documents.has(f.file)){const data=document(ROOT,f.file);delete data.fieldDocumentation;documents.set(f.file,data);}need(equal(pointer(documents.get(f.file),f.path),f.default),'TEXT_FIELD_DEFAULT',key);for(const k of ['meaning','unit','allowed','dependencies','source'])need(Object.hasOwn(f,k),'TEXT_FIELD_METADATA',key+' '+k);}
 for(const [file,data]of documents){let count=0;walk(data,(v,p)=>{need(keys.has(file+'#'+p),'TEXT_FIELD_UNCOVERED',file+'#'+p);count++;});coverage.push({file,fields:count,scope:file.endsWith('/local-preferences.json')?'local':'host'});}need(actual.length===3514&&keys.size===3514,'TEXT_FIELD_UNION');return coverage;}
function validateCatalog(en,expanded,pack){need(en.id==='TXT-01'&&en.locale==='en'&&expanded.id==='TXT-02'&&expanded.testReplacementOnly&&!expanded.shippedLocale,'TEXT_IDENTITY');const expected=catalogRows();need(equal(en.rows,expected),'TEXT_REQUIRED_SOURCE');need(expanded.rows.length===en.rows.length,'TEXT_EXPANDED_COUNT');for(const [i,row]of en.rows.entries()){const other=expanded.rows[i];need(other.id===row.id&&other.text.length>=row.text.length*2&&equal(other.placeholders,row.placeholders),'TEXT_EXPANSION',row.id);need(equal(placeholders(other.text),placeholders(row.text)),'TEXT_PLACEHOLDERS',row.id);if(row.plural)for(const key of ['zero','one','other'])need(other.plural[key].length>=row.plural[key].length*2&&equal(placeholders(other.plural[key]),placeholders(row.plural[key])),'TEXT_PLURAL',row.id);}
 need(pack.documentation.sourcePath===DOC&&unpackDocumentation(pack)===bytes(ROOT,DOC).toString('utf8')&&hash(Buffer.from(unpackDocumentation(pack)))===pack.documentation.sha256,'TEXT_PACKAGED_DOC');need(unpackDocumentation(pack)===docs(),'TEXT_FIELD_DOCUMENTATION');for(const ref of pack.bindings)need(hash(bytes(ROOT,BASE+ref.path))===ref.sha256,'TEXT_BINDING_HASH',ref.path);return {strings:en.rows.length,fields:fields().length,sourceBindings:en.rows.reduce((n,x)=>n+x.sources.length,0),packagedDocumentationBytes:Buffer.byteLength(unpackDocumentation(pack))};}
async function catalog(context){const before=fingerprint([EN,EXPANDED,PACK,DOC,...sources()]);write(context.directory,'inputs.json',before);write(context.directory,'field-union.json',fieldUnion());const en=document(ROOT,EN),ex=document(ROOT,EXPANDED),pack=document(ROOT,PACK),result=validateCatalog(en,ex,pack),controls=[];for(const kind of ['missing-message','placeholder-type','plural','current-binding','expanded-label','packaged-doc']){const a=structuredClone(en),b=structuredClone(ex),p=structuredClone(pack);if(kind==='missing-message')a.rows.pop();if(kind==='placeholder-type')a.rows.find(x=>x.id==='hub.loading').placeholders.id='integer';if(kind==='plural')b.rows.find(x=>x.id==='count.items').plural.one='items';if(kind==='current-binding')a.rows.find(x=>x.bindingRef).bindingRef='missing-action';if(kind==='expanded-label')b.rows[0].text='short';if(kind==='packaged-doc')p.documentation.sha256='bad';assert.throws(()=>validateCatalog(a,b,p));controls.push({id:kind,rejected:true});}controls.push(...campaignRowControls(),...persistenceRowControls(),...playerRowControls(),...documentationControls(en,ex,pack));write(context.directory,'negative-controls.json',controls);write(context.directory,'fields.json',fields());need(equal(before,fingerprint([EN,EXPANDED,PACK,DOC,...sources()])),'TEXT_SOURCE_CHANGED');return {...result,negativeControls:controls.length,scope:'Source/headless text and documentation only; native readability and ASSET acceptance pending04-32'};}
const metadata={group:'text',title:'Complete English catalog typed formatting and packaged designer documentation',importance:'High',rationale:'Missing or mutated text/field defaults makes required content unusable or silently changes authoring authority',needsGameWindow:false,runGroup:'G0-text',order:1,requirements:['ASSET-01','ASSET-02','ASSET-03','ASSET-04'],acceptance:['AC-10','AC-11','AC-13'],setup:'Actual authored definitions and exact English/expanded replacement resources; no game window',actions:['Compare every current source label and required copy with stable catalog messages','Check typed placeholders plurals current-binding actions and twice-length replacements','Authenticate full packaged field documentation and reject independent corrupt controls'],expected:'Every required current text/source binding field default and packaged documentation passes with explicit negative controls',reset:'Read-only source checks; discard detached corrupt subjects',evidence:['inputs.json','negative-controls.json','fields.json','result.json']};
runner.registerCase('text.catalog',metadata,catalog);
module.exports={EN,EXPANDED,PACK,DOC,CAMP_COPY,CAMPAIGN_COPY,sources,fields,textSources,catalogRows,docs,validateCatalog,fingerprint,pointer,walk,authorDocumentation,documentationControls};
if(require.main===module&&process.argv.includes('--author'))author();
if(require.main===module&&process.argv.includes('--author-documentation'))authorDocumentation();
const COMPAT=BASE+'content/compatibility/appearance-layout.json',COMPATPACK=BASE+'content/packs/compatibility.json',CODE=BASE+'inspection/DataTextPreview.cs';
const STATES=['empty','loading','error','populated','partial','overflow','zero-one-many','long-text'];
function authorCompatibility(){const legacy=document(ROOT,BASE+'content/ui/legacy-stash-targets.json').samples[0];const common={schemaVersion:1,contentVersion:1,savedContentVersion:1,body:'CH-01',kind:'alive',equipment:{torso:'IT-11',legs:'IT-12',left:'IT-07',right:'IT-02'},selected:true,saved:legacy.saved,currentDestination:legacy.currentDestination,explored:[[-120,120]],ruins:['left.portal.1'],work:{id:'main-upgrade-2',completedTier:1,requestedTier:2,paid:200,progressSeconds:30,requiredSeconds:90,buyer:'disconnected',worker:'replacement-builder',paymentRetained:true},queues:[{id:'left.regular.1',portal:'left.portal.2',remaining:6,order:0}],loops:['ambience.day-night.forest-night','ambience.fire-wind.local-fire'],pastEvents:['death','destruction','payment','recruit','warning']};
 const samples=[{...common,id:'compatibility.legacy',kind:'corpse'}, {...common,id:'compatibility.current',savedContentVersion:2,contentVersion:2,kind:'alive',loops:['ambience.day-night.forest-day']}, {...common,id:'compatibility.missing',equipment:{torso:'IT-99'}}];
 const data={schemaVersion:1,id:'DT-24',version:1,sampleDataOnly:true,gameplayTransactions:false,samples,backstops:['UI-TEXT-STATUS','DATA-TEXT-INSPECTOR'].flatMap(surface=>STATES.map(state=>({id:surface+'.'+state,surface,state,expected:state==='error'?'Exact unavailable definition and recovery without substitution':state==='zero-one-many'?'Independent zero one and many counts/plural labels':state==='overflow'?'Native vertical and horizontal scroll with full text':state==='long-text'?'Complete multiline accented and long identity text; unsupported glyph remains diagnostic':state==='partial'?'Available rows stay usable beside exact missing definitions':state==='loading'?'Loading identity before current candidate publication':state==='empty'?'Zero rows with visible recovery':'Actual shipped current resource values'})))};
 for(const [file,value]of [[COMPAT,data],[COMPATPACK,{schemaVersion:1,id:'compatibility',version:1,obligations:['DT-24'],sampleDataOnly:true,gameplayTransactions:false,completedObligations:[],visualReview:null,bindings:[COMPAT,PACK,BASE+'content/packs/corpses-wildlife.json',BASE+'content/ui/legacy-stash-targets.json',BASE+'content/audio/events.json',BASE+'content/world/portal-assemblies.json'].map(file=>({path:file.slice(BASE.length),sha256:hash(file===COMPAT?Buffer.from(JSON.stringify(data,null,2)+'\n'):bytes(ROOT,file))}))}]]){fs.mkdirSync(path.dirname(inside(ROOT,file)),{recursive:true});fs.writeFileSync(inside(ROOT,file),JSON.stringify(value,null,2)+'\n');}}
Object.assign(module.exports,{COMPAT,COMPATPACK,CODE,STATES});
if(require.main===module&&process.argv.includes('--author-compat'))authorCompatibility();
const TEXT_HARNESS=String.raw`using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
namespace KingdomZombies.TextProof;
public sealed partial class TextHarness:Node {
 private readonly List<object> _outcomes=new();private bool _failed;private Type _type=null!,_gateway=null!;
 private static readonly string[] States={"empty","loading","error","populated","partial","overflow","zero-one-many","long-text"};
 private static byte[] Read(string file)=>System.IO.File.ReadAllBytes(ProjectSettings.GlobalizePath("res://"+file));
 private static bool Eq(string? left,string? right)=>StringComparer.Ordinal.Equals(left,right);
 private static string Digest(byte[] bytes)=>Convert.ToHexStringLower(SHA256.HashData(bytes));
 private void Check(string id,bool pass,object observed){_outcomes.Add(new{id,pass,observed});_failed|=!pass;}
 private static object? Invoke(object owner,string method,params object[] args)=>owner.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(owner,args);
 private static object Field(object owner,string name)=>owner.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(owner)??throw new InvalidOperationException("Missing reflection field/property");
 private static object Property(object owner,string name)=>owner.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)!.GetValue(owner)??throw new InvalidOperationException("Missing reflection field/property");
 private static IEnumerable<Node> Nodes(Node node){yield return node;foreach(var child in node.GetChildren())foreach(var next in Nodes(child))yield return next;}
 private object New(Node2D root,string id,Func<string,byte[]?>? reader=null)=>Activator.CreateInstance(_type,BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{root,Activator.CreateInstance(_gateway,true)!,reader??new Func<string,byte[]?>(Read),id},null)!;
 private static void Select(Node root,string name,int index){var control=root.GetNode<OptionButton>("Body/Choices/"+name);control.Select(index);control.EmitSignal(OptionButton.SignalName.ItemSelected,index);}
 private static string Detail(Node root)=>root.GetNode<TextEdit>("Body/Detail").Text;
 private readonly Dictionary<ulong,string> _audioResources=new();private int _retirementFrames;private ulong _retirementStarted;private int _initialLive;
 private void RememberAudio(Node root){foreach(var player in Nodes(root).OfType<AudioStreamPlayer>()){if(player.Stream is{} stream)_audioResources.TryAdd(stream.GetInstanceId(),stream.GetType().Name);using var playback=player.GetStreamPlayback();if(playback is not null)_audioResources.TryAdd(playback.GetInstanceId(),playback.GetType().Name);}}
 private object Retirement()=>new{initiallyLive=_initialLive,processFrames=_retirementFrames,elapsedMilliseconds=Time.GetTicksMsec()-_retirementStarted,ownersReleased=_ownersReleased,ownedStreamsClosed=_ownedStreamsClosed,nativePlaybackStopped=_nativePlaybackStopped,mixBoundaries=_mixBoundaries,ownerRelease=_ownerEvidence.ToArray(),resources=_audioResources.Select(x=>new{id=x.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),kind=x.Value,alive=GodotObject.IsInstanceIdValid(x.Key)}).ToArray()};
 private object[] ObserveEngineReferences(out bool playing){playing=false;var rows=new List<object>();foreach(var pair in _audioResources){bool alive=GodotObject.IsInstanceIdValid(pair.Key);int? refs=null;bool? active=null;if(alive){using var observer=GodotObject.InstanceFromId(pair.Key) as RefCounted;if(observer is not null){refs=observer.GetReferenceCount();if(observer is AudioStreamPlayback playback){var getter=playback.GetType().GetMethod("IsPlaying",BindingFlags.Public|BindingFlags.Instance)??throw new InvalidOperationException("TEXT_PLAYBACK_OBSERVER_API");active=(bool)getter.Invoke(playback,null)!;playing|=active.Value;}}}rows.Add(new{id=pair.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),kind=pair.Value,alive,refsWithOwnedObserver=refs,nativePlaybackPlaying=active,afterObserverDispose=GodotObject.IsInstanceIdValid(pair.Key)});}return rows.ToArray();}
 private async Task RetireOwnedAudio(){_retirementStarted=Time.GetTicksMsec();_initialLive=_audioResources.Keys.Count(GodotObject.IsInstanceIdValid);if(!_ownersReleased)throw new InvalidOperationException("TEXT_OWNER_RELEASE");double baseline=AudioServer.GetTimeSinceLastMix(),previous=baseline;var rows=ObserveEngineReferences(out bool playing);File.WriteAllText(ProjectSettings.GlobalizePath("res://native-engine-refs-before.json"),JsonSerializer.Serialize(rows));File.WriteAllText(ProjectSettings.GlobalizePath("res://native-retirement.json"),JsonSerializer.Serialize(Retirement()));while(playing||(_initialLive>0&&_mixBoundaries==0)){await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);_retirementFrames++;double current=AudioServer.GetTimeSinceLastMix();if(current<previous)_mixBoundaries++;previous=current;rows=ObserveEngineReferences(out playing);if(!playing||(_retirementFrames&(_retirementFrames-1))==0)File.WriteAllText(ProjectSettings.GlobalizePath("res://native-retirement.json"),JsonSerializer.Serialize(Retirement()));}_nativePlaybackStopped=true;File.WriteAllText(ProjectSettings.GlobalizePath("res://native-engine-refs.json"),JsonSerializer.Serialize(rows));File.WriteAllText(ProjectSettings.GlobalizePath("res://native-mix-retirement.json"),JsonSerializer.Serialize(new{baseline,last=previous,mixBoundaries=_mixBoundaries,frames=_retirementFrames,nativePlaybackStopped=_nativePlaybackStopped,ownersReleased=_ownersReleased}));File.WriteAllText(ProjectSettings.GlobalizePath("res://native-retirement.json"),JsonSerializer.Serialize(Retirement()));}
 private readonly List<object> _ownerEvidence=new();private bool _ownersReleased=true;private int _ownedStreamsClosed;private int _mixBoundaries;private bool _nativePlaybackStopped;
 private void Release(Node2D root,object owner){var audio=owner.GetType().GetField("_audio",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(owner);var players=audio is null?null:(IDictionary)Property(Field(audio,"_state"),"Players");var rows=new List<(AudioStreamPlayer Player,AudioStreamWav Stream,ulong Id,bool Same,int Before,int After)>();if(players is not null)foreach(object tuple in players.Values){var player=(AudioStreamPlayer)tuple.GetType().GetField("Item1")!.GetValue(tuple)!;var stream=(AudioStreamWav)tuple.GetType().GetField("Item2")!.GetValue(tuple)!;int before=stream.GetReferenceCount();bool same=ReferenceEquals(stream,player.Stream);rows.Add((player,stream,stream.GetInstanceId(),same,before,stream.GetReferenceCount()));}RememberAudio(root);Invoke(owner,"Close");RemoveChild(root);root.Free();_ownersReleased&=(players is null||players.Count==0)&&rows.All(row=>!GodotObject.IsInstanceValid(row.Player)&&!GodotObject.IsInstanceValid(row.Stream));_ownedStreamsClosed+=rows.Count;foreach(var row in rows)_ownerEvidence.Add(new{id=row.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),getterIsProducerWrapper=row.Same,refsBeforeGetter=row.Before,refsAfterGetter=row.After,producerWrapperStillValid=GodotObject.IsInstanceValid(row.Stream),playerStillValid=GodotObject.IsInstanceValid(row.Player),nativeStreamStillAlive=GodotObject.IsInstanceIdValid(row.Id),producerPlayersAfterClose=players!.Count});File.WriteAllText(ProjectSettings.GlobalizePath("res://owner-evidence.json"),JsonSerializer.Serialize(_ownerEvidence));}
 public override async void _Ready(){try{await Run();File.WriteAllText(ProjectSettings.GlobalizePath("res://pre-retirement-results.json"),JsonSerializer.Serialize(new{pid=OS.GetProcessId(),nonce=OS.GetEnvironment("TEXT_NONCE"),failed=_failed,outcomes=_outcomes}));await RetireOwnedAudio();}catch(Exception e){Check("fixture-exception",false,e.ToString());}var report=new{pid=OS.GetProcessId(),nonce=OS.GetEnvironment("TEXT_NONCE"),failed=_failed,outcomes=_outcomes,audioRetirement=Retirement(),assemblySha256=Digest(Read("subjects/KingdomZombies.dll")),coreSha256=Digest(Read("subjects/KingdomZombies.Core.dll"))};System.IO.File.WriteAllText(ProjectSettings.GlobalizePath("res://native-results.json"),JsonSerializer.Serialize(report));GD.Print("TEXT_NATIVE_COMPLETE "+report.nonce+" "+(_failed?"FAIL":"PASS"));GetTree().Quit(_failed?1:0);}
 private async Task Run(){var alc=AssemblyLoadContext.GetLoadContext(GetType().Assembly)!;var core=alc.LoadFromAssemblyPath(ProjectSettings.GlobalizePath("res://subjects/KingdomZombies.Core.dll"));var game=alc.LoadFromAssemblyPath(ProjectSettings.GlobalizePath("res://subjects/KingdomZombies.dll"));_type=game.GetType("KingdomZombies.Inspection.DataTextPreview",true)!;_gateway=game.GetType("KingdomZombies.Proofs.MainThreadGateway",true)!;Check("actual-production-alc",AssemblyLoadContext.GetLoadContext(core)==alc&&AssemblyLoadContext.GetLoadContext(game)==alc&&!_type.IsPublic&&_type.IsSealed&&!typeof(GodotObject).IsAssignableFrom(_type),game.FullName!);
  foreach(var pair in new[]{("UI-TEXT-STATUS","TXT-01"),("DATA-TEXT-INSPECTOR","DT-01")})Backstops(pair.Item1,pair.Item2);
  foreach(string id in new[]{"DT-01","DT-14","DT-25"})Domain(id);
  Documentation();await Compatibility();Rejections();AllDomains();ExpandedFields();ParseBounds();SavedBounds();
 }
 private void Backstops(string surface,string id){var root=new Node2D();AddChild(root);object owner=New(root,id);try{Check(surface+".read-only",!root.GetNode<TextEdit>("Body/Detail").Editable,Detail(root).Length);for(int i=0;i<States.Length;i++){Select(root,"State",i);string text=Detail(root);bool pass=States[i] switch{"empty"=>text.Contains("0 results")&&text.Contains("Choose another definition"),"loading"=>text.Contains("Loading "+id)&&!text.Contains("Shipped default"),"error"=>text.Contains("Missing definition TXT-unknown")&&text.Contains("content/text/en.json")&&text.Contains("field /rows/TXT-unknown")&&text.Contains("Recheck resources"),"populated"=>Eq(id,"TXT-01")?text.Contains("item.IT-01.name")&&text.Contains("Current binding example: E"):text.Contains("content/config/run.json")&&text.Contains("startingSurvivors"),"partial"=>text.Contains("Partial data")&&text.Contains("Missing definition")&&text.Contains("Host balance"),"overflow"=>text.Length>2000000&&root.GetNode<TextEdit>("Body/Detail").WrapMode==TextEdit.LineWrappingMode.None&&root.GetNode<TextEdit>("Body/Detail").GetVScrollBar().MaxValue>0,"zero-one-many"=>text.Contains("0 items")&&text.Contains("1 item\n")&&text.Contains("240 items")&&text.Contains("E"),"long-text"=>text.Contains("Élodie")&&text.Contains("İpek")&&text.Contains("U+0378")&&text.Contains("long-identity-")&&text.Contains('\n'),_=>false};Check(surface+"."+States[i],pass,new{length=text.Length,preview=text[..Math.Min(160,text.Length)]});}Select(root,"State",3);Select(root,"TextLength",1);Check(surface+".expanded",Detail(root).Contains("Extended inspection label"),Detail(root).Length);Select(root,"TextLength",0);}finally{Release(root,owner);}}
 private void Domain(string id){var root=new Node2D();AddChild(root);object owner=New(root,id);try{string file=Eq(id,"DT-01")?"run.json":Eq(id,"DT-14")?"zombie-progression.json":"local-preferences.json";var control=root.GetNode<OptionButton>("Body/Choices/Field");Check("domain-initial-"+id,control.GetItemText(control.Selected).StartsWith(file+" ",StringComparison.Ordinal),control.GetItemText(control.Selected));int found=Enumerable.Range(0,control.ItemCount).First(i=>control.GetItemText(i).StartsWith(file+" /",StringComparison.Ordinal));Select(root,"Field",found);Check("domain-source-"+id,Detail(root).Contains("content/config/"+file)&&Detail(root).Contains("dependencies")&&Detail(root).Contains("allowed")&&Detail(root).Contains("default"),Detail(root)[..Math.Min(400,Detail(root).Length)]);Check("host-local-"+id,Detail(root).Contains("Host balance — shared by the run")&&Detail(root).Contains("Local preferences — this player only")&&Detail(root).Contains("never overrides"),file);Check("field-union-"+id,control.ItemCount==3514,control.ItemCount);}finally{Release(root,owner);}}
 private void Documentation(){var root=new Node2D();AddChild(root);object owner=New(root,"DT-18");try{string text=Detail(root);string doc=File.ReadAllText(ProjectSettings.GlobalizePath("res://fields.md"),Encoding.UTF8);Check("full-authenticated-documentation",text.EndsWith(doc,StringComparison.Ordinal)&&Eq(Digest(Encoding.UTF8.GetBytes(doc)),JsonDocument.Parse(Read("content/packs/text-data.json")).RootElement.GetProperty("documentation").GetProperty("sha256").GetString()),new{bytes=Encoding.UTF8.GetByteCount(doc),textLength=text.Length});}finally{Release(root,owner);}}
 private readonly List<object> _mixEvidence=new();
 private async Task ObserveStartedLoops(Node root){var players=Nodes(root).OfType<AudioStreamPlayer>().ToArray();var baseline=players.Select(p=>p.GetPlaybackPosition()).ToArray();var duration=players.Select(p=>p.Stream.GetLength()).ToArray();double firstMix=AudioServer.GetTimeSinceLastMix(),previousMix=firstMix;bool boundary=false;int frames=0;float[] current=baseline.ToArray();while(!boundary||!current.Select((p,i)=>p>=baseline[i]?p-baseline[i]:duration[i]-baseline[i]+p).All(delta=>delta>0)){if(players.Any(p=>!p.Playing))throw new InvalidOperationException("TEXT_LOOP_NOT_PLAYING");await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;double mix=AudioServer.GetTimeSinceLastMix();boundary|=mix<previousMix;previousMix=mix;current=players.Select(p=>p.GetPlaybackPosition()).ToArray();if((frames&(frames-1))==0)File.WriteAllText(ProjectSettings.GlobalizePath("res://native-relative-pending.json"),JsonSerializer.Serialize(new{baseline,current,duration,firstMix,previousMix,boundary,frames}));}_mixEvidence.Add(new{baseline,current,duration,firstMix,lastMix=previousMix,boundary,frames,relativeDeltas=current.Select((p,i)=>p>=baseline[i]?p-baseline[i]:duration[i]-baseline[i]+p).ToArray()});File.WriteAllText(ProjectSettings.GlobalizePath("res://native-mix.json"),JsonSerializer.Serialize(_mixEvidence));}
 private async Task Compatibility(){var root=new Node2D();AddChild(root);object owner=New(root,"DT-24");try{Check("compatibility-reachable",root.HasNode("Body/Choices/Sample"),Detail(root)[..Math.Min(200,Detail(root).Length)]);if(!root.HasNode("Body/Choices/Sample"))return;for(int index=0;index<2;index++){Select(root,"Sample",index);await ObserveStartedLoops(root);string text=Detail(root);var saved=root.GetNode<Control>("Body/Geometry/Saved");var knife=saved.GetNode<Control>("old-knife");Check("saved-geometry-"+index,knife.Position==Vector2.Zero&&knife.Size==new Vector2(72,24)&&saved.CustomMinimumSize==new Vector2(192,144)&&root.GetNode<Control>("Body/Geometry/Destination").CustomMinimumSize==new Vector2(48,24),new{knifeWidth=knife.Size.X,knifeHeight=knife.Size.Y,savedWidth=saved.CustomMinimumSize.X,savedHeight=saved.CustomMinimumSize.Y});Check("saved-incompatible-metadata-"+index,DisplayedMetadata(text),text.Length);object appearance=Field(owner,"_appearance")!;JsonElement state=(JsonElement)Property(appearance,"Snapshot")!;Check("quiet-appearance-"+index,state.GetProperty("eventCount").GetInt32()==0&&state.GetProperty("gameplayEvents").GetInt32()==0&&!state.GetProperty("transientVisible").GetBoolean()&&Eq(state.GetProperty("equipment").GetProperty("torso").GetString(),"IT-11"),state.GetRawText());object world=Field(owner,"_world")!;Check("quiet-current-world-"+index,Eq((string)Property(world,"Sample"),"portal.ruins")&&(int)Property(world,"EventCount")==0&&(int)Property(world,"TransientCount")==0,Property(world,"Sample")!);var audio=root.GetNode<Control>("CurrentLoops/Audio/Content");string loops=audio.GetMeta("loops").AsString();string[] expected=index==0?new[]{"ambience.day-night.forest-night","ambience.fire-wind.local-fire"}:new[]{"ambience.day-night.forest-day"};Check("quiet-current-loops-"+index,loops.Split(',').Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal),StringComparer.Ordinal)&&audio.GetMeta("one_shots").AsInt32()==0&&Nodes(audio.GetParent().GetParent()).OfType<AudioStreamPlayer>().All(p=>p.VolumeDb<=-80),new{loops,oneShots=audio.GetMeta("one_shots").AsInt32()});RememberAudio(root);object work=Field(Field(owner,"_building")!,"_state")!;Check("quiet-current-work-"+index,(int)Property(work,"CompletedTier")==1&&(int)Property(work,"RequestedTier")==2&&Math.Abs((double)Property(work,"Progress")!-1d/3)<0.000001,Property(work,"Progress")!);}
 Select(root,"Sample",2);Check("exact-missing-definition",Detail(root).Contains("Missing definition IT-99")&&Detail(root).Contains("field /samples/2/equipment")&&Detail(root).Contains("no substitute"),Detail(root)[^Math.Min(400,Detail(root).Length)..]);Select(root,"Sample",0);Check("restored-compatibility-positive",Detail(root).Contains("Quiet AppearanceState")&&root.HasNode("Body/Geometry/Saved/old-knife"),Detail(root).Length);await ObserveStartedLoops(root);
 }finally{Release(root,owner);}}
 private void Rejections(){foreach(string kind in new[]{"missing","hash","duplicate","invalid-utf8"}){var root=new Node2D();AddChild(root);Func<string,byte[]?> reader=file=>{if(Eq(file,"content/packs/text-data.json")&&Eq(kind,"duplicate"))return Encoding.UTF8.GetBytes("{\"id\":1,\"id\":2}");if(Eq(file,"content/text/en.json")&&Eq(kind,"missing"))return null;if(Eq(file,"content/text/en.json")&&Eq(kind,"hash"))return Encoding.UTF8.GetBytes("{}");if(Eq(file,"content/packs/text-data.json")&&Eq(kind,"invalid-utf8"))return new byte[]{255,255};return Read(file);};object? owner=null;try{owner=New(root,"TXT-01",reader);string text=Detail(root);Check("rejection-"+kind,text.Contains("Recheck resources")&&(Eq(kind,"missing")?text.Contains("content/text/en.json")&&text.Contains("field bytes"):Eq(kind,"hash")?text.Contains("field sha256")&&text.Contains("hash mismatch"):Eq(kind,"duplicate")?text.Contains("duplicate/unsafe field id"):text.Contains("UTF")),text[..Math.Min(500,text.Length)]);}catch(TargetInvocationException e){Check("rejection-"+kind,false,"Uncaught production parse exception: "+e.InnerException);}finally{if(owner is not null)Release(root,owner);else{RemoveChild(root);root.Free();}}}var restored=new Node2D();AddChild(restored);object positive=New(restored,"TXT-01");try{Check("restored-text-positive",Detail(restored).Contains("item.IT-01.name"),Detail(restored).Length);}finally{Release(restored,positive);}}
 private static readonly string[] DomainFiles={"run","time","survivors","items","combat","inventory","jobs","food-wildlife","map-sites","structures","towers","zombies","zombie-loot","zombie-progression","portals-assaults","session-save","presentation","local-preferences"};
 private static bool DisplayedMetadata(string text){string shown=text.Split("\nSaved/current layout:\n",2,StringSplitOptions.None)[1].Split("\nQuiet AppearanceState:",2,StringSplitOptions.None)[0];using var doc=JsonDocument.Parse(shown);JsonElement data=doc.RootElement,saved=data.GetProperty("saved");return Eq(saved.GetProperty("slot").GetString(),"headwear")&&saved.GetProperty("items")[1].GetProperty("quantity").GetInt32()==31&&saved.GetProperty("depth").GetInt32()==4&&Eq(data.GetProperty("work").GetProperty("buyer").GetString(),"disconnected")&&data.GetProperty("queues").GetArrayLength()==1&&Eq(data.GetProperty("queues")[0].GetProperty("portal").GetString(),"left.portal.2")&&data.GetProperty("ruins").EnumerateArray().Any(x=>Eq(x.GetString(),"left.portal.1"));}
 private void AllDomains(){for(int i=0;i<DomainFiles.Length;i++){string id="DT-"+(i==17?25:i+1).ToString("00",System.Globalization.CultureInfo.InvariantCulture);var root=new Node2D();AddChild(root);object owner=New(root,id);try{var field=root.GetNode<OptionButton>("Body/Choices/Field");string selected=field.GetItemText(field.Selected),file=DomainFiles[i]+".json";Check("all-domain-initial-"+id,selected.StartsWith(file+" ",StringComparison.Ordinal)&&Detail(root).Contains("Source: src/godot-game/content/config/"+file)&&field.ItemCount==3514,new{selected,fields=field.ItemCount});}finally{Release(root,owner);}}}
 private void ExpandedFields(){var root=new Node2D();AddChild(root);object owner=New(root,"DT-14");try{var fields=(IList)Field(owner,"_fields");int index=(int)(long)Field(owner,"_fieldIndex");object row=fields[index]!;JsonElement field=(JsonElement)row.GetType().GetField("Item2")!.GetValue(row)!;string exact=field.GetRawText();string before=Detail(root);Select(root,"TextLength",1);Check("expanded-actual-copy-unchanged-fields",before.Contains(exact)&&Detail(root).Contains(exact)&&Detail(root).Contains("Extended inspection label")&&(long)Field(owner,"_fieldIndex")==index,new{field=field.GetProperty("path").GetString(),before=before.Length,after=Detail(root).Length});Select(root,"TextLength",0);Check("expanded-restored-positive",Eq(Detail(root),before),Detail(root).Length);}finally{Release(root,owner);}}
 private object? Static(string method,params object[] args)=>_type.GetMethod(method,BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,args);
 private static Exception? Failure(Action action){try{action();return null;}catch(TargetInvocationException error){return error.InnerException??error;}catch(Exception error){return error;}}
 private void ParseBounds(){foreach(var pair in new[]{("json-byte-bound",new byte[1048577]),("json-bom",new byte[]{239,187,191,123,125}), ("strict-invalid-utf8",new byte[]{255,255})}){Exception? failure=Failure(()=>Static("Parse",pair.Item2,"content/packs/text-data.json"));Check("bounded-"+pair.Item1,failure is InvalidDataException&&failure.Message.Contains("content/packs/text-data.json")&&(Eq(pair.Item1,"strict-invalid-utf8")?failure.Message.Contains("field bytes")&&failure.Message.Contains("UTF-8"):failure.Message.Contains("bound/BOM")),failure?.ToString()??"Unexpected acceptance");}using var pack=JsonDocument.Parse(Read("content/packs/text-data.json"));JsonElement source=pack.RootElement.GetProperty("documentation");foreach(string kind in new[]{"decoded-bound","decoded-hash"}){var changed=source.EnumerateObject().ToDictionary(x=>x.Name,x=>x.Value,StringComparer.Ordinal);if(Eq(kind,"decoded-bound"))changed["uncompressedBytes"]=JsonSerializer.SerializeToElement(16777217);else changed["sha256"]=JsonSerializer.SerializeToElement("bad");Exception? failure=Failure(()=>Static("Documentation",JsonSerializer.SerializeToElement(changed)));Check("bounded-"+kind,failure is InvalidDataException&&(Eq(kind,"decoded-bound")?failure.Message.Contains("decoded bound"):failure.Message.Contains("decoded hash/size")),failure?.Message??"Unexpected acceptance");}string restored=(string)Static("Documentation",source)!;Check("bounded-documentation-restored-positive",Eq(restored,File.ReadAllText(ProjectSettings.GlobalizePath("res://fields.md"),Encoding.UTF8)),restored.Length);var root=new Node2D();AddChild(root);object owner=New(root,"DT-14");try{Check("utf8-restored-independent-domain",Detail(root).Contains("content/config/zombie-progression.json")&&!Detail(root).Contains("value invalid UTF-8"),Detail(root).Length);}finally{Release(root,owner);}}
 private void SavedBounds(){var root=new Node2D();AddChild(root);object owner=New(root,"DT-24");try{var saved=root.GetNode<Control>("Body/Geometry/Saved");var knife=saved.GetNode<Control>("old-knife");var berries=saved.GetNode<Control>("old-berries");var bag=saved.GetNode<Control>("old-bag");var destination=root.GetNode<Control>("Body/Geometry/Destination");Check("saved-native-control-bounds",knife.Position==Vector2.Zero&&knife.Size==new Vector2(72,24)&&berries.Position==new Vector2(72,0)&&berries.Size==new Vector2(24,24)&&bag.Position==new Vector2(96,0)&&bag.Size==new Vector2(72,96)&&saved.CustomMinimumSize==new Vector2(192,144)&&destination.CustomMinimumSize==new Vector2(48,24)&&!Nodes(saved).OfType<Button>().Any(),new{knife=new[]{knife.Position.X,knife.Position.Y,knife.Size.X,knife.Size.Y},berries=new[]{berries.Position.X,berries.Position.Y,berries.Size.X,berries.Size.Y},bag=new[]{bag.Position.X,bag.Position.Y,bag.Size.X,bag.Size.Y},destination=new[]{destination.CustomMinimumSize.X,destination.CustomMinimumSize.Y}});}finally{Release(root,owner);}}
}
`;
const HUB_TEXT_DRIVER=String.raw`extends SceneTree
var hub: Node
var failed := false
var outcomes: Array = []
const BASE = "Shell/Workspace/Preview/Surface/Current/DataText/Body/"
func _initialize() -> void:
 call_deferred("run")
func check_case(id: String, ok: bool, observed: Variant) -> void:
 outcomes.append({"id":id,"pass":ok,"observed":observed})
 failed = failed or not ok
func choose(id: String) -> bool:
 var list = hub.get_node("Shell/Workspace/Controls/Browser/Resources")
 for i in list.item_count:
  if list.get_item_text(i).begins_with(id+" · "):
   list.select(i)
   list.item_selected.emit(i)
   return true
 return false
func run() -> void:
 root.size = Vector2i(1280,720)
 hub = load("res://inspection/Inspection.tscn").instantiate()
 root.add_child(hub)
 for i in range(240):
  await process_frame
  if not hub.get_node("Summary/Status").text.begins_with("Loading"):
   break
 var category = hub.get_node("Shell/Workspace/Navigation/Category")
 for i in category.item_count:
  if category.get_item_text(i) == "Data/text":
   category.select(i)
   category.item_selected.emit(i)
 for id in ["TXT-01","TXT-02","DT-01","DT-14","DT-18","DT-24","DT-25"]:
  var found = choose(id)
  check_case("hub-data-"+id,found and hub.has_node(BASE+"Detail") and not hub.get_node(BASE+"Detail").editable and hub.get_node(BASE+"Identity").text.begins_with(id),hub.get_node("Summary/Status").text)
 choose("DT-24")
 var loops_root = hub.get_node(BASE.trim_suffix("Body/")+"CurrentLoops")
 var loop_panel = loops_root.get_node("Audio/Content")
 var original_players: Array = []
 for child in loops_root.get_children():
  if child is AudioStreamPlayer and not child.is_queued_for_deletion():
   original_players.append(child)
 var initial_playing = original_players.size() == 2
 for player in original_players:
  initial_playing = initial_playing and player.playing and player.volume_db <= -80
 var initial_routes = str(loop_panel.get_meta("loops")).split(",")
 initial_routes.sort()
 check_case("installed-current-loops-playing",initial_playing and initial_routes == PackedStringArray(["ambience.day-night.forest-night","ambience.fire-wind.local-fire"]),{"playing":initial_playing,"routes":initial_routes})
 check_case("installed-quiet-restore",int(loop_panel.get_meta("one_shots")) == 0 and hub.get_node(BASE+"Detail").text.contains("historical events: 0"),hub.get_node(BASE+"Detail").text.length())
 var sample = hub.get_node(BASE+"Choices/Sample")
 sample.select(1)
 sample.item_selected.emit(1)
 var replaced_stopped = true
 for player in original_players:
  replaced_stopped = replaced_stopped and (not is_instance_valid(player) or not player.playing)
 var current_players: Array = []
 for child in loops_root.get_children():
  if child is AudioStreamPlayer and not child.is_queued_for_deletion():
   current_players.append(child)
 check_case("installed-current-loop-replacement",replaced_stopped and str(loop_panel.get_meta("loops")) == "ambience.day-night.forest-day" and current_players.size() == 1 and current_players[0].playing,{"retiredStopped":replaced_stopped,"routes":loop_panel.get_meta("loops"),"current":current_players.size()})
 choose("DT-25")
 var closed_stopped = true
 for player in current_players:
  closed_stopped = closed_stopped and (not is_instance_valid(player) or not player.playing)
 check_case("installed-loop-retirement",closed_stopped and not hub.has_node(BASE.trim_suffix("Body/")+"CurrentLoops"),{"stopped":closed_stopped})
 root.remove_child(hub)
 hub.free()
 var result = {"pid":OS.get_process_id(),"nonce":OS.get_environment("TEXT_NONCE"),"failed":failed,"outcomes":outcomes,"scope":"Actual native production hub; no actual appearance/readability acceptance"}
 var report = FileAccess.open("res://native-results.json",FileAccess.WRITE)
 report.store_string(JSON.stringify(result))
 report.close()
 print("TEXT_NATIVE_COMPLETE "+result.nonce+" "+("FAIL" if failed else "PASS"))
 quit(1 if failed else 0)
`;
function foundationInputs(){const walk=directory=>fs.readdirSync(inside(ROOT,directory),{withFileTypes:true}).flatMap(entry=>entry.isDirectory()?walk(directory+'/'+entry.name):[directory+'/'+entry.name]);return walk(BASE+'foundation').filter(file=>/\.(cs|tscn|tres)$/.test(file)).sort();}
function nativeInputs(){return [...new Set([...require('./world.cjs').inspectorFiles(),...foundationInputs(),EN,EXPANDED,PACK,DOC,COMPAT,COMPATPACK,CODE,'src/godot-game/inspection/InspectionRoot.cs','tools/phase4/cases/text-data.cjs'])].sort();}
// The GUI executable of the Godot found through KZ_GODOT or PATH and accepted by its version (docs/workflow/setup.md#godot).
async function officialEngine(context){const tool=require('./items.cjs').engine(),executable=tool.native;write(context.directory,'engine.json',{...tool,consoleExecutable:tool.executable,executable});return executable;}
async function observeNative(context,name,project,executable,env){let child;try{child=await runner.command(context,name,executable,['--headless','--path',project,'--script','res://probe.gd'],{env:{...env,TEXT_NONCE:context.nonce}});}catch(error){const file=inside(context.directory,name+'.command.json');if(!fs.existsSync(file))throw error;child=document(context.directory,name+'.command.json');need(child.code===1&&!child.reason&&!child.signal,'TEXT_NATIVE_INFRASTRUCTURE',name);}
 const result=document(project,'native-results.json');write(context.directory,name+'-observation.json',result);need(result.pid===child.pid&&result.nonce===context.nonce&&Array.isArray(result.outcomes)&&result.outcomes.length>0,'TEXT_NATIVE_IDENTITY',name);return {result,child,clean:child.stderr.trim()===''&&!/ERROR:|SCRIPT ERROR:|FATAL|leaked/i.test(child.stdout+child.stderr)&&child.stdout.includes('TEXT_NATIVE_COMPLETE '+context.nonce+' '+(result.failed?'FAIL':'PASS'))};}
async function nativeCompatibility(context,support=false){const env=require('../case-support.cjs').isolated(),executable=await officialEngine(context),built=await runner.command(context,'text-strict','dotnet',['build',inside(ROOT,'src/godot-game/KingdomZombies.slnx'),'--no-restore','--disable-build-servers','-p:UseSharedCompilation=false','-nodeReuse:false','-p:NuGetAudit=false','-v:q'],{env});need(/0 Warning\(s\)[\s\S]*0 Error\(s\)/.test(built.stdout),'TEXT_STRICT_BUILD');const binaries=inside(ROOT,'src/godot-game/game/.godot/mono/temp/bin/Debug'),closure=fs.readdirSync(binaries).filter(file=>fs.statSync(path.join(binaries,file)).isFile()).map(file=>({file,sha256:hash(fs.readFileSync(path.join(binaries,file)))}));write(context.directory,'production-assemblies.json',closure);
 const controller=inside(context.directory,'native-controller');fs.mkdirSync(controller);for(const file of ['assets','content'])fs.cpSync(inside(ROOT,BASE+file),inside(controller,file),{recursive:true});fs.cpSync(binaries,inside(controller,'subjects'),{recursive:true});write(controller,'fields.md',bytes(ROOT,DOC));for(const file of ['Directory.Build.props','Directory.Build.targets'])write(controller,file,Buffer.from('<Project />'));write(controller,'TextProof.csproj',Buffer.from('<Project Sdk="Godot.NET.Sdk/4.7.2"><PropertyGroup><TargetFramework>net10.0</TargetFramework><AssemblyName>TextProof</AssemblyName><Nullable>enable</Nullable><TreatWarningsAsErrors>true</TreatWarningsAsErrors><EnableDynamicLoading>true</EnableDynamicLoading></PropertyGroup></Project>'));write(controller,'TextHarness.cs',Buffer.from(support?SUPPORT_HARNESS:TEXT_HARNESS));write(controller,'project.godot',Buffer.from('config_version=5\n[application]\nconfig/name="TextProof"\n[dotnet]\nproject/assembly_name="TextProof"\n[display]\nwindow/size/viewport_width=1280\nwindow/size/viewport_height=720\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n'));write(controller,'probe.gd',Buffer.from('extends SceneTree\nfunc _initialize():\n root.add_child(load("res://TextHarness.cs").new())\n'));const build=await runner.command(context,'text-controller-build','dotnet',['build',inside(controller,'TextProof.csproj'),'--disable-build-servers','-p:UseSharedCompilation=false','-nodeReuse:false','-p:NuGetAudit=false','-p:RestoreIgnoreFailedSources=true','-v:q'],{env});need(/0 Warning\(s\)[\s\S]*0 Error\(s\)/.test(build.stdout),'TEXT_CONTROLLER_BUILD');await runner.command(context,'text-controller-import',executable,['--headless','--path',controller,'--editor','--import','--quit'],{env});const first=await observeNative(context,'text-controller-native',controller,executable,env);
 const hub=inside(context.directory,'native-hub');fs.mkdirSync(hub);for(const file of ['project.godot','foundation','inspection','content','assets','.godot/mono/temp/bin/Debug'])fs.cpSync(inside(ROOT,BASE+'game/'+file),inside(hub,file),{recursive:true});write(hub,'probe.gd',Buffer.from(support?SUPPORT_HUB_DRIVER:HUB_TEXT_DRIVER));await runner.command(context,'text-hub-import',executable,['--headless','--path',hub,'--editor','--import','--quit'],{env});const second=await observeNative(context,'text-hub-native',hub,executable,env);write(context.directory,'native-summary.json',{controller:{pid:first.result.pid,clean:first.clean,outcomes:first.result.outcomes.length,failed:first.result.failed},hub:{pid:second.result.pid,clean:second.clean,outcomes:second.result.outcomes.length,failed:second.result.failed}});
 need(first.result.assemblySha256===closure.find(x=>x.file==='KingdomZombies.dll').sha256&&first.result.coreSha256===closure.find(x=>x.file==='KingdomZombies.Core.dll').sha256,'TEXT_NATIVE_ASSEMBLIES');if(!support)for(const surface of ['UI-TEXT-STATUS','DATA-TEXT-INSPECTOR'])for(const state of STATES)need(first.result.outcomes.filter(x=>x.id===surface+'.'+state).length===1,'TEXT_NATIVE_DISTINCT_BACKSTOP',surface+'.'+state);for(const name of ['text-controller-import','text-hub-import']){const imported=document(context.directory,name+'.command.json');need(imported.stderr.trim()===''&&!/ERROR:|SCRIPT ERROR:|FATAL|leaked/i.test(imported.stdout+imported.stderr),'TEXT_IMPORT_CLEAN',name);}need(first.result.audioRetirement&&first.result.audioRetirement.ownersReleased&&first.result.audioRetirement.nativePlaybackStopped&&(first.result.audioRetirement.initiallyLive===0||first.result.audioRetirement.mixBoundaries>0)&&(support||first.result.audioRetirement.ownedStreamsClosed>0),'TEXT_OWNED_AUDIO_RETIREMENT');need(first.clean&&second.clean&&!first.result.failed&&!second.result.failed&&[...first.result.outcomes,...second.result.outcomes].every(x=>x.pass),'TEXT_NATIVE_SEMANTICS');return {controller:first.result.outcomes.length,hub:second.result.outcomes.length,productionAssemblies:closure};}
async function compatibility(context){const before=fingerprint(nativeInputs());write(context.directory,'inputs.json',before);const data=document(ROOT,COMPAT),pack=document(ROOT,COMPATPACK);need(data.id==='DT-24'&&data.sampleDataOnly&&!data.gameplayTransactions&&pack.id==='compatibility'&&equal(pack.completedObligations,[])&&pack.visualReview===null,'TEXT_COMPAT_SCOPE');need(equal(data.backstops.map(x=>x.id),['UI-TEXT-STATUS','DATA-TEXT-INSPECTOR'].flatMap(surface=>STATES.map(state=>surface+'.'+state))),'TEXT_COMPAT_BACKSTOPS');for(const ref of pack.bindings)need(hash(bytes(ROOT,BASE+ref.path))===ref.sha256,'TEXT_COMPAT_BINDING',ref.path);const native=await nativeCompatibility(context);need(equal(before,fingerprint(nativeInputs())),'TEXT_COMPAT_SOURCE_DRIFT');return {native,scope:'Actual production-native read-only text/data/quiet compatibility only; actual input/draw/readability/hearing32/33 pending'};}
runner.registerCase('text.compatibility',{...metadata,title:'Actual native read-only text data and quiet compatibility with independent held-out states',importance:'Critical',rationale:'Lost saved geometry, obsolete loops or replayed historical events violates persistent state and content identity',order:2,acceptance:['AC-10','AC-11','AC-13','AC-14','AC-16','AC-19','AC-20'],setup:'Current strict actual production DLL, version-accepted official headless Godot, isolated controller and separate actual KingdomZombies hub process',actions:['Inspect actual current fields defaults typed messages plurals current binding and packaged documentation','Independently exercise all16 native UI-TEXT-STATUS and DATA-TEXT-INSPECTOR states','Restore current gear corpse ruin work and loop owners silently with exact old geometry and separate destination','Reject exact missing malformed and corrupt subjects then restore actual valid definitions','Select actual production hub Data/text entries through native navigation signals'],expected:'All individual actual production-native assertions pass, exact failures remain visible and independent resources remain usable',reset:'Close only owned preview lifetimes and retire native controls after immutable observations; no save or gameplay transactions',evidence:['inputs.json','engine.json','production-assemblies.json','text-controller-native-observation.json','text-hub-native-observation.json','native-summary.json','result.json']},compatibility);
Object.assign(module.exports,{TEXT_HARNESS,HUB_TEXT_DRIVER,nativeInputs,compatibility});

const SUPPORT_CATALOG='tools/phase4/required-cases.json',DELIVERY=BASE+'content/packs/delivery.json';
function supportReference(ref,root=ROOT){const value=bytes(root,ref.path);need(value.length===ref.bytes&&hash(value)===ref.sha256,'SUPPORT_REFERENCE',ref.path);return value;}
function validateSupport(catalog=document(ROOT,SUPPORT_CATALOG),delivery=document(ROOT,DELIVERY)){
 need(catalog.schemaVersion===1&&catalog.id==='asset-fixture-catalog'&&catalog.version>0,'SUPPORT_CATALOG_HEADER');
 const coverage=bytes(ROOT,'.planning/phases/04-asset-production/04-ACCEPTANCE-COVERAGE.md').toString('utf8'),tables=pattern=>coverage.split(/\r?\n/).filter(x=>pattern.test(x)).map(x=>x.split('|').slice(1,-1).map(y=>y.trim()));
 for(const [key,pattern,count,field]of [['heldout',/^\| H\d\d \|/,34,'intent'],['backstops',/^\| UIH\./,70,'intent'],['acceptance',/^\| AC-\d\d \|/,24,'criterion'],['decisions',/^\| D-\d\d \|/,32,'statement'],['judgments',/^\| P[1-4] \|/,4,'statement']]){
  const expected=tables(pattern);need(catalog[key].length===count&&equal(catalog[key].map(x=>x.id),expected.map(x=>x[0])),'SUPPORT_COVERAGE_IDS',key);
  for(const [i,row]of catalog[key].entries())need(row[field]===expected[i][key==='backstops'||key==='heldout'?2:1],'SUPPORT_COVERAGE_INTENT',row.id);
 }
 need(catalog.actualAcceptedObligations===0&&catalog.fixtures.length===9,'SUPPORT_ACCEPTANCE_SCOPE');
 const caseIds=new Set();for(const entry of catalog.cases){need(!caseIds.has(entry.id)&&entry.sourceBinding.id===entry.id,'SUPPORT_CASE_ID',entry.id);caseIds.add(entry.id);for(const key of ['title','importance','rationale','runGroup','setup','expected','reset'])need(typeof entry[key]==='string'&&entry[key].length>0,'SUPPORT_CASE_METADATA',entry.id+'/'+key);need(entry.actions.length>0&&entry.evidence.length>0,'SUPPORT_CASE_PROCEDURE',entry.id);}
 walk(catalog,value=>{if(value&&typeof value==='object'&&!Array.isArray(value)&&value.status==='implemented-source-case'){need(caseIds.has(value.id)&&value.module.startsWith('src/godot-game/tools/asset-pipeline/cases/')&&bytes(ROOT,value.module).length>0,'SUPPORT_CASE_BINDING',value.id);}});
 for(const fixture of catalog.fixtures){need(fixture.resources.length>0&&fixture.sourceCases.length>0&&fixture.actualAppearance==='pending32/33','SUPPORT_FIXTURE_SCOPE',fixture.id);for(const ref of fixture.resources){const value=supportReference(ref);need(ref.path.endsWith('.json'),'SUPPORT_FIXTURE_JSON',ref.path);JSON.parse(value.toString('utf8'));}}
 for(const row of catalog.judgments)need(row.status==='pending-named-judgment'&&row.procedure.result===null&&row.procedure.actions.length>0&&row.procedure.requiredEvidence.includes('Named reviewer'),'SUPPORT_JUDGMENT',row.id);
 need(new Set(catalog.judgments.map(x=>x.procedure.actions.join('\n'))).size===4,'SUPPORT_DISTINCT_JUDGMENTS');
 need(delivery.schemaVersion===1&&delivery.id==='delivery'&&delivery.version>0&&equal(delivery.obligations,['DT-19','DT-20','DT-21','DT-22','DT-23','DT-26','DT-27'])&&equal(delivery.acceptedObligations,[])&&delivery.acceptance.completedObligations.length===0,'SUPPORT_DELIVERY_SCOPE');
 need(delivery.fixtureCatalog.sourcePath===SUPPORT_CATALOG&&unpackDocumentation({documentation:delivery.fixtureCatalog})===bytes(ROOT,SUPPORT_CATALOG).toString('utf8')&&hash(bytes(ROOT,SUPPORT_CATALOG))===delivery.fixtureCatalog.sha256,'SUPPORT_CATALOG_PAYLOAD');
 const refs=[...new Map(catalog.fixtures.flatMap(x=>x.resources).map(x=>[x.path,x])).values()];need(equal(delivery.fixtureResources,refs),'SUPPORT_FIXTURE_CLOSURE');for(const ref of delivery.fixtureResources)supportReference(ref);
 need(delivery.guides.length===3,'SUPPORT_GUIDES');for(const guide of delivery.guides){need(guide.encoding==='UTF-8'&&Buffer.byteLength(guide.text)===guide.bytes&&hash(Buffer.from(guide.text))===guide.sha256&&supportReference(guide).toString('utf8')===guide.text,'SUPPORT_GUIDE',guide.path);}
 need(delivery.textPackBinding.path==='content/packs/text-data.json'&&hash(bytes(ROOT,PACK))===delivery.textPackBinding.sha256,'SUPPORT_TEXT_BINDING');
 supportReference(delivery.application.icon);need(delivery.application.title==='KingdomZombies'&&delivery.application.icon.sha256==='198b2c20db8b42c23e7a863a1ae39aeef600266911e12f5411ace6cf17fcfc3c'&&!delivery.application.appliedToCurrentExport,'SUPPORT_ICON_SCOPE');
 need(delivery.platformRecords.windowsFinalPackage.status==='pending'&&delivery.platformRecords.windowsAppearanceInputReadabilityListening.status==='pending'&&delivery.platformRecords.linuxExecution.status==='unperformed'&&!delivery.finalExport.nativeEntryComplete,'SUPPORT_PLATFORM_SCOPE');
 return {cases:catalog.cases.length,heldout:34,backstops:70,acceptance:24,decisions:32,judgments:4,fixtures:9,resources:refs.length,accepted:0};
}
async function supportCatalog(context){const catalog=document(ROOT,SUPPORT_CATALOG),delivery=document(ROOT,DELIVERY),result=validateSupport(catalog,delivery),controls=[];
 for(const kind of ['heldout-intent','missing-backstop','case-module','fixture-bytes','judgment-result','guide-text','text-binding','false-acceptance']){const a=structuredClone(catalog),b=structuredClone(delivery);if(kind==='heldout-intent')a.heldout[0].intent+=' altered';if(kind==='missing-backstop')a.backstops.pop();if(kind==='case-module')a.cases.find(x=>x.sourceBinding.status==='implemented-source-case').sourceBinding.module='src/godot-game/tools/asset-pipeline/cases/missing-module.cjs';if(kind==='fixture-bytes')a.fixtures[0].resources[0].sha256='0'.repeat(64);if(kind==='judgment-result')a.judgments[0].procedure.result='pass';if(kind==='guide-text')b.guides[0].text+=' altered';if(kind==='text-binding')b.textPackBinding.sha256='0'.repeat(64);if(kind==='false-acceptance')b.acceptedObligations=['DT-26'];assert.throws(()=>validateSupport(a,b));controls.push({id:kind,rejected:true});}
 const original=docs({delivery}),changed=structuredClone(delivery);changed.version++;changed.textPackBinding.sha256='0'.repeat(64);need(docs({delivery:changed})===original,'SUPPORT_DELIVERY_DOC_CYCLE');assert.throws(()=>validateSupport(catalog,changed),/SUPPORT_TEXT_BINDING/);controls.push({id:'delivery-publication-cycle',stableDocumentation:true,independentTamperRejected:true});const schema=structuredClone(delivery);schema.schemaVersion='invalid';need(docs({delivery:schema})!==original,'SUPPORT_DELIVERY_SCHEMA_HIDDEN');assert.throws(()=>validateSupport(catalog,schema),/SUPPORT_DELIVERY_SCOPE/);controls.push({id:'delivery-schema-retained',rejected:true});validateSupport(catalog,delivery);controls.push({id:'restored-current-support',pass:true});write(context.directory,'controls.json',controls);return {...result,controls:controls.length,scope:'Actual source fixtures/catalog/docs only; executable30gates/final31export/32-33judgments remain pending'};
}
runner.registerCase('text.support-catalog',{...metadata,title:'Actual DT26/27 source fixture crosswalk and acyclic delivery documentation',order:3,importance:'Critical',rationale:'Missing fixture or falsely accepted delivery prevents honest inspection and final package verification',setup:'Current fixed fixture corpus, exact coverage matrix, authored source cases and delivery guides',actions:['Authenticate every actual fixture and current case module','Compare all34H/70backstops/24AC/32D/four procedures with independent matrix','Corrupt coverage/bindings/docs/acceptance independently and restore','Prove dynamic publication values cannot cause documentation cycles while independent byte validation rejects tampering'],expected:'Complete source crosswalk with exact immutable resources and honest pending judgments',reset:'Detached negative controls; authored production bytes stay unchanged',evidence:['controls.json','result.json']},supportCatalog);
Object.assign(module.exports,{validateSupport,SUPPORT_CATALOG,DELIVERY});

const SUPPORT_RUN=String.raw`  Support();
 }
 private void Support(){foreach(string id in new[]{"DT-26","DT-27"}){var root=new Node2D();AddChild(root);object owner=New(root,id);try{string text=Detail(root);Check("support-current-"+id,text.Contains(id)&&text.Contains(Eq(id,"DT-26")?"asset-fixture-catalog":"Windows inspection and evidence")&&text.Contains("pending")&&!root.GetNode<TextEdit>("Body/Detail").Editable,new{length=text.Length,preview=text[..Math.Min(240,text.Length)]});}finally{Release(root,owner);}}
 foreach(string kind in new[]{"missing-delivery","catalog-hash","fixture-hash","guide-hash","false-acceptance","unsupported-schema"}){var root=new Node2D();AddChild(root);Func<string,byte[]?> reader=file=>{if(Eq(file,"content/packs/delivery.json")){if(Eq(kind,"missing-delivery"))return null;var data=System.Text.Json.Nodes.JsonNode.Parse(Read(file))!;if(Eq(kind,"catalog-hash"))data["fixtureCatalog"]!["sha256"]="bad";if(Eq(kind,"fixture-hash"))data["fixtureResources"]![0]!["sha256"]="bad";if(Eq(kind,"guide-hash"))data["guides"]![0]!["sha256"]="bad";if(Eq(kind,"false-acceptance"))data["acceptedObligations"]!.AsArray().Add("DT-26");if(Eq(kind,"unsupported-schema"))data["schemaVersion"]=2;return Encoding.UTF8.GetBytes(data.ToJsonString());}return Read(file);};object owner=New(root,"DT-26",reader);try{string status=(string)Property(owner,"Status"),detail=Detail(root);Check("support-reject-"+kind,status.StartsWith("Unavailable",StringComparison.Ordinal)&&detail.Contains("Recheck resources")&&(Eq(kind,"missing-delivery")?detail.Contains("content/packs/delivery.json"):Eq(kind,"catalog-hash")?detail.Contains("decoded hash/size"):Eq(kind,"fixture-hash")?detail.Contains("fixture sha256"):Eq(kind,"guide-hash")?detail.Contains("guide sha256"):Eq(kind,"false-acceptance")?detail.Contains("acceptedObligations"):detail.Contains("schemaVersion")),new{status,detail=detail[..Math.Min(350,detail.Length)]});}finally{Release(root,owner);}}
 var restored=new Node2D();AddChild(restored);object positive=New(restored,"DT-26");try{Check("support-restored-current",Detail(restored).Contains("asset-fixture-catalog")&&!((string)Property(positive,"Status")).StartsWith("Unavailable",StringComparison.Ordinal),Detail(restored).Length);}finally{Release(restored,positive);}
 }
`;
const SUPPORT_HARNESS=TEXT_HARNESS.slice(0,TEXT_HARNESS.indexOf('  foreach(var pair'))+SUPPORT_RUN+TEXT_HARNESS.slice(TEXT_HARNESS.indexOf(' private void Backstops')).replace("private async Task Run(){", "private void Run(){").replace("try{await Run();", "try{Run();");
const SUPPORT_HUB_DRIVER=HUB_TEXT_DRIVER.slice(0,HUB_TEXT_DRIVER.indexOf(' for id in ["TXT-01"'))+String.raw` for id in ["DT-26","DT-27"]:
  var found = choose(id)
  var detail = hub.get_node_or_null(BASE+"Detail")
  check_case("hub-support-"+id,found and detail != null and not detail.editable and detail.text.contains(id) and detail.text.contains("asset-fixture-catalog" if id == "DT-26" else "Windows inspection and evidence"),hub.get_node("Summary/Status").text)
`+HUB_TEXT_DRIVER.slice(HUB_TEXT_DRIVER.indexOf(' root.remove_child(hub)'));
async function supportNative(context){const before=fingerprint([...nativeInputs(),DELIVERY,SUPPORT_CATALOG]);write(context.directory,'inputs.json',before);const native=await nativeCompatibility(context,true);need(equal(before,fingerprint([...nativeInputs(),DELIVERY,SUPPORT_CATALOG])),'SUPPORT_NATIVE_SOURCE_DRIFT');return {native,scope:'Actual current native DT26/27 read-only source views; no final package/appearance/hearing/judgment acceptance'};}
runner.registerCase('text.support-native',{...metadata,title:'Actual DT26/27 native read-only fixtures and delivery guide views',order:4,importance:'Critical',rationale:'Unreachable or unauthenticated support views hide missing runtime resources',setup:'Current strict actual production DLL and authenticated official headless engine; isolated controller and actual hub',actions:['Read actual bounded DT26 fixture catalog and DT27 startup guides through current native controls','Reject missing delivery and invalid catalog/fixture/guide/schema/acceptance independently','Restore actual current support and select both views in the real production hub'],expected:'All independent observations pass with natural completion, exact assembly/PID/nonce identity and clean logs',reset:'Dispose owned previews and controls after materializing immutable observations',evidence:['inputs.json','engine.json','production-assemblies.json','text-controller-native-observation.json','text-hub-native-observation.json','native-summary.json','result.json']},supportNative);
Object.assign(module.exports,{supportNative});
// Binds the current bytes of every fixture resource in required-cases.json and in the delivery pack, and the text pack in
// the delivery pack. asset-bindings.cjs --write does the rest: the catalog, the guides and the pack index.
function authorSupport(){const catalog=document(ROOT,SUPPORT_CATALOG),delivery=document(ROOT,DELIVERY),put=(file,value)=>fs.writeFileSync(inside(ROOT,file),JSON.stringify(value,null,2)+'\n');
 for(const ref of catalog.fixtures.flatMap(x=>x.resources)){const value=bytes(ROOT,ref.path);if(ref.sha256!==hash(value))console.log('bound '+ref.path);ref.bytes=value.length;ref.sha256=hash(value);}
 delivery.fixtureResources=[...new Map(catalog.fixtures.flatMap(x=>x.resources).map(x=>[x.path,x])).values()];delivery.textPackBinding.sha256=hash(bytes(ROOT,PACK));
 put(SUPPORT_CATALOG,catalog);put(DELIVERY,delivery);}
if(require.main===module&&process.argv.includes('--author-support'))authorSupport();

'use strict';
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),dgram=require('node:dgram');
const {spawn}=require('node:child_process');
const {acquireLock}=require('../gameplay-checks/check.cjs');
const {GODOT_KEYS,cannotSave,leaveRun}=require('../gameplay-checks/run-menu.cjs');
const {startRun,privateFolders}=require('./run-start.cjs');
const delay=ms=>new Promise(resolve=>setTimeout(resolve,ms));
function requireTrue(value,message){if(!value)throw new Error(message);}
async function allocatePort(){
  const socket=dgram.createSocket('udp4');
  try {await new Promise((resolve,reject)=>{socket.once('error',reject);socket.bind(0,'127.0.0.1',resolve);});return socket.address().port;}
  finally {socket.close();}
}
function frames(peer){
  const file=path.join(peer.directory,'frames.ndjson');if(!fs.existsSync(file))return [];
  const text=fs.readFileSync(file,'utf8'),lines=text.split('\n');lines.pop();
  return lines.filter(Boolean).map(line=>JSON.parse(line));
}
// Godot through KZ_GODOT or PATH, accepted by its version (docs/workflow/setup.md#godot): the game runs in the GUI
// executable, the import in the console one.
function engineIdentity(){
  const godot=require('../godot-engine.cjs').locate();
  return {engine:godot.native,consoleEngine:godot.console,version:godot.version};
}
async function prepareProject(context){
  const {consoleEngine}=engineIdentity();
  const project=path.join(context.directory,'imported-game');
  const original=path.join(context.root,'src/godot-game/game');
  fs.mkdirSync(project);
  const assemblies='.godot/mono/temp/bin/Debug';
  for(const entry of ['project.godot','assets','content','foundation','inspection','proofs',assemblies]){
    fs.cpSync(path.join(original,entry),path.join(project,entry),
      {recursive:true,filter:source=>!source.endsWith('.import')});
  }
  const userdata=path.join(context.directory,'import-userdata');
  fs.mkdirSync(userdata);
  const env={...context.env,APPDATA:userdata,LOCALAPPDATA:userdata,XDG_DATA_HOME:userdata,
    XDG_CONFIG_HOME:userdata,XDG_CACHE_HOME:userdata};
  const result=await require('../asset-pipeline/check.cjs').command(context,'game-import',consoleEngine,
    ['--headless','--path',project,'--editor','--import','--quit'],{env});
  requireTrue(!result.stderr.trim()&&!/ERROR:|Failed to load|Error importing/.test(result.stdout),'GAME_IMPORT_LOG');
  return project;
}
// A second game beside the imported one, in the same run folder, so it goes away with it. change(project) makes it differ.
function copyProject(context,name,change){
  const project=path.join(context.directory,name);
  requireTrue(context.project&&!fs.existsSync(project),'PROJECT_COPY '+name);
  fs.cpSync(context.project,project,{recursive:true});change(project);
  return project;
}
// Rendered peers tile a 2x2 grid of 1280x720 client areas, in physical desktop pixels, so no owned peer window
// covers another (Run 2a R2a-5 to R2a-8). Each origin leaves room above for a caption scaled up to 300 percent and
// beside for the frame, so the grid needs a desktop of at least 2700x1780 physical pixels (the development desktop
// is 3840x2160; requireSlotsFit checks each used slot before the first input). The desktop has room for no fifth
// slot, so a fifth or later live peer must name the slot it covers (context.coverSlot): the slot of a peer that the
// case does not drive while the new peer lives. An unnamed fifth launch fails with WINDOW_SLOT_EXHAUSTED and no slot
// is covered twice, because a silent share let a live challenger cover the driven host (Run 2b R2b-6).
const WINDOW_SLOTS=Object.freeze([[32,120],[1376,120],[32,1000],[1376,1000]].map(slot=>Object.freeze(slot)));
const liveSlots=new Map();
function windowSlot(occupied,count=WINDOW_SLOTS.length,cover=null){
  for(let slot=0;slot<count;slot++)if(!occupied.has(slot))return slot;
  requireTrue(cover!==null,'WINDOW_SLOT_EXHAUSTED occupied='+[...occupied].sort((a,b)=>a-b).join(','));
  requireTrue(Number.isInteger(cover)&&cover>=0&&cover<count,'WINDOW_SLOT_COVER '+cover);
  return cover;
}
function windowPosition(slot){
  const origin=WINDOW_SLOTS[slot];requireTrue(origin,'WINDOW_SLOT '+slot);return origin[0]+','+origin[1];
}
// The outer window bounds a slot needs: the frame beside and below the client area, a 300 percent caption above.
const WINDOW_FRAME=24,WINDOW_CAPTION=120,WINDOW_DESKTOP=Object.freeze([2700,1780]);
// The two sizes of a window. The large one covers the other slots, so it lives alone.
const WINDOW_SIZES=Object.freeze([[1280,720],[1920,1080]].map(size=>Object.freeze(size)));
function windowSize(wanted){
  if(wanted===undefined||wanted===null)return WINDOW_SIZES[0];
  const size=WINDOW_SIZES.find(([width,height])=>Array.isArray(wanted)&&wanted.length===2&&wanted[0]===width&&wanted[1]===height);
  requireTrue(size,'WINDOW_SIZE '+JSON.stringify(wanted));return size;
}
function requireSizeAlone(size,living=liveSlots.size,large=[...liveSlots.keys()].some(claim=>claim.size!==WINDOW_SIZES[0])){
  requireTrue(!living||size===WINDOW_SIZES[0]&&!large,'WINDOW_SIZE_ALONE');
}
function slotBounds(slot,[width,height]=WINDOW_SIZES[0]){
  const [x,y]=windowPosition(slot).split(',').map(Number);
  return {left:x-WINDOW_FRAME,top:y-WINDOW_CAPTION,right:x+width+WINDOW_FRAME,bottom:y+height+WINDOW_FRAME};
}
// desktop is the driver's virtual screen [left, top, width, height] in physical pixels. A slot that does not fit
// would start its peer partly off-screen, and its clicks would fail later as DRIVER_MOUSE_POINT_NOT_OWNED.
function requireSlotsFit(desktop,slots,size=WINDOW_SIZES[0]){
  requireTrue(Array.isArray(desktop)&&desktop.length===4&&desktop.every(Number.isSafeInteger)&&desktop[2]>0&&desktop[3]>0,
    'WINDOW_SLOT_DESKTOP_UNREAD '+JSON.stringify(desktop));
  const [left,top,width,height]=desktop;
  for(const slot of slots){const bounds=slotBounds(slot,size);
    requireTrue(bounds.left>=left&&bounds.top>=top&&bounds.right<=left+width&&bounds.bottom<=top+height,
      'WINDOW_SLOT_DESKTOP required='+WINDOW_DESKTOP.join('x')+' actual='+width+'x'+height+' origin='+left+','+top+
      ' slot='+slot+' needs='+bounds.left+','+bounds.top+','+bounds.right+','+bounds.bottom);}
}
function claimWindowSlot(cover=null,size=WINDOW_SIZES[0]){
  requireSizeAlone(size);
  const held=[...liveSlots.values()],slot=windowSlot(new Set(held),WINDOW_SLOTS.length,cover);
  requireTrue(held.filter(value=>value===slot).length<=1,'WINDOW_SLOT_COVERED_TWICE '+slot);
  const claim={slot,size};liveSlots.set(claim,claim.slot);
  claim.release=()=>liveSlots.delete(claim);
  return claim;
}
function launch(context,role,port,retainedRoot=null){
  const directory=path.join(context.directory,role),profileRoot=retainedRoot??path.join(directory,"profiles");
  const folders=privateFolders(directory,profileRoot);fs.mkdirSync(directory);
  const {engine,version}=engineIdentity();fs.mkdirSync(profileRoot,{recursive:true});
  const profileFile=path.join(profileRoot,"profiles.json");
  if(!fs.existsSync(profileFile)){const id=crypto.randomUUID().replaceAll("-","");fs.writeFileSync(profileFile,JSON.stringify({schema:1,selected:id,profiles:[{id,name:"Player 1",ordinal:1}]}));}
  const profile=JSON.parse(fs.readFileSync(profileFile)).selected;
  const size=context.rendered?windowSize(context.windowSize):null,window=size?claimWindowSlot(context.coverSlot??null,size):null;
  const args=context.rendered?['--path',context.project??path.join(context.root,'src/godot-game/game'),'--rendering-method','gl_compatibility','--resolution',size.join('x'),
    '--position',windowPosition(window.slot)]
    :['--headless','--path',context.project??path.join(context.root,'src/godot-game/game')];
  fs.mkdirSync(folders.APPDATA);
  let attestation,child,launchedAt;
  try{
    attestation=context.beforeGame?.(role,directory,engine);launchedAt=String(process.hrtime.bigint());
    child=(context.startGame??spawn)(engine,args,{cwd:context.root,windowsHide:!context.rendered,
      env:{...(attestation?.env??context.env),...folders,KZ_LAN_NONCE:context.nonce,KZ_LAN_OUTPUT:directory,KZ_LAN_RUN_ROOT:context.runRoot??context.directory,
        KZ_LAN_ROLE:role,KZ_LAN_INPUT_DRIVER:context.rendered?"declared-per-event-external-driver":"synthetic-native-ParseInputEvent",KZ_LAN_PORT:String(port)},stdio:['ignore','pipe','pipe']});
  }catch(error){window?.release();throw error;}
  if(window){child.once('exit',window.release);child.once('error',window.release);}
  context.watchChild?.(child,attestation);
  const peer={role,directory,profile,profileRoot,child,pid:child.pid,launchedAt,windowSlot:window?.slot??null,windowSize:size,sequence:0,output:'',exit:null,error:null,budget:context.budget};
  child.stdout.on('data',bytes=>peer.output+=bytes);child.stderr.on('data',bytes=>peer.output+=bytes);
  child.once('error',error=>peer.error=error);require('./terminal.cjs').track(peer,context);
  fs.writeFileSync(path.join(directory,'launch.json'),JSON.stringify({role,profile,pid:child.pid,launchedAt,port,headless:!context.rendered,
    inputDriver:context.rendered?'declared-per-event-external-driver':'synthetic-native-ParseInputEvent',
    mainScene:'res://foundation/Foundation.tscn',engine,engineVersion:version,nonce:context.nonce,windowSlot:window?.slot??null,windowPosition:window?windowPosition(window.slot):null},null,2));
  return peer;
}
async function waitFor(peers,deadline,predicate,message){
  // A driver can give its peers a limit for more than one wait; rendered.cjs asks it in the same way.
  const budget=peers.find(peer=>peer.budget)?.budget;
  if(budget)deadline=Math.min(deadline,Date.now()+budget(deadline-Date.now(),message));
  while(Date.now()<deadline){for(const peer of peers){if(peer.error)throw peer.error;if(peer.exit&&!peer.expectedTermination)throw new Error('CHILD_EXIT '+peer.role+' '+JSON.stringify(peer.exit)+' '+peer.output.slice(-1500));}
    const result=predicate();if(result)return result;await delay(25);}
  throw new Error('SUBJECT_TIMEOUT '+message);
}
async function input(peer,context,deadline,request){
  const sequence=++peer.sequence,file=path.join(peer.directory,'input.request');
  fs.writeFileSync(file+'.tmp',JSON.stringify({nonce:context.nonce,sequence,...request}));fs.renameSync(file+'.tmp',file);
  // The ack line holds this request's sequence, then, for a survivors-action request only, the sequence that request
  // allocated. Every other request, including survivors-workspace, fixture-attack and spectator-proof-lethal requests,
  // acks its own sequence alone.
  const ack=await waitFor([peer],deadline,()=>{const file=path.join(peer.directory,'input.ack');if(!fs.existsSync(file))return null;
    const match=/^(\d+)(?: (\d+))?\n$/.exec(fs.readFileSync(file,'utf8'));return match?.[1]===String(sequence)?{submitted:match[2]===undefined?null:Number(match[2])}:null;},
    ['input ack',peer.role,request.action,request.control].filter(Boolean).join(' '));
  return ack.submitted;
}
async function key(peer,context,deadline,code,pressed){await input(peer,context,deadline,{action:'key',key:code,pressed});}
async function activate(peer,context,deadline,control){
  await input(peer,context,deadline,{action:'focus',control});await key(peer,context,deadline,4194309,true);await key(peer,context,deadline,4194309,false);
}
function actor(row,player){return row?.snapshot?.Participants.find(p=>p.Actor.PlayerId===player)?.Actor;}
// The newest guest frame whose snapshot the host drew at the same revision, both ready with two native actors, once the
// guest has walked more than 300 subunits east of `from`, its position when the hold began (Phase 7 spawns can start
// east of the Phase 6 -8000 lane, so an absolute line would pass before the hold).
function coherent(peers,context,from=-8000){
  const host=frames(peers[0]),guest=frames(peers[1]);
  const byRevision=new Map(host.filter(row=>row.snapshot).map(row=>[row.snapshot.Revision,row]));
  for(const current of guest.slice().reverse()){
    const match=byRevision.get(current.snapshot?.Revision);
    if(!match||!current.ready||!match.ready||current.nativeActors!==2||match.nativeActors!==2)continue;
    if(JSON.stringify(current.snapshot)!==JSON.stringify(match.snapshot))continue;
    if(!actor(current,peers[1].profile)||actor(current,peers[1].profile).PositionSubunits<=from+300)continue;
    for(const row of [current,match])requireTrue(row.nonce===context.nonce&&row.provenance==='read-only-state-observation','FRAME_IDENTITY');
    return {host:match,guest:current};
  }
  return null;
}
// The hold's start: the guest's and the host's positions in the guest's ready snapshot, the one observation both
// peers' later agreement is judged against. Neither spawn is pinned to the Phase 6 -8000 lane (repair1R-IN-02), and a
// ready snapshot without either actor is a diagnostic, not a TypeError (repair1R-IN-03).
function holdStart(ready,guestProfile,hostProfile){
  const guest=actor(ready,guestProfile),host=actor(ready,hostProfile);
  requireTrue(guest,'GUEST_ACTOR_REQUIRED');requireTrue(host,'HOST_ACTOR_REQUIRED');
  return {from:guest.PositionSubunits,hostFrom:host.PositionSubunits};
}
// D-33: the idle window starts at the host's first full frame after Host ready. That frame's one-time cost (Phase 7's
// first world projection) is returned as evidence; every later gap must stay within 250 ms over at least 2 s and 60
// frames. Returns null until the window spans 2 s.
function idleWindow(rows){
  const ready=rows.findIndex(row=>row.ready);
  if(ready<0||ready+1>=rows.length)return null;
  const window=rows.slice(ready+1),first=window[0],last=window.at(-1);
  if(last.nowMilliseconds-first.nowMilliseconds<2000)return null;
  const gaps=window.slice(1).map((row,index)=>row.nowMilliseconds-window[index].nowMilliseconds);
  requireTrue(window.length>=60&&Math.max(...gaps)<=250,'IDLE_POLL_STALLED_UPDATES');
  return {frames:window.length,elapsedMilliseconds:last.nowMilliseconds-first.nowMilliseconds,
    maximumUpdateGapMilliseconds:Math.max(...gaps),readyFrame:rows[ready].frame,firstFrame:first.frame,
    firstFrameMilliseconds:first.nowMilliseconds-rows[ready].nowMilliseconds};
}
async function tapKey(peer,context,deadline,code){
  await key(peer,context,deadline,code,true);await key(peer,context,deadline,code,false);
}
// The newest frame, read forward from the last call: a long run writes far too many frames to read them all again.
const lastFrame=peer=>require('./rendered.cjs').lines(path.join(peer.directory,'frames.ndjson')).at(-1);
// Starts a run from the main menu through the shared start step. `peers` are the processes that must live meanwhile.
async function startGame(peer,context,deadline,{hosted=false,before=null,peers=[peer]}={}){
  return startRun({activate:control=>activate(peer,context,deadline,control),record:()=>lastFrame(peer),
    wait:(check,name)=>waitFor(peers,deadline,check,name+' '+peer.role)},{hosted,before});
}
// Leaves the peer's running session through the in-run menu and returns the time of the confirming key.
async function leave(peer,context,deadline){
  return leaveRun({keys:GODOT_KEYS,unsaved:()=>cannotSave(lastFrame(peer)),tap:code=>tapKey(peer,context,deadline,code),
    seen:(reached,description)=>waitFor([peer],deadline,()=>reached(lastFrame(peer)?.runMenu),description+' '+peer.role)});
}
async function stop(peer,context,deadline){
  if(lastFrame(peer)?.ready)await leave(peer,context,deadline);
  else await tapKey(peer,context,deadline,GODOT_KEYS.escape);
  await input(peer,context,deadline,{action:'focus',control:'Menu/Quit'});
  // A press can synchronously exit before writing the driver ack; process exit is the expected acknowledgment.
  const file=path.join(peer.directory,'input.request');
  require('./terminal.cjs').requestQuit(peer);
  fs.writeFileSync(file+'.tmp',JSON.stringify({nonce:context.nonce,sequence:++peer.sequence,action:'key',key:4194309,pressed:true}));
  fs.renameSync(file+'.tmp',file);
}
async function cleanup(peer){
  return require('./terminal.cjs').cleanup(peer);
}
async function tracer(context,item){
  if(item.id==='network.discovery-profile')return discoveryProfile(context,item);
  if(item.id==='network.four-peer')return fourPeer(context,item);
  if(item.id==='network.lifecycle'||item.id==='network.idle-poll')return lifetime(context,item);
  const started=Date.now(),deadline=started+60000,peers=[];let unlock,result,error;
  try{
    unlock=acquireLock(context.root,context.nonce);const port=await allocatePort();
    const host=launch(context,'host',port);peers.push(host);
    await waitFor(peers,deadline,()=>frames(host).length>1,'host main scene');
    await startGame(host,context,deadline,{hosted:true,peers});
    await waitFor(peers,deadline,()=>frames(host).at(-1)?.ready,'host ready');
    const guest=launch(context,'guest',port);peers.push(guest);
    await waitFor(peers,deadline,()=>frames(guest).length>1,'guest main scene');
    await activate(guest,context,deadline,'Menu/Join');
    await input(guest,context,deadline,{action:'address',address:'127.0.0.1:'+port});
    await pressJoin(guest,context,deadline,{peers});
    const ready=await waitFor(peers,deadline,()=>{const h=frames(host).at(-1),g=frames(guest).at(-1);return h?.snapshot?.Participants.length===2&&g?.ready&&g.nativeActors===2?g:null;},'guest installed and ready');
    requireTrue(ready.installedRevision>=0,'BASELINE_INSTALL_REQUIRED');
    const install=ready.events.findIndex(value=>value.startsWith('baseline-installed:')),
      ack=ready.events.findIndex(value=>value.startsWith('baseline-acknowledged:'));
    requireTrue(install>=0&&ack>install,'BASELINE_ACK_ORDER');
    requireTrue(new Set(ready.snapshot.Participants.map(p=>p.Actor.PlayerId)).size===2&&new Set(ready.snapshot.Participants.map(p=>p.Actor.ActorId)).size===2&&new Set(ready.snapshot.Participants.map(p=>p.BindingId)).size===2,'DISTINCT_BINDINGS');
    requireTrue(host.pid!==guest.pid&&ready.pid===guest.pid,'REAL_PROCESS_IDENTITY');
    const before=ready.inputEvents,{from,hostFrom}=holdStart(ready,guest.profile,host.profile);await key(guest,context,deadline,68,true);
    const agreement=await waitFor(peers,deadline,()=>coherent(peers,context,from),'guest movement at both peers');
    const holds=frames(guest).filter(row=>row.direction===1&&row.polledRight===true&&row.inputEvents>before);
    requireTrue(holds.length>=3,'SYNTHETIC_HOLD_MUST_SURVIVE_NATIVE_POLL');
    await key(guest,context,deadline,68,false);
    await waitFor(peers,deadline,()=>{const row=frames(guest).at(-1);return row?.direction===0&&row.polledRight===false;},'native release');
    requireTrue(actor(agreement.host,host.profile)?.PositionSubunits===hostFrom,'HOST_UNAUTHORIZED_MOVEMENT');
    result={id:item.id,status:'pass',nonce:context.nonce,input:context.input,tool:context.tool,platform:context.platform,
      port,peers:peers.map(peer=>({role:peer.role,pid:peer.pid,profile:peer.profile})),agreement,
      provenance:'synthetic-native-ParseInputEvent',noRenderedOrPhysicalInputCredit:true};
    fs.writeFileSync(path.join(context.directory,'network.tracer.agreement.json'),JSON.stringify({...result,status:'observation-pending-teardown'},null,2),{flag:'wx'});
    await stop(guest,context,deadline);await stop(host,context,deadline);
    while(peers.some(peer=>!peer.exit)&&Date.now()<deadline)await delay(25);
    for(const peer of peers)requireTrue(peer.exit?.code===0&&!peer.exit.signal,'CLEAN_EXIT '+peer.role+' '+JSON.stringify(peer.exit));
  }catch(failure){error=failure;}
  finally{for(const peer of peers){try{await cleanup(peer);}catch(failure){error??=failure;}}if(unlock)unlock();}
  for(const peer of peers)if(/(?:SCRIPT ERROR:|ERROR:|Unhandled exception|FATAL)/.test(peer.output))error??=new Error('NATIVE_ERROR_LOG '+peer.role+' '+peer.output.slice(0,1600));
  if(error)throw error;
  requireTrue(Date.now()-started<=60000,'SUBJECT_DEADLINE');
  return {...result,durationMilliseconds:Date.now()-started,cleanup:'two owned children exited zero'};
}

async function discoveryProfile(context,item){
  const started=Date.now(),deadline=started+60000,peers=[];let unlock,result,error;
  try{
    unlock=acquireLock(context.root,context.nonce);const port=await allocatePort();
    const host=launch(context,'discovery-host',port);peers.push(host);
    await waitFor(peers,deadline,()=>frames(host).length>1,'host menu');
    await input(host,context,deadline,{action:'regression-browser'});
    await startGame(host,context,deadline,{hosted:true,peers});
    await waitFor(peers,deadline,()=>frames(host).at(-1)?.ready,'host ready');
    const original=launch(context,'profile-before-restart',port);peers.push(original);
    await waitFor(peers,deadline,()=>frames(original).at(-1)?.profile?.PlayerId===original.profile,'original persisted profile');
    const profileRoot=original.profileRoot,profile=original.profile;
    await stop(original,context,deadline);
    while(!original.exit&&Date.now()<deadline)await delay(25);
    requireTrue(original.exit?.code===0,'RESTART_ORIGINAL_EXIT');original.expectedTermination=true;
    const guest=launch(context,'profile-after-restart',port,profileRoot);peers.push(guest);
    await waitFor(peers,deadline,()=>frames(guest).at(-1)?.profile?.PlayerId===profile,'restarted exact profile');
    requireTrue(require('./evidence.cjs').inTurn([original,guest].map(require('./terminal.cjs').span))&&guest.profile===profile,'ACTUAL_PROFILE_RESTART');
    await activate(guest,context,deadline,'Menu/Join');
    const selected=await waitFor(peers,deadline,()=>{
      const h=frames(host).at(-1),g=frames(guest).at(-1);
      const index=g?.discoveryRows?.findIndex(row=>row.SessionId===h?.snapshot?.SessionId);
      return index>=0?{index,row:g.discoveryRows[index]}:null;
    },'ordinary multicast browser row');
    requireTrue(selected.row.Port===port&&selected.row.Address,'SENDER_DERIVED_DISCOVERY_ENDPOINT');
    await activate(guest,context,deadline,'Browser/Scroll/Rows/Session'+selected.index);
    await pressJoin(guest,context,deadline,{peers,control:'Browser/Footer/JoinSession'});
    const ready=await waitFor(peers,deadline,()=>{
      const row=frames(guest).at(-1);return row?.ready&&row.nativeActors===2?row:null;
    },'discovered ordinary join ready');
    requireTrue(ready.playerId===profile&&ready.snapshot.Participants.some(row=>row.Actor.PlayerId===profile),'PERSISTED_PROFILE_OWNS_READY_ACTOR');
    result={id:item.id,status:'pass',nonce:context.nonce,input:context.input,tool:context.tool,platform:context.platform,
      peers:peers.map(peer=>({role:peer.role,pid:peer.pid,profile:peer.profile,profileRoot:peer.profileRoot})),selected,ready,
      provenance:'synthetic-native-ParseInputEvent',noRenderedOrPhysicalInputCredit:true};
    await stop(guest,context,deadline);await stop(host,context,deadline);
    while(peers.some(peer=>!peer.exit)&&Date.now()<deadline)await delay(25);
    for(const peer of peers)requireTrue(peer.exit?.code===0,'CLEAN_EXIT '+peer.role);
  }catch(failure){error=failure;}
  finally{for(const peer of peers){try{await cleanup(peer);}catch(failure){error??=failure;}}if(unlock)unlock();}
  for(const peer of peers)if(/(?:SCRIPT ERROR:|ERROR:|Unhandled exception|FATAL)/.test(peer.output))error??=new Error('NATIVE_ERROR_LOG '+peer.role+' '+peer.output.slice(0,1600));
  if(error)throw error;
  return {...result,durationMilliseconds:Date.now()-started,cleanup:'three owned children exited zero; same ordinary profile root retained'};
}
// A guest is ready a moment before its world shows. Until then the loading screen has the keys, and Escape cancels.
const inRun=row=>row?.ready===true&&(row.persistence?.Join?.Progress??'None')==='None';
// What a frame after the press shows: the loading screen, the run, or why the attempt ended.
const joinShown=row=>row.persistence?.Screen==='Joining'||inRun(row)||(row.persistence?.End?.Reason||'None')!=='None';
// Presses a button that joins and waits until the loading screen covers the LAN screen or the attempt is over, so that
// no later press lands on a control behind it. The start of an attempt clears the reason of the one before.
async function pressJoin(peer,context,deadline,{control='Browser/JoinAddress',peers=[peer]}={}){
  await activate(peer,context,deadline,control);
  const pressed=lastFrame(peer).frame;
  return waitFor(peers,deadline,()=>{const row=lastFrame(peer);return row.frame>pressed&&joinShown(row)?row:null;},
    'the loading screen or the end of the join '+peer.role);
}
async function joinPeer(context,peers,deadline,role,port){
  const peer=launch(context,role,port);peers.push(peer);
  await waitFor(peers,deadline,()=>frames(peer).length>1,role+' main scene');
  await activate(peer,context,deadline,'Menu/Join');
  await input(peer,context,deadline,{action:'address',address:'127.0.0.1:'+port});
  return peer;
}
function matchingRoster(peers,count){
  const rows=peers.map(peer=>frames(peer));
  const histories=rows.map(history=>new Map(history.filter(row=>row.ready&&row.snapshot?.Participants.length===count
    &&row.snapshot.Participants.every(p=>p.Ready)).map(row=>[row.snapshot.Revision,row])));
  for(const [revision,first] of [...histories[0]].reverse()){
    const matches=histories.map(history=>history.get(revision));
    if(matches.every(row=>row&&JSON.stringify(row.snapshot)===JSON.stringify(first.snapshot)))return matches;
  }
  return null;
}
async function fourPeer(context,item){
  const started=Date.now(),deadline=started+60000,peers=[];let unlock,result,error;
  try{
    unlock=acquireLock(context.root,context.nonce);const port=await allocatePort();
    const host=launch(context,'four-host',port);peers.push(host);
    await waitFor(peers,deadline,()=>frames(host).length>1,'host scene');
    await startGame(host,context,deadline,{hosted:true,peers});
    await waitFor(peers,deadline,()=>frames(host).at(-1)?.ready,'host ready');
    await key(host,context,deadline,68,true);
    const initial=actor(frames(host).at(-1),host.profile).PositionSubunits;
    for(let index=1;index<=2;index++){
      const guest=await joinPeer(context,peers,deadline,'four-guest'+index,port);
      await pressJoin(guest,context,deadline,{peers});
      await waitFor(peers,deadline,()=>inRun(frames(guest).at(-1)),'guest '+index+' ready');
      requireTrue(actor(frames(host).at(-1),host.profile).PositionSubunits>initial,'HOST_MOVES_DURING_JOIN');
    }
    const challengers=[];
    for(let index=1;index<=2;index++)challengers.push(await joinPeer(context,peers,deadline,'challenger'+index,port));
    await Promise.all(challengers.map(peer=>pressJoin(peer,context,deadline,{peers})));
    await waitFor(peers,deadline,()=>challengers.filter(peer=>frames(peer).at(-1)?.ready).length===1
      &&challengers.filter(peer=>frames(peer).some(row=>row.error==='Full')).length===1,'last-slot race');
    const winner=challengers.find(peer=>frames(peer).at(-1)?.ready);
    const admitted=[...peers.slice(0,3),winner];
    await key(host,context,deadline,68,false);
    const agreement=await waitFor(peers,deadline,()=>matchingRoster(admitted,4),'complete four-peer agreement');
    const roster=agreement[0].snapshot.Participants;
    for(const field of [p=>p.BindingId,p=>p.Actor.ActorId,p=>p.Actor.PlayerId,p=>p.Slot])
      requireTrue(new Set(roster.map(field)).size===4,'FOUR_DISTINCT_OWNERS');
    requireTrue(new Set(peers.map(peer=>peer.pid)).size===5,'FIVE_REAL_PROCESSES');
    requireTrue(frames(host).every(row=>!row.snapshot||row.snapshot.Participants.length<=4),'CAPACITY_NEVER_EXCEEDED');
    result={id:item.id,status:'pass',nonce:context.nonce,input:context.input,tool:context.tool,platform:context.platform,
      port,peers:peers.map(peer=>({role:peer.role,pid:peer.pid,profile:peer.profile})),agreement,
      noRenderedOrPhysicalInputCredit:true,simultaneousFinalSlot:true};
    for(const peer of peers.slice().reverse())await stop(peer,context,deadline);
    while(peers.some(peer=>!peer.exit)&&Date.now()<deadline)await delay(25);
    for(const peer of peers)requireTrue(peer.exit?.code===0&&!peer.exit.signal,'CLEAN_EXIT '+peer.role);
  }catch(failure){error=failure;}
  finally{for(const peer of peers){try{await cleanup(peer);}catch(failure){error??=failure;}}if(unlock)unlock();}
  for(const peer of peers)if(/(?:SCRIPT ERROR:|ERROR:|Unhandled exception|FATAL)/.test(peer.output))
    error??=new Error('NATIVE_ERROR_LOG '+peer.role+' '+peer.output.slice(0,1600));
  if(error)throw error;
  requireTrue(Date.now()-started<=60000,'SUBJECT_DEADLINE');
  return {...result,durationMilliseconds:Date.now()-started,cleanup:'five owned children exited zero'};
}
// The role whose loss the last shown confirmation named.
function menuRole(peer){return frames(peer).findLast(row=>row.runMenu?.Page==='Leave')?.runMenu.Role;}
async function joinAgain(peer,context,deadline,port){
  await activate(peer,context,deadline,'Menu/Join');
  await input(peer,context,deadline,{action:'address',address:'127.0.0.1:'+port});
  await pressJoin(peer,context,deadline);
}
async function terminateOwned(peer){
  await require('./terminal.cjs').terminateExpected(peer,'network.lifecycle','Deliberate owned peer loss');
}
async function readyCount(peers,deadline,host,count){
  return waitFor(peers.filter(peer=>!peer.expectedTermination),deadline,()=>{
    const row=frames(host).at(-1);return row?.snapshot?.Participants.length===count
      &&row.snapshot.Participants.every(p=>p.Ready)?row:null;
  },'ready count '+count);
}
async function lifecycleSubject(context,peers,deadline,port){
  const host=peers[0];const guests=[];
  for(let index=1;index<=2;index++){
    const guest=await joinPeer(context,peers,deadline,'life-guest'+index,port);guests.push(guest);
    await pressJoin(guest,context,deadline,{peers});
    await waitFor(peers,deadline,()=>inRun(frames(guest).at(-1)),'lifecycle guest ready');
  }
  await readyCount(peers,deadline,host,3);
  const firstSession=frames(host).at(-1).snapshot.SessionId;
  const firstGuest=actor(frames(host).at(-1),guests[0].profile);
  const survivor=actor(frames(host).at(-1),guests[1].profile);
  const guestLeftAt=await leave(guests[0],context,deadline);
  requireTrue(menuRole(guests[0])==='Guest','GUEST_CONFIRMS_LEAVING_THE_SESSION');
  const departed=await readyCount(peers,deadline,host,2);
  const guestLeaveMilliseconds=Date.now()-guestLeftAt;
  requireTrue(guestLeaveMilliseconds<1000,'GRACEFUL_GUEST_DEPARTURE_MUST_NOT_WAIT_FOR_LOSS_TIMEOUT');
  await waitFor(peers,deadline,()=>[host,guests[1]].every(peer=>frames(peer).at(-1)?.nativeActors===2),
    'departed placeholder removed on remaining peers');
  requireTrue(actor(departed,guests[1].profile).PositionSubunits===survivor.PositionSubunits,'SURVIVOR_PRESERVED');
  await joinAgain(guests[0],context,deadline,port);
  const replaced=await readyCount(peers,deadline,host,3);
  const secondGuest=actor(replaced,guests[0].profile);
  requireTrue(secondGuest.ActorId!==firstGuest.ActorId,'FRESH_REPLACEMENT_ACTOR');
  requireTrue(replaced.snapshot.Participants.find(p=>p.Actor.PlayerId===guests[0].profile).Slot===2,'SLOT_REUSED');
  const lostAt=Date.now();await terminateOwned(guests[0]);
  await readyCount(peers,deadline,host,2);
  const guestLossMilliseconds=Date.now()-lostAt;
  requireTrue(guestLossMilliseconds>=9000&&guestLossMilliseconds<13000,'GUEST_RESPONSE_LOSS_BOUND');
  const replacement=await joinPeer(context,peers,deadline,'life-replacement',port);
  await pressJoin(replacement,context,deadline);
  await readyCount(peers,deadline,host,3);
  const active=[host,guests[1],replacement];
  await leave(host,context,deadline);
  requireTrue(menuRole(host)==='Host','HOST_CONFIRMS_ENDING_THE_SESSION');
  await waitFor(active,deadline,()=>active.slice(1).every(peer=>frames(peer).at(-1)?.error==='HostEnded'),
    'graceful host-ended feedback');
  requireTrue(active.slice(1).every(peer=>frames(peer).at(-1)?.nativeActors===0),'END_REMOVES_PROJECTION');
  await waitFor(active,deadline,()=>frames(host).at(-1)?.nowMilliseconds-frames(host).find(row=>
    row.snapshot?.SessionId===firstSession)?.nowMilliseconds>1000,'host drain');
  await delay(300);
  await startGame(host,context,deadline,{hosted:true,peers:active});
  await waitFor(active,deadline,()=>frames(host).at(-1)?.ready,'fresh host');
  const secondSession=frames(host).at(-1).snapshot.SessionId;
  requireTrue(secondSession!==firstSession,'FRESH_SESSION_ID');
  for(const guest of active.slice(1)){
    await joinAgain(guest,context,deadline,port);
    await waitFor(active,deadline,()=>inRun(frames(guest).at(-1)),'rehost guest');
  }
  await readyCount(active,deadline,host,3);
  const hostLostAt=Date.now();await terminateOwned(host);
  await waitFor(active.slice(1),deadline,()=>active.slice(1).every(peer=>
    frames(peer).at(-1)?.error==='HostLost'),'unexpected host-lost feedback');
  const hostLossMilliseconds=Date.now()-hostLostAt;
  requireTrue(hostLossMilliseconds>=9000&&hostLossMilliseconds<13000,'HOST_RESPONSE_LOSS_BOUND');
  for(const guest of active.slice(1)){
    requireTrue(frames(guest).at(-1).nativeActors===0,'LOSS_REMOVES_PROJECTION');
    await startGame(guest,context,deadline,{peers:active.slice(1)});
    await waitFor(active.slice(1),deadline,()=>frames(guest).at(-1)?.ready,'usable solo after loss');
    requireTrue(actor(frames(guest).at(-1),guest.profile).PositionSubunits===-8000,'FRESH_INPUT_AFTER_RETURN');
  }
  return {firstSession,secondSession,firstGuest,secondGuest,guestLeaveMilliseconds,guestLossMilliseconds,hostLossMilliseconds,
    outcomes:['graceful guest leave','same-profile replacement','guest loss','fresh replacement',
      'graceful host end','fresh rehost','host loss','usable solo controls']};
}
async function lifetime(context,item){
  const started=Date.now(),deadline=started+60000,peers=[];let unlock,result,error;
  try{
    unlock=acquireLock(context.root,context.nonce);const port=await allocatePort();
    const host=launch(context,item.id==='network.idle-poll'?'idle-host':'life-host',port);peers.push(host);
    await waitFor(peers,deadline,()=>frames(host).length>1,'main scene');
    await startGame(host,context,deadline,{hosted:true,peers});
    await waitFor(peers,deadline,()=>frames(host).at(-1)?.ready,'host ready');
    let observations;
    if(item.id==='network.idle-poll'){
      const window=await waitFor(peers,deadline,()=>idleWindow(frames(host)),'two seconds idle ENet');
      observations={...window,actualProvider:'pinned ENetMultiplayerPeer'};
    }else observations=await lifecycleSubject(context,peers,deadline,port);
    result={id:item.id,status:'pass',nonce:context.nonce,input:context.input,tool:context.tool,platform:context.platform,
      port,observations,peers:peers.map(peer=>({role:peer.role,pid:peer.pid,profile:peer.profile,
        expectedTermination:peer.expectedTermination??false})),noRenderedOrPhysicalInputCredit:true};
    for(const peer of peers.filter(peer=>!peer.expectedTermination))await stop(peer,context,deadline);
    while(peers.some(peer=>!peer.exit)&&Date.now()<deadline)await delay(25);
    for(const peer of peers.filter(peer=>!peer.expectedTermination))
      requireTrue(peer.exit?.code===0&&!peer.exit.signal,'CLEAN_EXIT '+peer.role);
  }catch(failure){error=failure;}
  finally{for(const peer of peers){try{await cleanup(peer);}catch(failure){error??=failure;}}if(unlock)unlock();}
  for(const peer of peers)if(/(?:SCRIPT ERROR:|ERROR:|Unhandled exception|FATAL)/.test(peer.output))
    error??=new Error('NATIVE_ERROR_LOG '+peer.role+' '+peer.output.slice(0,1600));
  if(error)throw error;
  requireTrue(Date.now()-started<=60000,'SUBJECT_DEADLINE');
  return {...result,durationMilliseconds:Date.now()-started,cleanup:'all invocation-owned children exited'};
}
async function observed(context,item){
  const directory=path.join(context.directory,item.id);fs.mkdirSync(directory);
  const subject={...context,directory,runRoot:context.directory};
  const project=await prepareProject(subject);
  const result=await tracer({...subject,project},item);
  const evidence=require('./evidence.cjs');
  const ref=file=>({path:path.relative(context.directory,file),sha256:evidence.hash(fs.readFileSync(file))});
  return {...result,revision:context.revision,osFingerprint:context.osFingerprint,peers:result.peers.map(peer=>({...peer,
    launch:ref(path.join(directory,peer.role,'launch.json')),log:ref(path.join(directory,peer.role,'console.log')),
    terminal:ref(path.join(directory,peer.role,'terminal.json')),
    frames:ref(path.join(directory,peer.role,'frames.ndjson'))}))};
}
module.exports={WINDOW_SLOTS,WINDOW_DESKTOP,windowSlot,windowPosition,windowSize,requireSizeAlone,slotBounds,requireSlotsFit,claimWindowSlot,tracer,observed,frames,coherent,holdStart,idleWindow,allocatePort,launch,waitFor,input,key,activate,actor,cleanup,leave,stop,
  matchingRoster,prepareProject,copyProject,startGame,inRun,joinShown,pressJoin};

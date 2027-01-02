'use strict';
// Ordinary menu/native-input scenarios. Importing this module never launches a process or sends input.
const fs=require('node:fs'),path=require('node:path'),e=require('./evidence.cjs'),net=require('./network.cjs'),r=require('./rendered.cjs');
const {WINDOWS_KEYS,leaveRun}=require('../gameplay-checks/run-menu.cjs');
const {startRun}=require('./run-start.cjs');
const {acquireLock}=require('../gameplay-checks/check.cjs');
const delay=ms=>new Promise(resolve=>setTimeout(resolve,ms));
const latest=peer=>r.draws(peer).at(-1);
function participant(peer,profile=peer.profile){return latest(peer)?.snapshot?.Participants.find(row=>row.Actor.PlayerId===profile);}
async function focus(input,peer){return require('./foreground.cjs').run(()=>input.send(peer,{action:'focus',method:'physical-SendInput'}));}
async function tap(input,peer,key){return require('./foreground.cjs').run(async()=>{await input.send(peer,{action:'key',method:'physical-SendInput',key,pressed:true});await delay(30);return input.send(peer,{action:'key',method:'physical-SendInput',key,pressed:false});});}
async function click(input,peer,control,expectedSession=null){
  return require('./foreground.cjs').run(async()=>{
  await focus(input,peer);const node=latest(peer)?.controls.find(row=>row.path===control);
  e.requireTrue(node?.visible,'CONTROL_NOT_VISIBLE '+peer.role+'/'+control);
  if(expectedSession!==null)e.requireTrue(node.session===expectedSession,'CONTROL_SESSION_CHANGED '+control);
  if(control.startsWith('Browser/Scroll/Rows/'))e.requireTrue(insideScroll(node,latest(peer).controls.find(row=>row.path==='Browser/Scroll')),'CONTROL_CLIPPED '+control);
  if(control==='Menu/Quit')require('./terminal.cjs').requestQuit(peer);
  await input.send(peer,{action:'click',method:'physical-SendInput',x:Math.round(node.x),y:Math.round(node.y)});await delay(60);
  });
}
function insideScroll(node,clip){return clip&&node.x>=clip.x-clip.width/2&&node.x<=clip.x+clip.width/2&&
  node.y-node.height/2>=clip.y-clip.height/2&&node.y+node.height/2<=clip.y+clip.height/2;}
async function focusSession(input,peer,session){
  await focus(input,peer);
  for(let index=0;index<40;index++){
    const state=latest(peer),row=state.controls.find(control=>control.session===session&&control.focused);
    if(row){const target=await r.until([peer],()=>{const controls=latest(peer).controls,current=controls.find(control=>control.session===session&&control.focused);
      return current&&insideScroll(current,controls.find(control=>control.path==='Browser/Scroll'))?current:null;},'focused row scrolled into view');return target.path;}
    await tap(input,peer,9);await delay(35);
  }throw new Error('SESSION_KEYBOARD_FOCUS '+session);
}
async function text(input,peer,control,value){
  return require('./foreground.cjs').run(async()=>{
  await click(input,peer,control);await input.send(peer,{action:'key',method:'physical-SendInput',key:17,pressed:true});
  await tap(input,peer,65);await input.send(peer,{action:'key',method:'physical-SendInput',key:17,pressed:false});
  await tap(input,peer,8);
  await r.until([peer],()=>latest(peer)?.controls.find(row=>row.path===control)?.text==='','native clear '+control);
  await input.send(peer,{action:'text',method:'physical-SendInput',text:value});
  await r.until([peer],()=>latest(peer)?.controls.find(row=>row.path===control)?.text===value,'native text '+control);
  });
}
// The way to the main menu from what a draw shows. A guest that is still joining has a snapshot already, and Escape cancels
// its join. So the loading screen comes before the run. A start that failed leaves the settings of the new run open.
const ways=['Joining/Cancel','run','Setup/Back','Browser/Footer/Back'];
const wayOut=draw=>ways.find(way=>way==='run'?draw?.snapshot:draw?.controls.find(row=>row.path===way)?.visible)??null;
async function menu(input,peer){
  const way=wayOut(latest(peer));
  if(way==='run'){await focus(input,peer);await leaveRun({keys:WINDOWS_KEYS,tap:code=>tap(input,peer,code),
    seen:(reached,description)=>r.until([peer],()=>reached(latest(peer)?.input.runMenu),description+' '+peer.role)});}
  else if(way)await click(input,peer,way);
  await r.until([peer],()=>!latest(peer)?.snapshot&&latest(peer)?.controls.find(row=>row.path==='Menu/Host')?.visible,'ordinary menu');
}
// Starts a run from the main menu through the shared start step.
async function start(input,peer,options={}){
  return startRun({activate:control=>click(input,peer,control),record:()=>latest(peer)?.input,
    wait:(check,name)=>r.until([peer],check,name+' '+peer.role)},options);
}
async function host(input,peer){await menu(input,peer);await start(input,peer,{hosted:true});await r.until([peer],()=>latest(peer)?.input.ready,'ordinary host ready');}
async function browse(input,peer){await menu(input,peer);await click(input,peer,'Menu/Join');await r.until([peer],()=>latest(peer)?.controls.find(row=>row.path==='Browser/Address')?.visible,'ordinary browser');}
async function join(input,peer,port){
  await browse(input,peer);await text(input,peer,'Browser/Address','127.0.0.1:'+port);await click(input,peer,'Browser/JoinAddress');
  // A refused join only times out here, so the deadline names the refusal the peer shows (backlog 999.14).
  await r.until([peer],()=>net.inRun(latest(peer)?.input),'ordinary manual join '+peer.role).catch(error=>{
    if(/^RENDERED_DEADLINE/.test(error.message))error.message+=' error='+JSON.stringify(latest(peer)?.input.error??null);
    throw error;
  });
}
async function roster(peers,count){
  await r.until(peers,()=>peers.every(peer=>latest(peer)?.snapshot?.Participants.filter(row=>row.Ready).length===count&&latest(peer)?.actors.length===count),'complete ready roster '+count);
  const state=latest(peers[0]).snapshot;
  e.requireTrue(new Set(state.Participants.map(row=>row.Actor.ActorId)).size===count&&new Set(state.Participants.map(row=>row.BindingId)).size===count,'ROSTER_DISTINCT');
}
// Re-forms the whole participant set: a host and one guest on the development PC, four in the Phase 11 variants (D-49).
async function reform(state){
  for(const peer of state.peers.filter(peer=>peer!==state.host&&!peer.exit))await menu(state.input,peer);
  await menu(state.input,state.host);await delay(300);await host(state.input,state.host);
  for(const peer of state.peers.filter(peer=>peer!==state.host&&!peer.exit))await join(state.input,peer,state.port);
  await roster(state.peers,state.peers.length);
}
async function create(context,group,roles,launches,retained={}){
  const directory=path.join(context.directory,group);fs.mkdirSync(directory,{recursive:true});
  const local={...context,directory,runRoot:context.runRoot??context.directory,rendered:true},port=await net.allocatePort();
  const peers=[];let input;
  try{
    for(const role of roles){const peer=net.launch(local,role,port,retained[role]);peers.push(peer);
      launches.push({group,role:peer.role,pid:peer.pid,profile:peer.profile,port,reason:'Shared '+group+' scenario process set',directory:path.relative(context.directory,peer.directory)});}
    await r.until(peers,()=>peers.every(peer=>latest(peer)?.controls.length),'first completed draws');
    input=r.driver(local,peers);await input.start();for(const peer of peers)peer.driver=input;
    return {context:local,outer:context,group,port,peers,host:peers[0],browser:peers.at(-1),input,extra:[],drivers:[],allDrivers:[input],launches};
  }catch(error){if(input)try{await input.close();}catch{}for(const peer of peers)try{await net.cleanup(peer);}catch{}throw error;}
}
// cover names the role whose window slot this peer may share when all four slots are in use: a peer that the case
// does not drive while this one lives (net.claimWindowSlot). Retire the challenger before that role is driven again.
async function extra(state,role,profileRoot=null,reason='specified challenger',ownedPort=null,cover=null){
  let context=state.context;
  if(fs.existsSync(path.join(context.directory,role))){const directory=path.join(context.directory,'additional-'+state.extra.length);fs.mkdirSync(directory);context={...context,directory};}
  if(cover!==null){const covered=[...state.peers,...state.extra].find(peer=>peer.role===cover&&!peer.exit);
    e.requireTrue(Number.isInteger(covered?.windowSlot),'WINDOW_COVER_ROLE '+cover);context={...context,coverSlot:covered.windowSlot};}
  const port=ownedPort??state.port,peer=net.launch(context,role,port,profileRoot);state.extra.push(peer);
  state.launches.push({group:state.group,role,pid:peer.pid,profile:peer.profile,port,reason,directory:path.relative(state.outer.directory,peer.directory)});
  await r.until([peer],()=>latest(peer)?.controls.length,'additional completed draw');
  const input=r.driver(state.context,[peer]);peer.driver=input;state.drivers.push(input);state.allDrivers.push(input);await input.start();return {peer,input};
}
// Quits a finished challenger through its own menu, so its window no longer covers the peer whose slot it shared.
async function retire(value){
  if(value.peer.exit)return;
  await menu(value.input,value.peer);
  const exited=new Promise(resolve=>value.peer.child.once('exit',resolve));
  await click(value.input,value.peer,'Menu/Quit');await Promise.race([exited,delay(5000)]);
  e.requireTrue(value.peer.exit?.code===0,'CHALLENGER_EXIT '+value.peer.role+' '+JSON.stringify(value.peer.exit));
}
async function take(state,item,peers=state.peers){
  const observations=[];
  for(const role of item.roles){
    const peer=peers.find(row=>row.role===role);e.requireTrue(peer&&!peer.exit,'REQUIRED_PEER_LOST '+role);
    const picture=await r.capture(state.outer,peer,item.id.replace('rendered.','')+'-scene');picture.image.checkpoint='scene';picture.image.screen=item.screen??'game';
    const sample=picture.state,own=sample.snapshot?.Participants.find(row=>row.BindingId===sample.bindingId);
    observations.push({role,pid:peer.pid,profile:peer.profile,session:sample.snapshot?.SessionId??null,
      actor:own?.Actor.ActorId??null,binding:sample.bindingId??null,minimumRevision:sample.snapshot?.Revision??0,
      images:[picture.image],_peer:peer});
  }return observations;
}
async function checkpoint(state,peer,name,screen){
  // The loading screen can still cover the LAN screen for a moment, and its draw has no snapshot either.
  if(e.outside[screen])await r.until([peer],()=>e.outside[screen].includes(latest(peer)?.input.persistence?.Screen),'screen of the picture '+name+' '+peer.role);
  const picture=await r.capture(state.outer,peer,name);picture.image.checkpoint=name;picture.image.screen=screen;
  const own=picture.state.snapshot?.Participants.find(row=>row.BindingId===picture.state.bindingId);
  if(own)picture.image.subject={session:picture.state.snapshot.SessionId,actor:own.Actor.ActorId,binding:own.BindingId,minimumRevision:picture.state.snapshot.Revision};
  return picture.image;
}
// The picture of an attempt that no host answers. The loading screen covers the LAN screen in it.
async function joining(state,peer){
  await r.until([peer],()=>latest(peer)?.input.persistence?.Screen==='Joining','loading screen '+peer.role);
  return checkpoint(state,peer,'pending','joining');
}
// A Phase 11 four-player form runs its base case's steps with its own roles, hosts, images and screens (D-49).
const dispatched=item=>({...item,id:require('./catalog.cjs').caseOf(item)});
async function g2(state,catalogItem){
  const item=dispatched(catalogItem),browser=state.browser,input=state.input;
  const images=[];
  if(item.id!=='rendered.browser'&&!latest(state.host)?.snapshot)await host(input,state.host);
  if(item.id==='rendered.entry'){
    await browse(input,browser);await text(input,browser,'Browser/Address','127.0.0.1:'+await net.allocatePort());
    await click(input,browser,'Browser/JoinAddress');images.push(await joining(state,browser));
    await click(input,browser,'Joining/Cancel');images.push(await checkpoint(state,browser,'cancelled','browser'));
    await menu(input,browser);await browse(input,browser);
    e.requireTrue(!latest(browser).snapshot&&latest(browser).input.nativeActors===0,'CANCEL_LEAK');
  }else if(item.id==='rendered.browser'){
    // The development PC discovers the one discovery host (D-49). The Phase 11 variant adds three equally named hosts
    // for same-label session identity and scrolling overflow (fourPlayerVariant.hosts 4).
    const hosts=item.hosts??1;
    await menu(input,state.host);await browse(input,browser);await click(input,browser,'Browser/Refresh');
    await r.until([browser],()=>latest(browser).input.discoveryRows.length===0,'empty real browser',6000);
    images.push(await checkpoint(state,browser,'empty','browser'));
    const longName='Étoile 雪 🌙 '+ 'Long camp name '.repeat(30);
    await text(input,state.host,'Menu/Name',longName);await tap(input,state.host,13);await host(input,state.host);
    for(let index=2;index<=hosts;index++){
      const additional=await extra(state,'browser-host'+index,null,'Four real equally named hosts provide Unicode, same-label session identity and scrolling overflow',await net.allocatePort(),
        index===4?'browser-host2':null);
      await text(additional.input,additional.peer,'Menu/Name',longName);await tap(additional.input,additional.peer,13);await host(additional.input,additional.peer);
    }
    await browse(input,browser);
    await r.until([browser],()=>latest(browser).input.discoveryRows.length>=hosts,hosts>1?'actual discovery and overflow':'actual discovery');
    await click(input,browser,'Browser/Refresh');
    const rows=await r.until([browser],()=>latest(browser).input.discoveryRows.length?latest(browser).input.discoveryRows:null,'refreshed rows');
    e.requireTrue(new Set(rows.map(row=>row.SessionId)).size===rows.length,'DISCOVERY_DUPLICATE');
    if(hosts>1)e.requireTrue(rows.length>=hosts&&new Set(rows.map(row=>row.SessionName)).size<rows.length&&rows.some(row=>row.SessionName.includes('雪')),'EQUAL_UNICODE_DISTINCT_SESSIONS');
    else e.requireTrue(rows.some(row=>row.SessionId===latest(state.host).snapshot.SessionId&&row.SessionName.includes('雪')),'UNICODE_DISCOVERED_SESSION');
    const index=rows.findIndex(row=>row.SessionId===latest(state.host).snapshot.SessionId);e.requireTrue(index>=0,'HOST_ROW');
    images.push(await checkpoint(state,browser,'populated','browser'));
    const selected=await focusSession(input,browser,rows[index].SessionId);
    await click(input,browser,selected,rows[index].SessionId);
    await r.until([browser],()=>latest(browser).controls.some(control=>control.session===rows[index].SessionId&&control.focused),'clicked exact discovered session');
    images.push(await checkpoint(state,browser,'focused-detail','browser'));
    await click(input,browser,'Browser/Footer/JoinSession');await roster([state.host,browser],2);
    // The host refuses a profile it still lists (the reason Connected), and it drops a leaver
    // on its bye or after 10 s of silence; the rejoin waits for the host's own roster (backlog 999.14).
    await menu(input,browser);await roster([state.host],1);await join(input,browser,state.port);images.push(await checkpoint(state,browser,'manual-ready','game'));
    await menu(input,browser);await browse(input,browser);
  }else if(item.id==='rendered.join-errors'){
    await browse(input,browser);
    for(const [value,name] of [['','invalid-empty'],['bad-address','invalid-malformed'],['127.0.0.1:0','invalid-port']]){
      await text(input,browser,'Browser/Address',value);await click(input,browser,'Browser/JoinAddress');
      e.requireTrue(!latest(browser).snapshot&&!latest(browser).input.ready,'INVALID_ADDRESS_READY');
      images.push(await checkpoint(state,browser,name,'browser'));
    }
    await text(input,browser,'Browser/Address','127.0.0.1:'+await net.allocatePort());
    const started=r.now();await click(input,browser,'Browser/JoinAddress');images.push(await joining(state,browser));
    await r.until([browser],()=>latest(browser)?.input.error==='Timeout'&&!latest(browser)?.input.ready,'unreachable timeout',33000);
    e.requireTrue(r.now()-started<=33000000000n,'JOIN_TIMEOUT_BOUND');images.push(await checkpoint(state,browser,'timeout','browser'));await menu(input,browser);await browse(input,browser);
  }else if(item.id==='rendered.profiles'){
    await menu(input,browser);const original=latest(browser).input.profile.PlayerId;
    const unicode='Étoile 雪 🌙 '+ 'Long profile '.repeat(35);await text(input,browser,'Menu/Name',unicode);await tap(input,browser,13);
    await r.until([browser],()=>latest(browser).input.profile.DisplayName===unicode,'persist full Unicode name');
    images.push(await checkpoint(state,browser,'unicode','menu'));
    await click(input,browser,'Menu/NewProfile');e.requireTrue(latest(browser).input.profile.PlayerId!==original,'NEW_PROFILE_ID');
    await text(input,browser,'Menu/Name',unicode);await tap(input,browser,13);
    await click(input,browser,'Menu/Profiles');
    await r.until([browser],()=>latest(browser).controls.find(control=>control.path==='Menu/Profiles')?.popupVisible,'native profile popup');
    for(let attempts=0;attempts<8;attempts++){
      const popup=latest(browser).controls.find(control=>control.path==='Menu/Profiles');
      e.requireTrue(popup?.popupVisible,'PROFILE_POPUP_CLOSED_BEFORE_SELECTION');
      if(popup.popupFocusedIndex===0)break;
      const before=popup.popupFocusedIndex;await tap(input,browser,before<0?40:38);
      await r.until([browser],()=>latest(browser).controls.find(control=>control.path==='Menu/Profiles')?.popupFocusedIndex!==before,'native profile highlight change');
    }
    e.requireTrue(latest(browser).controls.find(control=>control.path==='Menu/Profiles')?.popupFocusedIndex===0,'PROFILE_ORIGINAL_NOT_HIGHLIGHTED');
    await tap(input,browser,13);
    await r.until([browser],()=>latest(browser).input.profile.PlayerId===original,'select persisted original');
    images.push(await checkpoint(state,browser,'equal-name','menu'));
    const originalEvidence=(await take(state,{...item,roles:['browser']},[browser]))[0];originalEvidence.images.push(...images);
    images.length=0;
    const root=browser.profileRoot;await click(input,browser,'Menu/Quit');
    await Promise.race([new Promise(resolve=>browser.child.once('exit',resolve)),delay(5000)]);e.requireTrue(browser.exit?.code===0,'PROFILE_EXIT');await state.input.close();
    const restartDirectory=path.join(state.context.directory,'restart');fs.mkdirSync(restartDirectory);
    const restarted=net.launch({...state.context,directory:restartDirectory},'browser-restart',state.port,root);
    state.extra.push(browser);state.peers[state.peers.indexOf(browser)]=restarted;state.browser=restarted;
    state.launches.push({group:'G2',role:'browser-restart',pid:restarted.pid,profile:restarted.profile,reason:'Actual persisted-profile restart requires a new process after the first one ended',directory:path.relative(state.outer.directory,restarted.directory)});
    await r.until([restarted],()=>latest(restarted)?.input.profile?.PlayerId===original,'actual restart identity');
    e.requireTrue(e.inTurn([browser,restarted].map(require('./terminal.cjs').span))&&latest(restarted).input.profile.DisplayName===unicode,'PROFILE_RESTART');
    state.input=r.driver(state.context,[state.host,restarted]);await state.input.start();
    state.allDrivers.push(state.input);
    state.host.driver=state.input;restarted.driver=state.input;
    images.push(await checkpoint(state,restarted,'restart','menu'));
    const restartedEvidence=(await take(state,{...item,roles:['browser-restart']},[restarted]))[0];restartedEvidence.images.push(...images);
    return {peers:[originalEvidence,restartedEvidence]};
  }else throw new Error('UNKNOWN_G2_CASE');
  const peers=await take(state,item,[state.browser]);peers[0].images.push(...images);return {peers};
}
async function synthetic(state,peer,key,pressed){
  await net.key(peer,state.context,Date.now()+5000,key,pressed);
  await r.until([peer],()=>latest(peer)?.input.lastInput?.key===key&&latest(peer).input.lastInput.pressed===pressed,'SYNTHETIC_NATIVE_ACK');
}
// Only the focused window applies world movement (FoundationInput.WorldAllowed, 06-10), so the peers walk in turns
// (06-CONTEXT D-49). The focused walker holds D by physical input for at least one second of its own movement while
// every other actor stays still. Then the host stops it and every peer shows it at the host's stopped position.
async function walkers(state,item){
  const initial=state.peers.map(peer=>participant(peer).Actor),turns=[];
  e.requireTrue(initial.length===item.roles.length&&new Set(initial.map(row=>row.ActorId)).size===initial.length,'WALKER_ACTUAL_PEERS');
  for(const walker of state.peers){
    await focus(state.input,walker);
    let held=true;
    try{turns.push(await walkTurn(state,walker,initial,()=>{held=false;}));}
    catch(error){if(held)try{await state.input.send(walker,{action:'key',method:'physical-SendInput',key:68,pressed:false});}catch{}throw error;}
  }
  return {peers:await take(state,item),turns,provenance:[{method:'physical-SendInput',status:'executed',walking:'turns',physicalInputCredit:true}],
    simultaneousPhysicalInputCredit:false};
}
async function walkTurn(state,walker,initial,released){
  const authority=id=>latest(state.host)?.snapshot?.Participants.find(row=>row.Actor.ActorId===id)?.Actor;
  const id=participant(walker).Actor.ActorId,others=initial.filter(row=>row.ActorId!==id).map(row=>authority(row.ActorId));
  await r.look(state.input,walker,68);
  const origin=authority(id).PositionSubunits,press=await r.nativeKey(state.outer,state.input,walker,68,true);
  await r.until([walker],()=>latest(walker).focused&&latest(walker).input.direction===1,'focused walker holds movement '+walker.role);
  const start=await r.until(state.peers,()=>{const row=authority(id);return row&&row.PositionSubunits>origin?row:null;},'host moves walker '+walker.role);
  const end=await r.until(state.peers,()=>{const row=authority(id);return row&&row.ElapsedMilliseconds-start.ElapsedMilliseconds>=1000?row:null;},'one second walk '+walker.role);
  const elapsed=end.ElapsedMilliseconds-start.ElapsedMilliseconds,delta=end.PositionSubunits-start.PositionSubunits,shown=latest(walker);
  const moved=others.map(row=>({actor:row.ActorId,before:row.PositionSubunits,after:authority(row.ActorId).PositionSubunits})).filter(row=>row.after!==row.before);
  const accepted=latest(state.host).input.acceptedIntents,release=await r.nativeKey(state.outer,state.input,walker,68,false);released();
  const turn={role:walker.role,actor:id,elapsed,delta,rate:elapsed?delta/elapsed:null,focused:shown.focused,direction:shown.input.direction,
    polledRight:shown.input.polledRight,press,release};
  e.requireTrue(delta>=elapsed*2.85&&delta<=elapsed*3.15,'WALK_TURN_SPEED '+JSON.stringify(turn));
  e.requireTrue(!moved.length,'WALK_TURN_OTHER_MOVED '+JSON.stringify({walker:walker.role,moved}));
  await r.until([state.host],()=>{const input=latest(state.host).input;return input.acceptedIntents>accepted&&
    input.lastAcceptedIntent?.ActorId===id&&input.lastAcceptedIntent.Direction===0;},'host accepted the stop of '+walker.role);
  let rest=null;
  turn.stopped=await r.until(state.peers,()=>{const row=authority(id),now=latest(state.host).input.nowMilliseconds;if(!row)return null;
    if(rest?.row.PositionSubunits!==row.PositionSubunits){rest={row,now};return null;}
    return now-rest.now>=100?row:null;},'host stopped '+walker.role);
  turn.arrivals=await r.until(state.peers,()=>{
    const rows=state.peers.map(peer=>{const draw=latest(peer),seen=draw?.snapshot?.Participants.find(row=>row.Actor.ActorId===id)?.Actor,shownActor=r.actor(draw,id);
      return {observer:peer.role,positionSubunits:seen?.PositionSubunits,revision:draw?.snapshot?.Revision,drawFrame:draw?.drawFrame,
        visible:shownActor?.visible,insideCamera:shownActor?.insideCamera};});
    return rows.every(row=>row.positionSubunits===turn.stopped.PositionSubunits&&row.visible&&row.insideCamera)?rows:null;},
  'every peer sees '+walker.role+' arrive');
  return turn;
}
async function timed(state,item){
  await reform(state);const timings=[],stopped=[];
  for(const origin of state.peers){
    await focus(state.input,origin);await r.look(state.input,origin,68);
    for(const [action,key,pressed] of [['start',68,true],['reversal',65,true],['stop',65,false]]){
      const result=await r.transition(state.outer,state.input,state.peers,origin,key,pressed,action);timings.push(...result.timings);
      if(action==='stop')stopped.push(...await r.stopAgreement(state.outer,state.peers,origin,result.ack,result.actor));
      await delay(100);
    }
    await r.nativeKey(state.outer,state.input,origin,68,true);await delay(100);
    const loss=await r.transition(state.outer,state.input,state.peers,origin,68,false,'focus-stop');timings.push(...loss.timings);
    await state.input.send(origin,{action:'key',method:'physical-SendInput',key:68,pressed:false});await focus(state.input,origin);
    await r.nativeKey(state.outer,state.input,origin,68,true);await r.nativeKey(state.outer,state.input,origin,68,false);
  }
  const peers=await take(state,item);
  for(const row of timings)peers.find(peer=>peer.role===row.observer).images.push({...row.image,checkpoint:'timing-'+row.origin+'-'+row.action,screen:'game'});
  return {peers,timings,stopped};
}
async function raceJoins(context,values){
  const prepared=[];
  for(const value of values){
    await click(value.input,value.peer,'Browser/Address');await tap(value.input,value.peer,9);
    const draw=await r.until([value.peer],()=>latest(value.peer)?.controls.some(control=>control.path==='Browser/JoinAddress'&&control.focused)?latest(value.peer):null,'ordinary focused Join control');
    prepared.push({value,frame:draw.drawFrame});
  }
  const acknowledgments=await Promise.all(prepared.map(async({value,frame})=>{
    const ack=await r.nativeKey(context,value.input,value.peer,13,true,'window-message');
    Object.assign(ack,{preparedControl:'Browser/JoinAddress',preparedControlDrawFrame:frame});return ack;
  }));
  await Promise.all(prepared.map(({value})=>r.nativeKey(context,value.input,value.peer,13,false,'window-message')));
  return {method:'window-message',physicalInputCredit:false,acknowledgments};
}
async function g3(state,catalogItem){
  const item=dispatched(catalogItem);
  if(item.id==='rendered.moving-join'){
    // Only the focused window applies world movement (FoundationInput.WorldAllowed, 06-10), so the host keeps the
    // foreground while it moves. Each guest first focuses its Join address control, then receives Enter as a targeted
    // window message, which joins it without taking the foreground (Run 2b R2b-3).
    await host(state.input,state.host);const joins=[];
    for(const peer of state.peers.slice(1)){
      await browse(state.input,peer);await text(state.input,peer,'Browser/Address','127.0.0.1:'+state.port);
      await click(state.input,peer,'Browser/Address');await tap(state.input,peer,9);
      const prepared=await r.until([peer],()=>latest(peer)?.controls.some(control=>control.path==='Browser/JoinAddress'&&control.focused)?latest(peer):null,'ordinary focused Join control');
      await focus(state.input,state.host);
      await synthetic(state,state.host,68,false);await synthetic(state,state.host,68,true);
      await r.until([state.host],()=>latest(state.host)?.focused&&latest(state.host).input.direction===1,'focused host holds movement');
      const before=participant(state.host).Actor.PositionSubunits;
      const ack=await r.nativeKey(state.outer,state.input,peer,13,true,'window-message');
      await r.nativeKey(state.outer,state.input,peer,13,false,'window-message');
      joins.push({role:peer.role,preparedControl:'Browser/JoinAddress',preparedControlDrawFrame:prepared.drawFrame,acknowledgment:ack});
      await r.until([peer],()=>latest(peer).input.ready,'moving admission');
      const after=participant(state.host).Actor.PositionSubunits,shown=latest(state.host);
      e.requireTrue(after>before,'EXISTING_ACTOR_STALLED '+JSON.stringify({guest:peer.role,before,after,
        hostFocused:shown.focused,direction:shown.input.direction,focusLosses:shown.input.focusLosses}));
    }
    await synthetic(state,state.host,68,false);await roster(state.peers,state.peers.length);
    return {peers:await take(state,item),movingJoinDriver:'synthetic-native-ParseInputEvent; separate physical timing remains required',
      joinDelivery:{method:'window-message',physicalInputCredit:false,joins}};
  }
  if(!state.peers.every(peer=>latest(peer)?.input.ready))await reform(state);
  if(item.id==='rendered.walkers')return walkers(state,item);
  if(item.id==='rendered.timing')return timed(state,item);
  if(item.id==='rendered.focus'){
    for(const peer of state.peers){await focus(state.input,peer);await r.nativeKey(state.outer,state.input,peer,68,true);await delay(80);
      const before=latest(peer).input.focusLosses;await state.input.send(peer,{action:'focus-sink',method:'physical-SendInput'});
      await r.until([peer],()=>latest(peer).input.focusLosses>before&&latest(peer).input.direction===0,'focus cleared native latch');
      await state.input.send(peer,{action:'key',method:'physical-SendInput',key:68,pressed:false});await focus(state.input,peer);
      e.requireTrue(latest(peer).input.direction===0,'FOCUS_RETAINED_HOLD');await r.nativeKey(state.outer,state.input,peer,68,true);await r.nativeKey(state.outer,state.input,peer,68,false);}
    return {peers:await take(state,item)};
  }
  if(item.id==='rendered.admission'){
    const fifth=await extra(state,'capacity-challenger',null,'Fifth capacity refusal requires a separate process beyond the four participants',null,'host');
    await browse(fifth.input,fifth.peer);await text(fifth.input,fifth.peer,'Browser/Address','127.0.0.1:'+state.port);await click(fifth.input,fifth.peer,'Browser/JoinAddress');
    await r.until([fifth.peer],()=>latest(fifth.peer).input.error==='Full','visible Full refusal');await roster(state.peers,4);
    const full=await checkpoint(state,fifth.peer,'full','browser');
    const leaving=state.peers.at(-1);await menu(state.input,leaving);await roster(state.peers.slice(0,3),3);
    const sixth=await extra(state,'race-challenger',null,'Two actual final-slot contenders prove serialized capacity',null,'guest1');
    for(const value of [fifth,sixth]){await browse(value.input,value.peer);await text(value.input,value.peer,'Browser/Address','127.0.0.1:'+state.port);}
    const raceDelivery=await raceJoins(state.outer,[fifth,sixth]);
    await r.until([fifth.peer,sixth.peer],()=>[fifth.peer,sixth.peer].filter(peer=>latest(peer).input.ready).length===1&&[fifth.peer,sixth.peer].some(peer=>latest(peer).input.error==='Full'),'last-slot race');
    const racePictures=[];
    for(const value of [fifth,sixth])racePictures.push(await checkpoint(state,value.peer,'race-result',latest(value.peer).snapshot?'game':'browser'));
    const winner=[fifth,sixth].find(value=>latest(value.peer).input.ready);await menu(winner.input,winner.peer);await roster(state.peers.slice(0,3),3);await join(state.input,leaving,state.port);
    await menu(state.input,leaving);await roster(state.peers.slice(0,3),3);
    const duplicate=await extra(state,'duplicate-identity',state.peers[1].profileRoot,'Actual duplicate stable-identity refusal requires one challenger sharing that owned profile root',null,'guest2');
    await browse(duplicate.input,duplicate.peer);await text(duplicate.input,duplicate.peer,'Browser/Address','127.0.0.1:'+state.port);await click(duplicate.input,duplicate.peer,'Browser/JoinAddress');
    await r.until([duplicate.peer],()=>latest(duplicate.peer).input.error==='Connected'&&!latest(duplicate.peer).input.ready,'duplicate identity refusal');
    const duplicatePicture=await checkpoint(state,duplicate.peer,'duplicate','browser');await join(state.input,leaving,state.port);await roster(state.peers,4);
    const additionalPeers=[fifth,sixth,duplicate].map((value,index)=>({role:value.peer.role,pid:value.peer.pid,profile:value.peer.profile,
      session:null,actor:null,binding:null,minimumRevision:0,images:index===0?[full,racePictures[0]]:index===1?[racePictures[1]]:[duplicatePicture],_peer:value.peer}));
    const peers=await take(state,item);for(const value of [duplicate,sixth,fifth])await retire(value);
    return {peers,additionalPeers,raceDelivery};
  }
  if(item.id==='rendered.guest-lifecycle'){
    // With a host and one guest (D-49) that guest both leaves and is lost; the four-player variant loses guest2.
    const count=state.peers.length,guest=state.peers[1],before=participant(guest).Actor.ActorId;
    await menu(state.input,guest);await roster(state.peers.filter(peer=>peer!==guest),count-1);await join(state.input,guest,state.port);await roster(state.peers,count);
    e.requireTrue(participant(guest).Actor.ActorId!==before,'REPLACEMENT_ACTOR_REUSED');
    const index=Math.min(2,count-1),lost=state.peers[index];
    await require('./terminal.cjs').terminateExpected(lost,item.id,'Deliberate guest loss before replacement');state.extra.push(lost);
    await r.until(state.peers.filter(peer=>peer!==lost),()=>latest(state.host).snapshot.Participants.length===count-1,'guest loss default',13000);
    await state.input.close();const replacement=await extra(state,lost.role,null,'Deliberate guest process loss requires a fresh replacement process');
    state.peers[index]=replacement.peer;
    await join(replacement.input,replacement.peer,state.port);await roster(state.peers,count);
    state.input=r.driver(state.context,state.peers);await state.input.start();
    state.allDrivers.push(state.input);
    for(const peer of state.peers)peer.driver=state.input;
    return {peers:await take(state,item)};
  }
  if(item.id==='rendered.host-end'){
    const previous=latest(state.host).snapshot.SessionId;await menu(state.input,state.host);
    for(const peer of state.peers.slice(1))await r.until([peer],()=>!latest(peer)?.snapshot&&latest(peer)?.input.error==='HostEnded','host-ended copy');
    const pictures=await take(state,item);await reform(state);e.requireTrue(latest(state.host).snapshot.SessionId!==previous,'REHOST_SESSION_REUSED');return {peers:pictures};
  }
  if(item.id==='rendered.host-loss'){
    if(!state.peers.every(peer=>latest(peer)?.input.ready))await reform(state);
    const before=await take(state,{...item,screen:'game'});
    const host=state.host;await require('./terminal.cjs').terminateExpected(host,item.id,'Deliberate final host-loss scenario');
    for(const peer of state.peers.slice(1))await r.until([peer],()=>!latest(peer)?.snapshot&&latest(peer)?.input.error==='HostLost','unexpected host-loss menu',13000);
    const guests=await take(state,{...item,roles:item.roles.filter(role=>role!=='host'),screen:'menu'});
    for(const peer of state.peers.slice(1)){await start(state.input,peer);await r.until([peer],()=>latest(peer).input.ready,'usable solo after host loss');await menu(state.input,peer);}
    return {peers:[before.find(peer=>peer.role==='host'),...guests],hostCheckpoint:'pre-loss actual completed draw; exited host cannot produce a post-loss image'};
  }
  throw new Error('UNKNOWN_G3_CASE '+item.id);
}
async function quitRestart(input,peer){
  await require('./foreground.cjs').run(async()=>{
    const focused=control=>latest(peer)?.controls.some(row=>row.path==='Menu/'+control&&row.visible&&row.focused);
    await focus(input,peer);
    await r.until([peer],()=>focused('Start'),'restarted browser Start focus');
    for(const control of ['Host','Load','Join','Settings','Quit']){
      const drawFrame=latest(peer).drawFrame;
      await tap(input,peer,9);
      await r.until([peer],()=>latest(peer)?.drawFrame>drawFrame&&focused(control),'restarted browser '+control+' focus');
    }
    require('./terminal.cjs').requestQuit(peer);
    await input.send(peer,{action:'tap',method:'physical-SendInput',key:32});
  });
}
async function close(state){
  const errors=[];
  // The latest additional peers quit first, so a peer that covers another's slot is gone before that peer is driven.
  for(const peer of [...new Set([...[...state.extra].reverse(),...state.peers])].filter(peer=>!peer.exit))try{
    await menu(peer.driver,peer);
    if(peer.role==='browser-restart')await quitRestart(peer.driver,peer);
    else await click(peer.driver,peer,'Menu/Quit');
  }catch(error){errors.push('normal quit '+peer.role+': '+error.message);}
  for(const input of [state.input,...state.drivers])try{await input.close();}catch(error){errors.push(error.message);}
  for(const peer of [...new Set([...state.peers,...state.extra])])try{await net.cleanup(peer);}catch(error){errors.push(error.message);}
  if(errors.length)throw new Error('OWNED_SCENARIO_CLEANUP '+errors.join('; '));
}
// Every rendered role starts from one imported copy of the current game in the invocation directory.
async function prepare(context){
  const {project,assemblies}=await require('../gameplay-checks/rendered.cjs').prepareRenderedProject(context);
  return {...context,project,preparedProject:{path:path.relative(context.directory,project).split(path.sep).join('/'),assemblies}};
}
async function shut(state){state.closed=true;await close(state);}
// Batches a run group's cases by process roles. G2 always launches its discovery host and browser. G3 and G4 launch
// the case's own participants: a host and one guest on the development PC, four in the Phase 11 variants (D-49).
function batches(group,selected){
  const sets=[];
  for(const item of selected){
    const roles=group==='G2'?['discovery-host','browser']:item.roles;
    e.requireTrue(group==='G2'||Array.isArray(roles)&&roles.length>=2&&roles[0]==='host'&&new Set(roles).size===roles.length,'GROUP_ROLES '+item.id);
    const key=roles.join(',');let set=sets.find(row=>row.key===key);
    if(!set)sets.push(set={key,roles,label:sets.length?group+'-'+roles.length+'-peer':group,items:[]});set.items.push(item);
  }return sets;
}
async function run(outer,items){
  const unlock=outer.ownsDesktopLock?()=>{}:acquireLock(outer.root,outer.nonce),results=[],launches=[],states=[];
  const identity={nonce:outer.nonce,input:outer.input,tool:outer.tool,platform:outer.platform,revision:outer.revision,osFingerprint:outer.osFingerprint};
  let context=outer;
  try{
    try{context=await prepare(outer);identity.preparedProject=context.preparedProject;}
    catch(error){for(const item of items)results.push({id:item.id,status:'blocked',...identity,message:'PROJECT_PREPARE '+error.message});return {results,launches};}
    for(const group of ['G2','G3','G4']){
      const selected=items.filter(row=>row.runGroup===group).sort((a,b)=>a.order-b.order);if(!selected.length)continue;
      for(const batch of batches(group,selected)){
        let state;
        if(group==='G4')state=states.find(row=>row.runGroup==='G3'&&row.key===batch.key&&!row.closed&&row.peers.every(peer=>!peer.exit));
        // A process set with other roles first quits the live one, so no more peers live than the desktop has slots.
        if(!state)for(const live of states.filter(row=>!row.closed))try{await shut(live);}catch(error){require('./terminal.cjs').invalidate(results,live,error);}
        if(!state)try{state=await create(context,batch.label,batch.roles,launches);Object.assign(state,{runGroup:group,key:batch.key});states.push(state);}
        catch(error){for(const item of batch.items)results.push({id:item.id,status:'blocked',...identity,message:'GROUP_START '+error.message});continue;}
        for(const item of batch.items){console.log('Checking '+item.id);
          try{const observed=group==='G2'?await g2(state,item):await g3(state,item);results.push({id:item.id,status:'pass',...identity,...observed,_state:state});}
          catch(error){results.push({id:item.id,status:'fail',...identity,message:error.message,stack:error.stack});fs.writeFileSync(path.join(context.directory,item.id+'.failure.log'),error.stack,{flag:'wx'});}
        }
        if(group==='G2')try{await shut(state);}catch(error){require('./terminal.cjs').invalidate(results,state,error);}
      }
    }
  }finally{
    for(const state of states.filter(row=>!row.closed))try{await shut(state);}catch(error){require('./terminal.cjs').invalidate(results,state,error);}
    try{await require('./png-worker.cjs').close();}finally{unlock();}
  }
  const artifact=file=>({path:path.relative(context.directory,file),sha256:e.hash(fs.readFileSync(file))});
  for(const result of results)if(result._state){result.nativeDrivers=result._state.allDrivers.map(input=>artifact(input.file));
    result.ownedProcesses=[...new Set([...result._state.peers,...result._state.extra])].map(peer=>({role:peer.role,pid:peer.pid,launchedAt:peer.launchedAt,terminal:artifact(path.join(peer.directory,'terminal.json'))}));delete result._state;}
  for(const result of results)for(const peer of [...result.peers??[],...result.additionalPeers??[]]){peer.launch=artifact(path.join(peer._peer.directory,'launch.json'));peer.log=artifact(path.join(peer._peer.directory,'console.log'));peer.draws=artifact(path.join(peer._peer.directory,'draws.ndjson'));peer.terminal=artifact(path.join(peer._peer.directory,'terminal.json'));delete peer._peer;}
  return {results,launches};
}
module.exports={run,prepare,click,text,menu,host,browse,join,roster,reform,create,close,raceJoins,wayOut};

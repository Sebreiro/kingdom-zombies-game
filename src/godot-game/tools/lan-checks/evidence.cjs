'use strict';
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const baseline=require('../verification/check.cjs');
const {validate:decodePng}=require('./png.cjs');
const hash=bytes=>crypto.createHash('sha256').update(bytes).digest('hex');
function requireTrue(value,message){if(!value)throw new Error(message);}
// The DT-09 travel limit in subunits; mirrors RunWorld.TravelLimitSubunits (±320 u x 1 000).
const travelLimitSubunits=320000;
// The world is drawn enlarged about the ground line; mirrors WorldCamera.Zoom. Actor x and cameraX stay in world pixels.
const worldZoom=2.5;
function read(file){return JSON.parse(fs.readFileSync(file,'utf8'));}
function inside(root,relative){
  const file=baseline.inside(root,relative),canonicalRoot=fs.realpathSync(root);
  let current=file;
  while(!fs.existsSync(current)){const parent=path.dirname(current);requireTrue(parent!==current,'PATH_MISSING');current=parent;}
  const canonical=fs.realpathSync(current),relativeCanonical=path.relative(canonicalRoot,canonical);
  requireTrue(relativeCanonical!== '..'&&!relativeCanonical.startsWith('..'+path.sep)&&!path.isAbsolute(relativeCanonical),'PATH_SYMLINK_ESCAPE');
  return file;
}
function exact(expected,actual,label){
  requireTrue(Array.isArray(expected)&&expected.length>0&&Array.isArray(actual),'EXACT_EMPTY '+label);
  requireTrue(new Set(expected).size===expected.length&&new Set(actual).size===actual.length,'EXACT_DUPLICATE '+label);
  requireTrue(expected.length===actual.length&&actual.every(id=>expected.includes(id)),'EXACT_MEMBERSHIP '+label);
}
// One process after another: each one had ended before the next began. Windows may give a process the number of one that
// ended, so a new number proves nothing here. All times come from the one clock of the runner. The last one may still run.
function inTurn(launches){
  const time=value=>/^\d+$/.test(value??'')?BigInt(value):null;
  return launches.length>1&&launches.every((row,index)=>{
    const began=time(row.launchedAt),ended=time(row.endedAt),before=index?time(launches[index-1].endedAt):0n;
    return began!==null&&before!==null&&before<=began&&(ended===null||began<=ended);
  });
}
// Processes are different when their numbers differ, or when one had ended before the other began.
function apart(launches){
  return launches.every((row,index)=>launches.slice(0,index).every(other=>row.pid!==other.pid||inTurn([other,row])||inTurn([row,other])));
}
function timing(row){
  requireTrue(row.clock==='coordinator-hrtime','TIMING_CLOCK');
  requireTrue(row.actor===row.expectedActor&&row.session===row.expectedSession&&Number.isSafeInteger(row.revision)&&row.revision>=row.minimumRevision,'TIMING_SUBJECT');
  requireTrue(row.drawn===true&&row.drawFrame>0&&row.visible===true&&row.insideCamera===true&&row.imageBound===true,'TIMING_DRAW');
  requireTrue(row.eventAcknowledged===true&&row.transformChanged===true,'TIMING_EVENT_TRANSFORM');
  if(row.action==='reversal'){
    const witness=row.reversalWitness;
    requireTrue(witness&&[witness.beforeX,witness.afterX].every(Number.isFinite)&&
      [witness.beforeFrame,witness.afterFrame].every(Number.isSafeInteger)&&witness.beforeFrame>=row.baselineDrawFrame&&
      witness.afterFrame>witness.beforeFrame&&witness.afterFrame<=row.drawFrame&&witness.afterX<witness.beforeX&&
      witness.afterFacing===-1,'TIMING_REVERSAL_DRAW');
  }
  requireTrue(['physical-SendInput','window-message','synthetic-native-ParseInputEvent'].includes(row.provenance),'TIMING_PROVENANCE');
  const values=['deliveryBefore','deliveryAfter','observedBefore','observedAfter','uncertaintyNanoseconds'];
  requireTrue(values.every(key=>typeof row[key]==='string'&&/^\d+$/.test(row[key])),'TIMING_INTEGER');
  const [before,after,observedBefore,observedAfter,uncertainty]=values.map(key=>BigInt(row[key]));
  requireTrue(after>=before&&observedBefore>=before&&observedAfter>=observedBefore&&observedAfter>=after,'TIMING_ORDER');
  const upper=observedAfter-before+uncertainty;requireTrue(upper<=250000000n,'TIMING_OVER_LIMIT');
  return {upperNanoseconds:String(upper),physicalInputCredit:row.provenance==='physical-SendInput'};
}
function stopped(row){
  requireTrue(row.clock==='coordinator-hrtime'&&row.actor===row.expectedActor&&row.session===row.expectedSession,'STOP_SUBJECT_CLOCK');
  requireTrue([row.positionSubunits,row.hostPositionSubunits,row.revision,row.minimumRevision].every(Number.isSafeInteger)&&row.revision>=row.minimumRevision,'STOP_POSITION_REVISION');
  requireTrue(['observedBefore','observedAfter','releaseBefore','releaseAfter','uncertaintyNanoseconds'].every(key=>typeof row[key]==='string'&&/^\d+$/.test(row[key])),'STOP_CLOCK_INTEGER');
  requireTrue(Math.abs(row.positionSubunits)<=travelLimitSubunits&&Math.abs(row.hostPositionSubunits)<=travelLimitSubunits,'STOP_POSITION_BOUNDS');
  requireTrue(BigInt(row.releaseAfter)>=BigInt(row.releaseBefore)&&BigInt(row.observedBefore)>=BigInt(row.releaseAfter)&&BigInt(row.observedAfter)>=BigInt(row.observedBefore),'STOP_ORDER');
  requireTrue(BigInt(row.uncertaintyNanoseconds)<=1000000n,'STOP_UNCERTAINTY');
  requireTrue(row.observerDraw?.sha256&&row.hostDraw?.sha256&&row.releaseAcknowledgment?.nativeDrawFrame>0&&row.authorityDrawFrame>0,'STOP_REFERENCES');
  requireTrue(BigInt(row.observedAfter)-BigInt(row.releaseBefore)+BigInt(row.uncertaintyNanoseconds)<=500000000n,'STOP_TIME');
  requireTrue(Math.abs(row.positionSubunits-row.hostPositionSubunits)<=50,'STOP_DISTANCE');return row;
}
function identity(row,context){for(const key of ['nonce','input','tool','platform','revision','osFingerprint'])requireTrue(typeof context[key]==='string'&&row[key]===context[key],'RESULT_IDENTITY '+key);}
function artifact(context,row){
  requireTrue(typeof row.path==='string'&&/^[a-f0-9]{64}$/.test(row.sha256),'ARTIFACT_DECLARATION');
  const file=inside(context.directory,row.path);requireTrue(hash(fs.readFileSync(file))===row.sha256,'ARTIFACT_HASH '+row.path);return file;
}
// What a picture without a run may show. An attempt that ended can lead to the LAN screen or to the main menu.
const outside=Object.freeze({menu:['Menu'],browser:['Browser','Menu']});
function withoutRun(screen,state){
  requireTrue(state.snapshot===null,'IMAGE_SCREEN_LIFETIME');
  requireTrue(outside[screen].includes(state.input?.persistence?.Screen),'IMAGE_SCREEN_OUTSIDE');
}
function image(context,row,peer){
  const file=artifact(context,row);decodePng(file,1280,720);
  const state=read(artifact(context,{path:row.statePath,sha256:row.stateSha256}));
  requireTrue(state.nonce===context.nonce&&state.pid===peer.pid&&state.role===peer.role&&state.profile===peer.profile,'IMAGE_SUBJECT');
  requireTrue(state.drawn===true&&state.drawFrame>0&&state.checkpoint===row.captureId&&state.width===1280&&state.height===720,'IMAGE_DRAW');
  if(outside[row.screen]){withoutRun(row.screen,state);return state;}
  if(row.screen==='joining'){
    requireTrue(state.snapshot===null&&state.input?.persistence?.Screen==='Joining','IMAGE_SCREEN_JOINING');return state;
  }
  const subject=row.subject??peer;
  requireTrue(state.snapshot?.SessionId===subject.session&&state.bindingId===subject.binding&&state.playerId===peer.profile,'IMAGE_BINDING');
  requireTrue(state.snapshot.Revision>=subject.minimumRevision,'IMAGE_REVISION');
  const visual=state.actors?.find(actor=>actor.actorId===subject.actor);
  requireTrue(visual&&visual.visible&&visual.insideCamera&&Number.isFinite(visual.screenX)&&Number.isFinite(visual.facing),'IMAGE_ACTOR');
  for(const participant of state.snapshot.Participants.filter(row=>row.Ready)){
    const actor=state.actors.find(row=>row.actorId===participant.Actor.ActorId);
    requireTrue(actor&&actor.playerId===participant.Actor.PlayerId&&actor.bindingId===participant.BindingId,'IMAGE_ROSTER');
    requireTrue(Math.abs(actor.x-participant.Actor.PositionSubunits*16/1000)<0.001&&actor.facing===participant.Actor.Facing,'IMAGE_TRANSFORM');
    requireTrue(Math.abs(actor.screenX-(640+(actor.x-state.cameraX)*worldZoom))<0.001&&actor.y===540&&Number.isFinite(state.cameraX),'IMAGE_CAMERA');
  }
  return state;
}
function peers(context,item,result){
  exact(item.roles,result.peers?.map(peer=>peer.role),'peers '+item.id);
  const owned=[],profiles=new Set(),actors=new Set(),bindings=new Set();
  for(const peer of result.peers){
    requireTrue(Number.isSafeInteger(peer.pid)&&peer.pid>0,'PEER_PID');
    requireTrue(typeof peer.profile==='string'&&peer.profile.length>0,'PEER_PROFILE');
    if(!item.profileRestart)requireTrue(!profiles.has(peer.profile),'PEER_PROFILE_DUPLICATE');profiles.add(peer.profile);
    const launch=read(artifact(context,peer.launch));
    requireTrue(launch.pid===peer.pid&&launch.profile===peer.profile&&launch.role===peer.role&&launch.nonce===context.nonce,'PEER_LAUNCH');
    const end=peer.terminal?read(artifact(context,peer.terminal)):null;
    requireTrue(!end||end.pid===peer.pid&&end.role===peer.role&&end.nonce===context.nonce,'PEER_TERMINAL_IDENTITY');
    owned.push({pid:peer.pid,launchedAt:launch.launchedAt,endedAt:end?.exit?.observedAt});requireTrue(apart(owned),'PEER_PID');
    requireTrue(launch.headless===!item.needsGameWindow,'PEER_RENDER_MODE');
    artifact(context,peer.log);
    const logs=fs.readFileSync(inside(context.directory,peer.log.path),'utf8');
    requireTrue(!/(?:SCRIPT ERROR:|ERROR:|Unhandled exception|FATAL)/.test(logs),'PEER_ERROR_LOG');
    if(item.needsGameWindow){
      const terminal=read(artifact(context,peer.terminal));
      requireTrue(terminal.nonce===context.nonce&&terminal.pid===peer.pid&&terminal.role===peer.role,'PEER_TERMINAL_IDENTITY');
      require('./terminal.cjs').validate(terminal,true);
      if(item.group==='rendered')artifact(context,peer.draws);
      if(peer.session){requireTrue(peer.actor&&peer.binding&&Number.isSafeInteger(peer.minimumRevision),'PEER_BINDING');
        requireTrue(!actors.has(peer.actor)&&!bindings.has(peer.binding),'PEER_ACTOR_BINDING_DUPLICATE');actors.add(peer.actor);bindings.add(peer.binding);}
      exact(item.imagesByRole?.[peer.role]??item.images,peer.images?.map(row=>row.checkpoint),'images '+item.id+'/'+peer.role);
      for(const row of peer.images){const expected=item.screensByRole?.[peer.role]??item.imageScreens?.[row.checkpoint]??item.screen??'game';
        requireTrue(Array.isArray(expected)?expected.includes(row.screen??'game'):(row.screen??'game')===expected,'IMAGE_EXPECTED_SCREEN');image(context,row,peer);}
    }else{
      requireTrue(!peer.images?.length&&result.noRenderedOrPhysicalInputCredit===true,'HEADLESS_CREDIT');
      const rows=fs.readFileSync(artifact(context,peer.frames),'utf8').trim().split('\n').map(JSON.parse);
      requireTrue(rows.length>1&&rows.every(row=>row.nonce===context.nonce&&row.pid===peer.pid),'HEADLESS_OBSERVATION');
      requireTrue(rows.some(row=>row.profile?.PlayerId===peer.profile),'HEADLESS_PROFILE');
    }
  }
}
function reconcile(selected,results,context){
  exact(selected.map(row=>row.id),results.map(row=>row.id),'cases');
  for(const result of results){
    const item=selected.find(row=>row.id===result.id);identity(result,context);requireTrue(result.status==='pass','RESULT_NOT_PASS '+result.id);
    if(item.roles?.length)peers(context,item,result);
    else{
      requireTrue(result.artifacts?.length>=2,'SUBJECT_LOG_REQUIRED');exact(result.artifacts.map(row=>row.path),result.artifacts.map(row=>row.path),'artifacts');
      for(const row of result.artifacts)artifact(context,row);
      if(item.implementation==='csharp'){
        requireTrue(result.artifacts.some(row=>row.path===result.testReport),'TEST_REPORT_REQUIRED');
        const report=read(inside(context.directory,result.testReport));
        requireTrue(report.results.summary.tests===1&&report.results.summary.passed===1&&report.results.summary.failed===0,'TEST_EXECUTION_COUNT');
      }
    }
    if(item.group==='rendered'){
      requireTrue(result.ownedProcesses?.length>=result.peers.length,'OWNED_TERMINALS_REQUIRED');
      requireTrue(apart(result.ownedProcesses.map(owned=>({pid:owned.pid,launchedAt:owned.launchedAt,endedAt:read(artifact(context,owned.terminal)).exit?.observedAt}))),'OWNED_PROCESS_PIDS');
      for(const peer of [...result.peers,...result.additionalPeers??[]])requireTrue(result.ownedProcesses.some(owned=>owned.pid===peer.pid&&owned.terminal.sha256===peer.terminal.sha256),'OWNED_TERMINAL_MEMBERSHIP');
      for(const owned of result.ownedProcesses){const terminal=read(artifact(context,owned.terminal));
        requireTrue(terminal.nonce===context.nonce&&terminal.pid===owned.pid&&terminal.role===owned.role,'OWNED_TERMINAL_IDENTITY');require('./terminal.cjs').validate(terminal,true);}
      requireTrue(result.nativeDrivers?.length>0,'NATIVE_DRIVER_LOG_REQUIRED');
      for(const reference of result.nativeDrivers){const driver=read(artifact(context,reference));
        requireTrue(driver.nonce===context.nonce&&driver.ended===true&&!driver.stderr&&driver.records.length>0&&driver.pid>0,'NATIVE_DRIVER_LOG');
        requireTrue(driver.scriptSha256===hash(fs.readFileSync(path.join(context.root,'src/godot-game/tools/lan-checks/windows-input.ps1'))),'NATIVE_DRIVER_TOOL');}
    }
    if(item.additionalRoles){
      requireTrue(result.additionalPeers?.every(peer=>!result.peers.some(required=>required.pid===peer.pid)),'ADDITIONAL_PID_SUBSTITUTION');
      peers(context,{...item,roles:item.additionalRoles,imagesByRole:item.additionalImagesByRole,screensByRole:item.additionalScreensByRole,profileRestart:true},{...result,peers:result.additionalPeers});
      const raced=result.additionalPeers.filter(peer=>['capacity-challenger','race-challenger'].includes(peer.role)).map(peer=>peer.images.find(image=>image.checkpoint==='race-result'));
      requireTrue(raced.length===2&&raced.filter(image=>image?.screen==='game').length===1,'RACE_IMAGE_MEMBERSHIP');
      const delivery=result.raceDelivery,contenders=result.additionalPeers.filter(peer=>['capacity-challenger','race-challenger'].includes(peer.role));
      requireTrue(delivery?.method==='window-message'&&delivery.physicalInputCredit===false,'RACE_TARGETED_PROVENANCE');
      exact(contenders.map(peer=>peer.pid),delivery.acknowledgments?.map(ack=>ack.pid),'race native acknowledgments');
      const records=result.nativeDrivers.flatMap(reference=>read(artifact(context,reference)).records);
      for(const ack of delivery.acknowledgments){
        const peer=contenders.find(peer=>peer.pid===ack.pid),draws=fs.readFileSync(artifact(context,peer.draws),'utf8').trim().split('\n').map(JSON.parse);
        const preparation=draws.find(draw=>draw.drawFrame===ack.preparedControlDrawFrame),native=draws.find(draw=>draw.drawFrame===ack.nativeDrawFrame);
        requireTrue(ack.method==='window-message'&&ack.action==='key'&&ack.key===13&&ack.pressed===true&&ack.nativeInputEvents>0&&
          ack.preparedControl==='Browser/JoinAddress'&&preparation?.controls.some(control=>control.path===ack.preparedControl&&control.focused)&&
          native?.input.lastInput?.key===4194309&&native.input.lastInput.pressed===true&&native.input.inputEvents===ack.nativeInputEvents&&
          records.filter(record=>record.driverPid===ack.driverPid&&record.sequence===ack.sequence&&JSON.stringify(record)===JSON.stringify(ack)).length===1,'RACE_NATIVE_HANDLER_ACK');
      }
    }
    if(require('./catalog.cjs').caseOf(item)==='rendered.timing'){
      const expected=[];for(const origin of item.roles)for(const observer of item.roles.filter(role=>role!==origin))for(const action of ['start','reversal','stop','focus-stop'])expected.push(origin+'/'+observer+'/'+action);
      exact(expected,result.timings?.map(row=>row.origin+'/'+row.observer+'/'+row.action),'timing matrix');
      for(const row of result.timings){
        requireTrue(row.provenance==='physical-SendInput','PHYSICAL_TIMING_REQUIRED');timing(row);
        const peer=result.peers.find(peer=>peer.role===row.observer),bound=peer.images.find(image=>image.sha256===row.image?.sha256&&image.path===row.image.path);
        requireTrue(bound&&row.image.stateSha256===bound.stateSha256,'TIMING_IMAGE_BINDING');
        const state=image(context,bound,peer),visible=state.actors.find(actor=>actor.actorId===row.actor);
        requireTrue(state.snapshot.SessionId===row.session&&state.snapshot.Revision===row.revision&&state.drawFrame===row.drawFrame&&visible.insideCamera&&visible.visible,'TIMING_IMAGE_SUBJECT');
        const ack=row.inputAcknowledgment;requireTrue(ack?.pid===result.peers.find(peer=>peer.role===row.origin).pid&&ack.method===row.provenance&&ack.deliveryBefore===row.deliveryBefore,'TIMING_DRIVER_SUBJECT');
        const matched=result.nativeDrivers.flatMap(reference=>read(artifact(context,reference)).records).filter(record=>record.driverPid===ack.driverPid&&record.sequence===ack.sequence&&record.pid===ack.pid&&record.deliveryBefore===ack.deliveryBefore&&record.method===ack.method);
        requireTrue(matched.length===1&&(row.action==='focus-stop'?matched[0].nativeFocusLosses>0:matched[0].nativeInputEvents>0),'TIMING_NATIVE_ACK_BINDING');
        const host=result.peers.find(peer=>peer.role==='host'),authority=fs.readFileSync(artifact(context,host.draws),'utf8').trim().split('\n').map(JSON.parse).find(draw=>draw.drawFrame===row.authorityDrawFrame);
        requireTrue(authority?.pid===host.pid&&authority.nonce===context.nonce&&authority.input.lastAcceptedRevision===row.acceptedRevision&&JSON.stringify(authority.input.lastAcceptedIntent)===JSON.stringify(row.acceptedIntent),'TIMING_AUTHORITY_BINDING');
        requireTrue(row.acceptedIntent.ActorId===row.actor&&row.acceptedIntent.SessionId===row.session&&row.acceptedIntent.Direction===(row.action==='start'?1:row.action==='reversal'?-1:0)&&row.minimumRevision>row.acceptedRevision,'TIMING_ACCEPTED_INTENT');
        if(row.action==='reversal'){
          const witness=row.reversalWitness,draws=fs.readFileSync(artifact(context,peer.draws),'utf8').trim().split('\n').map(JSON.parse);
          const before=draws.find(draw=>draw.drawFrame===witness.beforeFrame),after=draws.find(draw=>draw.drawFrame===witness.afterFrame);
          const previous=before?.actors.find(actor=>actor.actorId===row.actor),current=after?.actors.find(actor=>actor.actorId===row.actor);
          requireTrue(before?.pid===peer.pid&&after?.pid===peer.pid&&before.nonce===context.nonce&&after.nonce===context.nonce&&
            before.snapshot?.SessionId===row.session&&after.snapshot?.SessionId===row.session&&after.snapshot.Revision>=row.minimumRevision&&
            previous?.x===witness.beforeX&&current?.x===witness.afterX&&current.facing===witness.afterFacing&&
            previous.visible&&previous.insideCamera&&current.visible&&current.insideCamera&&visible.facing===-1&&visible.x<=current.x,'TIMING_REVERSAL_DRAW_BINDING');
        }
      }
      exact(item.roles.flatMap(origin=>item.roles.map(observer=>origin+'/'+observer)),result.stopped?.map(row=>row.origin+'/'+row.observer),'stopped matrix');
      require('./stopped.cjs').reconcile(context,result);
    }
  }return results;
}
module.exports={hash,read,inside,requireTrue,exact,inTurn,apart,timing,stopped,identity,artifact,image,outside,withoutRun,peers,reconcile};

'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const fs=require('node:fs'),path=require('node:path');
// Controls live in this checkout's temp folder; a temporary shared root keeps them off the real one.
const workspace=require('../workspace-paths.cjs');
// Each control is removed after its test; the shared root, an emptied controls folder and the variable after the file.
const controls=workspace.locations().temp('lan-checks'),remove=directory=>fs.rmSync(directory,{recursive:true,force:true,maxRetries:3});
function control(prefix){for(;;){fs.mkdirSync(controls,{recursive:true});try{return fs.mkdtempSync(path.join(controls,prefix));}catch(error){if(error.code!=='ENOENT')throw error;}}}
const shared=control('shared-'),priorShared=process.env.KZ_SHARED_LOCAL;process.env.KZ_SHARED_LOCAL=shared;
test.after(()=>{
  remove(shared);if(priorShared===undefined)delete process.env.KZ_SHARED_LOCAL;else process.env.KZ_SHARED_LOCAL=priorShared;
  try{fs.rmdirSync(path.join(controls,'controls'));}catch(error){if(!['ENOENT','ENOTEMPTY','EEXIST','EBUSY','EPERM'].includes(error.code))throw error;}
  try{fs.rmdirSync(controls);}catch(error){if(!['ENOENT','ENOTEMPTY','EEXIST','EBUSY','EPERM'].includes(error.code))throw error;}
});
test('parallel PNG validation keeps observations responsive and preserves exact validation and hashes',async t=>{
  const crypto=require('node:crypto'),parallel=require('./png-worker.cjs');
  const directory=control('png-worker-control-');t.after(()=>remove(directory));
  const file=path.join(directory,'actual.png'),broken=path.join(directory,'broken.png');
  fs.writeFileSync(file,require('./runner-fixture.cjs').png());
  const bytes=fs.readFileSync(file),expected={...require('./png.cjs').validate(file),sha256:crypto.createHash('sha256').update(bytes).digest('hex')};
  try{
    let responsive=false;
    const pending=Array.from({length:4},()=>parallel.validate(file));
    setImmediate(()=>responsive=true);
    for(const decoded of await Promise.all(pending))assert.deepEqual(decoded,expected);
    assert.equal(responsive,true,'PNG reads, CRC, reconstruction and content checks must not block observation polling');
    bytes[bytes.length-5]^=1;fs.writeFileSync(broken,bytes);
    await assert.rejects(parallel.validate(broken),/PNG_CRC/);
    assert.deepEqual(await parallel.validate(file),expected,'a rejected image must not contaminate later work');
  }finally{await parallel.close();}
  try{assert.deepEqual(await parallel.validate(file),expected,'closed workers can be created for a later invocation');}
  finally{await parallel.close();}
});
test('a picture passes only with the size that is asked for, also through the worker',async t=>{
  const parallel=require('./png-worker.cjs'),{png}=require('./runner-fixture.cjs'),{validate}=require('./png.cjs');
  const directory=control('png-size-control-');t.after(()=>remove(directory));
  const small=path.join(directory,'small.png'),large=path.join(directory,'large.png');
  fs.writeFileSync(small,png());fs.writeFileSync(large,png(1920,1080));
  assert.throws(()=>validate(large));assert.throws(()=>validate(small,1920,1080));
  assert.equal(validate(large,1920,1080).width,1920);
  try{
    assert.equal((await parallel.validate(large,1920,1080)).width,1920);assert.equal((await parallel.validate(small)).width,1280);
    await assert.rejects(parallel.validate(large));await assert.rejects(parallel.validate(small,1920,1080));
  }finally{await parallel.close();}
});
test('draw timing requires an inclusive conservative external-clock bound',()=>{
  const moduleFile=__dirname+'/evidence.cjs';
  const evaluate=fs.existsSync(moduleFile)?require(moduleFile).timing:null;
  assert.equal(typeof evaluate,'function','post-draw timing evaluator must exist');
  const row={clock:'coordinator-hrtime',origin:'host',observer:'guest1',actor:'a',session:'s',revision:7,
    expectedActor:'a',expectedSession:'s',minimumRevision:7,deliveryBefore:'1000000000',deliveryAfter:'1001000000',
    observedBefore:'1249000000',observedAfter:'1250000000',uncertaintyNanoseconds:'0',drawFrame:1,
    drawn:true,visible:true,insideCamera:true,imageBound:true,provenance:'physical-SendInput',
    eventAcknowledged:true,transformChanged:true};
  assert.equal(evaluate(row).upperNanoseconds,'250000000');
  for(const delta of [{observedAfter:'1250000001'},{uncertaintyNanoseconds:'1'},{clock:'peer-uptime'},
    {actor:'foreign'},{session:'old'},{revision:6},{drawn:false},{visible:false},{insideCamera:false},
    {drawFrame:0},{imageBound:false},{eventAcknowledged:false},{transformChanged:false}])assert.throws(()=>evaluate({...row,...delta}));
});
test('stopped agreement includes exact distance and time equality',()=>{
  const evaluate=require('./evidence.cjs').stopped;
  const row={clock:'coordinator-hrtime',actor:'a',expectedActor:'a',session:'s',expectedSession:'s',revision:2,minimumRevision:2,
    positionSubunits:50,hostPositionSubunits:0,releaseBefore:'1000000000',releaseAfter:'1000000000',observedBefore:'1500000000',observedAfter:'1500000000',uncertaintyNanoseconds:'0',
    observerDraw:{sha256:'fixture'},hostDraw:{sha256:'fixture'},releaseAcknowledgment:{nativeDrawFrame:1},authorityDrawFrame:1};
  assert.equal(evaluate(row).positionSubunits,50);
  for(const delta of [{positionSubunits:51},{observedAfter:'1500000001'},{uncertaintyNanoseconds:'1'},
    {observedBefore:'999999999'},{observedAfter:'999999999'},{uncertaintyNanoseconds:'1000001'},
    {observerDraw:null},{hostDraw:null},{releaseAcknowledgment:null},
    {uncertaintyNanoseconds:'-1'},{actor:'other'},{session:'old'},{revision:1},{clock:'peer-uptime'},{positionSubunits:NaN}])assert.throws(()=>evaluate({...row,...delta}));
});

test('reversal requires later leftward drawn motion while still ahead of an older baseline',()=>{
  const evaluate=require('./evidence.cjs').timing;
  const row={clock:'coordinator-hrtime',action:'reversal',actor:'a',session:'s',revision:7,
    expectedActor:'a',expectedSession:'s',minimumRevision:7,deliveryBefore:'1000000000',deliveryAfter:'1001000000',
    observedBefore:'1100000000',observedAfter:'1120000000',uncertaintyNanoseconds:'1000000',drawFrame:12,baselineDrawFrame:8,
    drawn:true,visible:true,insideCamera:true,imageBound:true,provenance:'physical-SendInput',eventAcknowledged:true,transformChanged:true,
    reversalWitness:{beforeFrame:9,afterFrame:10,beforeX:6,afterX:5,afterFacing:-1}};
  assert.equal(evaluate(row).upperNanoseconds,'121000000');
  for(const delta of [{afterX:6},{afterX:7},{afterFacing:1},{beforeFrame:7},{afterFrame:9},{afterFrame:13}])
    assert.throws(()=>evaluate({...row,reversalWitness:{...row.reversalWitness,...delta}}));
  assert.throws(()=>evaluate({...row,reversalWitness:null}));
});
test('draw stream polling retains partial Unicode and refuses truncation',t=>{
  const path=require('node:path'),crypto=require('node:crypto'),{lines}=require('./rendered.cjs');
  const directory=path.join(controls,'controls',crypto.randomUUID());fs.mkdirSync(directory,{recursive:true});t.after(()=>remove(directory));
  const file=path.join(directory,'draws.ndjson'),row=Buffer.from(JSON.stringify({frame:1,label:'雪'})+'\n');
  const split=row.indexOf(Buffer.from('雪'))+1;fs.writeFileSync(file,row.subarray(0,split));assert.deepEqual(lines(file),[]);
  fs.appendFileSync(file,row.subarray(split));assert.deepEqual(lines(file),[{frame:1,label:'雪'}]);
  fs.appendFileSync(file,JSON.stringify({frame:2})+'\n');assert.equal(lines(file).at(-1).frame,2);
  fs.writeFileSync(file,'');assert.throws(()=>lines(file),/TRUNCATED/);
});

test('the full reconciler binds every stopped scalar to current release, authority and peer draws',t=>{
  const directory=control('stopped-control-');t.after(()=>remove(directory));require('./stopped-fixture.cjs').run(directory);
});

test('a restarted process may have the number of the one that ended, and only then',t=>{
  const e=require('./evidence.cjs'),directory=control('restart-control-');t.after(()=>remove(directory));
  const {context,selected,results}=require('./runner-fixture.cjs').fixture(directory),[first,second]=results[0].peers;
  const change=(name,delta)=>{const file=path.join(directory,name);fs.writeFileSync(file,JSON.stringify({...e.read(file),...delta}));return e.hash(fs.readFileSync(file));};
  const judge=(began,ended)=>{
    const one={role:first.role,pid:first.pid,terminal:first.terminal,launchedAt:'1'},two={role:second.role,pid:first.pid,launchedAt:began};
    first.launch.sha256=change('host.launch.json',{launchedAt:'1'});
    first.terminal.sha256=change('host.terminal.json',{exit:{code:0,signal:null,observedAt:ended}});
    second.launch.sha256=change('guest1.launch.json',{pid:first.pid,launchedAt:began});
    second.terminal.sha256=change('guest1.terminal.json',{pid:first.pid,exit:{code:0,signal:null,observedAt:'9'},
      quitAck:{...e.read(path.join(directory,'guest1.terminal.json')).quitAck,pid:first.pid}});
    second.images[0].stateSha256=change('guest1.json',{pid:first.pid});second.pid=first.pid;
    e.reconcile(selected,results,context);assert.equal(e.apart([one,two].map(row=>({...row,endedAt:row===one?ended:'9'}))),true);
  };
  judge('5','5');
  for(const [began,ended] of [['4','5'],[undefined,'5'],['soon','5']])assert.throws(()=>judge(began,ended),/PEER_PID/,String(began));
});

test('one process after another has ended before the next one began, whatever their numbers are',()=>{
  const {inTurn,apart}=require('./evidence.cjs'),{span}=require('./terminal.cjs');
  const one=span({pid:7,launchedAt:'100',exit:{code:0,observedAt:'200'}}),two=span({pid:7,launchedAt:'200',exit:null});
  assert.equal(inTurn([one,two]),true,'Windows gave the same number again and the second one still runs');
  assert.equal(inTurn([one,{...two,pid:8}]),true);
  assert.equal(inTurn([one,{...two,endedAt:'300'},{pid:7,launchedAt:'1000'}]),true,'the times are numbers, not texts');
  for(const [name,rows] of Object.entries({'both at the same time':[one,{...two,launchedAt:'199'}],'the other order':[{...two,endedAt:'300'},one],
    'the first one still runs':[{...one,endedAt:undefined},two],'no start':[one,{...two,launchedAt:undefined}],
    'an end before its start':[{...one,launchedAt:'201'},two],'one process twice':[one,one],'one':[one],'none':[]}))assert.equal(inTurn(rows),false,name);
  assert.equal(apart([one,{pid:8}]),true,'two numbers are two processes');
  assert.equal(apart([two,{pid:8},one]),true);
  assert.equal(apart([one,{...two,launchedAt:'199'}]),false);assert.equal(apart([one,{pid:7}]),false);
});

test('capture waits for atomic JSON publication and brackets the complete PNG read',async t=>{
  const path=require('node:path'),crypto=require('node:crypto'),r=require('./rendered.cjs');
  const directory=path.join(controls,'controls',crypto.randomUUID());fs.mkdirSync(directory,{recursive:true});t.after(()=>remove(directory));
  const context={directory,nonce:'atomic-control'},peer={directory,pid:123,role:'control',exit:null};
  const pending=r.capture(context,peer,'atomic');
  const request=JSON.parse(fs.readFileSync(path.join(directory,'draw.request'),'utf8')),file=path.join(directory,request.checkpoint+'.json');
  fs.writeFileSync(file+'.tmp','{');await new Promise(resolve=>setTimeout(resolve,100));assert.equal(fs.existsSync(file),false);
  fs.writeFileSync(path.join(directory,request.checkpoint+'.png'),require('./runner-fixture.cjs').png());
  const state={nonce:context.nonce,pid:123,role:'control',profile:'profile',playerId:'profile',bindingId:'local',drawn:true,drawFrame:1,
    checkpoint:request.checkpoint,width:1280,height:720,cameraX:0,
    snapshot:{SessionId:'session',Revision:7,Participants:[{Ready:true,BindingId:'local',Actor:{ActorId:'actor',PlayerId:'profile',PositionSubunits:0,Facing:1}}]},
    actors:[{actorId:'actor',playerId:'profile',bindingId:'local',x:0,y:540,screenX:640,facing:1,visible:true,insideCamera:true}]};
  fs.writeFileSync(file+'.tmp',JSON.stringify(state));
  fs.renameSync(file+'.tmp',file);const published=r.now(),capture=await pending;
  assert.ok(BigInt(capture.after)>=published);assert.equal(capture.state.drawFrame,1);
  assert.equal(capture.image.subject.minimumRevision,7);
  require('./evidence.cjs').image(context,capture.image,{pid:123,role:'control',profile:'profile',session:'session',actor:'actor',binding:'local',minimumRevision:999});
});

'use strict';
const {inRun,joinShown}=require('./network.cjs');
const {wayOut}=require('./scenarios.cjs'),{withoutRun}=require('./evidence.cjs');
const fs=require('node:fs'),path=require('node:path'),test=require('node:test'),assert=require('node:assert/strict');
test('the inherited keyboard procedure follows the actual native scene neighbors in both directions',async()=>{
  const scene=fs.readFileSync(path.resolve(__dirname,'../../game/foundation/Foundation.tscn'),'utf8');
  const nodes=new Map([...scene.matchAll(/\[node name="([^"]+)"[^\]]*parent="Menu"\]([\s\S]*?)(?=\[node|$)/g)].map(match=>[match[1],match[2]]));
  let current='Start',shift=false,observations=0;
  async function send(action,key){
    if(key==='Shift_L'){shift=action==='down';return;}
    assert.equal(action,'tap');const property=key==='Tab'?(shift?'focus_previous':'focus_next')
      :'focus_neighbor_'+{Up:'top',Down:'bottom',Left:'left',Right:'right'}[key];
    const neighbor=nodes.get(current).match(new RegExp(property+' = NodePath\\("\\.\\./([^"/]+)"\\)'));assert.ok(neighbor,current+'/'+property);current=neighbor[1];
  }
  await require('../gameplay-checks/menu-navigation.cjs').check(send,async()=>{observations++;return {focusedControl:current};},(value,label)=>assert.ok(value,label));
  assert.equal(current,'Start');assert.equal(shift,false);assert.equal(observations,31);
});
test('a pressed join is seen as the loading screen, the run or a reason, and ready alone is not the run',()=>{
  const row=(screen,progress,reason='',ready=false)=>({ready,persistence:{Screen:screen,Join:{Progress:progress,Name:''},End:{Reason:reason}}});
  assert.equal(joinShown(row('Browser','None')),false,'the press has not worked yet');
  assert.equal(joinShown(row('Joining','Connecting')),true);
  assert.equal(joinShown(row('Browser','None','Full')),true);
  assert.equal(joinShown(row('World','None','',true)),true);
  assert.equal(inRun(row('Joining','Ready','',true)),false,'Escape would cancel the join here');
  assert.equal(inRun(row('World','None','',true)),true);
  assert.equal(inRun(row('Browser','None')),false);
  assert.equal(inRun(undefined),false);
});
test('the way to the main menu starts where the window stands',()=>{
  const draw=(names,snapshot=null)=>({snapshot,controls:[...names,'Menu/Host'].map(path=>({path,visible:path!=='Menu/Host'}))});
  assert.equal(wayOut(draw([])),null);
  assert.equal(wayOut(undefined),null);
  assert.equal(wayOut(draw([],{})),'run');
  assert.equal(wayOut(draw(['Joining/Cancel'],{})),'Joining/Cancel','a join that is under way has a snapshot');
  assert.equal(wayOut(draw(['Setup/Back'])),'Setup/Back','a start that failed');
  assert.equal(wayOut(draw(['Browser/Footer/Back'])),'Browser/Footer/Back');
  assert.equal(wayOut({snapshot:null,controls:[{path:'Setup/Back',visible:false}]}),null);
});
test('a picture without a run shows the LAN screen or the main menu, and never the loading screen',()=>{
  const state=(Screen,snapshot=null)=>({snapshot,input:{persistence:{Screen}}});
  for(const [screen,shown] of [['browser','Browser'],['browser','Menu'],['menu','Menu']])withoutRun(screen,state(shown));
  for(const [screen,shown] of [['browser','Joining'],['menu','Browser'],['menu','Setup'],['browser',undefined]])
    assert.throws(()=>withoutRun(screen,state(shown)),/IMAGE_SCREEN_OUTSIDE/);
  assert.throws(()=>withoutRun('browser',{snapshot:null}),/IMAGE_SCREEN_OUTSIDE/);
  assert.throws(()=>withoutRun('browser',state('Browser',{})),/IMAGE_SCREEN_LIFETIME/);
});

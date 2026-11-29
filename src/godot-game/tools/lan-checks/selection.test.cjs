'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const {select,repairIds}=require('./check.cjs');
test('exact all-selection preserves the independent required case set',()=>{
  const catalog={cases:[{id:'one',group:'core'},{id:'two',group:'runner'}]};
  let selection;
  try {selection=select(catalog,['--all']);}catch(error){assert.match(error.message,/USAGE/);}
  assert.equal(selection!==undefined,true,'exhaustive selection must be supported');
  assert.deepEqual(selection.selected.map(row=>row.id),['one','two']);
  for(const args of [['--case',''],['--case','one,one'],['--case','unknown'],['--group','unknown'],['--all','--case','one']])assert.throws(()=>select(catalog,args));
});

test('Select_DeferredAdmissionAndTimingBeforePhase11_AreLeftOutOfAllGroupAndFailedAndRejectedByCase',()=>{
  const manifest=require('./required-cases.json'),ids=rows=>rows.map(row=>row.id);
  for(const args of [['--all'],['--group','rendered']]){
    const selection=select(manifest,args);
    for(const id of ['rendered.admission','rendered.timing'])assert.ok(!ids(selection.selected).includes(id),args.join(' ')+' '+id);
    assert.ok(ids(selection.selected).includes('rendered.walkers'),args.join(' '));
    assert.deepEqual(selection.deferred,['rendered.timing','rendered.admission'],args.join(' '));
  }
  assert.equal(select(manifest,['--all']).selected.length,manifest.cases.length-2);
  // D-49 addendum of 2026-11-29: the two-player timing case is deferred to Phase 11 like admission.
  const timing=manifest.cases.find(row=>row.id==='rendered.timing');
  assert.ok(timing.deferredTo===11&&/D-49/.test(timing.deferredReason)&&/Run 2c/.test(timing.deferredReason)&&timing.roles.length===2);
  for(const id of ['rendered.admission','rendered.timing','rendered.timing.four-player'])
    assert.throws(()=>select(manifest,['--case','rendered.entry,'+id]),new RegExp('SELECTION_PLANNED '+id.replaceAll('.','\\.')));
  assert.deepEqual(ids(select(manifest,['--case','rendered.admission'],{planned:true}).selected),['rendered.admission']);
  assert.throws(()=>select(manifest,['--case','no.such.case']),/SELECTION_EMPTY_OR_UNKNOWN/);
  const previous={results:[{id:'rendered.admission',status:'fail'},{id:'rendered.timing',status:'fail'},{id:'rendered.walkers',status:'blocked'},
    {id:'rendered.entry',status:'pass'},{id:'no.such.case',status:'fail'}]};
  const repair=repairIds(manifest,previous);
  assert.deepEqual(repair,{ids:['rendered.walkers','no.such.case'],deferred:['rendered.admission','rendered.timing']});
  assert.throws(()=>select(manifest,['--case',repair.ids.join(',')]),/SELECTION_EMPTY_OR_UNKNOWN/,'an unknown failed ID still fails closed');
  assert.throws(()=>repairIds(manifest,{results:[{id:'rendered.admission',status:'fail'}]}),/NO_FAILED_CASES_BEFORE_PHASE_11 rendered\.admission/);
  assert.throws(()=>repairIds(manifest,{results:[{id:'rendered.entry',status:'pass'}]}),/NO_FAILED_CASES/);
});

test('prelaunch rejects every known affected analyzer, generated and register omission with a nonblank excuse',()=>{
  const path=require('node:path'),root=path.resolve(__dirname,'../../../..'),e=require('./evidence.cjs'),catalog=require('./catalog.cjs');
  const cases=e.read(path.join(root,'src/godot-game/tools/verification/required-cases.json')).cases,required=require('./selection-impact.cjs').affected(cases);
  const definition=e.read(path.join(root,'src/godot-game/tools/lan-checks/required-cases.json')),saved=catalog.validate(root,definition);
  assert.ok(required.length>=31);
  for(const id of required){const changed=structuredClone(saved);changed.selected.phase1=changed.selected.phase1.filter(value=>value!==id);
    changed.omitted.phase1.push({id,reason:'This nonblank excuse must not bypass known changed consumers.'});
    assert.throws(()=>catalog.validate(root,definition,changed),new RegExp('AFFECTED_PHASE1_OMITTED '+id.replaceAll('.','\\.')));
  }
});

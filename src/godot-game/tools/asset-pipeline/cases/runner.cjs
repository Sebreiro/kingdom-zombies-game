'use strict';

const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');

const ROOT = path.resolve(__dirname, '../../../../..');
const check = require('../check.cjs');
const content = require('../content.cjs');

function baseFixture() {
  const current = {revision:'1'.repeat(40), source:'2'.repeat(64), media:'3'.repeat(64),
    tool:'4'.repeat(64), build:'5'.repeat(64)};
  const reviewedAt = '2026-11-20T10:00:00.000Z';
  const startedAt = '2026-11-20T11:00:00.000Z';
  const finishedAt = '2026-11-20T11:01:00.000Z';
  const item = {id:'heldout.H01', runGroup:'G1-hub', expected:'Same-named source objects retain different identities'};
  const invocation = crypto.randomUUID();
  const report = {...current, schemaVersion:1, invocation, previousInvocation:null, kind:'initial', status:'pass',
    startedAt, finishedAt, selected:[item.id], outcomes:[{id:item.id, runGroup:item.runGroup, invocation,
      status:'pass', execution:'executed-now', expected:item.expected, observed:'Both observations retain separate source locators'}]};
  const review = {...current, schemaVersion:1, reviewedAt, independent:true, status:'complete', reportStatus:'issues_found',
    scope:'phase-04-whole-source', reviewedBy:'Test Reviewer', implementedBy:'Test Author', report:{sha256:'6'.repeat(64)},
    findings:[{id:'CR-01', severity:'high', summary:'Fixture finding'}]};
  const reportText = ['---',`reviewer: ${review.reviewedBy}`,`reviewed: ${reviewedAt}`,`revision: ${current.revision}`,
    `source: ${current.source}`,`media: ${current.media}`,`tool: ${current.tool}`,'findings:','  critical: 1','  warning: 0',
    '  info: 0','  total: 1','status: issues_found','---','','### CR-01 — Fixture finding','',
    '**Severity:** high  ','**File:** `src/godot-game/tools/gameplay-checks/rendered.cjs:10-12`',''].join('\n');
  const originalReport = {text:reportText,sha256:crypto.createHash('sha256').update(reportText).digest('hex')};
  const fixes = {schemaVersion:1, reviewReport:review.report.sha256, originalReport:originalReport.sha256,
    findings:[{id:'CR-01',status:'resolved',reason:'Fixture fix proof',proof:{id:'test-proof'}}]};
  const declarations = {report:reportText, originalReport,
    verifyProof:(finding,proof) => {assert.equal(finding.id,'CR-01');assert.equal(proof.id,'test-proof');}};
  const process = {role:'hub', pid:4242, startedAt, finishedAt, timedOut:false, crashed:false, exitCode:0,
    signal:null, streamsClosed:true, inputReleased:true, remainingPids:[]};
  return {current, item, report, review, fixes, declarations, process};
}

function rejectsInvalidWave() {
  const e = require('../evidence.cjs');
  const {current,review} = baseFixture();
  const relative = content.tempPath('tdd','04-30-wave-' + crypto.randomUUID());
  const ref = e.writeExclusive(ROOT,relative+'/sample.wav',Buffer.from('An exact digest does not make text into a WAV.'));
  const sample = {id:'AU-01/test-wave', version:'1', sampleSha256:ref.sha256};
  const verdict = {...current,...sample,kind:'listening',reviewer:'Test Reviewer',reviewedAt:review.reviewedAt,
    verdict:'pass',observations:'Synthetic fixture claim',files:[ref]};
  assert.throws(() => e.validateNamed(ROOT,verdict,'listening',sample,current), /EVIDENCE_WAV_FORMAT/,
    'Exact listening bytes must be a genuine WAV and must not gain a verdict from their extension');
}

function repairHistoryControls(reject) {
  const e=require('../evidence.cjs'), s=require('../scenarios.cjs');
  const {current,report:base}=baseFixture();
  const items=['heldout.H12','heldout.H13'].map(id=>({id,runGroup:'G1-hub',expected:id+' expected state'}));
  const [h12,h13]=items.map(row=>row.id), campaign=crypto.randomUUID();
  function report(kind,previous,cases,affected=[]) {
    const invocation=crypto.randomUUID(), startedAt=previous?.finishedAt??base.startedAt;
    const outcomes=cases.map(([index,status])=>({...items[index],invocation,status,execution:'executed-now',observed:'Detached history control'}));
    return {...current,campaign,schemaVersion:1,invocation,kind,previousInvocation:previous?.invocation??null,startedAt,
      finishedAt:new Date(Date.parse(startedAt)+1000).toISOString(),repairReason:kind==='focused'?'Scoped repair':undefined,
      selected:outcomes.map(row=>row.id),outcomes,newlyAffectedCaseIds:affected,status:outcomes.every(row=>row.status==='pass')?'pass':'fail'};
  }
  const initial=report('initial',null,[[0,'fail'],[1,'pass']]);
  const unrelated=report('focused',initial,[[1,'pass']]);
  const invalidFinal=report('final',unrelated,[[0,'pass'],[1,'pass']]);
  reject('focused-unrelated-H13-cannot-clear-H12',/EVIDENCE_REPAIR_PROOF.*heldout\.H12/,() => e.freshFinal(items,[initial,unrelated,invalidFinal],current));
  const repaired=report('focused',initial,[[0,'pass']]);
  const final=report('final',repaired,[[0,'pass'],[1,'pass']]);
  assert.equal(e.freshFinal(items,[initial,repaired,final],current),final);
  const partial=report('focused',initial,[[0,'pass'],[1,'invalid']],[h13]);
  const remaining=report('focused',partial,[[1,'pass']]);
  const rest=report('final',remaining,[[0,'pass'],[1,'pass']]);
  assert.equal(e.freshFinal(items,[initial,partial,remaining,rest],current),rest);
  reject('final-skips-unresolved-invalid-case',/EVIDENCE_REPAIR_PROOF/,() =>
    e.freshFinal(items,[initial,partial,report('final',partial,[[0,'pass'],[1,'pass']])],current));
  const selection={...current,groups:[{id:'G1-hub',cases:[h12,h13]}],selected:[
    {id:h12,dependencies:['src/godot-game/inspection/BuildingPreview.cs']},{id:h13,dependencies:['src/godot-game/inspection/CharacterPreview.cs']}]};
  const affected=s.repairAffected(selection,selection,['src/godot-game/inspection/CharacterPreview.cs']);
  assert.deepEqual(affected,[h13]);
  const previous={path:'detached/initial.json',sha256:'a'.repeat(64),bytes:1};
  const declaration={...current,campaign,kind:'focused',declaredAt:initial.startedAt,previousRun:previous,repairReason:partial.repairReason,
    caseIds:partial.selected,newlyAffectedCaseIds:[h13]};
  assert.deepEqual(s.attemptDeclaration(partial,declaration,selection,previous,affected).map(row=>row.id),[h12,h13]);
  reject('focused-report-does-not-match-own-declaration',/EVIDENCE_SET/,() =>
    s.attemptDeclaration(partial,{...declaration,caseIds:[h13]},selection,previous,affected));
  reject('focused-declaration-omits-real-new-impact',/EVIDENCE_SET/,() =>
    s.attemptDeclaration(partial,{...declaration,newlyAffectedCaseIds:[]},selection,previous,affected));
  reject('focused-declaration-substitutes-prior-input',/EVIDENCE_ATTEMPT_DECLARATION/,() =>
    s.attemptDeclaration(partial,{...declaration,previousRun:{...previous,bytes:2}},selection,previous,affected));
}

function controlRunner(context, name, run, controls = []) {
  const e = require('../evidence.cjs');
  function reject(id, pattern, action) {assert.throws(action,pattern,id);controls.push(id);}
  const result = run(reject);
  e.writeExclusive(context.directory,name+'-controls.json',{scope:'Synthetic source-only fixture records; no real windows, reviewers, listening or acceptance.',controls});
  return {controls,...result};
}

function pcmFixture() {
  const wav = Buffer.alloc(48);
  wav.write('RIFF',0);wav.writeUInt32LE(40,4);wav.write('WAVEfmt ',8);wav.writeUInt32LE(16,16);
  wav.writeUInt16LE(1,20);wav.writeUInt16LE(2,22);wav.writeUInt32LE(44100,24);wav.writeUInt32LE(176400,28);
  wav.writeUInt16LE(4,32);wav.writeUInt16LE(16,34);wav.write('data',36);wav.writeUInt32LE(4,40);wav.writeInt16LE(9,44);
  return wav;
}

function judgmentControls(context) {
  const e = require('../evidence.cjs');
  const result = controlRunner(context,'judgments',reject => {
    rejectsInvalidWave();
    const {current,report} = baseFixture();
    const root = context.directory;
    const file = e.writeExclusive(root,'fixture.wav',pcmFixture());
    const picture = e.writeExclusive(root,'fixture-image-reference.bin',Buffer.from('Synthetic image reference on detached fixture'));
    const authority = {id:'P1',statement:'Synthetic procedure text',criterion:'AC-22',cases:['heldout.H01']};
    const audio = audioJudgmentFixture(root,report,picture,reject);
    const final = {...report,outcomes:[{id:'heldout.H01',status:'pass',checkpoints:[{image:picture}]},audio]};
    const subjects = e.listeningSubjects(root,final), expected = e.listeningExpectations(root);
    const time = (at,delta) => new Date(Date.parse(at)+delta).toISOString();
    const row = (kind, id, fields) => ({...current,id,kind,reviewer:'Fixture Reviewer',reviewedAt:final.finishedAt,
      observations:'Synthetic check of file identity and verdict fields.',verdict:'pass',...fields});
    const listening = {...current,schemaVersion:2,invocation:final.invocation,verdicts:expected.map(item=>{
      const subject = {method:'actual-listening',caseId:audio.id,invocation:final.invocation,version:item.version,
        catalogSha256:item.catalogSha256,mediaIndex:subjects.media,reviewedAt:time(subjects.preparedAt,2000),
        listenerCapability:'actual-hearing',player:'Fixture player',outputDevice:'Fixture output'};
      if (item.kind==='mix') {
        const checkpoints = subjects.decisions.get(item.id);
        const files = [...new Map(checkpoints.flatMap(point=>point.files).map(ref=>[ref.path,ref])).values()];
        return row('mix',item.id,{...subject,checkpoints,files,playbackMethod:'live-native-mix',heardEveryCue:true,
          listenedFrom:final.startedAt,listenedThrough:final.finishedAt,
          findings:{swing:'Fixture swing',impact:'Fixture impact',confirmation:'Fixture confirmation',dayFire:'Fixture day',
            nightWind:'Fixture night',actionAndConfirmation:'Fixture action and confirmation'}});
      }
      const {wav,loop} = subjects.samples.get(item.id);
      return row('listening',item.id,{...subject,sample:item,sampleSha256:item.sampleSha256,files:loop?[wav,loop]:[wav],
        playbackMethod:loop?'repeated-loop-extract':'exact-wav-extract',heardEntireSample:true,heardLoopBoundaries:2,
        listenedFrom:time(subjects.preparedAt,10),listenedThrough:time(subjects.preparedAt,1500),
        findings:{suitability:'Fixture suitability',sourceIdentity:'Fixture source',onsetTail:'Fixture onset',silence:'Fixture silence',
          distortion:'Fixture distortion',music:'Fixture music',speech:'Fixture speech',loopSeam:'Fixture seam'}});
    })};
    const judgments = {...current,schemaVersion:1,invocation:final.invocation,verdicts:[row('judgment',authority.id,
      {method:'actual-named-review',statement:authority.statement,criterion:authority.criterion,caseIds:authority.cases,files:[picture]})]};
    const verify = (a,b=judgments,outcome=audio) => e.validateJudgments(root,a,b,current,expected,[authority],
      {...final,outcomes:[final.outcomes[0],outcome]});
    verify(listening,judgments);
    reject('absent-listening',/EVIDENCE_SET/,() => verify({...listening,verdicts:[]},judgments));
    reject('absent-judgment',/EVIDENCE_SET/,() => verify(listening,{...judgments,verdicts:[]}));
    const change = (data, fields, id=data.verdicts[0].id) => ({...data,verdicts:data.verdicts.map(row=>row.id===id?{...row,...fields}:row)});
    reject('listener-missing',/EVIDENCE_NAMED_LISTENING/,() => verify(change(listening,{reviewer:''}),judgments));
    reject('sample-version-stale',/EVIDENCE_LISTENING_SAMPLE/,() => verify(change(listening,{version:'2'}),judgments));
    reject('audio-review-output-only',/EVIDENCE_LISTENING_RUN/,() => verify(change(listening,{method:'successful-play'}),judgments));
    reject('audible-required-failure',/EVIDENCE_LISTENING_FAILED/,() => verify(change(listening,{verdict:'fail'}),judgments));
    reject('wrong-sample-digest',/EVIDENCE_AUDIO_SAMPLE_BINDING/,() => verify(change(listening,{sampleSha256:'f'.repeat(64)})));
    const sample = expected[0], loop = expected.find(row=>row.loopFrames);
    reject('unrelated-sample-route',/EVIDENCE_AUDIO_SAMPLE_BINDING/,() =>
      verify(change(listening,{sample:{...sample,routes:['other.route']}},sample.id)));
    reject('unrelated-sample-wav',/EVIDENCE_AUDIO_SAMPLE_BINDING/,() => verify(change(listening,{files:[file]})));
    reject('missing-listened-loop-iteration',/EVIDENCE_AUDIO_HEARD_FINDINGS/,() =>
      verify(change(listening,{heardLoopBoundaries:1},loop.id)));
    reject('historical-listening-context',/EVIDENCE_LISTENING_RUN/,() =>
      verify(change(listening,{invocation:crypto.randomUUID()})));
    reject('legacy-verdict-schema',/EVIDENCE_JUDGMENT_SET/,() => verify({...listening,schemaVersion:1}));
    reject('unrelated-mix-wav',/EVIDENCE_AUDIO_DECISION_WAV/,() => verify(change(listening,{files:[file]},'D-31')));
    reject('stale-mix-version',/EVIDENCE_LISTENING_SAMPLE/,() => verify(change(listening,{version:'2'},'D-32')));
    reject('missing-mix-listening',/EVIDENCE_SET/,() =>
      verify({...listening,verdicts:listening.verdicts.filter(row=>row.id!=='D-32')}));
    reject('other-decision-checkpoints',/EVIDENCE_AUDIO_DECISION_BINDING/,() =>
      verify(change(listening,{checkpoints:subjects.decisions.get('D-31')},'D-32')));
    reject('unrelated-mix-screenshot',/EVIDENCE_AUDIO_DECISION_BINDING/,() => {
      const checkpoints=structuredClone(subjects.decisions.get('D-32'));
      checkpoints[0].image=file;
      verify(change(listening,{checkpoints},'D-32'));
    });
    reject('mix-without-independent-heard-finding',/EVIDENCE_AUDIO_HEARD_FINDINGS/,() =>
      verify(change(listening,{findings:{dayFire:'Only one condition'}},'D-32')));
    reject('listening-outside-live-play',/EVIDENCE_AUDIO_DECISION_BINDING/,() =>
      verify(change(listening,{listenedFrom:final.finishedAt,listenedThrough:time(final.finishedAt,100)},'D-32')));
    reject('stale-owned-audio-draw',/EVIDENCE_AUDIO_DECISION_CHECKPOINT/,() => {
      const checkpoints=structuredClone(audio.checkpoints);
      const draw=e.document(root,checkpoints[0].draw);
      checkpoints[0].draw=e.writeExclusive(root,'old-audio-draw.json',{...draw,invocation:crypto.randomUUID()});
      verify(listening,judgments,{...audio,checkpoints});
    });
    reject('wrong-audio-draw-step-id',/EVIDENCE_AUDIO_DECISION_CHECKPOINT/,() => {
      const checkpoints=structuredClone(audio.checkpoints);
      checkpoints[0].draw=checkpoints[1].draw;
      verify(listening,judgments,{...audio,checkpoints});
    });
    reject('missing-actual-image',/EVIDENCE_JUDGMENT_IMAGE/,() => verify(listening,change(judgments,{files:[file]})));
    reject('prohibition-failure',/EVIDENCE_JUDGMENT_FAILED/,() => verify(listening,change(judgments,{verdict:'fail'})));
    reject('old-judgment-source',/EVIDENCE_IDENTITY/,() => verify(listening,change(judgments,{source:'f'.repeat(64)})));
    reject('wrong-judgment-statement',/EVIDENCE_JUDGMENT_RUN/,() => verify(listening,change(judgments,{statement:'Different prohibition'})));
    assert.equal(subjects.samples.size,93);
    assert.equal(new Set([...subjects.samples.values()].filter(row=>row.sample.pack==='packs/audio-interface-ambience.json')
      .map(row=>row.sample.variant)).size,27);
    assert.equal(subjects.decisions.size,2);
    return {audioExpectations:expected.length,sampleAndLoopRows:subjects.samples.size,mixDecisions:subjects.decisions.size,actualNamedVerdicts:0};
  });
  return result;
}

function audioJudgmentFixture(root,report,picture,reject) {
  const e = require('../evidence.cjs');
  const {AUDIO_CASE,AUDIO_PLAYBACK,template,validateDeclaration} = require('../rendered-contracts.cjs');
  const base = 'src/godot-game/';
  for (const file of ['content/audio/events.json','content/fixtures/audio-states.json','content/packs/audio-actions.json',
    'content/packs/audio-interface-ambience.json','assets/audio/actions.wav','assets/audio/interface-ambience.wav']) {
    // Logical record paths resolve to the physical game folder in both trees, as audioAuthority reads them.
    const target = content.inside(root,base+file);
    fs.mkdirSync(path.dirname(target),{recursive:true});
    fs.copyFileSync(content.inside(ROOT,base+file),target,fs.constants.COPYFILE_EXCL);
  }
  const authority = e.audioAuthority(root);
  const id = AUDIO_CASE, invocation = report.invocation;
  const steps = template(id).map(step=>({...step,action:'click',x:100,y:200,
    ...(step.openMenu?{openMenu:{x:110,y:210}}:{})}));
  const driver = {id,stimulus:'Fixture audio controls',steps};
  validateDeclaration(driver,{id});
  reject('missing-physical-audio-menu-open',/RENDERED_CASE_MENU/,()=>validateDeclaration({...driver,
    steps:steps.map(step=>step.id==='select-swing'?{...step,openMenu:null}:step)},{id}));
  const {masterPercent,effectsPercent,ambiencePercent}=authority.events.defaults;
  function clip(routeId,loop) {
    const route=authority.routes.get(routeId),sample=authority.sampleById.get(route.variants[0]);
    return {route:routeId,variant:sample.id,version:sample.version,wavSha256:sample.sha256,pcmSha256:sample.pcmSha256,
      bus:route.bus,gainLinear:route.gainLinear,loopFrames:loop?[0,sample.frames]:null,stateLoop:loop,playing:true,
      volumeDb:20*Math.log10(masterPercent*(loop?ambiencePercent:effectsPercent)*route.gainLinear/10000)};
  }
  let previous = null;
  const checkpoints = [...AUDIO_PLAYBACK].map(([step,{route,state}])=>{
    if (step==='play-impact'||step==='play-confirmation') previous=null;
    const play = {epoch:1,serial:(previous?.serial??0)+1,oneShots:(previous?.oneShots??0)+1,
      catalogVersion:authority.events.version,masterPercent,effectsPercent,ambiencePercent,muted:false,
      cue:clip(route,false),overlap:authority.states.get(state).slice().sort().map(route=>clip(route,true))};
    const native = (value) => ({id:62,value:value?JSON.stringify(value):null});
    const playback = e.audioPlayback(authority,step,native(previous),native(play));
    if (step==='play-day-swing') {
      const before=native(previous);
      const mutate=(name,pattern,edit)=>reject(name,pattern,()=>{
        const changed=structuredClone(play);
        edit(changed);
        e.audioPlayback(authority,step,before,native(changed));
      });
      mutate('wrong-selected-variant',/EVIDENCE_AUDIO_CLIP/,value=>{value.cue.variant='action.4872.full';});
      mutate('wrong-cue-route',/EVIDENCE_AUDIO_CLIP/,value=>{value.cue.route='melee.swing.club-bat';});
      mutate('wrong-playback-sample-version',/EVIDENCE_AUDIO_CLIP/,value=>{value.cue.version++;});
      mutate('wrong-cue-wav',/EVIDENCE_AUDIO_CLIP/,value=>{value.cue.wavSha256=value.overlap[0].wavSha256;});
      mutate('no-overlapping-action',/EVIDENCE_AUDIO_CLIP/,value=>{value.cue=null;});
      mutate('missing-active-ambience',/EVIDENCE_SET/,value=>{value.overlap.pop();});
      mutate('wrong-overlapping-ambience',/EVIDENCE_SET/,value=>{value.overlap[0]=clip('ambience.day-night.forest-night',true);});
      mutate('missing-live-loop-configuration',/EVIDENCE_AUDIO_LOOP/,value=>{value.overlap[0].loopFrames=null;});
      mutate('wrong-live-loop-configuration',/EVIDENCE_AUDIO_LOOP/,value=>{value.overlap[0].loopFrames[1]--;});
      mutate('wrong-effective-gain',/EVIDENCE_AUDIO_GAIN/,value=>{value.cue.volumeDb=-80;});
      mutate('muted-audio-playback',/EVIDENCE_AUDIO_MIX_SETTINGS/,value=>{value.muted=true;});
      reject('stale-native-audition-record',/EVIDENCE_AUDIO_PLAY_TRANSITION/,()=>e.audioPlayback(authority,step,before,before));
    }
    previous = play;
    const flags = {caseId:id,checkpoint:step,invocation,token:crypto.randomUUID()};
    const draw = e.writeExclusive(root,step+'-draw.json',{...flags,at:'2026-11-20T11:00:03.000Z',drawn:true,imageSha256:picture.sha256});
    const input = e.writeExclusive(root,step+'-input.json',{...flags,actionStartedAt:'2026-11-20T11:00:02.000Z'});
    return {id:step,playback,draw,input,image:picture};
  });
  return {id,invocation,status:'pass',checkpoints,listeningMedia:e.writeAuditionMedia(root,invocation)};
}

// The compiled native proof is derived from the trait discovery: a proof of another class or trait, an empty selection, a case
// that did not pass and another case's result each fail closed on synthetic run folders.
function nativeProofControls(context, reject) {
  const e = require('../evidence.cjs');
  const CLASS = 'KingdomZombies.Phase1.Tests.ContentNativePermissionTests';
  const hex = value => value.toString(16).padStart(64,'0');
  function build(name, {count = 3, passed = count, className = CLASS, trait = 'AssetPipelineCase=content.native-permissions', caseId = 'content.native-permissions'} = {}) {
    const nonce = crypto.randomUUID(), prefix = content.runsPath(nonce)+'/';
    const tests = [], results = [];
    for (let i = 0; i < count; i++) {
      const uid = hex(i), testUid = hex(100+i);
      const report = e.writeExclusive(context.directory,prefix+'case-'+i+'/tests.json',
        {results:{summary:{tests:1,passed:1,failed:0,skipped:0},tests:[{extra:{id:testUid}}]}});
      const first = {file:path.join(context.directory,report.path),sha256:report.sha256};
      const dummy = record => ({file:path.join(context.directory,prefix+'case-'+i+'/'+record),sha256:'0'.repeat(64)});
      tests.push({uid,testUid});
      results.push({uid,testUid,records:[first,...['xunit.command.json','xunit.exit.json','xunit.stdout.log','xunit.stderr.log'].map(dummy)]});
    }
    const selection = e.writeExclusive(context.directory,prefix+'native-permissions-selection.json',{class:className,trait,tests});
    const execution = e.writeExclusive(context.directory,prefix+'native-permissions-execution.json',
      {selected:count,passed,failed:0,skipped:0,results});
    const result = e.writeExclusive(context.directory,prefix+'result.json',
      {nonce,caseId,status:'pass',observations:{compiled:{selected:count,passed:count,skipped:0}}});
    return {record:{selection,execution},result,name};
  }
  const verify = proof => e.validateNativeHostProof(context.directory,proof.record,proof.result);
  verify(build('accepted'));
  reject('native-proof-wrong-class',/EVIDENCE_NATIVE_HOST_EXECUTION/,() => verify(build('wrong-class',{className:'Other.Tests.Other'})));
  reject('native-proof-wrong-trait',/EVIDENCE_NATIVE_HOST_EXECUTION/,() => verify(build('wrong-trait',{trait:'Case=other'})));
  reject('native-proof-empty-selection',/EVIDENCE_NATIVE_HOST_RESULT/,() => verify(build('empty',{count:0})));
  reject('native-proof-unexecuted-case',/EVIDENCE_NATIVE_HOST_EXECUTION/,() => verify(build('unexecuted',{passed:2})));
  reject('native-proof-other-case',/EVIDENCE_NATIVE_HOST_RESULT/,() => verify(build('other-case',{caseId:'content.census'})));
}

function artifactControls(context) {
  const e = require('../evidence.cjs');
  return controlRunner(context,'artifacts',reject => {
    repairHistoryControls(reject);
    const {current} = baseFixture();
    const source = 'function chooseExact() { return 7; }';
    const file = e.writeExclusive(context.directory,'test-source.cjs',Buffer.from(source + '\n'));
    const symbol = {path:file.path,member:'chooseExact',signature:'chooseExact()',line:1,sourceLine:source};
    nativeProofControls(context,reject);
    const expected = {files:[file.path],cases:['sample.case'],archives:[]};
    const audit = {...current,schemaVersion:1,sourceSymbols:[symbol],archives:[]};
    const inventory = {...current,schemaVersion:1,files:[file],sourceSymbols:[symbol],caseExports:expected.cases,archives:[]};
    const verify = (value, proof=audit) => e.validateArtifactInventory(context.directory,value,expected,proof,current);
    verify(inventory);
    reject('omitted-source-file',/EVIDENCE_SET/,() => verify({...inventory,files:[]}));
    reject('changed-source-bytes',/EVIDENCE_HASH/,() => verify({...inventory,files:[{...file,bytes:file.bytes+1}]}));
    reject('omitted-symbol',/EVIDENCE_SET/,() => verify({...inventory,sourceSymbols:[]}));
    reject('unreal-source-symbol',/EVIDENCE_SYMBOL_SOURCE/,() => {
      const fake={...symbol,member:'forged',signature:'forged()'};
      verify({...inventory,sourceSymbols:[fake]},{...audit,sourceSymbols:[fake]});
    });
    reject('missing-case-export',/EVIDENCE_SET/,() => verify({...inventory,caseExports:[]}));
    reject('older-audit-build',/EVIDENCE_IDENTITY/,() => verify(inventory,{...audit,build:'f'.repeat(64)}));
    return {verifiedFixtureFiles:inventory.files.length};
  });
}

if (require.main === module) {
  require('node:test').test('listening evidence rejects non-WAV bytes with an exact digest', rejectsInvalidWave);
} else {
  const base = {group:'runner',importance:'Critical',needsGameWindow:false,runGroup:'G0-runner',
    requirements:['ASSET-01','ASSET-02','ASSET-03','ASSET-04','ASSET-05'],acceptance:['AC-17','AC-19','AC-20'],
    tags:['source-only','runner','acceptance-integrity'],setup:'Fixed current source and invocation-owned negative fixtures',
    reset:'Keep original fixtures, review records and every prior invocation immutable'};
  check.registerCase('acceptance.judgments',{...base,order:302,title:'Named current media and separate prohibition judgments',
    rationale:'A missing or stale listening or real named verdict cannot support actual acceptance',
    actions:['Authenticate actual PCM WAV format, exact sample and version, and independent named verdict receipts','Check one distinct named result for each prohibition and exact current case images'],
    expected:'Every missing, stale, forged or failed named result rejects without mechanical listening or visual credit',
    evidence:['judgments-controls.json','result.json']},judgmentControls);
  check.registerCase('acceptance.artifacts-source',{...base,order:305,title:'Detached artifact inventory and receipt-history controls',
    rationale:'Source qualification must expose invalid evidence independently of the final closure result',
    actions:['Validate detached artifact, source signature and native permission controls','Reject repair histories whose focused runs do not cover each earlier failure'],
    expected:'Every omitted, changed or forged artifact, symbol, native proof or repair history is rejected',
    evidence:['artifacts-controls.json','result.json']},artifactControls);
}

module.exports = {baseFixture,rejectsInvalidWave,controlRunner,pcmFixture,judgmentControls,artifactControls};

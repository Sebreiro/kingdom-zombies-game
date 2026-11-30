'use strict';
const {launch:dotnetLaunch}=require('../dotnet.cjs');
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),os=require('node:os');
const {spawnSync}=require('node:child_process');
const baseline=require('../verification/check.cjs'),e=require('./evidence.cjs');
const {run:command}=require('./processes.cjs');
const {observed}=require('./network.cjs');
const workspace=require('../workspace-paths.cjs');
const {hash,requireTrue}=e;
// A planned case (06-CONTEXT D-49: deferredTo or a four-player form) never runs from --all, --group or --failed before
// its owning phase. --all and --group report only deferredTo rows as deferred; the four-player forms are not catalog
// rows, so they are simply never selected there. --case rejects it unless the shared runner, whose catalog owns the
// planned lifecycle, asks for it. Unknown IDs fail closed in every mode.
function select(catalog,args,{planned:allowPlanned=false}={}){
  requireTrue(args.length===1&&['--list','--all'].includes(args[0])||args.length===2&&['--case','--group','--failed'].includes(args[0]),'USAGE: --list | --all | --case ID[,ID] | --group GROUP | --failed REPORT');
  requireTrue(Array.isArray(catalog.cases)&&catalog.cases.length>0,'CATALOG_EMPTY');
  requireTrue(new Set(catalog.cases.map(row=>row.id)).size===catalog.cases.length,'CATALOG_DUPLICATE');
  const {expand,planned}=require('./catalog.cjs'),runs=expand(catalog.cases),known=new Map(runs.map(row=>[row.id,row]));requireTrue(known.size===runs.length,'CATALOG_DUPLICATE');
  const split=rows=>({selected:rows.filter(row=>!planned(row)),deferred:rows.filter(planned).map(row=>row.id)});
  if(args[0]==='--list')return {list:true,selected:catalog.cases};
  if(args[0]==='--all')return {all:true,...split(catalog.cases)};
  if(args[0]==='--failed')return {repair:args[1]};
  if(args[0]==='--group'){const rows=catalog.cases.filter(row=>row.group===args[1]);requireTrue(rows.length>0,'SELECTION_EMPTY_OR_UNKNOWN');
    const selection=split(rows);requireTrue(selection.selected.length>0,'SELECTION_PLANNED '+selection.deferred.join(','));return selection;}
  const ids=args[1].split(',');requireTrue(new Set(ids).size===ids.length,'SELECTION_DUPLICATE');
  requireTrue(ids.every(id=>id.length>0&&known.has(id)),'SELECTION_EMPTY_OR_UNKNOWN');
  const early=ids.filter(id=>planned(known.get(id)));requireTrue(allowPlanned||early.length===0,'SELECTION_PLANNED '+early.join(','));
  return {selected:ids.map(id=>known.get(id)),deferred:[]};
}
// The previous report's failed or blocked IDs to rerun, and the planned ones left to their owning phase.
function repairIds(catalog,previous){
  const failed=previous.results.filter(row=>row.status!=='pass').map(row=>row.id);requireTrue(failed.length>0,'NO_FAILED_CASES');
  const {required,deferred}=require('./catalog.cjs').runnable(failed,catalog.cases);
  requireTrue(required.length>0,'NO_FAILED_CASES_BEFORE_PHASE_11 '+deferred.join(','));return {ids:required,deferred};
}
const deferredNote=ids=>'Deferred to Phase 11 (06-CONTEXT D-49), not run: '+ids.join(', ');
function inputManifest(){return {inputs:['src','.editorconfig','docs/code','docs/architecture','docs/workflow/local-testing.md','docs/workflow/ai-collaboration.md','.planning/phases/03-four-player-lan-foundation/03-SCENARIOS.md','.planning/phases/03-four-player-lan-foundation/03-SELECTION.json']};}
function environment(root){return {...workspace.isolationEnv(root),
  CustomAfterMicrosoftCommonTargets:path.join(root,'src/godot-game/tools/lan-checks/reviewed-source.targets')};}
function createIdentity(root){
  const buildRevision=process.env.SourceRevisionId??null;
  requireTrue(buildRevision===null||/^[a-f0-9]{40}$/.test(buildRevision),'BUILD_REVISION_MALFORMED');
  const env=environment(root),version=spawnSync('dotnet',['--version'],{cwd:dotnetLaunch(root,'dotnet',[]).cwd,env,encoding:'utf8',windowsHide:true,timeout:12000});requireTrue(version.status===0,'DOTNET_MISSING');
  const revision=spawnSync('git',['rev-parse','HEAD'],{cwd:root,encoding:'utf8',windowsHide:true});requireTrue(revision.status===0,'REVISION_UNAVAILABLE');
  const operatingSystem={platform:process.platform,architecture:process.arch,release:os.release(),version:os.version()};
  return {platform:process.platform+'-'+process.arch,os:operatingSystem,osFingerprint:hash(JSON.stringify(operatingSystem)),
    input:baseline.snapshot(root,inputManifest()).sha256,revision:revision.stdout.trim(),buildRevision,
    tool:hash(JSON.stringify({node:process.version,dotnet:version.stdout.trim(),pins:hash(fs.readFileSync(path.join(root,'src/godot-game/tools/verification/toolchain.json'))),
      testBinary:hash(fs.readFileSync(path.join(root,'src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll')))}))};
}
async function csharp(context,item){
  const env={...context.env,PHASE1_ROOT:context.root,PHASE1_RESULT_DIRECTORY:context.directory,
    PHASE1_NONCE:context.nonce,PHASE1_INPUT:context.input,PHASE1_TOOL:context.tool,PHASE1_PLATFORM:context.platform};
  const timeout=item.csharpTimeoutMs??180000;
  requireTrue(Number.isSafeInteger(timeout)&&timeout>0&&timeout<=600000,'CSHARP_CASE_TIMEOUT '+item.id);
  let run;
  try{run=await command('dotnet',[path.join(context.root,'src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll'),
    '--filter-method',item.test,'--report-xunit-ctrf','--report-xunit-ctrf-filename',item.id+'.ctrf.json','--results-directory',context.directory],{cwd:dotnetLaunch(context.root,'dotnet',[]).cwd,env},timeout);}
  catch(error){fs.writeFileSync(path.join(context.directory,item.id+'.console.log'),JSON.stringify(error.record??{error:error.stack},null,2),{flag:'wx'});throw error;}
  fs.writeFileSync(path.join(context.directory,item.id+'.console.log'),run.stdout+run.stderr,{flag:'wx'});
  const report=e.read(path.join(context.directory,item.id+'.ctrf.json'));
  requireTrue(report.results.summary.tests===1&&report.results.summary.passed===1&&report.results.summary.failed===0,'TEST_EXECUTION_COUNT');
  const proof=e.read(path.join(context.directory,item.id+'.proof.json'));
  for(const key of ['nonce','input','tool','platform'])requireTrue(proof[key]===context[key],'PROOF_IDENTITY '+key);
  requireTrue(proof.id===item.id&&proof.status==='pass'&&proof.evidence.length>0,'PROOF_SUBJECT');
  return {...proof,revision:context.revision,osFingerprint:context.osFingerprint,testReport:item.id+'.ctrf.json',artifacts:[...proof.evidence,item.id+'.ctrf.json'].map(file=>({path:file,sha256:hash(fs.readFileSync(e.inside(context.directory,file)))}))};
}
async function main(root,args){
  const catalog=e.read(path.join(root,'src/godot-game/tools/lan-checks/required-cases.json'));
  if(args[0]==='--verify-completion'){
    requireTrue(args.length===2,'USAGE_COMPLETION');const index=e.read(e.inside(root,args[1]));
    const current=createIdentity(root);const result=e.verifyCompletion(root,index,catalog.cases,current);console.log(JSON.stringify(result));return result;
  }
  const selection=select(catalog,args);
  if(selection.list){require('./catalog.cjs').validate(root,catalog);console.log(JSON.stringify(selection.selected,null,2));return;}
  let repairOf;
  if(selection.repair){
    const file=e.inside(root,selection.repair),previous=e.read(file);requireTrue(previous.schemaVersion===2&&Array.isArray(previous.results),'REPAIR_REPORT_SCHEMA');
    e.exact(previous.selected,previous.results.map(row=>row.id),'repair baseline');
    const {ids,deferred}=repairIds(catalog,previous);
    Object.assign(selection,{selected:select(catalog,['--case',ids.join(',')]).selected,deferred});repairOf={path:selection.repair,sha256:hash(fs.readFileSync(file)),nonce:previous.nonce};
  }
  if(selection.deferred.length)console.log(deferredNote(selection.deferred));
  const nonce=crypto.randomUUID(),identity=createIdentity(root),directory=workspace.locations(root).runs('lan-checks',identity.platform,nonce);
  fs.mkdirSync(directory,{recursive:true});fs.writeFileSync(path.join(directory,'observation.owner'),nonce,{flag:'wx'});
  const context={root,directory,nonce,...identity,env:environment(root)};
  fs.writeFileSync(path.join(directory,'inputs.json'),JSON.stringify(baseline.snapshot(root,inputManifest()),null,2),{flag:'wx'});
  const startedAt=Date.now(),results=[];let prelaunchReview,selectionSha256,inherited,launches=[];
  const native=selection.selected.filter(row=>row.needsGameWindow);
  for(const item of selection.selected.filter(row=>!row.needsGameWindow)){
    console.log('Checking '+item.id);
    try{const result=item.implementation==='csharp'?await csharp(context,item):item.id==='runner.timing'?await require('./rendered.cjs').timingControl(context,item):await observed(context,item);
      e.reconcile([item],[result],context);results.push(result);
    }catch(error){fs.writeFileSync(path.join(directory,item.id+'.failure.log'),error.stack,{flag:'wx'});results.push({id:item.id,status:'fail',...identity,nonce,message:error.message,stack:error.stack});}
  }
  if(native.length)try{
    requireTrue(results.every(row=>row.status==='pass'),'NONWINDOW_PREREQUISITE_FAILED');
    const gate=require('./catalog.cjs').prelaunch(root,context);prelaunchReview=gate.review;selectionSha256=gate.selection.sha256;
    if(selection.all)inherited=await require('./inherited.cjs').run(context,gate.savedSelection);
    requireTrue(!inherited||inherited.nativeAllowed,'INHERITED_PREREQUISITE_FAILED '+inherited?.nativeBlockers.join(','));
    const rendered=await require('./scenarios.cjs').run(context,native);results.push(...rendered.results);launches=rendered.launches;
  }catch(error){for(const item of native)if(!results.some(row=>row.id===item.id))results.push({id:item.id,status:'blocked',...identity,nonce,message:error.message});}
  for(const result of results.filter(row=>row.status==='pass'))try{e.reconcile([selection.selected.find(item=>item.id===result.id)],[result],context);}catch(error){result.status='fail';result.message=error.message;}
  if(baseline.snapshot(root,inputManifest()).sha256!==context.input)for(const result of results){result.status='fail';result.message='SOURCE_CHANGED';}
  const status=results.length===selection.selected.length&&results.every(row=>row.status==='pass')&&(!inherited||inherited.status==='pass')?'pass':'fail';
  const summary={schemaVersion:2,...identity,nonce,status,selected:selection.selected.map(row=>row.id),deferred:selection.deferred,results,repairOf,prelaunchReview,selectionSha256,inherited,
    startedAt,finishedAt:Date.now(),launches,gameWindows:launches.length,scope:native.length?'Windows 1280x720 local; no VM':'headless diagnostics and pure proofs only'};
  for(const result of results)fs.writeFileSync(path.join(directory,result.id+'.result.json'),JSON.stringify(result,null,2),{flag:'wx'});
  fs.writeFileSync(path.join(directory,'summary.json'),JSON.stringify(summary,null,2),{flag:'wx'});
  console.log(status.toUpperCase()+' '+results.filter(row=>row.status==='pass').length+'/'+selection.selected.length+'; '+path.relative(root,path.join(directory,'summary.json')));
  for(const result of results.filter(row=>row.status!=='pass'))console.error(result.id+': '+result.message);
  for(const result of inherited?.commands??[])if(result.status!=='pass')console.error('Inherited '+result.family+' '+result.args.join(' ')+': '+result.status+' '+result.reason);
  if(status!=='pass')process.exitCode=1;return summary;
}
module.exports={main,select,repairIds,csharp,requireTrue,hash,inputManifest,createIdentity,environment};
if(require.main===module)main(path.resolve(__dirname,'../../../..'),process.argv.slice(2)).catch(error=>{console.error(error.stack);process.exitCode=1;});

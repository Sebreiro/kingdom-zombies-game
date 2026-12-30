'use strict';
const fs=require('node:fs'),path=require('node:path');
const {isDeepStrictEqual:equal}=require('node:util');
const runner=require('../check.cjs');
const {ROOT,inside,bytes,document,write,hash,need,tempPath}=require('../content.cjs');
const {pcm}=require('../case-support.cjs');
const PACK='src/godot-game/content/packs/audio-actions.json';
const BANK='src/godot-game/assets/audio/actions.wav';
const APPROVAL={id:'creator-au01-15-v1',provenance:'creator-user-chat-attestation',listener:'creator/user',
  statement:'All is approved',observedAtUtc:'2026-11-18T10:25:36Z',personalName:null,outputDevice:null,playbackMethod:null,
  hearingTimestamp:null,detailedObservations:null,assistantHearing:false,finalNativeMixApproved:false,
  scope:'Presented forty full sources and forty-four version1 adaptations for AU-01 through AU-15 source/category uses only',
  presentedManifestSha256:'826ba6acae7cf2a3b07c18903a0f18756e22893cf16748292513051f048daf69',
  presentedPacketSha256:'f37896dadfd5154a2f1c34d47f16f5714fc5bc2b349641159a893eb5eacc73c8',
  bankSha256:'fb173a9863cbc2ba1989cea83afddea3497d22bc760ba28803b9d5e8a545e144',
  sampleMatrixSha256:'940fbad18d29117fc43b1b54ca8560ee195aa3a593abe54d35d481ade8fa5f49',
  categoryMatrixSha256:'bff01047498c5af631f380437e19bab26cb805deba806f09e9e5e32f3e8a7e4a'};
const approvedListening=()=>({status:'Approved by creator attestation',listener:'creator/user',verdict:'accepted',approvalId:APPROVAL.id});
// Independent exact asset-plan anchors. A name is a candidate, never a hearing verdict.
const CANDIDATES=[
  [3294,'citizen_run01'],[4949,'citizen_run02'],[3369,'knight_newattack1'],[4872,'knight_newattack2'],
  [5123,'troll_hits_player'],[2880,'Greed_Archer_Take_Damage_Blunt_02'],[3700,'Greed_Archer_Take_Damage_Arrow_05'],
  [4523,'wall_wood_wreck'],[3574,'wall_iron_wreck01'],[3288,'arrow_shoot'],[5476,'arrow_generic_hit'],
  [3640,'arrow_hit_ground'],[4434,'arrow_hit_wall1'],[5020,'arrow_hit_wall2'],[3357,'arrow_hit_bunny'],
  [4692,'arrow_hits_portal01'],[2790,'lizard_spitexplosion_altv'],[2864,'troll_movement14'],[3150,'troll_charge01'],
  [3131,'Greed_Archer_Die_01'],[2804,'Greed_Knight_Death_02'],[3554,'sfx_greed_crusher_die_01'],
  [5736,'player_loses_crown01'],[3944,'deer_jump_v2'],[4247,'deer_is_killed'],[3811,'sfx_critter_hare_die_01'],
  [5272,'worker_hammer_wood01'],[3945,'worker_hammer_wood02'],[3804,'worker_hammer_iron01'],[5176,'worker_hammer_iron02'],
  [4611,'payment_choptree01'],[3741,'worker_chops_tree01'],[3672,'worker_chops_tree02'],[2862,'payment_build'],
  [4543,'wall_completed'],[4245,'ironbuilding_complete'],[4169,'troll_hitwallwood01'],[4041,'troll_hitwalliron01'],
  [5654,'wall_wood_wreck2'],[5154,'wall_iron_wreck02']
];
const COVERAGE=[
  ['AU-01','Survivor footsteps / walk / sprint / carrying / retreat',[3294,4949],'Footfalls rather than hooves; readable walking and sprint cadence.'],
  ['AU-02','Jump takeoff / landing',[3294,4949],'Can the short footfall trims read as human takeoff and landing without speech?'],
  ['AU-03','Fist / knife / machete / club / bat swings',[3369,4872],'Identify usable swing-only regions and any missing fist/wood/metal identity.'],
  ['AU-04','Flesh / armor impacts',[5123,2880,3700],'Identify flesh versus armor contacts and unwanted fantasy creature identity.'],
  ['AU-05','Equipment condition reaches zero',[4523,3574],'Do the 140ms crack/clink trims read as small equipment breakage, without building collapse?'],
  ['AU-06','Ordinary / tower bow release',[3288],'Does the complete short release read sharply without unrelated handling?'],
  ['AU-07','Arrow terrain / wood / metal / prey / portal contact',[5476,3640,4434,5020,3357,4692],'Classify the actual material of each first-hit contact.'],
  ['AU-08','Spit windup / release / direct hit',[2790],'Is any actual wet region usable without fire/explosion identity? Name exact seconds or reject.'],
  ['AU-09','Zombie movement / attack / hit / death',[2864,3150,3131,2804,3554,2880,3700],'Which portions fit shared undead actions; which retain an inappropriate creature identity?'],
  ['AU-10','Survivor damage / death / control succession',[5123,5736],'Can any loss-cue portion communicate restrained death/succession without music or crown loss?'],
  ['AU-11','Prey flee / hit / death',[3944,4247,3811,3357],'Confirm deer/rabbit identity and suitability of flee/hit/death variants.'],
  ['AU-12','Paid wood / metal building and repair',[5272,3945,3804,5176],'Classify wood/metal contacts; assess randomized work variants.'],
  ['AU-13','Tree mark / chop / fall',[4611,3741,3672,4523,5654],'Identify mark/chop/fall candidates; exclude coin-yield or pickup implication.'],
  ['AU-14','Build / upgrade begin and complete',[2862,4543,4245],'Confirm short noticeable start and single completion cues; identify musical content.'],
  ['AU-15','Wood / metal defense hit / collapse',[4169,4041,4523,5654,3574,5154],'Classify material impacts and collapse tails independently.']
];
const ids=()=>COVERAGE.map(x=>x[0]);
const sourceChannels=id=>[2880,3700,3131,3554,3811].includes(id)?1:2;
function validateApproval(pack){
  need(equal(pack.approval,APPROVAL),'AUDIO_APPROVAL_SCOPE');
  need(pack.status==='approved-production-source'&&equal(pack.listening,approvedListening()),'AUDIO_FALSE_AUDITION');
  need(pack.bank.sha256===APPROVAL.bankSha256&&hash(JSON.stringify(pack.samples.map(({listening,...sample})=>sample)))===APPROVAL.sampleMatrixSha256,
    'AUDIO_UNAPPROVED_SAMPLE');
  need(hash(JSON.stringify(pack.categories.map(({status,suitability,...category})=>category)))===APPROVAL.categoryMatrixSha256,'AUDIO_UNAPPROVED_CATEGORY');
}
function inputs(){return Object.fromEntries(['tools/phase4/cases/audio.cjs',PACK,BANK].map(x=>[x,hash(bytes(ROOT,x))]));}
function validate(pack,bank){
  const format=pcm(bank);
  need(pack.schemaVersion===1&&pack.id==='audio-actions'&&pack.version===1,'AUDIO_PACK_ID');
  need(equal(pack.categories.map(x=>x.id),ids()),'AUDIO_CATEGORY_IDS');
  need(hash(bank)===pack.bank.sha256,'AUDIO_BANK_HASH');
  need(format.frames===pack.bank.frames&&format.rate===pack.bank.rate&&format.channels===pack.bank.channels,'AUDIO_BANK_FORMAT');
  need(pack.samples.length===44&&new Set(pack.samples.map(x=>x.id)).size===44,'AUDIO_SAMPLE_IDS');
  need(pack.donorPolicy.synthesisPerformed===false&&pack.donorPolicy.unsuitabilityClaims.length===0,'AUDIO_FALSE_DONOR_REJECTION');
  need(equal(pack.listening,approvedListening()),'AUDIO_FALSE_AUDITION');
  const audio=bank.subarray(44),intervals=[];
  for(const sample of pack.samples){
    const anchor=CANDIDATES.find(x=>x[0]===sample.candidateId);
    need(anchor&&sample.candidateName===anchor[1]&&sample.source.owner==='resources.assets'&&sample.source.type==='AudioClip'&&
      sample.source.objectId===anchor[0]&&sample.source.name===anchor[1],'AUDIO_SOURCE_IDENTITY',sample.id);
    need(sample.version===1&&sample.channels===2&&sample.rate===44100&&sample.sampleWidth===2,'AUDIO_SAMPLE_FORMAT',sample.id);
    need(sample.original.channels===sourceChannels(sample.candidateId)&&sample.original.rate===44100&&sample.original.sampleWidth===2&&
      sample.channelTransform===(sourceChannels(sample.candidateId)===1?'duplicate-mono-to-stereo':'preserve-stereo'),'AUDIO_SOURCE_FORMAT',sample.id);
    need(equal(sample.listening,approvedListening()),'AUDIO_FALSE_AUDITION',sample.id);
    need(equal(sample.preservation.originalsBefore,sample.preservation.originalsAfter)&&sample.preservation.verifiedAfter,'AUDIO_ORIGINAL_MUTATION',sample.id);
    const [start,end]=sample.regionFrames,[trimStart,trimEnd]=sample.trimFrames;
    need([start,end,trimStart,trimEnd,sample.frames].every(Number.isSafeInteger)&&start>=0&&end<=format.frames&&end>start&&
      end-start===sample.frames&&trimStart>=0&&trimEnd<=sample.original.frames&&trimEnd-trimStart===sample.frames,'AUDIO_REGION',sample.id);
    need(sample.durationSeconds===sample.frames/sample.rate&&sample.loop===null&&Number.isFinite(sample.gainDb)&&
      sample.gainLinear>0&&sample.gainLinear<=1&&Math.abs(20*Math.log10(sample.gainLinear)-sample.gainDb)<1e-12,'AUDIO_SAMPLE_METADATA',sample.id);
    const region=audio.subarray(start*4,end*4);need(hash(region)===sample.pcmSha256,'AUDIO_REGION_HASH',sample.id);
    let peak=0,nonzero=0,squares=0,clipped=0;
    for(let offset=0;offset<region.length;offset+=2){const value=region.readInt16LE(offset);peak=Math.max(peak,Math.abs(value));nonzero+=value!==0;squares+=value*value;clipped+=Math.abs(value)>=32767;}
    need(nonzero>0&&peak>0&&peak<=24575&&clipped===0,'AUDIO_PCM_DOMAIN',sample.id);
    need(sample.technical.peak===peak&&sample.technical.nonzeroSamples===nonzero&&sample.technical.fullScaleSamples===clipped&&
      Math.abs(sample.technical.rms-Math.sqrt(squares/(region.length/2)))<1e-8,'AUDIO_TECHNICAL_METADATA',sample.id);
    intervals.push([start,end]);
  }
  intervals.sort((a,b)=>a[0]-b[0]);need(intervals.every((x,i)=>i===0||x[0]>=intervals[i-1][1]),'AUDIO_REGION_OVERLAP');
  for(let i=0;i<COVERAGE.length;i++){
    const actual=pack.categories[i],expected=COVERAGE[i],role=actual.id==='AU-02'?'jump-trim':actual.id==='AU-05'?'break-trim':'full';
    need(equal(actual.candidateIds,expected[2])&&actual.title===expected[1]&&actual.question===expected[3],'AUDIO_CATEGORY_CONTRACT',actual.id);
    need(equal(actual.sampleIds,pack.samples.filter(x=>expected[2].includes(x.candidateId)&&x.id.endsWith('.'+role)).map(x=>x.id)),
      'AUDIO_CATEGORY_BINDING',actual.id);
    need(actual.status==='Selected by creator attestation'&&actual.suitability==='Approved for the presented source/category use','AUDIO_FALSE_AUDITION',actual.id);
  }
  need(new Set(pack.samples.filter(x=>x.id.endsWith('.full')).map(x=>x.pcmSha256)).size===40,'AUDIO_FALSE_REUSE');
  validateApproval(pack);
  return {categories:15,candidates:40,variants:44,frames:format.frames,seconds:format.frames/44100,clippedOutputSamples:0,listening:pack.listening,approval:pack.approval};
}
async function technical(context){
  const before=inputs();write(context.directory,'inputs.json',before);
  const pack=document(ROOT,PACK),bank=bytes(ROOT,BANK);const result=validate(pack,bank);
  const controls=[];
  for(const [name,code,edit]of [
    ['wrong-category','AUDIO_CATEGORY_IDS',x=>{x.categories[0].id='AU-30';}],
    ['known-valid-wrong-source','AUDIO_SOURCE_IDENTITY',x=>{x.samples[0].source.objectId=3288;}],
    ['wrong-bank-hash','AUDIO_BANK_HASH',x=>{x.bank.sha256='0'.repeat(64);}],
    ['region-rebound','AUDIO_REGION_HASH',x=>{x.samples[0].pcmSha256=x.samples[1].pcmSha256;}],
    ['fractional-frame','AUDIO_REGION',x=>{x.samples[0].regionFrames[0]=0.5;}],
    ['wrong-rate','AUDIO_SAMPLE_FORMAT',x=>{x.samples[0].rate=48000;}],
    ['wrong-channel','AUDIO_SAMPLE_FORMAT',x=>{x.samples[0].channels=1;}],
    ['false-listener','AUDIO_FALSE_AUDITION',x=>{x.listening.listener='invented';}],
    ['unsupported-unsuitability','AUDIO_FALSE_DONOR_REJECTION',x=>{x.donorPolicy.unsuitabilityClaims.push('unsupported');}],
    ['wrong-category-binding','AUDIO_CATEGORY_BINDING',x=>{x.categories[0].sampleIds=['action.3288.full'];}],
    ['original-mutation','AUDIO_ORIGINAL_MUTATION',x=>{x.samples[0].preservation.originalsAfter[0].sha256='0'.repeat(64);}],
    ['false-peak','AUDIO_TECHNICAL_METADATA',x=>{x.samples[0].technical.peak++;}],
    ['unsupported-approval','AUDIO_APPROVAL_SCOPE',x=>{x.approval.statement='approved';}],
    ['invented-personal-name','AUDIO_APPROVAL_SCOPE',x=>{x.approval.personalName='invented';}],
    ['invented-device','AUDIO_APPROVAL_SCOPE',x=>{x.approval.outputDevice='invented';}],
    ['unapproved-wav-hash','AUDIO_UNAPPROVED_SAMPLE',x=>{x.samples[0].sha256='0'.repeat(64);}],
    ['unapproved-source-hash','AUDIO_UNAPPROVED_SAMPLE',x=>{x.samples[0].source.stream.sha256='0'.repeat(64);}],
    ['unapproved-version','AUDIO_SAMPLE_FORMAT',x=>{x.samples[0].version=2;}]
  ]){
    const subject=structuredClone(pack);edit(subject);let failure;
    try{validate(subject,bank);}catch(error){failure=error.message;}
    need(failure?.split(' ')[0]===code,'AUDIO_NEGATIVE_CONTROL',name+' '+failure);controls.push({name,expectedDiagnostic:code,actual:failure});
    validate(pack,bank);
  }
  let truncated;try{validate(pack,bank.subarray(0,100));}catch(error){truncated=error.message;}
  need(truncated?.split(' ')[0]==='WAV_HEADER','AUDIO_TRUNCATION_CONTROL');controls.push({name:'truncated-bank',actual:truncated});
  need(equal(before,inputs()),'AUDIO_INPUT_CHANGED');write(context.directory,'negative-controls.json',controls);
  const complete={...result,negativeControls:controls.length,restoredPositives:18,
    inputHashes:before,scope:'Exact creator-attested source/category production approval; no assistant hearing or final native mix acceptance.'};
  write(context.directory,'technical.json',complete);return complete;
}
async function actions(context){
  return technical(context);
}
runner.registerCase('audio.actions',{group:'audio',title:'AU01-15 exact donor source/PCM/region integrity and actual listening gate',importance:'Critical',
  rationale:'False audio identity, truncated samples or invented hearing invalidates required action content',needsGameWindow:false,runGroup:'G0',order:121,
  requirements:['ASSET-01','ASSET-02','ASSET-04'],acceptance:['AC-03','AC-12','AC-14','AC-19'],
  setup:'Tracked exact candidate bank and manifest; actual capable source-only listener required for completion',
  actions:['Verify exact AU category contracts and forty distinct donor recordings','Verify integer regions and exact region PCM hashes',
    'Check exact deliberate failures plus restored positives','Require actual listener evidence; Not auditioned blocks completion'],
  expected:'Exact immutable source/sample matrix and literal creator attestation validate; invented or extended approvals reject',
  reset:'Fresh owned evidence directory only; no game window, playback, donor writes or changes to production bytes',
  evidence:['inputs.json','negative-controls.json','technical.json','result.json']},actions);
const INTERFACE_PACK='src/godot-game/content/packs/audio-interface-ambience.json';
const INTERFACE_BANK='src/godot-game/assets/audio/interface-ambience.wav';
const EVENTS='src/godot-game/content/audio/events.json';
const INTERFACE_CANDIDATES=[
  ['r',3254,'coin_pickup_v3'],['r',4864,'coin_drophitgroundv2'],['r',3195,'peasant_pickupbow'],['r',3863,'peasant_pickuphammer_v2'],
  ['r',4973,'soldiercloth_paid'],['r',3755,'chest_open'],['r',5586,'horn_blown_reverb'],['r',3558,'env_portalnormal'],
  ['r',2860,'sfx_ruler_heimdall_special_portal_open'],['r',5582,'sfx_ruler_heimdall_special_portal_close'],
  ['r',4364,'finalportal_collapsev3'],['r',4441,'env_homefire'],['s0',438,'menu_openv3'],['s0',485,'menu_closev2'],
  ['s0',449,'ui_select'],['s0',507,'ui_playerjoins'],['s0',437,'ui_playerleaves'],['s0',420,'menu_mouseover01'],['s0',392,'menu_mouseover02'],
  ['s2',68,'ui_daycounter_new_v2'],['s2',125,'amb_forest_123_day01_q0046'],['s2',138,'amb_forest_123_night01_q0064'],
  ['s2',152,'amblayer_forest_123_wind01_loop_q0003']
];
const ownerOf=key=>key==='r'?'resources.assets':key==='s0'?'sharedassets0.assets':'sharedassets2.assets';
const EVENT_IDS=['footstep','jump.land','melee.swing','melee.impact','equipment.broken','bow.release','arrow.contact','spit.release-impact',
  'zombie.move-attack-hit-death','survivor.hit-death-succession','wildlife.flee-hit-death','work.build-repair','tree.clear','structure.begin-complete',
  'structure.hit-collapse','money.payment','recruit.equip','inventory.transfer','food.use-sale','warning.day-night-retaliation-assault',
  'portal.active-spawn','portal.destroy','outcome','session.connection','save.error','ui.action','ambience.day-night','ambience.fire-wind','bloater.splash','gather.carry-handle'];
// Each named semantic operation selects its own exact recordings; shared PCM is explicit.
const ROUTES=[
  [['walk',['action.3294.full','action.4949.full']],['sprint',['action.3294.full','action.4949.full']],['npc-carry-retreat',['action.3294.full','action.4949.full']]],
  [['takeoff',['action.3294.jump-trim']],['landing',['action.4949.jump-trim']]],
  [['fist-knife-machete',['action.3369.full']],['club-bat',['action.4872.full']],['dual-contact',['action.3369.full','action.4872.full']]],
  [['flesh',['action.5123.full']],['armor-blunt',['action.2880.full']],['armor-arrow',['action.3700.full']]],
  [['wood-break',['action.4523.break-trim']],['metal-break',['action.3574.break-trim']]],
  [['ordinary-archer',['action.3288.full']],['tower-archer',['action.3288.full']]],
  [['terrain',['action.3640.full']],['wood',['action.4434.full']],['metal',['action.5020.full']],['prey',['action.3357.full']],['portal',['action.4692.full']],['generic',['action.5476.full']]],
  [['windup',['action.2790.full']],['release',['action.2790.full']],['direct-hit',['action.2790.full']]],
  [['movement',['action.2864.full']],['attack',['action.3150.full']],['hit',['action.2880.full','action.3700.full']],['death',['action.3131.full','action.2804.full','action.3554.full']]],
  [['damage',['action.5123.full']],['death',['action.5736.full']],['control-succession',['action.5736.full']]],
  [['flee',['action.3944.full']],['deer-hit-death',['action.4247.full']],['rabbit-hit-death',['action.3811.full','action.3357.full']]],
  [['wood-build-repair',['action.5272.full','action.3945.full']],['metal-build-repair',['action.3804.full','action.5176.full']]],
  [['mark',['action.4611.full']],['chop',['action.3741.full','action.3672.full']],['fall',['action.4523.full','action.5654.full']]],
  [['accepted-begin',['action.2862.full']],['wood-complete',['action.4543.full']],['metal-complete',['action.4245.full']]],
  [['wood-hit',['action.4169.full']],['metal-hit',['action.4041.full']],['wood-collapse',['action.4523.full','action.5654.full']],['metal-collapse',['action.3574.full','action.5154.full']]],
  [['pickup',['interface.r3254.full']],['drop',['interface.r4864.full']],['accepted-payment',['action.2862.full']],['food-sale-proceeds',['interface.r3254.full']]],
  [['recruit-appears',['interface.r4973.full']],['job-assigned',['interface.r3863.full']],['equipment-acquired',['interface.r3195.full','interface.r3863.full']]],
  [['open',['interface.s0438.full','interface.r3755.full']],['close',['interface.s0485.full']],['move',['interface.s0449.full']],['split',['interface.s0449.full']],['rotate',['interface.s0420.full']],['equip',['interface.r3195.full']]],
  [['consume',['interface.food-crunch.v1']],['sale',['interface.r3254.full']]],
  [['day',['interface.s268.full']],['night',['interface.s268.full']],['retaliation',['interface.r5586.full']],['assault',['interface.r5586.full']],['recall',['interface.s0485.full','interface.r5586.full']]],
  [['active-loop',['interface.r3558.loop']],['open',['interface.r2860.full']],['spawn',['interface.r5582.full']]],
  [['permanent-destruction',['interface.r4364.full']]],
  [['victory',['action.4543.full']],['defeat',['action.4523.full']]],
  [['join',['interface.s0507.full']],['leave',['interface.s0437.full']],['failure',['interface.s0485.negative']]],
  [['save-success',['interface.s0449.full']],['save-failure',['interface.s0485.negative']],['invalid-action',['interface.s0485.negative']],['content-error',['interface.s0485.negative']]],
  [['hover',['interface.s0420.full','interface.s0392.full']],['confirm',['interface.s0449.full']],['cancel',['interface.s0485.full']]],
  [['forest-day',['interface.s2125.loop']],['forest-night',['interface.s2138.loop']]],
  [['local-fire',['interface.r4441.loop']],['wind',['interface.s2152.loop']]],
  [['cosmetic-death-burst',['interface.bloater-burst.v1']]],
  [['gather',['interface.handling.v1']],['loot-pickup',['interface.handling.v1']],['carry-delivery',['interface.handling.v1']],['cloth-bag',['interface.handling.v1']]]
];
function eventCatalog(interfacePack){
  const action=document(ROOT,PACK),sampleMap=new Map([...action.samples,...interfacePack.samples].map(s=>[s.id,s]));
  const events=EVENT_IDS.map((id,i)=>{
    const category='AU-'+String(i+1).padStart(2,'0'),loopCategory=[20,26,27].includes(i),bus=loopCategory?'Ambience':'Effects';
    const gain=i===26?0.35:i===27?0.2:i===20?0.3:0.85;
    const routes=ROUTES[i].map(([operation,variants])=>{
      const looping=variants.every(v=>Boolean(sampleMap.get(v)?.loop));
      return {id:id+'.'+operation,operation,variants,selection:variants.length>1?'uniform-random-avoid-immediate-repeat':'single',bus,
        gainLinear:operation==='local-fire'?0.3:gain,attenuation:{mode:i>=15&&!loopCategory?'non-positional':'distance',referenceDistanceUnits:2,maximumDistanceUnits:40,rolloff:1},
        priority:[3,9,19,21,23,24].includes(i)?100:looping?10:60,cooldownMilliseconds:i===0?80:i===25?40:100,
        repetition:{maximumOverlap:4,overflow:'steal-oldest-lowest-priority',deduplicateCommittedEvent:true},
        trigger:looping?'reconcile current '+operation+' state':'accepted '+operation+' event only',
        lifecycle:{mode:looping?'current-state-loop':'one-shot',restore:looping?'reconcile-exact-current-owner':'do-not-replay-past-events',
          owner:'preview-generation-and-entity-id',onSelectionChange:'stop-owned-players',onStopAll:'stop-all-owned-players',onDispose:'release-owned-player-and-stream',
          crossfadeMilliseconds:looping?750:0},
        warningsVisibleWhenMuted:[19,21,22,23,24].includes(i),visualPairs:i===19?['UI-12','UI-26']:i===23?['UI-10','UI-11','UI-26']:
          i===24?['UI-22','UI-23','UI-26','UI-27']:i===21?['FX-05','UI-20','UI-26']:i===22?['UI-24','UI-26']:[]};
    });
    return {category,id,bus,gainLinear:gain,variants:[...new Set(routes.flatMap(r=>r.variants))],routes,
      semantics:i===20?'Active hostile portal only; no player teleport; destruction stops active loop permanently':
        i===28?'Cosmetic death splash only; no damage, burning, persistent hazard or stain loop':
        i===6?'Only actual first contact; passed allies and fired-arrow pickup emit nothing':
        i===11?'Actual accepted paid work; never free automatic repair':
        i===15?'Committed physical transfer/payment only; failed or duplicate transactions emit nothing':
        'Inspect resource routing; future gameplay/integration owns contextual event classification'};
  });
  return {schemaVersion:1,id:'sound-events',obligation:'DT-23',version:1,buses:['Master','Effects','Ambience'],
    defaults:{gameplayConcurrentLimit:24,repeatedEffectLimit:4,masterPercent:80,effectsPercent:80,ambiencePercent:60},
    configurableFields:{gameplayConcurrentLimit:{unit:'simultaneous-players',minimum:1,maximum:128},repeatedEffectLimit:{unit:'instances-per-effect',minimum:1,maximum:24},
      volumePercent:{unit:'percent',minimum:0,maximum:100}},
    sourcePreferences:'config/local-preferences.json',sourcePresentation:'config/presentation.json',
    samplePacks:['packs/audio-actions.json','packs/audio-interface-ambience.json'],events,
    audition:{autoPlayOnSelection:false,controls:['Play sound','Stop sound','Stop all audio','Loop preview'],states:['Playing','Stopped','Muted'],elapsedUnit:'seconds'},
    reconstruction:{currentLoopsOnly:true,replayHistoricalOneShots:false,obsoleteGenerationResults:'reject-before-cancellation'},
    acceptance:{newRecordings:'Not auditioned',creatorActionApprovalScope:APPROVAL.id,finalNativeMix:'pending-04-32',noMusicOrDialogueBank:true,
      existingContextSensitiveConsumerRoutes:'pending-04-23-classification'}};
}
function validateInterface(pack,bank,events){
  const f=pcm(bank);need(pack.id==='audio-interface-ambience'&&pack.version===1,'INTERFACE_PACK');
  need(hash(bank)===pack.bank.sha256&&f.frames===pack.bank.frames,'INTERFACE_BANK_HASH');
  need(pack.sources.length===23&&pack.samples.length===27,'INTERFACE_COUNTS');
  need(equal(pack.listening,{status:'Not auditioned',listener:null,verdicts:[],acceptanceOwner:'04-32'}),'INTERFACE_FALSE_AUDITION');
  for(const [key,id,name]of INTERFACE_CANDIDATES){const s=pack.sources.find(x=>x.id===key+id);
    need(s&&s.source.owner===ownerOf(key)&&s.source.objectId===id&&s.source.type==='AudioClip'&&s.source.name===name,'INTERFACE_SOURCE_IDENTITY',key+id);
    need(s.output.channels===([2860,5582].includes(id)?1:2)&&s.output.rate===44100&&s.output.sampleWidth===2,'INTERFACE_SOURCE_FORMAT',key+id);
    need(s.preservation.verifiedAfter&&equal(s.preservation.originalsBefore,s.preservation.originalsAfter),'INTERFACE_ORIGINAL_MUTATION',key+id);
  }
  const raw=bank.subarray(44);let loops=0;const ranges=[];
  for(const s of pack.samples){
    need(s.version===1&&s.channels===2&&s.rate===44100&&s.sampleWidth===2,'INTERFACE_SAMPLE_FORMAT',s.id);
    need(s.listening.status==='Not auditioned'&&s.listening.listener===null&&s.listening.verdict===null,'INTERFACE_FALSE_AUDITION',s.id);
    const [a,b]=s.regionFrames;need([a,b,s.frames,...s.trimFrames].every(Number.isSafeInteger)&&a>=0&&b>a&&b<=f.frames&&b-a===s.frames,'INTERFACE_REGION',s.id);
    need(s.durationSeconds===s.frames/44100&&Number.isFinite(s.gainDb)&&s.gainLinear>0&&s.gainLinear<=1&&
      Math.abs(s.gainDb-20*Math.log10(s.gainLinear))<1e-12,'INTERFACE_METADATA',s.id);
    const data=raw.subarray(a*4,b*4);need(hash(data)===s.pcmSha256,'INTERFACE_REGION_HASH',s.id);let peak=0,nonzero=0,squares=0;
    for(let i=0;i<data.length;i+=2){const v=data.readInt16LE(i);peak=Math.max(peak,Math.abs(v));nonzero+=v!==0;squares+=v*v;}
    need(peak>0&&peak<=24575&&nonzero>0&&peak===s.technical.peak&&nonzero===s.technical.nonzeroSamples&&s.technical.fullScaleSamples===0&&
      Math.abs(Math.sqrt(squares/(data.length/2))-s.technical.rms)<1e-8,'INTERFACE_PCM_DOMAIN',s.id);
    if(s.loop){loops++;need(s.loop.startFrame===0&&s.loop.endFrame===s.frames&&s.loop.crossfadeFrames===512&&
      s.frames===s.trimFrames[1]-s.trimFrames[0]-512&&s.loop.auditorySeamVerdict==='Not auditioned','INTERFACE_LOOP',s.id);}
    ranges.push([a,b]);
  }
  ranges.sort((a,b)=>a[0]-b[0]);need(ranges.every((x,i)=>i===0||x[0]>=ranges[i-1][1])&&loops===5,'INTERFACE_LOOP_COUNT');
  need(pack.donorGap.category==='AU-19'&&pack.donorGap.unsupportedDonorUnsuitabilityClaims.length===0,'INTERFACE_DONOR_GAP');
  need(equal(events,eventCatalog(pack)),'AUDIO_EVENT_CONTRACT');
  need(events.events[27].routes.find(r=>r.operation==='local-fire').gainLinear===0.3&&
    events.events[27].routes.find(r=>r.operation==='wind').gainLinear===0.2&&events.events[26].gainLinear===0.35&&
    equal(events.events[29].routes.find(r=>r.operation==='carry-delivery').variants,['interface.handling.v1'])&&
    events.events[24].routes.every(r=>r.visualPairs.includes('UI-27')&&!r.visualPairs.includes('UI-21'))&&
    events.events[22].routes.every(r=>r.visualPairs.includes('UI-24')&&r.warningsVisibleWhenMuted),'AUDIO_CANONICAL_ROUTING');
  const action=document(ROOT,PACK),known=new Map([...action.samples,...pack.samples].map(s=>[s.id,s]));
  need(equal(events.events.map(e=>e.id),EVENT_IDS)&&events.events.length===30,'AUDIO_EVENT_IDS');
  for(const e of events.events)for(const r of e.routes){need(r.variants.length>0&&r.variants.every(id=>known.has(id)),'AUDIO_EVENT_SAMPLE',r.id);
    need(r.lifecycle.mode!=='current-state-loop'||r.variants.every(id=>Boolean(known.get(id).loop)),'AUDIO_EVENT_LOOP',r.id);}
  const prefs=document(ROOT,'src/godot-game/content/config/local-preferences.json'),presentation=document(ROOT,'src/godot-game/content/config/presentation.json');
  need(events.defaults.masterPercent===prefs.audio.masterPercent&&events.defaults.effectsPercent===prefs.audio.effectsPercent&&events.defaults.ambiencePercent===prefs.audio.ambiencePercent&&
    events.defaults.gameplayConcurrentLimit===presentation.audio.gameplayConcurrentLimit&&events.defaults.repeatedEffectLimit===presentation.audio.repeatedEffectLimit,'AUDIO_DEFAULT_SOURCE');
  return {categories:30,sources:23,newVariants:27,loopCount:loops,events:events.events.length,routes:events.events.reduce((n,e)=>n+e.routes.length,0),listening:'New variants Not auditioned; final04-32 pending'};
}
async function bank(context){
  const files=[INTERFACE_PACK,INTERFACE_BANK,EVENTS,PACK,'tools/phase4/cases/audio.cjs',
    'src/godot-game/content/config/presentation.json','src/godot-game/content/config/local-preferences.json'];
  const p=document(ROOT,INTERFACE_PACK);
  const before=Object.fromEntries(files.map(file=>[file,hash(bytes(ROOT,file))]));write(context.directory,'inputs.json',before);
  const b=bytes(ROOT,INTERFACE_BANK),e=document(ROOT,EVENTS),observations=validateInterface(p,b,e);
  const controls=[];
  for(const [name,code,edit]of [
    ['missing-source','INTERFACE_COUNTS',x=>x.sources.pop()],['source-rebound','INTERFACE_SOURCE_IDENTITY',x=>{x.sources[0].source.objectId=4864;}],
    ['fractional-frame','INTERFACE_REGION',x=>{x.samples[0].regionFrames[0]+=0.5;}],['hash-rebound','INTERFACE_REGION_HASH',x=>{x.samples[0].pcmSha256='0'.repeat(64);}],
    ['false-audition','INTERFACE_FALSE_AUDITION',x=>{x.samples[0].listening.listener='creator';}],
    ['wrong-loop','INTERFACE_LOOP',x=>{x.samples.find(s=>s.loop).loop.endFrame++;}],['wrong-bank','INTERFACE_BANK_HASH',x=>{x.bank.sha256='0'.repeat(64);}],
    ['source-mutation','INTERFACE_ORIGINAL_MUTATION',x=>{x.sources[0].preservation.originalsAfter[0].sha256='0'.repeat(64);}],
    ['wrong-rate','INTERFACE_SAMPLE_FORMAT',x=>{x.samples[0].rate=48000;}],['wrong-channel','INTERFACE_SAMPLE_FORMAT',x=>{x.samples[0].channels=1;}],
    ['clipping-metadata','INTERFACE_PCM_DOMAIN',x=>{x.samples[0].technical.fullScaleSamples=1;}]
  ]){const x=structuredClone(p);edit(x);let error;try{validateInterface(x,b,e);}catch(failure){error=failure.message;}need(error?.split(' ')[0]===code,'INTERFACE_NEGATIVE_CONTROL',name+' '+error);controls.push({name,diagnostic:error});validateInterface(p,b,e);}
  for(const [name,edit]of [['wrong-limit',x=>{x.defaults.gameplayConcurrentLimit=25;}],['wrong-preferences',x=>{x.defaults.masterPercent=81;}],
    ['wrong-event-category',x=>{x.events[0].category='AU-30';}],['missing-variant',x=>{x.events[0].routes[0].variants=['missing'];}],
    ['portal-teleport',x=>{x.events[20].semantics='player teleport';}],['acid-hazard',x=>{x.events[28].semantics='persistent damage loop';}],
    ['loop-replay',x=>{x.reconstruction.replayHistoricalOneShots=true;}]]){
    const x=structuredClone(e);edit(x);let error;try{validateInterface(p,b,x);}catch(failure){error=failure.message;}
    need(error?.split(' ')[0]==='AUDIO_EVENT_CONTRACT','INTERFACE_EVENT_CONTROL',name+' '+error);controls.push({name,diagnostic:error});validateInterface(p,b,e);
  }
  let truncation;try{validateInterface(p,b.subarray(0,100),e);}catch(error){truncation=error.message;}
  need(truncation?.split(' ')[0]==='WAV_HEADER','INTERFACE_TRUNCATION_CONTROL');controls.push({name:'truncated-bank',diagnostic:truncation});validateInterface(p,b,e);
  need(equal(before,Object.fromEntries(files.map(file=>[file,hash(bytes(ROOT,file))]))),'INTERFACE_INPUT_CHANGED');write(context.directory,'negative-controls.json',controls);
  return {...observations,rejectedControls:controls.length,restoredPositives:controls.length,scope:'Source/headless definitions and real recordings; no new hearing/mix credit'};
}
runner.registerCase('audio.bank',{group:'audio',title:'Thirty canonical sound categories and exact interface/ambience event resources',importance:'Critical',
  rationale:'Missing sound resources, invalid loops or false approval invalidate required production content',needsGameWindow:false,runGroup:'G0',order:122,
  requirements:['ASSET-01','ASSET-02','ASSET-04'],acceptance:['AC-03','AC-12','AC-14','AC-19'],
  setup:'Exact tracked action/interface banks and DT23 catalog; no game or automatic audition',
  actions:['Validate all canonical AU categories and explicit semantic routes','Check exact PCM region/loop metadata',
    'Reject false approval, wrong source/frames/loops/limits/preferences/category/portal/acid/restoration semantics','Retain Not auditioned state for every new recording'],
  expected:'Thirty categories resolve actual recordings, configurable24/4 and80/80/60 defaults, owned current loops and truthful pending hearing',
  reset:'Fresh invocation-owned evidence; no source mutation, playback, game window or native mix judgment',
  evidence:['inputs.json','negative-controls.json','result.json']},bank);
module.exports={CANDIDATES,COVERAGE,APPROVAL,validate,technical,actions,INTERFACE_CANDIDATES,eventCatalog,validateInterface,bank};
if(require.main===module){
  const command=process.argv[2];
  (command==='--technical'?technical({directory:(fs.mkdirSync(inside(ROOT,tempPath()),{recursive:true}),fs.mkdtempSync(inside(ROOT,tempPath('audio-technical-'))))}):
    Promise.reject(new Error('USAGE --technical'))).then(value=>{if(value)console.log(JSON.stringify(value));}).catch(error=>{console.error(error.stack);process.exitCode=1;});
}

// Native observations below are technical playback evidence, never hearing or final mix approval.
const AUDIO_FIXTURE='src/godot-game/content/fixtures/audio-states.json';
const AUDIO_HARNESS=String.raw`using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace KingdomZombies.AudioProof;

public sealed partial class InventoryHarness : Node
{
    // A wrapper finalized during engine shutdown crashes the process: docs/workflow/engine-defects.md.
    public override void _ExitTree()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception error) { Check("fixture-exception", false, error.ToString()); }
        var result = new { pid = OS.GetProcessId(), nonce = OS.GetEnvironment("INVENTORY_NONCE"),
            failed = _failed, outcomes = _outcomes, assemblySha256 = Hash(Read("subjects/KingdomZombies.dll")),
            coreSha256 = Hash(Read("subjects/KingdomZombies.Core.dll")), scope = "Source/headless actual players only; no hearing" };
        System.IO.File.WriteAllText(ProjectSettings.GlobalizePath("res://inventory-results.json"),
            JsonSerializer.Serialize(result));
        GD.Print("INVENTORY_NATIVE_COMPLETE " + result.nonce + " " + (_failed ? "FAIL" : "PASS"));
        GetTree().Quit(_failed ? 1 : 0);
    }

    private readonly List<object> _outcomes = new();
    private Type _type = null!;
    private Type _gateway = null!;
    private bool _failed;
    private string _prefix = "";
    private readonly List<(ulong Id,string Kind)> _partialResources = new();
    private static readonly string Fixture = "content/fixtures/audio-states.json";
    private static readonly string Events = "content/audio/events.json";
    private static bool Eq(string? a, string? b) => StringComparer.Ordinal.Equals(a,b);
    private static string Hash(byte[] b) => Convert.ToHexStringLower(SHA256.HashData(b));
    private static byte[] Read(string file) => Godot.FileAccess.GetFileAsBytes("res://"+file);
    private void Check(string id, bool pass, object detail)
    {
        _outcomes.Add(new { id = _prefix+id, pass, detail }); _failed |= !pass;
    }
    private object Call(object owner, string method, params object[] args) => _type.GetMethod(method,
        BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(owner,args)!;
    private long Epoch(object owner) => (long)_type.GetProperty("Epoch",BindingFlags.NonPublic|BindingFlags.Instance)!
        .GetValue(owner)!;
    private static VBoxContainer Panel(Node root) => root.GetNode<VBoxContainer>("Audio/Content");
    private static AudioStreamPlayer[] Players(Node root) => root.GetChildren().OfType<AudioStreamPlayer>().ToArray();
    private object New(Node2D root, string category, Func<string,byte[]?>? read = null)
    {
        read ??= file => Read(file);
        return Activator.CreateInstance(_type,BindingFlags.Instance|BindingFlags.NonPublic,null,
            new object[] { root, Activator.CreateInstance(_gateway,true)!,read,category },CultureInfo.InvariantCulture)!;
    }
    private static void Press(Node root, string name) => Panel(root).GetNode<Button>(name)
        .EmitSignal(BaseButton.SignalName.Pressed);
    private static void Select(Node root, int index)
    {
        var selector = Panel(root).GetNode<OptionButton>("Event"); selector.Select(index);
        selector.EmitSignal(OptionButton.SignalName.ItemSelected,index);
    }
    private async Task Frames()
    {
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    }
    private async Task Run()
    {
        var alc=AssemblyLoadContext.GetLoadContext(GetType().Assembly)!;
        var core=alc.LoadFromAssemblyPath(ProjectSettings.GlobalizePath("res://subjects/KingdomZombies.Core.dll"));
        var game=alc.LoadFromAssemblyPath(ProjectSettings.GlobalizePath("res://subjects/KingdomZombies.dll"));
        _type=game.GetType("KingdomZombies.Inspection.AudioPreview",true)!;
        _gateway=game.GetType("KingdomZombies.Proofs.MainThreadGateway",true)!;
        Check("actual-production-alc",AssemblyLoadContext.GetLoadContext(game)==alc
            &&AssemblyLoadContext.GetLoadContext(core)==alc&&!_type.IsPublic&&!typeof(GodotObject).IsAssignableFrom(_type),game.FullName!);
        using var catalog=JsonDocument.Parse(Read(Events));
        foreach(var category in catalog.RootElement.GetProperty("events").EnumerateArray())
        {
            string id=category.GetProperty("category").GetString()!;
            var root=new Node2D();AddChild(root);var owner=New(root,id);
            try
            {
                var selector=Panel(root).GetNode<OptionButton>("Event");
                Check(id+"-all-routes",selector.ItemCount==category.GetProperty("routes").GetArrayLength(),selector.ItemCount);
                Check(id+"-selection-silent",Players(root).Length==0,Panel(root).GetNode<Label>("Status").Text);
                for(int i=0;i<selector.ItemCount;i++)
                {
                    Select(root,i);Panel(root).GetNode<CheckButton>("Loop").ButtonPressed=true;Press(root,"Play");
                    var players=Players(root);string route=selector.GetItemText(i);
                    Check(route+"-actual-playing",players.Length==1&&players[0].Playing,players.Length);
                    if(players.Length==1) Inspect(players[0],route);
                    Call(owner,"Tick",1.0);Press(root,"Stop");
                    Check(route+"-stopped-freed",Players(root).Length==0&&!GodotObject.IsInstanceValid(players[0]),route);
                }
            }
            finally { Call(owner,"Close"); root.Free(); }
        }
        Limits();
        await Lifetime();
        AuditionReceipt();
        PartialStops();
        await Backstops();
        PartialResourcesRetired();
        await Hub();
    }
    private void Limits()
    {
        var root=new Node2D();AddChild(root);var owner=New(root,"AU-01");
        string[] routes={"footstep.walk","footstep.sprint","footstep.npc-carry-retreat",
            "jump.land.takeoff","jump.land.landing","melee.swing.club-bat"};
        int number=0;
        foreach(string route in routes)for(int i=0;i<4;i++)
        {
            Call(owner,"Tick",1.0);
            Check("H19-admit-"+number,(bool)Call(owner,"Trigger",route,"limit-"+number++,Epoch(owner),true,false),route);
        }
        Check("H19-exact-global24",Players(root).Length==24&&Players(root).All(p=>p.Playing),Players(root).Length);
        var previous=Players(root).Where(p=>Eq(p.GetMeta("route").AsString(),routes[0])).Select(p=>p.GetInstanceId()).ToArray();
        Call(owner,"Tick",1.0);Call(owner,"Trigger",routes[0],"effect-overflow",Epoch(owner),true,false);
        Check("H19-exact-effect4",Players(root).Length==24&&Players(root).Count(p=>Eq(p.GetMeta("route").AsString(),routes[0]))==4
            &&!Players(root).Any(p=>p.GetInstanceId()==previous[0]),Players(root).Length);
        Call(owner,"Trigger","warning.day-night-retaliation-assault.assault","critical-priority",Epoch(owner),true,false);
        Check("H19-priority-admitted",Players(root).Length==24&&Players(root).Any(p=>Eq(p.GetMeta("route").AsString(),
            "warning.day-night-retaliation-assault.assault")),Players(root).Length);
        Panel(root).GetNode<SpinBox>("gameplayConcurrentLimit").Value=1;
        Check("H19-lowered-limit-preserves-priority",Players(root).Length==1&&Eq(Players(root)[0].GetMeta("route").AsString(),
            "warning.day-night-retaliation-assault.assault"),Players(root).Length);
        Call(owner,"Tick",1.0);
        Check("H19-low-priority-denied",!(bool)Call(owner,"Trigger",routes[1],"low-after-critical",Epoch(owner),true,false)
            &&Players(root).Length==1,Players(root).Length);
        Call(owner,"Close");root.Free();
    }
    private void Inspect(AudioStreamPlayer player,string route)
    {
        string sample=player.GetMeta("sample").AsString();JsonElement found=default,bank=default;
        foreach(string file in new[]{"content/packs/audio-actions.json","content/packs/audio-interface-ambience.json"})
        {
            using var pack=JsonDocument.Parse(Read(file));
            foreach(var item in pack.RootElement.GetProperty("samples").EnumerateArray())
                if(Eq(item.GetProperty("id").GetString(),sample))
                { found=item.Clone();bank=pack.RootElement.GetProperty("bank").Clone(); }
        }
        var stream=(AudioStreamWav)player.Stream;int start=found.GetProperty("regionFrames")[0].GetInt32();
        int end=found.GetProperty("regionFrames")[1].GetInt32();byte[] bytes=Read(bank.GetProperty("path").GetString()!);
        byte[] expected=bytes.AsSpan(44+start*4,(end-start)*4).ToArray();
        Check(route+"-exact-pcm",expected.SequenceEqual(stream.Data)&&Eq(Hash(stream.Data),found.GetProperty("pcmSha256").GetString()),new{sample,start,end,hash=Hash(stream.Data)});
        Check(route+"-native-format",stream.MixRate==44100&&stream.Stereo&&stream.Format==AudioStreamWav.FormatEnum.Format16Bits,stream.MixRate);
        Check(route+"-native-loop-boundary",stream.LoopMode==AudioStreamWav.LoopModeEnum.Forward&&stream.LoopBegin==0&&stream.LoopEnd==end-start,new{stream.LoopBegin,stream.LoopEnd});
        Check(route+"-exact-binding",Eq(player.GetMeta("route").AsString(),route)&&player.GetMeta("epoch").AsInt64()>0,sample);
        if(Eq(sample,"interface.food-crunch.v1")||Eq(sample,"interface.bloater-burst.v1"))
        {
            string info=Panel(player.GetParent()).GetNode<TextEdit>("Details").Text;
            bool generated=Eq(sample,"interface.food-crunch.v1");
            Check(generated?"generated-current-source-info":"shared-current-source-info",
                info.Contains(generated?"seed190021":"action.2790.full",StringComparison.Ordinal)
                &&info.Contains(generated?"recipes/assemble-interface.py":"9b29b74a94784a96307282820866e3be9731670dc32e9baa2ddd3bdbcb53f4cb",StringComparison.Ordinal)
                &&info.Contains("derivedListening",StringComparison.Ordinal)
                &&info.Contains("Not auditioned",StringComparison.Ordinal),info);
        }
    }
    private async Task Lifetime()
    {
        var root=new Node2D();AddChild(root);var owner=New(root,"AU-20");
        var expected=new[]{"ambience.day-night.forest-day","ambience.fire-wind.local-fire"};
        Call(owner,"Restore",(object)expected);var original=Players(root).Select(p=>p.GetInstanceId()).Order().ToArray();
        int events=Panel(root).GetMeta("one_shots").AsInt32();
        for(int i=0;i<19;i++)
        {
            Call(owner,"Restore",(object)expected);
            Check("H25-restore-"+i,Players(root).Select(p=>p.GetInstanceId()).Order().SequenceEqual(original)
                &&Players(root).All(p=>p.Playing)&&Panel(root).GetMeta("one_shots").AsInt32()==events,
                Players(root).Select(p=>p.GetMeta("route").AsString()).ToArray());
        }
        long old=Epoch(owner);Call(owner,"Close");
        Check("H26-close-frees-players",Players(root).Length==0,Players(root).Length);
        var replacement=New(root,"AU-20");
        Check("H26-global-owner-fence",Epoch(replacement)>old&&!(bool)Call(replacement,"Trigger",
            "warning.day-night-retaliation-assault.assault","stale-A",old,true,false),Epoch(replacement));
        Check("H26-current-A-restored",(bool)Call(replacement,"Trigger","warning.day-night-retaliation-assault.assault",
            "current-A",Epoch(replacement),true,false)&&Players(root).Length==1,Players(root).Length);
        var retired=Players(root)[0];Select(root,0);
        Check("H26-select-stops-A-silent-B",Players(root).Length==0&&!GodotObject.IsInstanceValid(retired),Players(root).Length);
        var mute=Panel(root).GetNode<CheckButton>("Mute");mute.ButtonPressed=true;
        Check("H26-muted-warning",Panel(root).GetNode<Label>("Status").Text.Contains("Sound muted",StringComparison.Ordinal)
            &&Panel(root).GetNode<Label>("Status").Text.Contains("Critical visual warning",StringComparison.Ordinal),Panel(root).GetNode<Label>("Status").Text);
        Check("muted-immediate-repeat-cooldown",!(bool)Call(replacement,"Trigger",
            "warning.day-night-retaliation-assault.assault","immediate-muted-repeat",Epoch(replacement),true,false)
            &&Players(root).Length==0,Players(root).Length);
        Call(replacement,"Tick",0.101);
        Press(root,"Play");Check("muted-actual-native-volume",Players(root).Length==1&&Players(root)[0].VolumeDb<=-80,Players(root).Length);
        Call(replacement,"Close");root.Free();await Frames();
    }
    private void PartialStops()
    {
        var root=new Node2D();AddChild(root);var owner=New(root,"AU-01",
            file=>Eq(file,"assets/audio/actions.wav")?null:Read(file));
        try
        {
            var panel=Panel(root);var state=panel.GetNode<OptionButton>("CurrentState");
            int index=Enumerable.Range(0,state.ItemCount).Single(i=>Eq(state.GetItemText(i),"day-fire"));
            state.Select(index);state.EmitSignal(OptionButton.SignalName.ItemSelected,index);
            var players=Players(root);var stop=panel.GetNode<Button>("Stop");var all=panel.GetNode<Button>("Stopall");
            var expected=new[]{"ambience.day-night.forest-day","ambience.fire-wind.local-fire"};
            Check("partial-independent-current-loops",!state.Disabled&&panel.GetNode<OptionButton>("Event").ItemCount==0
                &&players.Length==2&&players.All(p=>p.Playing&&p.GetMeta("state_loop").AsBool())
                &&players.Select(p=>p.GetMeta("route").AsString()).Order(StringComparer.Ordinal).SequenceEqual(expected,StringComparer.Ordinal),expected);
            Check("partial-play-disabled",panel.GetNode<Button>("Play").Disabled,panel.GetNode<Button>("Play").Disabled);
            Check("partial-stop-controls-reachable",!stop.Disabled&&!all.Disabled,new{stop=stop.Disabled,all=all.Disabled});
            foreach(var player in players)
            {
                _partialResources.Add((player.Stream.GetInstanceId(),player.Stream.GetType().Name));
                using var playback=player.GetStreamPlayback();
                _partialResources.Add((playback.GetInstanceId(),playback.GetType().Name));
            }
            int historical=panel.GetMeta("one_shots").AsInt32();
            if(!all.Disabled)Press(root,"Stopall");
            Check("partial-stopall-stops-and-frees",Players(root).Length==0&&players.All(p=>!GodotObject.IsInstanceValid(p))
                &&panel.GetMeta("loops").AsString().Length==0&&panel.GetMeta("one_shots").AsInt32()==historical,historical);
            if(!stop.Disabled&&!all.Disabled){Press(root,"Stop");Press(root,"Stopall");}
            Check("partial-empty-stop-harmless",!stop.Disabled&&!all.Disabled&&Players(root).Length==0
                &&panel.GetMeta("one_shots").AsInt32()==historical,historical);
        }
        finally{Call(owner,"Close");root.Free();}
    }
    private void AuditionReceipt()
    {
        var root=new Node2D();AddChild(root);var owner=New(root,"AU-26");
        try
        {
            var panel=Panel(root);
            Select(root,1);
            var state=panel.GetNode<OptionButton>("CurrentState");
            state.Select(1);state.EmitSignal(OptionButton.SignalName.ItemSelected,1);
            Press(root,"Play");
            string exact=panel.GetMeta("audition").AsString();
            using var verified=JsonDocument.Parse(exact);
            var receipt=verified.RootElement;
            var cue=receipt.GetProperty("cue");
            var overlap=receipt.GetProperty("overlap").EnumerateArray().ToArray();
            var audible=Players(root).ToDictionary(p=>p.GetMeta("route").AsString(),StringComparer.Ordinal);
            Check("current-audition-cue",receipt.GetProperty("epoch").GetInt64()==Epoch(owner)
                &&receipt.GetProperty("oneShots").GetInt32()==1&&Eq(cue.GetProperty("route").GetString(),"ui.action.confirm")
                &&Eq(cue.GetProperty("variant").GetString(),"interface.s0449.full")
                &&cue.GetProperty("loopFrames").ValueKind==JsonValueKind.Null&&MatchesNative(cue),exact);
            Check("current-audition-overlap",overlap.Select(clip=>clip.GetProperty("route").GetString()).SequenceEqual(
                new[]{"ambience.day-night.forest-day","ambience.fire-wind.local-fire"},StringComparer.Ordinal)
                &&overlap.All(clip=>MatchesNative(clip)&&clip.GetProperty("stateLoop").GetBoolean()
                    &&clip.GetProperty("loopFrames")[0].GetInt32()==0
                    &&clip.GetProperty("loopFrames")[1].GetInt32()==((AudioStreamWav)audible[clip.GetProperty("route").GetString()!].Stream).LoopEnd),exact);
            Press(root,"Stop");
            Check("retired-cue-audition-receipt",!GodotObject.IsInstanceValid(audible["ui.action.confirm"])
                &&Eq(panel.GetMeta("audition").AsString(),exact)&&Players(root).Length==2,receipt.GetProperty("serial").GetInt64());

            bool MatchesNative(JsonElement clip)
            {
                var player=audible[clip.GetProperty("route").GetString()!];
                return player.Playing&&clip.GetProperty("playing").GetBoolean()
                    &&clip.GetProperty("volumeDb").GetSingle()==player.VolumeDb
                    &&Eq(clip.GetProperty("pcmSha256").GetString(),Hash(((AudioStreamWav)player.Stream).Data));
            }
        }
        finally { Call(owner,"Close");root.Free(); }
    }
    private void PartialResourcesRetired()
    {
        var resources=_partialResources.Select(r=>new{id=r.Id.ToString(CultureInfo.InvariantCulture),kind=r.Kind,alive=GodotObject.IsInstanceIdValid(r.Id)}).ToArray();
        Check("partial-observer-resources-retired",resources.Length==4&&resources.Select(r=>r.id).Distinct(StringComparer.Ordinal).Count()==4
            &&resources.All(r=>!r.alive),resources);
    }
    private Func<string,byte[]?> ChangedCatalog(Action<JsonObject> change)
    {
        var data=JsonNode.Parse(Read(Events))!.AsObject();change(data);byte[] bytes=Encoding.UTF8.GetBytes(data.ToJsonString());
        var fixture=JsonNode.Parse(Read(Fixture))!;
        foreach(var binding in fixture["bindings"]!.AsArray())if(Eq(binding!["file"]!.GetValue<string>(),Events))binding["sha256"]=Hash(bytes);
        byte[] fixtureBytes=Encoding.UTF8.GetBytes(fixture.ToJsonString());
        return file=>Eq(file,Events)?bytes:Eq(file,Fixture)?fixtureBytes:Read(file);
    }
    private async Task Backstops()
    {
        var cardinalities=new List<int>();
        var root=new Node2D();AddChild(root);var owner=New(root,"AU-29");
        cardinalities.Add(Panel(root).GetNode<OptionButton>("Event").ItemCount);
        Check("AUDIO-AUDITION.populated",Panel(root).GetNode<OptionButton>("Event").ItemCount==1
            &&Panel(root).GetNode<TextEdit>("Details").Text.Contains("source",StringComparison.OrdinalIgnoreCase),Panel(root).GetNode<TextEdit>("Details").Text);
        await Frames();var scroll=root.GetNode<ScrollContainer>("Audio");
        Check("AUDIO-AUDITION.overflow",scroll.FollowFocus&&scroll.GetVScrollBar().MaxValue>scroll.GetVScrollBar().Page,scroll.GetVScrollBar().MaxValue);
        Call(owner,"Close");root.Free();
        root=new Node2D();AddChild(root);owner=New(root,"AU-20",ChangedCatalog(d=>d["events"]=new JsonArray()));
        cardinalities.Add(Panel(root).GetNode<OptionButton>("Event").ItemCount);
        Check("AUDIO-AUDITION.empty",Panel(root).GetNode<OptionButton>("Event").ItemCount==0
            &&Panel(root).GetNode<Button>("Play").Disabled&&Players(root).Length==0,Players(root).Length);
        Call(owner,"Close");root.Free();
        root=new Node2D();AddChild(root);owner=New(root,"AU-01",file=>Eq(file,"assets/audio/actions.wav")?null:Read(file));
        Check("AUDIO-AUDITION.error",Panel(root).GetNode<TextEdit>("Details").Text.Contains(
            "assets/audio/actions.wav, field bytes, value read — missing PCM bank",StringComparison.Ordinal),Panel(root).GetNode<TextEdit>("Details").Text);
        Call(owner,"Close");root.Free();
        root=new Node2D();AddChild(root);owner=New(root,"AU-20",file=>Eq(file,"assets/audio/actions.wav")?null:Read(file));
        cardinalities.Add(Panel(root).GetNode<OptionButton>("Event").ItemCount);
        Check("AUDIO-AUDITION.partial",Panel(root).GetNode<OptionButton>("Event").ItemCount==5&&Players(root).Length==0
            &&Panel(root).GetNode<TextEdit>("Details").Text.Contains("missing PCM bank",StringComparison.Ordinal),Panel(root).GetNode<OptionButton>("Event").ItemCount);
        Call(owner,"Close");root.Free();
        string longText="independent-long-audio-metadata-"+new string('W',1800);
        root=new Node2D();AddChild(root);owner=New(root,"AU-20",ChangedCatalog(d=>d["events"]!.AsArray()
            .First(e=>Eq(e!["category"]!.GetValue<string>(),"AU-20"))!["routes"]!.AsArray()
            .First(r=>Eq(r!["id"]!.GetValue<string>(),"warning.day-night-retaliation-assault.day"))!["trigger"]=longText));
        var daySelector=Panel(root).GetNode<OptionButton>("Event");
        int day=Enumerable.Range(0,daySelector.ItemCount).Single(i=>Eq(daySelector.GetItemText(i),
            "warning.day-night-retaliation-assault.day"));
        Select(root,day);
        var text=Panel(root).GetNode<TextEdit>("Details");
        Check("AUDIO-AUDITION.long-text",text.Text.Contains(longText,StringComparison.Ordinal)
            &&text.WrapMode==TextEdit.LineWrappingMode.Boundary&&!text.Editable,text.Text);
        Check("AUDIO-AUDITION.zero-one-many",Panel(root).GetNode<OptionButton>("Event").ItemCount==5
            &&cardinalities.SequenceEqual(new[]{1,0,5}),cardinalities.ToArray());
        Call(owner,"Close");root.Free();
        await Frames();
    }
    private async Task Hub()
    {
        // The helper project compiles only its bridge. Stage the exact production script resource afterwards,
        // then construct its already-loaded production type so Godot registers its existing script identity.
        System.IO.File.WriteAllBytes(ProjectSettings.GlobalizePath("res://inspection/InspectionRoot.cs"),
            Convert.FromBase64String("AUDIO_ROOT_SOURCE_BASE64"));
        var registration=(Node)Activator.CreateInstance(_type.Assembly.GetType(
            "KingdomZombies.Inspection.InspectionRoot",true)!)!;
        registration.Free();
        var scene=ResourceLoader.Load<PackedScene>("res://inspection/Inspection.tscn");var hub=scene.Instantiate<Node>();
        AddChild(hub);var status=hub.GetNode<Label>("Summary/Status");
        Check("AUDIO-AUDITION.loading",status.Text.StartsWith("Loading",StringComparison.Ordinal),status.Text);
        for(int i=0;i<500&&status.Text.StartsWith("Loading",StringComparison.Ordinal);i++)await Frames();
        var category=hub.GetNode<OptionButton>("Shell/Workspace/Navigation/Category");category.Select(5);
        category.EmitSignal(OptionButton.SignalName.ItemSelected,5L);
        var list=hub.GetNode<ItemList>("Shell/Workspace/Controls/Browser/Resources");
        int selected=-1;for(int i=0;i<list.ItemCount;i++)if(list.GetItemText(i).StartsWith("AU-27 ·",StringComparison.Ordinal))selected=i;
        Check("hub-all30-reachable",list.ItemCount==30&&selected>=0,list.ItemCount);
        list.Select(selected);list.EmitSignal(ItemList.SignalName.ItemSelected,(long)selected);
        Check("hub-native-audio-page",hub.HasNode("Shell/Workspace/Preview/Surface/Current/AudioPreview/Audio/Content"),status.Text);
        RemoveChild(hub);hub.Free();scene.Dispose();await Frames();
    }
}
`;
const AUDIO_HELDOUT_METHODS=String.raw`
    private static JsonElement Document(string file)
    {
        using var document=JsonDocument.Parse(Read(file));return document.RootElement.Clone();
    }
    private async Task Heldout()
    {
        _prefix="heldout.";
        HeldoutLimits();HeldoutVariants();HeldoutRestore();HeldoutOwners();HeldoutVolumes();HeldoutDomains();
        await Backstops();
        _prefix="";
    }
    private void HeldoutLimits()
    {
        var catalog=Document(Events);
        var routes=catalog.GetProperty("events").EnumerateArray().SelectMany(e=>e.GetProperty("routes").EnumerateArray())
            .ToDictionary(r=>r.GetProperty("id").GetString()!,r=>r,StringComparer.Ordinal);
        var choices=routes.Values.Where(r=>Eq(r.GetProperty("lifecycle").GetProperty("mode").GetString(),"one-shot"))
            .Select(r=>r.GetProperty("id").GetString()!).Order(StringComparer.Ordinal).Take(32).ToArray();
        foreach(var pair in Document(Fixture).GetProperty("heldout").GetProperty("limitPairs").EnumerateArray())
        {
            int global=pair.GetProperty("global").GetInt32(),repeated=pair.GetProperty("repeated").GetInt32();
            var root=new Node2D();AddChild(root);var owner=New(root,"AU-07");int serial=0;bool admitted=true;
            try
            {
                var g=Panel(root).GetNode<SpinBox>("gameplayConcurrentLimit");var p=Panel(root).GetNode<SpinBox>("repeatedEffectLimit");
                g.Value=global;p.Value=repeated;
                for(int i=0;i<global;i++)
                {
                    Call(owner,"Tick",1.0);admitted&=(bool)Call(owner,"Trigger",choices[i%choices.Length],"h19-"+serial++,Epoch(owner),true,false);
                }
                Check("H19-global-"+global,admitted&&Players(root).Length==global&&Players(root).All(x=>x.Playing),Players(root).Length);
                Check("H19-endpoints-"+global,g.MinValue==1&&g.MaxValue==128&&p.MinValue==1&&p.MaxValue==24
                    &&g.Value==global&&p.Value==repeated,new{global,repeated});
                for(int i=0;i<6;i++){Call(owner,"Tick",1.0);Call(owner,"Trigger",choices[0],"repeat-"+serial++,Epoch(owner),true,false);}
                int sourceMaximum=routes[choices[0]].GetProperty("repetition").GetProperty("maximumOverlap").GetInt32();
                Check("H19-repeated-"+global,Players(root).Length==global&&Players(root).Count(x=>Eq(x.GetMeta("route").AsString(),choices[0]))
                    ==Math.Min(global,Math.Min(repeated,sourceMaximum)),Players(root).Select(x=>x.GetMeta("route").AsString()).ToArray());
                var victim=Players(root).OrderBy(x=>routes[x.GetMeta("route").AsString()].GetProperty("priority").GetInt32()).First();
                bool accepted=(bool)Call(owner,"Trigger","warning.day-night-retaliation-assault.retaliation","priority",Epoch(owner),true,false);
                Check("H19-priority-"+global,accepted&&Players(root).Length==global&&!GodotObject.IsInstanceValid(victim)
                    &&Players(root).Any(x=>Eq(x.GetMeta("route").AsString(),"warning.day-night-retaliation-assault.retaliation")),Players(root).Length);
                Check("H19-lower-denied-"+global,!(bool)Call(owner,"Trigger","ambience.fire-wind.wind","too-low",Epoch(owner),true,false)
                    &&Players(root).Length==global,Players(root).Length);
            }
            finally{Call(owner,"Close");root.Free();}
        }
    }
    private void HeldoutVariants()
    {
        var root=new Node2D();AddChild(root);var owner=New(root,"AU-09");
        string route="zombie.move-attack-hit-death.death",previous="";var seen=new HashSet<string>(StringComparer.Ordinal);
        try
        {
            for(int i=0;i<24;i++)
            {
                Call(owner,"Tick",1.0);bool admitted=(bool)Call(owner,"Trigger",route,"variant-"+i,Epoch(owner),true,false);
                var player=Players(root).Last();string sample=player.GetMeta("sample").AsString();seen.Add(sample);
                var pack=Document("content/packs/audio-actions.json");var s=pack.GetProperty("samples").EnumerateArray()
                    .Single(x=>Eq(x.GetProperty("id").GetString(),sample));var bank=pack.GetProperty("bank");
                int first=s.GetProperty("regionFrames")[0].GetInt32(),last=s.GetProperty("regionFrames")[1].GetInt32();
                var stream=(AudioStreamWav)player.Stream;var expected=Read(bank.GetProperty("path").GetString()!).AsSpan(44+first*4,(last-first)*4).ToArray();
                Check("variants-"+i,admitted&&!Eq(previous,sample)&&stream.Data.SequenceEqual(expected)
                    &&Eq(Hash(stream.Data),s.GetProperty("pcmSha256").GetString())&&player.Playing,new{sample,first,last});previous=sample;
            }
            Check("variants-current-set",seen.SetEquals(new[]{"action.3131.full","action.2804.full","action.3554.full"}),seen.Order(StringComparer.Ordinal).ToArray());
            Call(owner,"Tick",1.0);
            bool duplicate=(bool)Call(owner,"Trigger",route,"variant-0",Epoch(owner),true,false);
            Check("committed-event-deduplicated",!duplicate,Players(root).Length);
            var foot=new Node2D();AddChild(foot);var other=New(foot,"AU-01");
            try{bool first=(bool)Call(other,"Trigger","footstep.walk","step-0",Epoch(other),true,false);
                bool early=(bool)Call(other,"Trigger","footstep.walk","step-1",Epoch(other),true,false);
                Call(other,"Tick",0.081);bool next=(bool)Call(other,"Trigger","footstep.walk","step-2",Epoch(other),true,false);
                Check("cooldown-boundary",first&&!early&&next&&Players(foot).Length==2,Players(foot).Length);}
            finally{Call(other,"Close");foot.Free();}
        }
        finally{Call(owner,"Close");root.Free();}
    }
    private void HeldoutRestore()
    {
        var root=new Node2D();AddChild(root);var owner=New(root,"AU-28");
        try
        {
            Call(owner,"Trigger","save.error.save-failure","historical-save-cue",Epoch(owner),true,false);
            int historical=Panel(root).GetMeta("one_shots").AsInt32();int state=0;
            foreach(var value in Document(Fixture).GetProperty("heldout").GetProperty("restores").EnumerateArray())
            {
                var wanted=value.EnumerateArray().Select(x=>x.GetString()!).Order(StringComparer.Ordinal).ToArray();
                Call(owner,"Restore",(object)wanted);var identities=Players(root).Select(x=>x.GetInstanceId()).Order().ToArray();
                for(int i=0;i<7;i++)
                {
                    Call(owner,"Restore",(object)wanted);var actual=Players(root);
                    Check("H25-"+state+"-"+i,actual.Select(x=>x.GetMeta("route").AsString()).Order(StringComparer.Ordinal).SequenceEqual(wanted,StringComparer.Ordinal)
                        &&actual.Select(x=>x.GetInstanceId()).Order().SequenceEqual(identities)&&actual.All(x=>x.Playing&&x.GetMeta("state_loop").AsBool())
                        &&Panel(root).GetMeta("one_shots").AsInt32()==historical,new{wanted,ids=actual.Select(x=>x.GetInstanceId()).ToArray(),historical});
                }
                state++;
            }
            Check("historical-one-shot-not-restored",!(bool)Call(owner,"Trigger","save.error.save-failure","past",Epoch(owner),false,true),historical);
        }
        finally{Call(owner,"Close");root.Free();}
    }
    private void HeldoutOwners()
    {
        var root=new Node2D();AddChild(root);long retired=0;
        for(int i=0;i<11;i++)
        {
            var owner=New(root,i%2==0?"AU-27":"AU-20");long epoch=Epoch(owner);
            bool stale=retired>0&&(bool)Call(owner,"Trigger","ambience.day-night.forest-night","old-"+i,retired,true,false);
            Call(owner,"Restore",(object)new[]{"ambience.day-night.forest-night","ambience.fire-wind.wind"});
            var players=Players(root);Check("H26-current-"+i,!stale&&epoch>retired&&players.Length==2&&players.All(p=>p.GetMeta("epoch").AsInt64()==epoch),epoch);
            Call(owner,"Close");Check("H26-retired-"+i,Players(root).Length==0&&players.All(p=>!GodotObject.IsInstanceValid(p)),epoch);
            Check("H26-closed-callback-"+i,!(bool)Call(owner,"Trigger","ambience.fire-wind.wind","closed",epoch,true,false),epoch);
            retired=epoch;
        }
        root.Free();
    }
    private void HeldoutVolumes()
    {
        foreach(string bus in new[]{"Master","Effects","Ambience"})
        {
            bool ambience=Eq(bus,"Ambience");var root=new Node2D();AddChild(root);var owner=New(root,ambience?"AU-28":"AU-20");
            try
            {
                if(!ambience){var select=Panel(root).GetNode<OptionButton>("Event");Select(root,Enumerable.Range(0,select.ItemCount)
                    .Single(i=>Eq(select.GetItemText(i),"warning.day-night-retaliation-assault.retaliation")));}
                Panel(root).GetNode<HSlider>(bus).Value=0;Panel(root).GetNode<CheckButton>("Loop").ButtonPressed=true;Press(root,"Play");
                string status=Panel(root).GetNode<Label>("Status").Text;var players=Players(root);
                Check("muted-bus-"+bus,status.Contains("Muted",StringComparison.Ordinal)&&status.Contains("Sound muted",StringComparison.Ordinal)
                    &&players.Length==1&&players[0].Playing&&players[0].VolumeDb<=-80
                    &&(ambience||status.Contains("Retaliation warning — prepare camp defenses.",StringComparison.Ordinal)),status);
                Panel(root).GetNode<HSlider>(bus).Value=100;
                Check("restored-bus-"+bus,Players(root).Length==1&&players[0].VolumeDb>-80
                    &&!Panel(root).GetNode<Label>("Status").Text.Contains("Sound muted",StringComparison.Ordinal),players[0].VolumeDb);
            }
            finally{Call(owner,"Close");root.Free();}
        }
    }
    private void HeldoutDomains()
    {
        var original=Read("assets/audio/actions.wav");var changed=(byte[])original.Clone();changed[44]^=1;
        var root=new Node2D();AddChild(root);var owner=New(root,"AU-01",file=>Eq(file,"assets/audio/actions.wav")?changed:Read(file));
        Check("wrong-current-bank-hash",Panel(root).GetNode<OptionButton>("Event").ItemCount==0&&Panel(root).GetNode<TextEdit>("Details").Text.Contains(
            "assets/audio/actions.wav, field sha256, value fb173a9863cbc2ba1989cea83afddea3497d22bc760ba28803b9d5e8a545e144 — bank hash mismatch",StringComparison.Ordinal),Players(root).Length);
        Call(owner,"Close");root.Free();
        root=new Node2D();AddChild(root);owner=New(root,"AU-20",ChangedCatalog(d=>d["events"]!.AsArray()
            .First(e=>Eq(e!["category"]!.GetValue<string>(),"AU-20"))!["routes"]!.AsArray()
            .First(r=>Eq(r!["id"]!.GetValue<string>(),"warning.day-night-retaliation-assault.day"))!["gainLinear"]=2));
        Check("rebound-invalid-current-gain",Panel(root).GetNode<OptionButton>("Event").ItemCount==4&&Panel(root).GetNode<TextEdit>("Details").Text.Contains(
            "content/audio/events.json, field mix, value warning.day-night-retaliation-assault.day — invalid gain/bus/priority/cooldown",StringComparison.Ordinal),Players(root).Length);
        Call(owner,"Close");root.Free();
        var shifted=ShiftedRegion();root=new Node2D();AddChild(root);owner=New(root,"AU-01",shifted);
        Check("rebound-shifted-pcm-region",Panel(root).GetNode<OptionButton>("Event").ItemCount==0&&Panel(root).GetNode<TextEdit>("Details").Text.Contains(
            "assets/audio/actions.wav, field pcmSha256, value 7f8e1eb3652fd168b508f5ba4d4db6b76dddcc92d936d34f8e3a772dde897298 — sample PCM hash mismatch",StringComparison.Ordinal),Players(root).Length);
        Call(owner,"Close");root.Free();
        // Headless Godot mixes on the Dummy driver thread: 4096 frames per wake-up, about every 93 ms. AU-06's 3016-frame
        // one-shot finishes in one wake-up, so Playing can turn false before an immediate read (the control below shows it).
        // The sibling check therefore loops its audition and stalls past several wake-ups, so a one-shot regression fails every run.
        root=new Node2D();AddChild(root);owner=New(root,"AU-06",shifted);Press(root,"Play");var oneShot=Players(root);int waited=0;
        for(;waited<2000&&oneShot.Length==1&&oneShot[0].Playing;waited+=10)OS.DelayMsec(10);
        Check("one-shot-ends-during-main-thread-stall",oneShot.Length==1&&!oneShot[0].Playing&&Players(root).Length==1,waited);
        Call(owner,"Close");root.Free();
        root=new Node2D();AddChild(root);owner=New(root,"AU-06",shifted);
        Panel(root).GetNode<CheckButton>("Loop").ButtonPressed=true;Press(root,"Play");OS.DelayMsec(500);
        Check("rebound-pcm-valid-sibling",Panel(root).GetNode<OptionButton>("Event").ItemCount==2&&Players(root).Length==1&&Players(root)[0].Playing,Players(root).Length);
        Call(owner,"Close");root.Free();
        root=new Node2D();AddChild(root);owner=New(root,"AU-20");Press(root,"Play");
        Check("restored-current-positive",Panel(root).GetNode<OptionButton>("Event").ItemCount==5&&Players(root).Length==1&&Players(root)[0].Playing,Players(root).Length);
        Call(owner,"Close");root.Free();
    }
    private Func<string,byte[]?> ShiftedRegion()
    {
        const string file="content/packs/audio-actions.json";var pack=JsonNode.Parse(Read(file))!;
        var sample=pack["samples"]!.AsArray().Single(x=>Eq(x!["id"]!.GetValue<string>(),"action.3294.full"))!;
        sample["regionFrames"]![0]=1;sample["regionFrames"]![1]=11026;
        byte[] changed=Encoding.UTF8.GetBytes(pack.ToJsonString());var fixture=JsonNode.Parse(Read(Fixture))!;
        foreach(var binding in fixture["bindings"]!.AsArray())if(Eq(binding!["file"]!.GetValue<string>(),file))binding["sha256"]=Hash(changed);
        byte[] bound=Encoding.UTF8.GetBytes(fixture.ToJsonString());
        return path=>Eq(path,file)?changed:Eq(path,Fixture)?bound:Read(path);
    }
`;
function audioPreviewFiles(){
 const foundation=[];
 function walk(directory){for(const entry of fs.readdirSync(inside(ROOT,directory),{withFileTypes:true})){
  const file=directory+'/'+entry.name;if(entry.isDirectory())walk(file);
  else if(entry.isFile()&&!file.endsWith('.uid')&&!file.endsWith('.import'))foundation.push(file);
 }}
 walk('src/godot-game/foundation');
 return [...new Set([...require('./world.cjs').inspectorFiles(),...foundation,'src/godot-game/icon.svg',
  'src/godot-game/inspection/AudioPreview.cs','src/godot-game/tests/verification/AudioPresentationTests.cs',AUDIO_FIXTURE,
  'tools/phase4/cases/audio.cjs'])];
}
const AUDIO_HUB_DRIVER=String.raw`extends SceneTree
var outcomes = []
var failed = false
func _initialize():
 call_deferred("run")
func check_case(id, passed, detail):
 outcomes.append({"id":id,"pass":passed,"detail":detail})
 failed = failed or not passed
func select_label(control, label):
 var matches = []
 for i in range(control.item_count):
  if control.get_item_text(i)==label:
   matches.append(i)
 if matches.size()!=1:
  check_case("status-filter-unique-label-"+label,false,matches)
  return
 control.select(matches[0])
 control.item_selected.emit(matches[0])
func row_ids(list):
 var ids = []
 for i in range(list.item_count):
  ids.append(list.get_item_text(i).split(" · ")[0])
 return ids
func filter_regressions(hub, category, list):
 var filter = hub.get_node("Shell/Workspace/Controls/Browser/Status")
 var expected = []
 for i in range(1,31):
  expected.append("AU-%02d" % i)
 for label in ["All statuses","Incomplete","Error"]:
  select_label(filter,label)
  var ids = row_ids(list)
  var expected_status = [] if label=="Error" else expected
  check_case("hub-audio-status-"+label.to_lower().replace(" ","-"),ids==expected_status,ids)
 select_label(filter,"Partial")
 check_case("hub-audio-partial-excludes-incomplete",row_ids(list).is_empty(),row_ids(list))
 select_label(category,"Register")
 select_label(filter,"Partial")
 var register = row_ids(list)
 check_case("hub-register-partial-only-bow",register==["common.bow"],register)
 var selected = register.find("common.bow")
 if selected>=0:
  list.select(selected)
  list.item_selected.emit(selected)
 hub.get_node("Shell/Workspace/Preview/Actions/Details").pressed.emit()
 var metadata = hub.get_node("Shell/Workspace/Preview/Metadata")
 check_case("hub-register-selected-mappings",hub.get_node("Summary/ResourceId").text=="common.bow" and metadata.visible and metadata.text.contains("Explicit shared mappings: IT-07"),metadata.text)
 hub.get_node("Shell/Workspace/Preview/Actions/Details").pressed.emit()
 select_label(filter,"All statuses")
 select_label(category,"Audio")
 select_label(filter,"All statuses")
 var restored = row_ids(list)
 selected = restored.find("AU-27")
 if selected>=0:
  list.select(selected)
  list.item_selected.emit(selected)
 check_case("hub-status-filter-restored",restored==expected and hub.get_node("Summary/ResourceId").text=="AU-27" and not metadata.visible,restored)
func run():
 var scene = load("res://inspection/Inspection.tscn")
 var hub = scene.instantiate()
 root.add_child(hub)
 var status = hub.get_node("Summary/Status")
 check_case("AUDIO-AUDITION.loading",status.text.begins_with("Loading"),status.text)
 for i in range(500):
  if not status.text.begins_with("Loading"):
   break
  await process_frame
  await process_frame
 var category = hub.get_node("Shell/Workspace/Navigation/Category")
 category.select(5)
 category.item_selected.emit(5)
 var list = hub.get_node("Shell/Workspace/Controls/Browser/Resources")
 var selected = -1
 for i in range(list.item_count):
  if list.get_item_text(i).begins_with("AU-27 ·"):
   selected = i
 check_case("hub-all30-reachable",list.item_count==30 and selected>=0,list.item_count)
 list.select(selected)
 list.item_selected.emit(selected)
 check_case("hub-native-audio-page",hub.has_node("Shell/Workspace/Preview/Surface/Current/AudioPreview/Audio/Content"),status.text)
 filter_regressions(hub,category,list)
 # AUDIO_HELDOUT_HUB
 root.remove_child(hub)
 hub.free()
 await process_frame
 var result = {"pid":OS.get_process_id(),"nonce":OS.get_environment("AUDIO_HUB_NONCE"),"outcomes":outcomes,"failed":failed}
 var report = FileAccess.open("res://audio-hub-results.json",FileAccess.WRITE)
 report.store_string(JSON.stringify(result))
 report.close()
 print("AUDIO_HUB_COMPLETE "+result.nonce+" "+("FAIL" if failed else "PASS"))
 quit(1 if failed else 0)
`;
const AUDIO_HELDOUT_HUB=String.raw`
 var base = "Shell/Workspace/Preview/Surface/Current/AudioPreview"
 var page = hub.get_node(base)
 var state = page.get_node("Audio/Content/CurrentState")
 var night = -1
 for i in range(state.item_count):
  if state.get_item_text(i)=="night-wind":
   night = i
 state.select(night)
 state.item_selected.emit(night)
 var loops = page.get_children().filter(func(n): return n is AudioStreamPlayer)
 var ids = loops.map(func(n): return n.get_instance_id())
 var expected = ["ambience.day-night.forest-night","ambience.fire-wind.wind"]
 for i in range(9):
  state.item_selected.emit(night)
 var current = page.get_children().filter(func(n): return n is AudioStreamPlayer)
 var names = current.map(func(n): return str(n.get_meta("route")))
 names.sort()
 check_case("heldout.Hub.H25-exact-loops",names==expected and current.map(func(n): return n.get_instance_id())==ids and current.all(func(n): return n.playing),names)
 var epoch = int(page.get_node("Audio/Content").get_meta("epoch"))
 category.select(0)
 category.item_selected.emit(0)
 check_case("heldout.Hub.H26-retired-view",loops.all(func(n): return not is_instance_valid(n)),epoch)
 category.select(5)
 category.item_selected.emit(5)
 var selected_resource = hub.get_node("Summary/ResourceId")
 var deferred_open = selected_resource.text=="AU-27" and not hub.has_node(base)
 var audio_row = row_ids(list).find("AU-27")
 if audio_row>=0:
  list.select(audio_row)
  list.item_selected.emit(audio_row)
 page = hub.get_node_or_null(base)
 check_case("heldout.Hub.H26-current-binding",deferred_open and page!=null and int(page.get_node("Audio/Content").get_meta("epoch"))>epoch and page.get_children().filter(func(n): return n is AudioStreamPlayer).is_empty() and selected_resource.text=="AU-27",selected_resource.text)
 hub.get_node("Shell/Toolbar/Recheck").pressed.emit()
 check_case("heldout.AUDIO-AUDITION.loading",status.text.begins_with("Loading") and not hub.has_node(base),status.text)
 for i in range(500):
  if not status.text.begins_with("Loading"):
   break
  await process_frame
  await process_frame
 var deferred_recheck = selected_resource.text=="AU-27" and not hub.has_node(base)
 audio_row = row_ids(list).find("AU-27")
 if audio_row>=0:
  list.select(audio_row)
  list.item_selected.emit(audio_row)
 check_case("heldout.Hub.restored-binding",deferred_recheck and hub.has_node(base) and hub.get_node(base+"/Audio/Content/Event").item_count==2 and hub.get_node(base).get_children().filter(func(n): return n is AudioStreamPlayer).is_empty(),status.text)
`;
function requireAudioHubImport(result){
 try{require('./ui-inventory.cjs').requireCleanImport(result,'audio-hub-import');}catch(error){need(false,'AUDIO_HUB_IMPORT_CLEAN',error.message);}
}
function audioHubImportControls(){
 const clean={code:0,stdout:'Godot Engine v4.7.2.stable.mono.official\n[import] complete\n',stderr:''},controls=[];
 const unicode='Unicode parsing error: Unpaired trail surrogate (f121 [lead?] dd26)';
 const records=[['clean',clean,false],['unicode-stdout',{...clean,stdout:unicode},true],['unicode-stderr',{...clean,stderr:unicode},true],['warning',{...clean,stdout:'WARNING: import warning'},true],['unknown-stderr',{...clean,stderr:'unexpected native diagnostic'},true],['error',{...clean,stdout:'ERROR: import failed'},true],['script-error',{...clean,stdout:'SCRIPT ERROR: parse failed'},true],['fatal',{...clean,stdout:'FATAL: import failed'},true],['leak',{...clean,stdout:'4 ObjectDB instances were leaked at exit'},true],['nonzero',{...clean,code:1},true],['restored',clean,false]];
 for(const [id,value,rejected]of records){let caught;try{requireAudioHubImport(value);}catch(error){caught=error;}need(rejected?caught?.message.includes('AUDIO_HUB_IMPORT_CLEAN'):!caught,'AUDIO_HUB_IMPORT_CONTROL',id);controls.push({id,rejected:!!caught});}return controls;
}
async function audioHub(context,sourceInputs,heldout=false){
 const project=inside(context.directory,'native-audio-hub');fs.mkdirSync(project);
 for(const file of ['project.godot','inspection','foundation','icon.svg','content','assets','.godot/mono/temp/bin/Debug'])
  fs.cpSync(inside(ROOT,'src/godot-game/game/'+file),inside(project,file),{recursive:true});
 const legacy=require('./provenance.cjs').legacyFixture(),inspection=fs.readFileSync(inside(project,'inspection/Inspection.tscn'));
 for(const output of legacy.index.outputs)for(const dependency of output.dependencies)if(dependency.path==='src/godot-game/inspection/Inspection.tscn'){dependency.bytes=inspection.length;dependency.sha256=hash(inspection);}
 fs.writeFileSync(inside(project,'content/pack-index.json'),JSON.stringify(legacy.index,null,2)+'\n');
 fs.writeFileSync(inside(project,'content/packs/tracer.json'),legacy.files.get('src/godot-game/content/packs/tracer.json'));
 write(context.directory,'legacy-partial-fixture.json',{scope:'Independent historical one-bow/28pending fixture; current actual scene/production assemblies; no actual current180 coverage',indexSha256:hash(fs.readFileSync(inside(project,'content/pack-index.json'))),scene:{bytes:inspection.length,sha256:hash(inspection)},originalDependency:'66702efb9bf9390f6454316ce0ec5bc7808cb5f439addf0430d46abccb589739'});
 const binaries=inside(project,'.godot/mono/temp/bin/Debug');
 const closure=fs.readdirSync(binaries).filter(file=>fs.statSync(path.join(binaries,file)).isFile())
  .map(file=>({file,sha256:hash(fs.readFileSync(path.join(binaries,file)))}));
 const controllerClosure=document(context.directory,'inventory-production-assemblies.json');
 need(equal(closure,controllerClosure),'AUDIO_HUB_CLOSURE_MISMATCH');
 write(context.directory,'audio-hub-production-assemblies.json',closure);
 write(project,'audio-hub-probe.gd',Buffer.from(AUDIO_HUB_DRIVER.replace(' # AUDIO_HELDOUT_HUB',heldout?AUDIO_HELDOUT_HUB:'')));
 const engine=document(context.directory,'inventory-engine.json');
 // The inventory controller ran the located Godot GUI executable (godot-engine.cjs); the hub runs the same one.
 need(engine.executable===require('../../godot-engine.cjs').locate().native,'AUDIO_HUB_ENGINE');
 write(context.directory,'audio-hub-engine.json',engine);
 const nonce=context.nonce+'.hub',env={...require('../case-support.cjs').isolated(),AUDIO_HUB_NONCE:nonce};
 const imported=await runner.command(context,'audio-hub-import',engine.executable,
  ['--headless','--path',project,'--editor','--import','--quit'],{env});
 write(context.directory,'audio-hub-import-controls.json',audioHubImportControls());requireAudioHubImport(imported);
 const child=await runner.command(context,'audio-hub-native',engine.executable,
  ['--headless','--path',project,'--script','res://audio-hub-probe.gd','--quit-after','1600'],{env});
 const result=document(project,'audio-hub-results.json');
 need(child.stderr.trim()===''&&!/ERROR:|SCRIPT ERROR:|FATAL|leaked/i.test(child.stdout+child.stderr)
  &&child.stdout.includes('AUDIO_HUB_COMPLETE '+nonce+' PASS'),'AUDIO_HUB_NATIVE_CLEAN');
 need(result.pid===child.pid&&result.nonce===nonce&&!result.failed,'AUDIO_HUB_NATIVE_IDENTITY');
 const expected=['AUDIO-AUDITION.loading','hub-all30-reachable','hub-native-audio-page',
  'hub-audio-status-all-statuses','hub-audio-status-incomplete','hub-audio-status-error',
  'hub-audio-partial-excludes-incomplete','hub-register-partial-only-bow',
  'hub-register-selected-mappings','hub-status-filter-restored',...(heldout?
  ['heldout.Hub.H25-exact-loops','heldout.Hub.H26-retired-view','heldout.Hub.H26-current-binding',
   'heldout.AUDIO-AUDITION.loading','heldout.Hub.restored-binding']:[])];
 need(equal(result.outcomes.map(row=>row.id),expected)
  &&result.outcomes.every(row=>row.pass),'AUDIO_HUB_REQUIRED_OUTCOMES');
 write(context.directory,'audio-hub-observation.json',{...result,group:'actual-project-hub',engine,
  productionAssemblies:closure,sourceInputs});
 return result;
}
function controllerOutcomeIds(heldout=false){
 const catalog=document(ROOT,'src/godot-game/content/audio/events.json');
 need(catalog.events.length===30&&catalog.events.flatMap(row=>row.routes).length===91,'AUDIO_CURRENT_CATALOG_SCOPE');
 const ids=['actual-production-alc'];
 for(const category of catalog.events){
  ids.push(category.category+'-all-routes',category.category+'-selection-silent');
  for(const route of category.routes.map(row=>row.id).sort()){
   ids.push(...['actual-playing','exact-pcm','native-format','native-loop-boundary','exact-binding'].map(s=>route+'-'+s));
   if(route==='food.use-sale.consume')ids.push('generated-current-source-info');
   if(route==='bloater.splash.cosmetic-death-burst')ids.push('shared-current-source-info');
   ids.push(route+'-stopped-freed');
  }
 }
 ids.push(...Array.from({length:24},(_,i)=>'H19-admit-'+i),
  'H19-exact-global24','H19-exact-effect4','H19-priority-admitted','H19-lowered-limit-preserves-priority',
  'H19-low-priority-denied',...Array.from({length:19},(_,i)=>'H25-restore-'+i),
  'H26-close-frees-players','H26-global-owner-fence','H26-current-A-restored','H26-select-stops-A-silent-B',
  'H26-muted-warning','muted-immediate-repeat-cooldown','muted-actual-native-volume',
  'current-audition-cue','current-audition-overlap','retired-cue-audition-receipt',
  'partial-independent-current-loops','partial-play-disabled','partial-stop-controls-reachable',
  'partial-stopall-stops-and-frees','partial-empty-stop-harmless',
  ...['populated','overflow','empty','error','partial','long-text','zero-one-many'].map(s=>'AUDIO-AUDITION.'+s),
  'partial-observer-resources-retired');
 if(heldout){
  const extra=[];
  for(const global of [1,7,128])extra.push(...['H19-global-','H19-endpoints-','H19-repeated-','H19-priority-','H19-lower-denied-'].map(s=>s+global));
  extra.push(...Array.from({length:24},(_,i)=>'variants-'+i),'variants-current-set','committed-event-deduplicated','cooldown-boundary');
  for(let state=0;state<3;state++)for(let i=0;i<7;i++)extra.push('H25-'+state+'-'+i);
  extra.push('historical-one-shot-not-restored');
  for(let i=0;i<11;i++)extra.push('H26-current-'+i,'H26-retired-'+i,'H26-closed-callback-'+i);
  for(const bus of ['Master','Effects','Ambience'])extra.push('muted-bus-'+bus,'restored-bus-'+bus);
  extra.push('wrong-current-bank-hash','rebound-invalid-current-gain','rebound-shifted-pcm-region',
   'one-shot-ends-during-main-thread-stall','rebound-pcm-valid-sibling','restored-current-positive',
   ...['populated','overflow','empty','error','partial','long-text','zero-one-many'].map(s=>'AUDIO-AUDITION.'+s));
  ids.push(...extra.map(id=>'heldout.'+id));
 }
 return ids;
}
async function lifecycle(context,heldout=false){
 const files=audioPreviewFiles(),before=Object.fromEntries(files.map(file=>[file,hash(bytes(ROOT,file))]));
 write(context.directory,'audio-inputs.json',before);
 const env=require('../case-support.cjs').isolated();
 const build=await runner.command(context,'audio-strict-build','dotnet',['build',inside(ROOT,'src/godot-game/KingdomZombies.slnx'),
  '--no-restore','--disable-build-servers','-p:UseSharedCompilation=false','-nodeReuse:false','-p:NuGetAudit=false','-v:q'],{env});
 need(/0 Warning\(s\)[\s\S]*0 Error\(s\)/.test(build.stdout),'AUDIO_STRICT_BUILD');
 const compiled=inside(context.directory,'audio-compiled');fs.mkdirSync(compiled);
 await runner.command(context,'audio-compiled','dotnet',[inside(ROOT,'src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Verification.Tests.dll'),
  '--filter-class','*AudioPresentationTests','--report-xunit-junit','--report-xunit-junit-filename','tests.xml',
  '--results-directory',compiled,'--no-ansi','--progress','off','--parallel','none','--timeout','45s'],{env});
 const paths=files.filter(file=>require('../layout.cjs').physical(file).startsWith('src/godot-game/game/')&&!file.endsWith('.cs')
  &&file!=='src/godot-game/project.godot'&&file!==AUDIO_FIXTURE).map(file=>file.slice(15));
 // Keep the original hub predicates and their final order in a separately qualified actual-project process.
 const source=heldout?AUDIO_HARNESS.replace('        await Hub();','        await Heldout();')
  .replace(/\n}\n$/,AUDIO_HELDOUT_METHODS+'\n}\n'):AUDIO_HARNESS.replace('        await Hub();','');
 const harness=source.replace('AUDIO_ROOT_SOURCE_BASE64',
  bytes(ROOT,'src/godot-game/inspection/InspectionRoot.cs').toString('base64'));
 const native=await require('./ui-inventory.cjs').native(context,{pack:AUDIO_FIXTURE,paths,harness});
 const controller=document(context.directory,'inventory-native-observation.json');
 need(equal(controller.outcomes.map(row=>row.id),controllerOutcomeIds(heldout)),'AUDIO_CONTROLLER_REQUIRED_ORDERED_OUTCOMES');
 const controllerLog=fs.readFileSync(inside(context.directory,'inventory-native.stdout.log'),'utf8')
  +fs.readFileSync(inside(context.directory,'inventory-native.stderr.log'),'utf8');
 need(!/ERROR:|SCRIPT ERROR:|FATAL|leaked/i.test(controllerLog),'AUDIO_CONTROLLER_CLEAN');
 const hub=await audioHub(context,before,heldout);
 const qualify=(result,group)=>result.outcomes.map(row=>({...row,group,pid:result.pid,nonce:result.nonce}));
 const report={groups:[{id:'controller',pid:controller.pid,nonce:controller.nonce,sourceInputs:before,
  productionAssemblies:document(context.directory,'inventory-production-assemblies.json'),
  engine:document(context.directory,'inventory-engine.json')},{id:'actual-project-hub',pid:hub.pid,nonce:hub.nonce,
  sourceInputs:before,productionAssemblies:document(context.directory,'audio-hub-production-assemblies.json'),
  engine:document(context.directory,'audio-hub-engine.json')}],
  outcomes:[...qualify(controller,'controller'),...qualify(hub,'actual-project-hub')]};
 need(new Set(report.outcomes.map(row=>row.id)).size===report.outcomes.length
  &&report.outcomes.every(row=>row.pass),'AUDIO_NATIVE_DUPLICATE_OR_FAILED_OUTCOME');
 write(context.directory,'audio-native-observation.json',report);
 for(const state of ['empty','loading','error','populated','partial','overflow','zero-one-many','long-text'])
  need(report.outcomes.filter(row=>row.id==='AUDIO-AUDITION.'+state&&row.pass).length===1,'AUDIO_BACKSTOP '+state);
 if(heldout)for(const state of ['empty','loading','error','populated','partial','overflow','zero-one-many','long-text'])
  need(report.outcomes.filter(row=>row.id==='heldout.AUDIO-AUDITION.'+state&&row.pass).length===1,'AUDIO_HELDOUT_BACKSTOP '+state);
 for(const file of files)need(hash(bytes(ROOT,file))===before[file],'AUDIO_SOURCE_DRIFT '+file);
 return {native,hub:{pid:hub.pid,nonce:hub.nonce,outcomes:hub.outcomes.length},
  scope:'Two separately qualified source/headless processes; no listening/native mix approval'};
}
runner.registerCase('audio.lifecycle',{group:'audio',title:'Native Audio controls exact PCM and current loop ownership',
 importance:'Critical',rationale:'Stale native players or historical cue replay breaks current inspection state',
 needsGameWindow:false,runGroup:'G0-audio-native',order:3,requirements:['ASSET-01','ASSET-02','ASSET-04'],
 acceptance:['AC-12','AC-14','AC-19'],setup:'Fresh strict production assemblies and authenticated headless native engine',
 actions:['Inspect all30categories and91routes through actual players','Compare exact native PCM and integer loop boundaries',
  'Restore current loops19times without historical events','Retire A then reject its stale callback in replacement A',
  'Restore valid day-fire loops beside missing action bank,activate reachable Stopall and verify exact native resource retirement',
  'Observe all eight independently named AUDIO-AUDITION backstops and real hub loading/navigation'],
 expected:'Every independent native assertion passes; hearing and final native mix remain04-32/33',
 reset:'Close acceptance then stop/free all owned players and streams; retire native controls and copied project',
 evidence:['audio-inputs.json','audio-compiled/tests.xml','inventory-production-assemblies.json','inventory-engine.json',
  'inventory-native-observation.json','result.json']},lifecycle);
Object.assign(module.exports,{AUDIO_HARNESS,audioPreviewFiles,lifecycle});
runner.registerCase('audio.heldout',{group:'audio',title:'Independent native audio endpoints restores replacements and backstops',
 importance:'Critical',rationale:'Wrong limits or stale audio ownership misrepresents current state and muted warnings',
 needsGameWindow:false,runGroup:'G0-audio-native',order:4,requirements:['ASSET-01','ASSET-02','ASSET-04'],
 acceptance:['AC-12','AC-14','AC-19'],setup:'Current strict production/controller and actual-project hub in two authenticated owned headless processes',
 actions:['Assert independent1/7/128global and1/2/24repeated input endpoints with actual admission/priority and source overlap ceilings',
  'Exercise actual24variant auditions,cooldown and committed-event deduplication','Restore three independently chosen loopsets without historical cues',
  'Replace eleven owners and actual hub categories,then reject stale callbacks','Mute each configured bus and retain full critical warning',
  'Independently assert all eight audio backstops and reject wrong current hash/rebound invalid gain before restored positive'],
 expected:'Every required ordered source/compiled/native observation passes; source/headless supplies no hearing or final mix judgment',
 reset:'Close every owner and free all players/streams/controls; native groups report naturally before exit',
 evidence:['audio-inputs.json','audio-compiled/tests.xml','inventory-native-observation.json','audio-hub-observation.json',
  'audio-native-observation.json','result.json']},context=>lifecycle(context,true));

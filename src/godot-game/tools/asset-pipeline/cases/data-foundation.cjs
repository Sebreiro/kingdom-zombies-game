'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {TextDecoder,isDeepStrictEqual:equal}=require('node:util');
const runner=require('../check.cjs'),content=require('../content.cjs');
const {ROOT,hash,write,inside,need}=content;
const BASE='src/godot-game/content/',SPEC='specs/0.1/initial-spec.md';
const FOUNDATION=['run','time','survivors'];
function fault(file,field,value,reason){
 const diagnostic={file,field,value:Number.isFinite(value)||typeof value!=='number'?value:String(value),reason};
 const error=new Error('DATA_INVALID '+JSON.stringify(diagnostic));error.diagnostic=diagnostic;throw error;
}
function check(ok,file,field,value,reason){if(!ok)fault(file,field,value,reason);}
// The most bytes of one document that this parser reads. ContentPack.DocumentLimit gives the game the same bound for
// every document except content/packs/common.json, which this parser does not read.
const DOCUMENT_LIMIT=1048576;
function strictParse(raw,file){
 check(Buffer.isBuffer(raw)&&raw.length>0&&raw.length<=DOCUMENT_LIMIT,file,'',raw?.length,'SIZE');
 let text;try{text=new TextDecoder('utf-8',{fatal:true,ignoreBOM:true}).decode(raw);}catch{fault(file,'','invalid UTF-8','ENCODING');}
 check(!text.startsWith('\ufeff'),file,'','BOM','ENCODING');let at=0,count=0;
 const ws=()=>{while(/[ \t\r\n]/.test(text[at]??'')&&at<text.length)at++;};
 function string(p){const match=/^"(?:[^"\\\u0000-\u001f]|\\(?:["\\/bfnrt]|u[0-9a-fA-F]{4}))*"/.exec(text.slice(at));check(match,file,p,text.slice(at,at+64),'JSON_STRING');at+=match[0].length;
  const value=JSON.parse(match[0]);check(value===value.normalize('NFC')&&!/[\ud800-\udfff]/u.test(value),file,p,value,'ENCODING');return value;}
 function value(p,depth){ws();check(++count<=100000&&depth<=16,file,p,count,'LIMIT');const ch=text[at];
  if(ch==='"')return string(p);
  if(ch==='{'||ch==='['){const array=ch==='[',result=array?[]:{},end=array?']':'}',keys=new Set();at++;ws();if(text[at]===end){at++;return result;}
   while(true){ws();let key=array?String(result.length):string(p);check(!keys.has(key),file,p+'/'+key,key,'DUPLICATE_KEY');keys.add(key);
    check(!['__proto__','prototype','constructor'].includes(key),file,p+'/'+key,key,'KEY');if(!array){ws();check(text[at++]===':',file,p+'/'+key,'','JSON_COLON');}
    result[key]=value(p+'/'+key,depth+1);ws();if(text[at]===end){at++;return result;}check(text[at++ ]===',',file,p,'','JSON_SEPARATOR');}
  }
  for(const [literal,result]of [['true',true],['false',false],['null',null]])if(text.startsWith(literal,at)){at+=literal.length;return result;}
  const match=/^-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?/.exec(text.slice(at));check(match,file,p,text.slice(at,at+64),'JSON_VALUE');at+=match[0].length;const result=Number(match[0]);check(Number.isFinite(result),file,p,match[0],'FINITE');return result;
 }
 const result=value('',0);ws();check(at===text.length,file,'',text.slice(at,at+64),'JSON_TRAILING');return result;
}
function read(file){const name=inside(ROOT,file),stat=fs.statSync(name);check(stat.isFile()&&stat.nlink===1&&stat.size>0&&stat.size<=DOCUMENT_LIMIT,file,'',stat.size,'SIZE');return strictParse(content.bytes(ROOT,file),file);}
// The working-tree specification is the source; the checkout keeps LF line endings (.gitattributes eol=lf).
function source(){let text;try{text=new TextDecoder('utf-8',{fatal:true}).decode(content.bytes(ROOT,SPEC));}catch(error){need(false,'SOURCE_READ',error.message);}
 need(text.length>0&&text.length<=1048576&&!text.includes('\r'),'SOURCE_READ',SPEC);return text;}
function section(text,id){const start=text.indexOf('### '+id+' ');need(start>=0,'SOURCE_SECTION',id);return text.slice(start).split(/\n(?=###? )/)[0];}
// Specification sections 17.7 and 17.16 replaced sentences of older sections. A field whose rule changed there takes its
// source from the paragraph that holds now; every other field takes the first text of its own section that was not
// replaced. A rule names its section as a fourth member; without it the section is 17.7.
const CURRENT_SECTION='17.7',SAVE_SECTION='17.16',CAMERA_SECTION='17.1',CURRENT_SECTIONS=[CAMERA_SECTION,CURRENT_SECTION,SAVE_SECTION];
const CURRENT_RULES=[
 ['presentation',/^\/camera\/horizontalUnits$/,'Camera.',CAMERA_SECTION],
 ['zombie-progression',/^\/regular(\/source)?$/,'Wave sources (D-01).'],
 ['zombie-progression',/^\/queues(\/corpseCap)?$/,'No limit on living zombies (D-02).'],
 ['zombie-progression',/^\/queues\//,'Releases and ready times (D-04, D-08).'],
 ['portals-assaults',/^\/(regular(\/source)?|retaliation\/sources)$/,'Wave sources (D-01).'],
 ['portals-assaults',/^\/defense\/delaySeconds$/,'Silent defenders (D-03).'],
 ['portals-assaults',/^\/retaliation\/trigger$/,'Releases and ready times (D-04, D-08).'],
 ['portals-assaults',/^\/rally\/shortage$/,'Squad (D-05).'],
 ['portals-assaults',/^\/rally\/simultaneousPerSide$/,'One squad per side until it is back (D-06).'],
 ['portals-assaults',/^\/rally\/unavailable(\/|$)/,'Rally prompt (D-11).'],
 ['jobs',/^\/army\/shortageMix$/,'Squad (D-05).'],
 ['jobs',/^\/army\/simultaneousPerSide$/,'One squad per side until it is back (D-06).'],
 ['jobs',/^\/army\/unavailable(\/|$)/,'Rally prompt (D-11).'],
 ['session-save',/^\/session(\/|$)/,'Session file.',SAVE_SECTION],
 ['session-save',/^\/saves(\/|$)/,'Autosaves and the exit save.',SAVE_SECTION],
 ['session-save',/^\/hostSettings(\/|$)/,'Run settings.',SAVE_SECTION]];
const ruleSection=rule=>rule[3]??CURRENT_SECTION;
// The sections that the rules of these tables use, in the order of the specification.
function currentSections(names){return CURRENT_SECTIONS.filter(id=>CURRENT_RULES.some(rule=>names.includes(rule[0])&&ruleSection(rule)===id));}
function replacedSentences(text){return CURRENT_SECTIONS.flatMap(id=>section(text,id).split('\n')).flatMap(line=>[...line.slice(Math.max(0,line.indexOf('This replaces'))).matchAll(/"([^"]*)"/g)]).map(x=>x[1]).filter(x=>/^[A-Z].{30}/.test(x));}
function withoutReplaced(text,line){return replacedSentences(text).reduce((rest,old)=>rest.split(old+'.').join(''),line).trim();}
function evidenceOf(text,name,p,sid){const rule=CURRENT_RULES.find(([domain,paths])=>domain===name&&paths.test(p));
 if(rule){const id=ruleSection(rule),line=section(text,id).split('\n').find(x=>x.startsWith('- **'+rule[2]+'**'));need(line,'SOURCE_PARAGRAPH',rule[2]);return {document:SPEC,section:id,evidence:line};}
 return {document:SPEC,section:sid,evidence:section(text,sid).split('\n').filter(x=>x.trim()&&!x.startsWith('#')).map(x=>withoutReplaced(text,x)).find(x=>x)};}
// No field may give a replaced sentence as the evidence of its value.
function checkEvidence(text,files){const replaced=replacedSentences(text);need(replaced.length>=5,'SOURCE_PARAGRAPH','replaced sentences of '+CURRENT_SECTIONS.join(' and '));for(const file of files)for(const f of file.fields)check(CURRENT_SECTIONS.includes(f.source.section)||!replaced.some(x=>f.source.evidence.includes(x)),file.path,f.path,f.source.evidence,'REPLACED_EVIDENCE');}
function row(text,id,label){const found=section(text,id).split('\n').filter(x=>x.startsWith('| '+label+' |'));need(found.length===1,'SOURCE_ROW',id+' '+label);return found[0].split('|').slice(1,-1).map(x=>x.trim());}
function numbers(text){return [...text.replaceAll(',','').matchAll(/\d+(?:\.\d+)?/g)].map(x=>Number(x[0]));}
function capture(text,pattern){const match=pattern.exec(text);need(match,'SOURCE_PARAGRAPH',String(pattern));return Number(match[1]);}
function roster(text){const table=section(text,'5.3').split('\n').filter(x=>/^\| [^|]+ \| \d+×\d+ \|/.test(x));need(table.length===30,'SOURCE_ITEM_ROSTER');return table.map((line,i)=>{const c=line.split('|').slice(1,-1).map(x=>x.trim());return {id:'IT-'+String(i+1).padStart(2,'0'),name:c[0],footprint:numbers(c[1]),maxStack:Number(c[2]),weightKilograms:numbers(c[3])[0],purpose:c[4]};});}
function referenceSets(){const packs=['items-01-10','items-11-24','items-25-30'].map(x=>read(BASE+'packs/'+x+'.json'));
 const bodies=read(BASE+'packs/bodies-a.json');const obligations=read('tools/phase4/expected-obligations.json').obligations;
 return {sourceItems:roster(source()),participants:read(BASE+'config/session-save.json').session.participantLimit,items:new Map(packs.flatMap(p=>p.items.map(x=>[x.id,{...x,pack:p}]))),bodies:new Set(bodies.bodies.map(x=>x.id)),obligations:new Set(obligations.map(x=>x.id))};}
// What each value does and which numbers the game takes. A star stands for a row. An entry with the number of a row
// adds to the entry with the star, and its numbers replace the ones there. A list as the maximum has one number for each row, "fixed" means that only the
// present value loads, and "with" names the other fields that have a say in it. A text loads only with its shipped
// value, unless "choices" lists all texts that load there while the other fields stay, or "text" is "any". Then
// "known" names the only texts that have an effect.
const NOTES=require('../field-notes.json');
function noteOf(name,p){const table=NOTES[name+'.json']??{},rows=p.replace(/\/\d+(?=\/|$)/g,'/*'),last=rows.endsWith('/*')?rows.slice(0,-1)+p.split('/').at(-1):rows;
 const all=[table[rows],table[last],table[p]].filter(Boolean),range=all.findLast(x=>x.fixed||'minimum' in x);return {...Object.assign({},...all),fixed:range?.fixed,minimum:range?.minimum,maximum:range?.maximum,integer:range?.integer,follows:range?.follows};}
function purposeOf(name,p){const {purpose}=noteOf(name,p);check(typeof purpose==='string'&&purpose.length>10,BASE+'config/'+name+'.json',p,purpose,'FIELD_PURPOSE_MISSING');return purpose;}
function rangeOf(name,p,value){const note=noteOf(name,p),index=Number(/\/(\d+)/.exec(p)?.[1]??0),row=x=>Array.isArray(x)?x[index]:x;
 const [minimum,maximum]=note.fixed?[value,value]:[row(note.minimum),row(note.maximum)];check(Number.isFinite(minimum)&&Number.isFinite(maximum),BASE+'config/'+name+'.json',p,note,'FIELD_RANGE_MISSING');
 return {minimum,maximum,integer:note.integer,...(note.follows?{follows:note.follows}:{})};}
function textsOf(name,p,value){const note=noteOf(name,p);if(note.text==='any')return {text:'any',...(note.known?{known:note.known}:{})};
 const choices=note.choices??[value];check(choices.includes(value),BASE+'config/'+name+'.json',p,note,'FIELD_CHOICES');return {choices};}
function relatedOf(name,p){return (noteOf(name,p).with??[]).map(x=>'src/godot-game/'+x);}
// A schema that is written by hand has the same ranges and related fields as the notes, and their purposes where they have one.
function checkNotes(files){for(const file of files){const name=path.basename(file.path,'.json');for(const f of file.fields){const note=noteOf(name,f.path);
 if(f.type==='number')check(equal(f.allowed,rangeOf(name,f.path,f.default)),file.path,f.path,f.allowed,'FIELD_RANGE');
 if(f.type==='string')check(equal(f.allowed,textsOf(name,f.path,f.default)),file.path,f.path,f.allowed,'FIELD_CHOICES');
 check(relatedOf(name,f.path).every(x=>f.dependencies.includes(x)),file.path,f.path,f.dependencies,'FIELD_RELATED');if(note.purpose)check(f.meaning===note.purpose,file.path,f.path,f.meaning,'FIELD_PURPOSE');}}}
function describeFields(schema){return schema.files.flatMap(file=>file.fields.map(field=>({file:file.path,...field})));}
function validateDocument(file,data,definition,refs){
 const fields=new Map();check(Array.isArray(definition.fields)&&definition.fields.length<=5000,file,'schema',definition.fields?.length,'SCHEMA');
 for(const field of definition.fields){check(!fields.has(field.path),file,field.path,field.path,'DUPLICATE_FIELD');fields.set(field.path,field);
  for(const key of ['id','path','type','meaning','unit','default','allowed','dependencies','source','referenceKind'])check(Object.hasOwn(field,key),file,field.path,key,'FIELD_METADATA');
  check(typeof field.meaning==='string'&&field.meaning.length>10&&typeof field.unit==='string'&&field.unit.length>0&&Array.isArray(field.dependencies)&&field.dependencies.length>0,file,field.path,field,'FIELD_METADATA');
  check(field.source.document==='specs/0.1/initial-spec.md'&&/^\d+\.\d+$/.test(field.source.section)&&typeof field.source.evidence==='string'&&field.source.evidence.length>0,file,field.path,field.source,'FIELD_SOURCE');
 }
 const seen=new Set();let count=0;
 function walk(v,p,depth){check(++count<=10000&&depth<=16,file,p,count,'LIMIT');const f=fields.get(p);check(f,file,p,v,'UNKNOWN_FIELD');seen.add(p);const type=v===null?'null':Array.isArray(v)?'array':typeof v;
  check(type===f.type,file,p,v,'TYPE');const a=f.allowed;
  if(type==='number'){check(Number.isFinite(v),file,p,v,'FINITE');check(!a.integer||Number.isSafeInteger(v),file,p,v,'INTEGER');check(v>=a.minimum&&v<=a.maximum,file,p,v,'BOUNDS');}
  if(type==='string')check(v.length>0&&v.length<=4096&&v===v.normalize('NFC')&&!/[\u0000-\u001f\ud800-\udfff]/u.test(v),file,p,v,'ENCODING');
  if(a.choices)check(a.choices.some(x=>equal(x,v)),file,p,v,'CHOICE');
  if(type==='array')check(v.length>=a.minItems&&v.length<=a.maxItems,file,p,v.length,'COUNT');
  if(f.referenceKind==='item')check(refs.items.has(v),file,p,v,'ITEM_REFERENCE');
  else if(f.referenceKind==='body')check(refs.bodies.has(v),file,p,v,'BODY_REFERENCE');
  else if(f.referenceKind==='content-obligation'||f.referenceKind==='sound-obligation')check(refs.obligations.has(v),file,p,v,'CONTENT_REFERENCE');
  else if(f.referenceKind==='resource'){try{read('src/godot-game/'+v);}catch{fault(file,p,v,'RESOURCE_REFERENCE');}}
  else check(f.referenceKind==='none'||['image','text','appearance'].includes(f.referenceKind),file,p,f.referenceKind,'REFERENCE_KIND');
  if(v&&typeof v==='object')for(const [key,child]of Object.entries(v))walk(child,p+'/'+key,depth+1);
 }walk(data,'',0);
 for(const p of fields.keys())check(seen.has(p),file,p,'<missing>','MISSING_FIELD');return seen.size;
}
// Fields that nothing in the game read, and fields of replaced rules. Neither a table nor its documentation may carry one
// again. A path has slashes between its names and a * for each row of a list. The members of a removed field are not listed.
const RETIRED_FIELDS={
 presentation:['camera/aspect','camera/clampToMap','camera/independentPerPlayer','camera/mapRef','minimap','ui','preview','effects',...['contract','physicalResourceStatus','legacyConsumerStatus','catalogOwner','integrationOwner','priority','buses','ambience','warningsVisibleWhenMuted','autoAuditionOnSelection','auditionControls','musicRequired','voiceRequired','eventContracts'].map(x=>'audio/'+x)],
 'local-preferences':['scope','hostBalanceOverride','display','audio/minimumPercent','audio/maximumPercent','audio/independent','bindings/*/mode','rebinding','settingsRef'],
 run:['activeZombieCap','playerLimit','defaultMap','livingPortals','outcomes','succession/reconnectPreviousPriority'],
 time:['regularWavesPerLivingPortalPerNight'],
 survivors:['controls','foodRecoveryTiming','appearance/bodyIds','appearance/crown','appearance/pack'],
 items:['definitions/*/nameKey','definitions/*/handlingSound','definitions/*/breakSound'],
 combat:['attacks/*/releaseSound','attacks/*/impactSound','bleeding','cosmeticAcid','criticalHits','headshots','penetration',
  'handRules/fallback','handRules/npcZombieAutoRefill'],
 inventory:['accessSeconds','conditionDisplay','dragPolicy','hauling','identityPolicy','inspectionLayoutObligations','legacy',
  'numberFormat','privateControlledInventories','ranges/rallyUnits','ranges/siteUnits','stash/automaticPlacement'],
 jobs:['army/allocation','army/combatPriority','army/nightfall','army/noWall','army/noWallRally','army/payer',
  'army/playerDirectAttack','army/rebalanceEligible','army/recall','army/returning','army/sidePreference','army/target',
  'army/targetDestroyed','army/targetDestroyedByOthers','army/unavailable','army/unavailableCharge',
  'assignment/eligible','assignment/menu','assignment/preserve','equipment/arrowHandIncluded',
  'equipment/civilianFleeFirstRetained','equipment/dualWield','equipment/emptyHandRefill',
  'equipment/equivalentPreference','equipment/fallback','equipment/meleePrimaryBow','equipment/noStowSpace',
  'equipment/protectionPreference','equipment/resultingLoad','equipment/storageContents','equipment/storagePreference',
  'hauling/addingItemCancelsCleanup','hauling/allEventuallyEligible','hauling/arrival','hauling/bag','hauling/capacity',
  'hauling/cosmeticFadeDeletesLoot','hauling/daylightExteriorOnly','hauling/death','hauling/eligible',
  'hauling/nonemptyExpires','hauling/primaryAndSafetyFirst','hauling/returnWhenNoFit','hauling/unfitting',
  'money/atomicRecheck','money/expenses','money/quote','money/stashWithdrawal','recruitment/creation',
  'recruitment/externalCamps','recruitment/involuntaryOverCap','recruitment/location','recruitment/waitingPlayer',
  'safety/alliesObstructArrows','safety/alliesObstructTravel','safety/border','safety/campWallBlock',
  'safety/campWallPass','safety/daylightExteriorJobs','safety/daytimeDanger','safety/fight','safety/interior',
  'safety/nightfall','safety/wallLoss','safety/warriorsRetainCombatWhileHauling','work/constructionClearingUnit',
  'work/continuousSave','work/dispatch','work/idleSpecialistsBuild','work/interruptedReservation',
  'work/purchaserDeathDisconnect','work/repairUnit','work/replacement','work/resumeInterrupted',
  'work/specialistPriority','work/warriorPriority'],
 'food-wildlife':['consumption/quickSlots','sale/carriedFood','sale/competition','sale/location','sale/quantity',
  'wildlife/corpseHauling','wildlife/dangerSource','wildlife/meat'],
 'map-sites':['boundaries/wallLoss','interaction','mapResource','pixelsPerUnit','plants/*/artBase','plants/*/stockLayers','rallies',
  'reveal/liveEnemiesThroughUnexplored','reveal/perPlayerCamera','reveal/preserveKnownTerrain','reveal/saveAndLateJoin',
  'reveal/shared','reveal/teammateIdentity','reveal/unknownPortalsVisible','rules/authored','rules/designUnit',
  'rules/destroyedPortal','rules/mandatoryNpcPlatformingGaps','rules/variable','rules/zombiePortal','terrain',
  'towers/*/artBoundsDoNotCollide','units','walls/*/artBoundsDoNotCollide','wildlifeZones/*/placement',
  'wildlifeZones/*/retainExisting','wildlifeZones/*/visibleBorder'],
 structures:['appearance','assemblyResources','construction/buyerDeathDisconnect','construction/constructionRebuildCompletion',
  'construction/freeRelocation','construction/mainDestroyed','construction/newOrRebuiltBeforeComplete',
  'construction/oldWallsRemain','construction/replacementWorker','construction/retained','construction/safetyResource',
  'construction/stashCapacity','construction/upgradeCompletion','construction/upgradeDefenseDestroyed',
  'construction/upgradePending','repair/buyerDeathDisconnect','repair/destruction','repair/mainRepair',
  'repair/maximumHealthSettingChange','repair/payment','repair/priceFormula','repair/valuationIncludesEarlierTiers',
  'repair/workerReplacement','repair/workers','tiers/*/artResource','tiers/*/assemblyResource','tiers/*/assemblyTierId',
  'tiers/*/collision/source','tiers/*/frame','tiers/*/material','tiers/*/obligationRef','tiers/*/states',
  'tiers/*/workAnchor','tiers/*/collision/factionBlocker'],
 towers:['intrinsic/partOfTower','intrinsic/suppliedByPrice','mainAttachments/attachments/*/health','resources/defenseAssembly',
  'resources/guardPack','resources/mainAssembly'],
 zombies:['common/equipmentAppearance','common/skin'],
 'zombie-loot':['generation/continuingSources','generation/exceptions']};
function isRetired(name,p){return (RETIRED_FIELDS[name]??[]).some(key=>new RegExp('^/'+key.replaceAll('*','\\d+')+'$').test(p));}
// The path of the first retired member at this place or below it.
function retiredIn(name,value,p){if(isRetired(name,p))return p;if(value===null||typeof value!=='object')return undefined;
 for(const [key,child]of Object.entries(value)){const found=retiredIn(name,child,p+'/'+key);if(found!==undefined)return found;}return undefined;}
function refuseRetiredFields(docs,files){for(const [name,data]of Object.entries(docs)){const file=BASE+'config/'+name+'.json',found=retiredIn(name,data,'');check(found===undefined,file,found,'present','RETIRED_FIELD');
 for(const f of files.find(x=>x.path===file)?.fields??[]){const documented=retiredIn(name,f.default,f.path);check(documented===undefined,file,documented,'documented','RETIRED_FIELD');}}}
// Each retired field is refused when it comes back, in the table and in its documentation.
function retiredControls(controls,docs,files){for(const name of Object.keys(docs))for(const key of RETIRED_FIELDS[name]??[]){const file=BASE+'config/'+name+'.json',p='/'+key.replaceAll('*','0'),parts=p.split('/').slice(1),old=structuredClone(docs[name]);
 const owner=parts.slice(0,-1).reduce((at,step)=>at?.[step],old);check(owner!==null&&typeof owner==='object','negative-controls','retired-field:'+name+p,p,'CONTROL_ORACLE');owner[parts.at(-1)]=1;
 negative(controls,'retired-field:'+name+p,file,p,'RETIRED_FIELD',()=>refuseRetiredFields({[name]:old},files));
 negative(controls,'retired-documentation:'+name+p,file,p,'RETIRED_FIELD',()=>refuseRetiredFields({[name]:docs[name]},[{path:file,fields:[{path:p,default:1}]}]));}}
function validateFoundation(docs,refs){const {run:r,time:t,survivors:s}=docs;
 const fail=(domain,p,v,why)=>check(false,BASE+'config/'+domain+'.json',p,v,why);
 if(r.startingSurvivors<refs.participants||r.startingSurvivors>r.recruitedSurvivorCap)fail('run','/startingSurvivors',r.startingSurvivors,'POPULATION_RELATIONSHIP');
 const ids=new Set();for(const [i,x]of r.initialStash.entries()){if(ids.has(x.item))fail('run','/initialStash/'+i+'/item',x.item,'DUPLICATE_ID');ids.add(x.item);const it=refs.items.get(x.item);
  const max=refs.sourceItems.find(y=>y.id===x.item)?.maxStack;
  if(x.quantity!==x.stackQuantity*x.stacks||x.stackQuantity>max)fail('run','/initialStash/'+i+'/stackQuantity',x.stackQuantity,'STACK_RELATIONSHIP');
  if(x.condition==='full'&&!['IT-03','IT-04','IT-05','IT-06','IT-07','IT-18','IT-19','IT-20','IT-25','IT-26'].includes(it.id))fail('run','/initialStash/'+i+'/condition',x.condition,'CONDITION_RELATIONSHIP');
 }
 if(t.firstScheduledNight!==t.openingWaveFreeDays+1||t.stageOriginDay!==r.initialDay)fail('time','/firstScheduledNight',t.firstScheduledNight,'TIME_RELATIONSHIP');
 if(s.backwardSpeedUnitsPerSecond>s.walkSpeedUnitsPerSecond)fail('survivors','/backwardSpeedUnitsPerSecond',s.backwardSpeedUnitsPerSecond,'SPEED_RELATIONSHIP');
 if(s.sprintSpeedUnitsPerSecond<s.walkSpeedUnitsPerSecond)fail('survivors','/sprintSpeedUnitsPerSecond',s.sprintSpeedUnitsPerSecond,'SPEED_RELATIONSHIP');
 if(s.load.softKilograms>=s.load.severeKilograms||s.load.minimumSpeedMultiplier>1||s.load.maximumActionCostMultiplier<1)fail('survivors','/load',s.load,'LOAD_RELATIONSHIP');
 check(equal(r.startingOutfit,s.appearance.outfitRefs),BASE+'config/survivors.json','/appearance/outfitRefs',s.appearance.outfitRefs,'OUTFIT_RELATIONSHIP');
 const slots=r.startingOutfit.map(x=>refs.items.get(x)?.slot);check(new Set(slots).size===slots.length&&slots.every(Boolean),BASE+'config/run.json','/startingOutfit',r.startingOutfit,'LOADOUT_RELATIONSHIP');
 return {initialStacks:r.initialStash.reduce((n,x)=>n+x.stacks,0),stageDays:[1,4,7,10].map(day=>({day,stage:t.stageOriginIndex+Math.floor((day-t.stageOriginDay)/t.escalationIntervalDays)})),loadEndpoints:[s.load.softKilograms,s.load.severeKilograms]};
}
function foundationSource(docs,text){const {run:r,time:t,survivors:s}=docs,observations=[];
 function exact(domain,p,value,expected,source){check(equal(value,expected),BASE+'config/'+domain+'.json',p,value,'SOURCE_BASELINE');observations.push({domain,field:p,value,expected,source});}
 const eq=(domain,key,expected,source)=>exact(domain,'/'+key,docs[domain][key],expected,source);
 const starting=section(text,'2.1'),words=['zero','one','two','three','four','five','six','seven','eight','nine','ten'],match=/defaults:\*\* (\w+) recruited/.exec(starting);need(match&&words.includes(match[1]),'SOURCE_START_COUNT');eq('run','startingSurvivors',words.indexOf(match[1]),'2.1 confirmed defaults');
 eq('run','initialDay',capture(starting,/dawn on day (\d+)/),'2.1');eq('run','initialMainTier',capture(starting,/tier-(\d+) main/),'2.1');
 eq('run','recruitedSurvivorCap',numbers(row(text,'6.4','Total recruited-survivor cap')[1])[0],'6.4');eq('run','livingWildlifeCap',numbers(row(text,'6.3','Total living wildlife cap')[1])[0],'6.3');
 const items=roster(text),stash=starting.split('\n').filter(x=>/^\| [^|]+ \| \d+ \|/.test(x)).map(line=>{const cells=line.split('|').slice(1,-1).map(x=>x.trim()),it=items.find(x=>x.name===cells[0]);need(it,'SOURCE_STASH_ITEM',cells[0]);const quantity=Number(cells[1]),stackQuantity=Math.min(quantity,it.maxStack);return {item:it.id,quantity,stackQuantity,stacks:quantity/stackQuantity,condition:cells[2].includes('Full durability')?'full':'not-applicable',contents:'empty'};});exact('run','/initialStash',r.initialStash,stash,'2.1 initial stash table plus5.3 legal stack maxima');
 exact('run','/startingOutfit',r.startingOutfit,['Basic shirt','Trousers','Boots'].map(name=>items.find(x=>x.name===name).id),'2.1 starter outfit paragraph;5.3 IDs');
 for(const [key,label]of [['daylightSeconds','Daylight'],['nightSeconds','Night'],['eveningLeadSeconds','Evening lead'],['openingWaveFreeDays','Opening scheduled-wave-free days'],['escalationIntervalDays','Escalation interval']])eq('time',key,numbers(row(text,'3.2',label)[1])[0],'3.2 '+label);
 const rules=[['maximumHealth','Survivor maximum health / stamina',0],['maximumStamina','Survivor maximum health / stamina',1],['walkSpeedUnitsPerSecond','Walk / sprint speed',0],['backwardSpeedUnitsPerSecond','Backward walk speed',0],['sprintSpeedUnitsPerSecond','Walk / sprint speed',1],['jumpHeightUnits','Jump',0],['jumpAirborneSeconds','Jump',1],['airWalkControlMultiplier','Air movement',0,100],['sprintStaminaPerSecond','Sprint stamina cost',0],['jumpStaminaCost','Jump stamina cost',0],['staminaRegenerationPerSecond','Natural stamina regeneration',0],['staminaRegenerationDelaySeconds','Natural stamina regeneration',1],['safeHealthRegenerationPerSecond','Safe-camp health regeneration',0],['safeRestDelaySeconds','Safe-camp health regeneration',1],['safeEnemyDistanceUnits','Safe-rest conditions',0],['foodCooldownSeconds','Food-use cooldown',0]];
 for(const [key,label,index,divisor=1]of rules)eq('survivors',key,numbers(row(text,'4.1',label)[1])[index]/divisor,'4.1 '+label);
 const thresholds=numbers(row(text,'4.1','Soft / severe carried-load thresholds')[1]),effects=numbers(row(text,'4.1','Load effect')[1]);
 for(const [key,value]of [['softKilograms',thresholds[0]],['severeKilograms',thresholds[1]],['minimumSpeedMultiplier',effects[0]/100],['maximumActionCostMultiplier',effects[1]/100]])exact('survivors','/load/'+key,s.load[key],value,'4.1 load table');
 eq('survivors','refugeDistanceUnits',capture(section(text,'3.3'),/refuge extends (\d+) u/),'3.3');
 eq('time','firstScheduledNight',capture(section(text,'3.2'),/first scheduled attack is night (\d+)/),'3.2');
 eq('time','stageOriginDay',r.initialDay,'2.1 dawn on day1;3.2 stage boundaries');
 eq('time','stageOriginIndex',capture(section(text,'3.2'),/days 1–3 are stage (\d+)/),'3.2');
 const regularWaves=row(text,'3.2','Regular waves')[1];need(regularWaves.includes('on each side, the surviving portal nearest to the main building'),'SOURCE_WAVE_PORTALS',regularWaves);
 eq('time','regularWavesPerSelectedPortalPerNight',words.indexOf(regularWaves.split(' ')[0].toLowerCase()),'3.2 regular wave table');
 exact('run','/succession/delaySeconds',r.succession.delaySeconds,words.indexOf(/configured (\w+)-second baseline/.exec(section(text,'2.2'))?.[1]),'2.2 succession delay');
 function policy(domain,p,value,expected,id,quote){need(section(text,id).includes(quote),'SOURCE_POLICY',quote);exact(domain,p,value,expected,id+' '+quote);}
 const policies=[
 ['run','/initialPhase',r.initialPhase,'dawn','2.1','starts at dawn'],
 ['run','/initialSiteState',r.initialSiteState,'unbuilt','2.1','an empty construction landscape at the marked sites'],
 ['run','/initialUncontrolledRole',r.initialUncontrolledRole,'unassigned','2.1','the rest are unassigned.'],
 ['run','/startingPersonalSupplies',r.startingPersonalSupplies,'outfit-only','2.1','They carry no personal money, food, weapon, ammunition, armor, or backpack'],
 ['run','/stashPerRunNotPerPlayer',r.stashPerRunNotPerPlayer,true,'2.1','Starting players do not add survivors or duplicate supplies.'],
 ['run','/recruitsReplenishStash',r.recruitsReplenishStash,false,'2.1','Purchased recruits do not replenish the initial stash.'],
 ['time','/activeGamePauses',t.activeGamePauses,false,'3.2','The world never pauses during active play'],
 ['time','/graceSuppressesProvocation',t.graceSuppressesProvocation,false,'3.2','Opening grace never suppresses provoked defenders or retaliation.'],
 ['time','/graceSuppressesRetaliation',t.graceSuppressesRetaliation,false,'3.2','Opening grace never suppresses provoked defenders or retaliation.'],
 ['time','/stageBoundary',t.stageBoundary,'dawn','3.2','Stage changes occur at dawn.'],
 ['survivors','/walkStaminaCost',s.walkStaminaCost,0,'4.1','walking never requires stamina.'],
 ['survivors','/unsafeHealthRegenerationPerSecond',s.unsafeHealthRegenerationPerSecond,0,'4.1','Health does not naturally regenerate outside the safe-camp conditions.'],
 ['survivors','/staminaRecoveryDuringCombat',s.staminaRecoveryDuringCombat,true,'4.1','Stamina can recover outside camp and during fights'],
 ['survivors','/spendingRestartsRegenerationDelay',s.spendingRestartsRegenerationDelay,true,'4.1','A spending action interrupts regeneration'],
 ['survivors','/requireSufficientStamina',s.requireSufficientStamina,true,'4.1','Actions require sufficient stamina'],
 ['survivors','/load/severeSprintAllowed',s.load.severeSprintAllowed,false,'4.1','No sprint or jump'],
 ['survivors','/load/severeJumpAllowed',s.load.severeJumpAllowed,false,'4.1','No sprint or jump'],
 ['survivors','/load/walkingAlwaysAllowed',s.load.walkingAlwaysAllowed,true,'4.1','Extremely heavy characters can still walk.'],
 ['survivors','/load/countNestedAndEquippedExactlyOnce',s.load.countNestedAndEquippedExactlyOnce,true,'4.1','Weight includes equipped items and every nested item exactly once.'],
 ['survivors','/safeRest',s.safeRest,{insideCamp:true,sprinting:false,jumping:false,attacking:false,ordinaryWalkingAllowed:true},'4.1','Inside camp, no enemy within 12 u, and not sprinting, jumping, or attacking; ordinary walking is allowed']];
 for(const args of policies)policy(...args);
 const proofs=[['2.1','Starting players do not add survivors or duplicate supplies.'],['2.1','Purchased recruits do not replenish the initial stash.'],['3.2','The world never pauses during active play'],['3.2','Opening grace never suppresses provoked defenders or retaliation.'],['4.1','walking never requires stamina.'],['4.1','Stamina can recover outside camp and during fights'],['4.1','Extremely heavy characters can still walk.']];
 for(const [id,quote]of proofs)need(section(text,id).includes(quote),'SOURCE_POLICY',quote);
 return observations;
}
function loadDomains(names,schemaName){const schema=read(BASE+'schema/'+schemaName+'.json'),docs=Object.fromEntries(names.map(name=>[name,read(BASE+'config/'+name+'.json')]));
 return {schema,docs};}
function validateSet(docs,schema,refs){let fields=0;for(const file of schema.files){const name=path.basename(file.path,'.json');check(Object.hasOwn(docs,name),file.path,'',name,'MISSING_DOMAIN');fields+=validateDocument(file.path,docs[name],file,refs);}return fields;}
function schemaEvidence(schema,docs,text){check(hash(text)===schema.sourceSha256,'schema','/sourceSha256',schema.sourceSha256,'SOURCE_HASH');
 const units={force:'force-points',survivorWeight:'force-points',pushMaximumUnits:'u',staggerMaximumSeconds:'seconds',downSeconds:'seconds',riseSeconds:'seconds',steadySeconds:'seconds',windUpSeconds:'seconds',weightKilograms:'kg/item',footprint:'cells',storage:'cells',pageGrid:'cells',maxStack:'items/stack',quantity:'items',stackQuantity:'items/stack',stacks:'stacks',daylightSeconds:'seconds',nightSeconds:'seconds',jumpAirborneSeconds:'seconds',staminaRegenerationDelaySeconds:'seconds',safeRestDelaySeconds:'seconds',foodCooldownSeconds:'seconds',intervalSeconds:'seconds',lifetimeSeconds:'seconds',emptyDelaySeconds:'seconds',accessSeconds:'seconds',softKilograms:'kg',severeKilograms:'kg',walkSpeedUnitsPerSecond:'u/second',sprintSpeedUnitsPerSecond:'u/second',backwardSpeedUnitsPerSecond:'u/second',speedUnitsPerSecond:'u/second',gravityUnitsPerSecondSquared:'u/second2',fullDrawSeconds:'seconds',minimumSpeedFraction:'ratio',startAfterIntervalFraction:'ratio',jumpHeightUnits:'u',safeEnemyDistanceUnits:'u',refugeDistanceUnits:'u',reachUnits:'u',targetRangeUnits:'u',mainBuildingUnits:'u',npcUnits:'u',corpseUnits:'u',siteUnits:'u',rallyUnits:'u',airWalkControlMultiplier:'ratio',minimumSpeedMultiplier:'ratio',maximumActionCostMultiplier:'ratio',reductionFraction:'ratio',rawDamageWearFraction:'ratio',maximumReductionFraction:'ratio',returnSoftLoadFraction:'ratio',friendlyDamageMultiplier:'ratio',slowdownFraction:'ratio'};
 for(const file of schema.files){const data=docs[path.basename(file.path,'.json')];for(const f of file.fields){let value=data;const parts=f.path.split('/').slice(1);for(const k of parts)value=value?.[k];check(equal(value,f.default),file.path,f.path,f.default,'DOCUMENTED_DEFAULT');check(section(text,f.source.section).includes(f.source.evidence),file.path,f.path,f.source,'SOURCE_CROSSWALK');const key=/^\d+$/.test(parts.at(-1))?parts.at(-2):parts.at(-1);if(units[key])check(f.unit===units[key],file.path,f.path,f.unit,'SOURCE_UNIT');}}
}
function negative(controls,name,file,field,reason,action){let caught;try{action();}catch(error){caught=error;}check(caught?.diagnostic?.file===file&&caught.diagnostic.field===field&&caught.diagnostic.reason===reason,'negative-controls',name,caught?.message??'<accepted>','CONTROL_ORACLE');controls.push({name,status:'rejected',...caught.diagnostic});}
// The schema with one more allowed text, so a control with a wrong text reaches the check behind the list.
function admitting(schema,file,p,value){const copy=structuredClone(schema),field=copy.files.find(x=>x.path===file).fields.find(x=>x.path===p);if(typeof value==='string'&&field?.allowed.choices)field.allowed.choices.push(value);return copy;}
async function foundation(context){const before=inputs(FOUNDATION,'fields-foundation'),{schema,docs}=loadDomains(FOUNDATION,'fields-foundation'),refs=referenceSets(),text=source();write(context.directory,'inputs.json',before);write(context.directory,'source-spec.md',text);
 refuseRetiredFields(docs,schema.files);const fields=validateSet(docs,schema,refs);schemaEvidence(schema,docs,text);checkNotes(schema.files);checkNotes(read(BASE+'schema/fields-buildings.json').files);const crosswalk=foundationSource(docs,text),relationships=validateFoundation(docs,refs),controls=[];
 const file=BASE+'config/time.json',bad=(name,p,v,reason)=>{const copy=structuredClone(docs),parts=p.split('/').slice(1);let subject=copy.time;for(const k of parts.slice(0,-1))subject=subject[k];subject[parts.at(-1)]=v;negative(controls,name,file,p,reason,()=>validateSet(copy,schema,refs));};
 bad('zero-duration','/daylightSeconds',0,'BOUNDS');bad('negative-duration','/nightSeconds',-1,'BOUNDS');bad('wrong-type','/nightSeconds','300','TYPE');bad('nonfinite','/nightSeconds',Infinity,'FINITE');bad('fractional-grace','/openingWaveFreeDays',1.5,'INTEGER');bad('unknown-field','/hiddenDefault',1,'UNKNOWN_FIELD');
 const missing=structuredClone(docs);delete missing.survivors.maximumHealth;negative(controls,'missing-health',BASE+'config/survivors.json','/maximumHealth','MISSING_FIELD',()=>validateSet(missing,schema,refs));
 const ref=structuredClone(docs);ref.run.startingOutfit[0]='it-11';negative(controls,'unlisted-item-id',BASE+'config/run.json','/startingOutfit/0','CHOICE',()=>validateSet(ref,schema,refs));negative(controls,'ordinal-item-id',BASE+'config/run.json','/startingOutfit/0','ITEM_REFERENCE',()=>validateSet(ref,admitting(schema,BASE+'config/run.json','/startingOutfit/0','it-11'),refs));
 negative(controls,'more-players-than-survivors',BASE+'config/run.json','/startingSurvivors','POPULATION_RELATIONSHIP',()=>validateFoundation(docs,{...refs,participants:docs.run.startingSurvivors+1}));
 for(const [name,edit,domain,p,reason]of [
  ['reversed-load',x=>{x.survivors.load.severeKilograms=10;},'survivors','/load','LOAD_RELATIONSHIP'],
  ['invalid-cap',x=>{x.run.recruitedSurvivorCap=2;},'run','/recruitedSurvivorCap','BOUNDS'],
  ['invalid-stacks',x=>{x.run.initialStash[0].stackQuantity=501;},'run','/initialStash/0/stackQuantity','BOUNDS'],
  ['duplicate-supply',x=>{x.run.initialStash[1].item=x.run.initialStash[0].item;},'run','/initialStash/1/item','DUPLICATE_ID'],
  ['invalid-first-night',x=>{x.time.firstScheduledNight=4;},'time','/firstScheduledNight','TIME_RELATIONSHIP']]){const copy=structuredClone(docs),subject=BASE+'config/'+domain+'.json';edit(copy);const wide=admitting(schema,subject,p,p.split('/').slice(1).reduce((at,key)=>at[key],copy[domain]));negative(controls,name,subject,p,reason,()=>{validateSet(copy,wide,refs);validateFoundation(copy,refs);});}
 // The ranges follow from the shipped values, so these two also stand alone against the relationship.
 for(const [name,edit,p,reason]of [['cap-below-start',x=>{x.run.recruitedSurvivorCap=2;},'/startingSurvivors','POPULATION_RELATIONSHIP'],['stack-above-item',x=>{x.run.initialStash[0].stackQuantity=501;},'/initialStash/0/stackQuantity','STACK_RELATIONSHIP']]){
  const copy=structuredClone(docs);edit(copy);negative(controls,name,BASE+'config/run.json',p,reason,()=>validateFoundation(copy,refs));}
 retiredControls(controls,docs,schema.files);
 negative(controls,'duplicate-json-key','fixture.json','/a','DUPLICATE_KEY',()=>strictParse(Buffer.from('{"a":1,"a":2}'),'fixture.json'));
 negative(controls,'overflow-json-number','fixture.json','/n','FINITE',()=>strictParse(Buffer.from('{"n":1e999}'),'fixture.json'));
 const sized=(file,length)=>()=>strictParse(Buffer.from('{}'.padEnd(length)),file);
 const pictures=BASE+'config/presentation.json';assert.deepEqual([sized(pictures,1048576)(),sized(file,1048576)()],[{},{}]);
 for(const [name,subject,length]of [['presentation-over-1mib',pictures,1048577],['other-config-over-1mib',file,1048577]])negative(controls,name,subject,'','SIZE',sized(subject,length));
 negative(controls,'invalid-utf8','fixture.json','','ENCODING',()=>strictParse(Buffer.from([0xff]),'fixture.json'));
 const edited=structuredClone(docs);edited.time.daylightSeconds=720;edited.survivors.load.softKilograms=22;validateSet(edited,schema,refs);validateFoundation(edited,refs);
 write(context.directory,'source-crosswalk.json',crosswalk);write(context.directory,'fields.json',describeFields(schema));write(context.directory,'negative-controls.json',controls);write(context.directory,'valid-edit.json',{daylightSeconds:720,softKilograms:22,accepted:true});assert.deepEqual(inputs(FOUNDATION,'fields-foundation'),before);
 return {fields,sourceAssertions:crosswalk.length,negativeControls:controls.length,relationships,validEdits:2,scope:'DT-01/02/03 data only; map obligation declared, resolved map and final hub/appearance pending'};
}
function inputs(names,schema){const paths=[...names.map(x=>BASE+'config/'+x+'.json'),BASE+'schema/'+schema+'.json',BASE+'config/session-save.json','tools/phase4/cases/data-foundation.cjs','tools/phase4/check.cjs','tools/phase4/content.cjs','tools/phase4/case-discovery.cjs','tools/phase4/expected-obligations.json',...['items-01-10','items-11-24','items-25-30','bodies-a'].map(x=>BASE+'packs/'+x+'.json')];
 if(names.includes('items'))paths.push(BASE+'animation/fits-a.json',BASE+'config/survivors.json',...['items-01-10','items-11-24','items-25-30'].map(x=>'src/godot-game/'+read(BASE+'packs/'+x+'.json').atlas.path));
 return {node:process.version,files:paths.map(file=>({file,sha256:hash(content.bytes(ROOT,file))}))};}
const metadata={group:'data',title:'Complete run time survivor baseline and exhaustive source field inventory',importance:'Critical',rationale:'Invalid shared baseline or silent fallback would prevent a coherent run and lose source identity',needsGameWindow:false,runGroup:'G0-data',order:40,requirements:['ASSET-02','ASSET-04'],acceptance:['AC-03','AC-11','AC-13'],setup:'Pinned committed specification, actual item/body packs, authored separate configs and field inventory; no game window',actions:['Read strict bounded UTF-8 documents with exact ordinal paths','Walk every field and its meaning unit default range dependencies and source','Compare complete numerical source rows and prose-derived relationships','Reject independent malformed documents missing fields references bounds and incoherent relationships','Accept independent designer edits without a hidden fallback'],expected:'Exact baseline/source crosswalk and strict validation pass; actual gameplay and final resource inspection remain pending',reset:'Fresh immutable source invocation; isolated in-memory edits only; no process or window',evidence:['inputs.json','source-spec.md','source-crosswalk.json','fields.json','negative-controls.json','valid-edit.json','result.json'],backstops:[{id:'H24',observation:'authored-units-and-exact-source-baselines',renderedCheckpoint:'data-formatting'},{id:'UI-TEXT-STATUS/error',observation:'file-field-value-reason',renderedCheckpoint:'data-errors'}]};
runner.registerCase('data.foundation',metadata,foundation);
module.exports={BASE,SPEC,FOUNDATION,CURRENT_SECTIONS,currentSections,evidenceOf,checkEvidence,fault,check,strictParse,read,source,section,row,numbers,capture,roster,referenceSets,describeFields,purposeOf,rangeOf,textsOf,relatedOf,checkNotes,validateDocument,validateFoundation,foundationSource,loadDomains,validateSet,schemaEvidence,negative,foundation,inputs,metadata,refuseRetiredFields,retiredControls};

const ITEMS_COMBAT=['items','combat','inventory'];
function legalLoadout(left,right,definitions){
 const file=BASE+'config/combat.json',map=new Map(definitions.map(x=>[x.id,x]));
 for(const [hand,id]of [['left',left],['right',right]])if(id!==null){check(map.has(id),file,'/loadout/'+hand,id,'ITEM_REFERENCE');check(map.get(id).slot==='either-logical-hand',file,'/loadout/'+hand,id,'SLOT_RELATIONSHIP');}
 const bow=definitions.find(x=>x.name==='Bow')?.id,arrows=definitions.find(x=>x.name==='Arrows')?.id;
 if(left===bow&&right!==null)check(right===arrows,file,'/loadout/right',right,'HAND_RELATIONSHIP');
 if(right===bow&&left!==null)check(left===arrows,file,'/loadout/left',left,'HAND_RELATIONSHIP');
 return {left,right,legal:true};
}
function itemReferences(item,index,refs,load=(file)=>content.bytes(ROOT,file)){
 const file=BASE+'config/items.json',p='/definitions/'+index,actual=refs.items.get(item.id);
 check(actual,file,p+'/id',item.id,'ITEM_REFERENCE');
 check(actual.nameKey==='item.'+item.id+'.name',file,p+'/id',actual.nameKey,'TEXT_REFERENCE');check(item.descriptionKey===actual.descriptionKey,file,p+'/descriptionKey',item.descriptionKey,'TEXT_REFERENCE');
 const pack='content/packs/'+actual.pack.id+'.json';check(item.appearance.pack===pack,file,p+'/appearance/pack',item.appearance.pack,'RESOURCE_REFERENCE');
 check(item.appearance.item===item.id,file,p+'/appearance/item',item.appearance.item,'APPEARANCE_REFERENCE');
 check(item.appearance.canonicalIcon===actual.canonicalIcon&&actual.pack.parts.some(x=>x.key===item.appearance.canonicalIcon),file,p+'/appearance/canonicalIcon',item.appearance.canonicalIcon,'IMAGE_REFERENCE');
 const atlas='src/godot-game/'+actual.pack.atlas.path;let bytes;try{bytes=load(atlas);}catch{fault(file,p+'/appearance/canonicalIcon',atlas,'IMAGE_MISSING');}
 check(Buffer.isBuffer(bytes)&&hash(bytes)===actual.pack.atlas.sha256,file,p+'/appearance/canonicalIcon',atlas,'IMAGE_IDENTITY');
 const fits=refs.fits.items.some(x=>x.id===item.id);
 check(item.appearance.fitFile===(fits?'content/animation/fits-a.json':null),file,p+'/appearance/fitFile',item.appearance.fitFile,'FIT_REFERENCE');
 check(item.appearance.fitItem===(fits?item.id:null),file,p+'/appearance/fitItem',item.appearance.fitItem,'FIT_REFERENCE');
}
function validateItemsCombat(docs,refs){const {items,combat:c,inventory:i}=docs,file=BASE+'config/items.json',defs=items.definitions,ids=new Set();
 for(const [n,item]of defs.entries()){check(!ids.has(item.id),file,'/definitions/'+n+'/id',item.id,'DUPLICATE_ID');ids.add(item.id);}
 for(const [n,item]of defs.entries()){
  itemReferences(item,n,refs);
  check(item.footprint.every(x=>Number.isSafeInteger(x)&&x>0&&x<=256),file,'/definitions/'+n+'/footprint',item.footprint,'GRID_BOUNDS');
  const [w,h]=item.footprint,[pw,ph]=i.stash.pageGrid;
  check(w<=pw&&h<=ph||item.rotatable&&h<=pw&&w<=ph,file,'/definitions/'+n+'/footprint',item.footprint,'STASH_FOOTPRINT');
  if(item.storage!==null){check(item.storage.every(x=>Number.isSafeInteger(x)&&x>0&&x<=256),file,'/definitions/'+n+'/storage',item.storage,'GRID_BOUNDS');check(item.maxStack===1,file,'/definitions/'+n+'/maxStack',item.maxStack,'CONTAINER_STACK');}
  if(item.slot!==null)check(item.maxStack===1||item.id===c.handRules.bowOtherHand,file,'/definitions/'+n+'/maxStack',item.maxStack,'EQUIPMENT_STACK');
  if(item.conditionMaximum!==null)check(item.maxStack===1,file,'/definitions/'+n+'/maxStack',item.maxStack,'CONDITION_STACK');
 }
 const combatFile=BASE+'config/combat.json',projectileIds=new Set();
 for(const [n,x]of c.projectiles.entries()){check(typeof x.projectileId==='string'&&/^[a-z][a-z0-9.-]*$/.test(x.projectileId),combatFile,'/projectiles/'+n+'/projectileId',x.projectileId,'ORDINAL_ID');check(!projectileIds.has(x.projectileId),combatFile,'/projectiles/'+n+'/projectileId',x.projectileId,'DUPLICATE_ID');projectileIds.add(x.projectileId);
  if(x.targetRangeUnits!==null)check(x.targetRangeUnits<=x.speedUnitsPerSecond*x.lifetimeSeconds,combatFile,'/projectiles/'+n+'/targetRangeUnits',x.targetRangeUnits,'PROJECTILE_RELATIONSHIP');}
 const attacks=new Set();for(const [n,x]of c.attacks.entries()){check(typeof x.attackId==='string'&&/^[a-z][a-z0-9.-]*$/.test(x.attackId),combatFile,'/attacks/'+n+'/attackId',x.attackId,'ORDINAL_ID');check(!attacks.has(x.attackId),combatFile,'/attacks/'+n+'/attackId',x.attackId,'DUPLICATE_ID');attacks.add(x.attackId);
  if(x.projectile!==null)check(projectileIds.has(x.projectile),combatFile,'/attacks/'+n+'/projectile',x.projectile,'PROJECTILE_REFERENCE');
  if(x.itemRef!==null)check(defs.some(d=>d.id===x.itemRef&&d.conditionMaximum>0&&d.slot==='either-logical-hand'),combatFile,'/attacks/'+n+'/itemRef',x.itemRef,'WEAPON_RELATIONSHIP');}
 check(attacks.has(c.handRules.emptyHandsAttack),combatFile,'/handRules/emptyHandsAttack',c.handRules.emptyHandsAttack,'ATTACK_REFERENCE');
 const armorIds=new Set();for(const [n,a]of c.armor.entries()){check(!armorIds.has(a.itemRef),combatFile,'/armor/'+n+'/itemRef',a.itemRef,'DUPLICATE_ID');armorIds.add(a.itemRef);const item=defs.find(x=>x.id===a.itemRef);
  check(item&&['body-armor','headwear'].includes(item.slot)&&item.conditionMaximum===a.maximumDurability,combatFile,'/armor/'+n+'/maximumDurability',a.maximumDurability,'ARMOR_RELATIONSHIP');
  check(a.reductionFraction>=0&&a.reductionFraction<=1&&a.rawDamageWearFraction>=0&&a.rawDamageWearFraction<=1,combatFile,'/armor/'+n,a,'PROBABILITY_BOUNDS');}
 check(c.maximumReductionFraction>=0&&c.maximumReductionFraction<=1,combatFile,'/maximumReductionFraction',c.maximumReductionFraction,'PROBABILITY_BOUNDS');
 check(defs.find(x=>x.id===c.handRules.bowOtherHand)?.name==='Arrows',combatFile,'/handRules/bowOtherHand',c.handRules.bowOtherHand,'HAND_RELATIONSHIP');
 check(i.nesting.maximumLevels>=i.nesting.rootContainerLevel&&i.nesting.maximumLevels<=16,BASE+'config/inventory.json','/nesting/maximumLevels',i.nesting.maximumLevels,'NESTING_RELATIONSHIP');
 return {items:defs.length,attacks:attacks.size,projectiles:projectileIds.size,armor:armorIds.size,stashGrid:i.stash.pageGrid,maximumNesting:i.nesting.maximumLevels};
}
function itemsSource(docs,text){const expectedItems=roster(text),observations=[],{items,combat:c,inventory:i}=docs;
 const exact=(domain,p,value,expected,source)=>{check(equal(value,expected),BASE+'config/'+domain+'.json',p,value,'SOURCE_BASELINE');observations.push({domain,field:p,value,expected,source});};
 for(const [n,expected]of expectedItems.entries()){
  const item=items.definitions[n];for(const key of ['id','name','footprint','maxStack','weightKilograms'])exact('items','/definitions/'+n+'/'+key,item[key],expected[key],'5.3 source roster row '+expected.name);
  const storage=expected.purpose.includes('pocket')||expected.purpose.includes('grid')?numbers(expected.purpose):null;
  exact('items','/definitions/'+n+'/storage',item.storage,storage,'5.3 purpose/storage '+expected.purpose);
  exact('items','/definitions/'+n+'/rotatable',item.rotatable,section(text,'5.3').includes('Every footprint below may rotate.'),'5.3 all footprints may rotate');
  const purpose=expected.purpose.toLowerCase(),slot=purpose.includes('hand')||purpose.includes('melee')?'either-logical-hand':purpose.startsWith('torso')?'torso-clothing':purpose.startsWith('legs')?'legs':purpose.startsWith('headwear')?'headwear':purpose.startsWith('face')?'face':purpose.startsWith('gloves')?'gloves':purpose.startsWith('boots')?'boots':purpose.startsWith('body armor')?'body-armor':purpose.startsWith('belt')?'belt':purpose.startsWith('backpack')?'backpack':purpose.startsWith('cloak')?'cloak':null;
  exact('items','/definitions/'+n+'/slot',item.slot,slot,'5.3 purpose '+expected.purpose+' and5.2 slot contract');
 }
 const attackRows=section(text,'4.3').split('\n').filter(x=>/^\| (Survivor fists|Knife|Wooden club|Machete|Metal bat|Bow|Spitter natural spit|Hammer|Axe) \|/.test(x)).map(x=>x.split('|').slice(1,-1).map(x=>x.trim()));
 check(c.attacks.length===attackRows.length,BASE+'config/combat.json','/attacks',c.attacks.length,'SOURCE_BASELINE');
 for(const [n,r]of attackRows.entries()){const a=c.attacks[n],item=expectedItems.find(x=>x.name===r[0]),isBow=r[0]==='Bow',isSpit=r[0]==='Spitter natural spit';
  for(const [key,expected]of [['itemRef',item?.id??null],['damage',Number(r[1])],['intervalSeconds',numbers(r[2])[0]],['reachUnits',isBow?null:numbers(r[3])[0]],['staminaCost',Number(r[4])],['force',r[6]==='—'?undefined:Number(r[6])]])exact('combat','/attacks/'+n+'/'+key,a[key],expected,'4.3 '+r[0]);
  if(item)exact('items','/definitions/'+expectedItems.indexOf(item)+'/conditionMaximum',items.definitions[expectedItems.indexOf(item)].conditionMaximum,Number(r[5]),'4.3 weapon durability');
  if(isBow||isSpit){const projectile=c.projectiles.find(x=>x.projectileId===(isBow?'arrow':'spit')),values=numbers(r[3]);exact('combat','/projectiles/'+(isBow?0:1)+'/speedUnitsPerSecond',projectile.speedUnitsPerSecond,values[isBow?0:1],'4.3 projectile speed');exact('combat','/projectiles/'+(isBow?0:1)+'/lifetimeSeconds',projectile.lifetimeSeconds,values[isBow?1:2],'4.3 projectile lifetime');exact('combat','/projectiles/'+(isBow?0:1)+'/gravityUnitsPerSecondSquared',projectile.gravityUnitsPerSecondSquared,isBow?values[2]:0,'4.3 projectile fall');
   if(isBow){exact('combat','/bowDraw/fullDrawSeconds',c.bowDraw.fullDrawSeconds,values[3],'4.3 full draw time');exact('combat','/bowDraw/minimumSpeedFraction',c.bowDraw.minimumSpeedFraction,values[4]/100,'4.3 undrawn speed');}}
 }
 const armorRows=section(text,'4.3').split('\n').filter(x=>/^\| (Improvised body armor|Plated body armor|Protective helmet) \|/.test(x)).map(x=>x.split('|').slice(1,-1).map(x=>x.trim()));
 for(const [n,r]of armorRows.entries()){const armor=c.armor[n],item=expectedItems.find(x=>x.name===r[0]);for(const [key,value]of [['itemRef',item.id],['reductionFraction',numbers(r[1])[0]/100],['maximumDurability',Number(r[2])],['rawDamageWearFraction',numbers(r[3])[0]/100]])exact('combat','/armor/'+n+'/'+key,armor[key],value,'4.3 '+r[0]);exact('items','/definitions/'+expectedItems.indexOf(item)+'/conditionMaximum',items.definitions[expectedItems.indexOf(item)].conditionMaximum,Number(r[2]),'4.3 armor maximum');}
 for(const [key,label,divisor=1]of [['survivorWeight','Weight of a survivor'],['pushUnitsPerPoint','Push for each point of surplus'],['pushMaximumUnits','Longest push'],['staggerSecondsPerPoint','Stagger for each point of surplus'],['staggerMaximumSeconds','Longest stagger'],['knockdownMargin','Surplus that throws down'],['spentStamina','Stamina below which every blow throws down'],['downSeconds','Time on the ground'],['riseSeconds','Time to stand up'],['steadySeconds','Steady time after standing up'],['hurtHealthFraction','Share of health at which wounds show',100],['heavy/forceFactor','Heavy blow: force'],['heavy/damageFactor','Heavy blow: damage'],['heavy/staminaFactor','Heavy blow: stamina'],['heavy/intervalFactor','Heavy blow: interval'],['heavy/windUpSeconds','Heavy blow: wind-up'],['shove/force','Shove: force'],['shove/reachUnits','Shove: reach'],['shove/staminaCost','Shove: stamina'],['shove/intervalSeconds','Shove: interval'],['shove/targets','Shove: most targets']])exact('combat','/impact/'+key,key.split('/').reduce((v,k)=>v[k],c.impact),numbers(row(text,'17.15',label)[1])[0]/divisor,'17.15 '+label);
 const stashRow=row(text,'5.2','Stash page')[1],nestingRow=row(text,'5.2','Maximum nested containers')[1];
 exact('inventory','/stash/pageGrid',i.stash.pageGrid,numbers(stashRow).slice(0,2),'5.2 stash grid');
 const words=['zero','one','two','three','four','five','six'];exact('inventory','/nesting/maximumLevels',i.nesting.maximumLevels,words.indexOf(nestingRow.split(' ')[0].toLowerCase()),'5.2 nesting');exact('inventory','/nesting/rootContainerLevel',i.nesting.rootContainerLevel,numbers(nestingRow)[0],'5.2 root level');exact('inventory','/quickSlots/count',i.quickSlots.count,words.indexOf(row(text,'5.2','Quick slots')[1].split(' ')[0].toLowerCase()),'5.2 quick references');
 const ranges=numbers(row(text,'4.1','Interaction distance')[1]);for(const key of Object.keys(i.ranges))exact('inventory','/ranges/'+key,i.ranges[key],ranges[key==='mainBuildingUnits'?0:1],'4.1 interaction distances');
exact('inventory','/cleanup/emptyDelaySeconds',i.cleanup.emptyDelaySeconds,capture(section(text,'5.5'),/expires after (\d+) seconds/),'5.5 physical cleanup');
 exact('combat','/maximumReductionFraction',c.maximumReductionFraction,capture(section(text,'4.3'),/capped at (\d+)%/)/100,'4.3 armor cap');
 const contact=/At most (\w+) melee zombies can strike one structure and (\w+) can strike one survivor/.exec(section(text,'4.2'));need(contact,'SOURCE_CONTACT');exact('combat','/contactLimits/structure',c.contactLimits.structure,words.indexOf(contact[1]),'4.2 contact cap');exact('combat','/contactLimits/survivor',c.contactLimits.survivor,words.indexOf(contact[2]),'4.2 contact cap');
 exact('combat','/projectiles/1/targetRangeUnits',c.projectiles[1].targetRangeUnits,numbers(row(text,'4.3','Spitter natural spit')[3])[0],'4.3 spitter targeting range independent of flight lifetime');
 const policies=[['4.3','weapons cannot make weapon attacks'],['4.3','Ordinary clothes, bags, and belts do not wear out'],['4.2','A dual attack uses the slower weapon\'s interval and the sum of both stamina costs.'],['5.6','Preserve saved positions, orientation, old display footprints/grid boundaries'],['5.6','Missing item definitions or unreadable save data produce an explicit error'],['5.5','Nonempty corpses and loot piles never expire because of age.']];for(const [id,quote]of policies)need(section(text,id).includes(quote),'SOURCE_POLICY',quote);
 function policy(domain,p,value,expected,id,quote){need(section(text,id).includes(quote),'SOURCE_POLICY',quote);exact(domain,p,value,expected,id+' '+quote);}
 const checks=[
 ['combat','/durability',c.durability,{meleeLossPerSuccessfulStrike:1,bowLossPerShot:1,zeroWeaponUsable:false,zeroArmorProtects:false,retainBrokenItems:true,ordinaryClothingWears:false,repairAllowed:false},'4.3','Melee weapons lose one durability per successful weapon strike; bows lose one per shot.'],
 ['combat','/armorCombination',c.armorCombination,'multiplicative','4.3','Protection combines multiplicatively'],
 ['combat','/armorWearSource',c.armorWearSource,'same-raw-hit-no-extra-damage','4.3','Armor wear is calculated from the same raw hit, without increasing the damage dealt.'],
 ['combat','/armorAppliesPerHit',c.armorAppliesPerHit,true,'4.2','Armor applies to each hit separately.'],
 ['combat','/friendlyDamageMultiplier',c.friendlyDamageMultiplier,0,'4.2','Friendly attacks cause no allied damage.'],
 ['combat','/handRules',c.handRules,{emptyHandsAttack:'survivor.fists',dualOneHanded:true,dualInterval:'maximum-of-both',dualStamina:'sum-of-both',dualTargets:'independent-per-weapon-may-share-target',targetsPerWeaponSwing:1,bowOtherHand:'IT-02',playerAutoRefill:false,actualArrowsConsumed:true},'4.2','With two one-handed weapons, one input swings both together.'],
 ['inventory','/stash/pageLimit',i.stash.pageLimit,'unlimited','5.4','unlimited aggregate space through new pages'],
 ['inventory','/stash/tierIndependent',i.stash.tierIndependent,true,'5.4','independent of building tier.'],
 ['inventory','/stash/remoteAccess',i.stash.remoteAccess,false,'5.4','There is no remote stash access.'],
 ['inventory','/quickSlots/referencesOnly',i.quickSlots.referencesOnly,true,'5.2','no duplicate storage or independent supply'],
 ['inventory','/quickSlots/foodOnly',i.quickSlots.foodOnly,true,'5.2','references to food stacks in carried storage'],
 ['inventory','/quickSlots/invalidateWhenRemovedConsumedOrLost',i.quickSlots.invalidateWhenRemovedConsumedOrLost,true,'5.2','Removing it from the character, consuming it, or losing it invalidates the reference.'],
 ['inventory','/quickSlots/substituteSimilarStack',i.quickSlots.substituteSimilarStack,false,'5.2','Another similar stack is not silently substituted.'],
 ['inventory','/cleanup/nonemptyExpires',i.cleanup.nonemptyExpires,false,'5.5','Nonempty corpses and loot piles never expire because of age.'],
 ['inventory','/cleanup/addingItemCancels',i.cleanup.addingItemCancels,true,'5.5','Adding an item cancels that cleanup countdown.'],
 ['inventory','/cleanup/cosmeticsDeleteLoot',i.cleanup.cosmeticsDeleteLoot,false,'5.5','Visual fading cannot delete loot.']];
 for(const args of checks)policy(...args);
 for(const item of items.definitions){if(!attackRows.some(x=>x[0]===item.name)&&!armorRows.some(x=>x[0]===item.name))exact('items','/definitions/'+items.definitions.indexOf(item)+'/conditionMaximum',item.conditionMaximum,null,'4.3 ordinary clothes bags belts do not wear;5.3 non-equipment');}
 // H24 compares both exact numeric identities and independent round-trip/display representations.
 const precision=expectedItems.map(x=>({id:x.id,authored:x.weightKilograms,serialized:JSON.stringify(x.weightKilograms),display:Number(x.weightKilograms).toFixed(2),footprint:x.footprint,maxStack:x.maxStack}));
 for(const x of precision)check(JSON.parse(x.serialized)===x.authored,'H24',x.id,x,'PRECISION');
 return {observations,precision};
}
async function itemsCombat(context){const before=inputs(ITEMS_COMBAT,'fields-items-combat'),{schema,docs}=loadDomains(ITEMS_COMBAT,'fields-items-combat'),refs=referenceSets();refs.fits=read(BASE+'animation/fits-a.json');const text=source();write(context.directory,'inputs.json',before);write(context.directory,'source-spec.md',text);
 refuseRetiredFields(docs,schema.files);const fields=validateSet(docs,schema,refs);schemaEvidence(schema,docs,text);checkNotes(schema.files);const relationships=validateItemsCombat(docs,refs),sourceProof=itemsSource(docs,text),controls=[];
 function invalid(name,domain,p,value,reason,semantic=false){const copy=structuredClone(docs),keys=p.split('/').slice(1);let subject=copy[domain];for(const k of keys.slice(0,-1))subject=subject[k];subject[keys.at(-1)]=value;const file=BASE+'config/'+domain+'.json',wide=reason==='CHOICE'?schema:admitting(schema,file,p,value);negative(controls,name,file,p,reason,()=>{validateSet(copy,wide,refs);if(semantic)validateItemsCombat(copy,refs);});}
 invalid('zero-weight','items','/definitions/0/weightKilograms',0,'BOUNDS');invalid('nonfinite-weight','items','/definitions/0/weightKilograms',NaN,'FINITE');invalid('fractional-footprint','items','/definitions/0/footprint/0',1.2,'INTEGER');invalid('negative-stack','items','/definitions/0/maxStack',-1,'BOUNDS');invalid('unlisted-item-id','items','/definitions/0/id','it-01','CHOICE');invalid('ordinal-item-id','items','/definitions/0/id','it-01','ITEM_REFERENCE');
 invalid('duplicate-item','items','/definitions/1/id','IT-01','DUPLICATE_ID',true);
 invalid('missing-icon','items','/definitions/0/appearance/canonicalIcon','missing','IMAGE_REFERENCE',true);invalid('missing-description-key','items','/definitions/0/descriptionKey','missing','TEXT_REFERENCE',true);

 invalid('missing-fit-item','items','/definitions/1/appearance/fitItem','IT-03','FIT_REFERENCE',true);
 invalid('missing-fit-resource','items','/definitions/1/appearance/fitFile','content/animation/missing.json','RESOURCE_REFERENCE');
 invalid('wrong-text-case','items','/definitions/0/descriptionKey','Item.IT-01.description','TEXT_REFERENCE',true);
 invalid('zero-attack-interval','combat','/attacks/0/intervalSeconds',0,'BOUNDS');invalid('nonfinite-projectile','combat','/projectiles/0/lifetimeSeconds',Infinity,'FINITE');invalid('duplicate-attack','combat','/attacks/1/attackId','survivor.fists','DUPLICATE_ID',true);invalid('duplicate-projectile','combat','/projectiles/1/projectileId','arrow','DUPLICATE_ID',true);
 invalid('uppercase-attack','combat','/attacks/0/attackId','Survivor.fists','ORDINAL_ID',true);
 invalid('armor-mismatch','combat','/armor/0/maximumDurability',99,'ARMOR_RELATIONSHIP',true);

 invalid('excessive-nesting','inventory','/nesting/maximumLevels',17,'NESTING_RELATIONSHIP',true);
 invalid('unknown-field','inventory','/hiddenFallback',true,'UNKNOWN_FIELD');
 retiredControls(controls,docs,schema.files);
 const missing=structuredClone(docs);delete missing.items.definitions[0].weightKilograms;negative(controls,'missing-item-weight',BASE+'config/items.json','/definitions/0/weightKilograms','MISSING_FIELD',()=>validateSet(missing,schema,refs));
 const grid=structuredClone(docs);grid.inventory.stash.pageGrid=[1,1];negative(controls,'stash-cannot-fit',BASE+'config/items.json','/definitions/1/footprint','STASH_FOOTPRINT',()=>{validateSet(grid,schema,refs);validateItemsCombat(grid,refs);});
 negative(controls,'missing-actual-atlas',BASE+'config/items.json','/definitions/0/appearance/canonicalIcon','IMAGE_MISSING',()=>itemReferences(docs.items.definitions[0],0,refs,()=>{throw Error('ENOENT');}));
 negative(controls,'tampered-actual-atlas',BASE+'config/items.json','/definitions/0/appearance/canonicalIcon','IMAGE_IDENTITY',()=>itemReferences(docs.items.definitions[0],0,refs,()=>Buffer.from('wrong-bytes')));
 const loadouts=[[null,null],['IT-03',null],['IT-03','IT-06'],['IT-07','IT-02'],['IT-02','IT-07']].map(([l,r])=>legalLoadout(l,r,docs.items.definitions));
 for(const [name,l,r,p,reason]of [['bow-knife','IT-07','IT-03','right','HAND_RELATIONSHIP'],['two-bows','IT-07','IT-07','right','HAND_RELATIONSHIP'],['wearable-in-hand','IT-17',null,'left','SLOT_RELATIONSHIP'],['unknown-hand-item','IT-99',null,'left','ITEM_REFERENCE']])negative(controls,name,BASE+'config/combat.json','/loadout/'+p,reason,()=>legalLoadout(l,r,docs.items.definitions));
 const edited=structuredClone(docs);edited.items.definitions[0].weightKilograms=0.002;edited.combat.attacks[0].intervalSeconds=0.8;edited.inventory.stash.pageGrid=[12,10];validateSet(edited,schema,refs);validateItemsCombat(edited,refs);
 const rounded=structuredClone(docs);rounded.items.definitions[0].weightKilograms=Number(rounded.items.definitions[0].weightKilograms.toFixed(2));negative(controls,'H24-rounded-default',BASE+'config/items.json','/definitions/0/weightKilograms','SOURCE_BASELINE',()=>itemsSource(rounded,text));
 const wrongUnit=structuredClone(schema),weight=wrongUnit.files[0].fields.find(x=>x.path==='/definitions/0/weightKilograms');weight.unit='g/item';negative(controls,'H24-unit-conversion',BASE+'config/items.json',weight.path,'SOURCE_UNIT',()=>schemaEvidence(wrongUnit,docs,text));
 write(context.directory,'fields.json',describeFields(schema));write(context.directory,'source-crosswalk.json',sourceProof.observations);write(context.directory,'H24-precision.json',sourceProof.precision);write(context.directory,'negative-controls.json',controls);write(context.directory,'legal-loadouts.json',loadouts);write(context.directory,'valid-edit.json',{moneyWeightKilograms:0.002,fistIntervalSeconds:0.8,stashGrid:[12,10],accepted:true});assert.deepEqual(inputs(ITEMS_COMBAT,'fields-items-combat'),before);
 return {fields,sourceAssertions:sourceProof.observations.length,negativeControls:controls.length,legalLoadouts:loadouts.length,relationships,scope:'DT-04/05/06 data; TXT/sound obligations declared only; no gameplay transactions or ASSET completion'};
}
runner.registerCase('data.items-combat',{...metadata,title:'All canonical items full combat and inventory baselines with independent H24 precision',order:41,actions:['Compare every24-item source row and actual icon/name/appearance/fit binding','Compare attack armor projectile contact storage timing and load baselines directly with source','Validate legal hand pairs stash geometry armor condition and reference relationships','Reject independent missing corrupt nonfinite ordinal duplicate bounds and precision-loss fixtures','Accept designer edits while keeping source defaults separately authenticated'],evidence:['inputs.json','source-spec.md','source-crosswalk.json','fields.json','H24-precision.json','negative-controls.json','legal-loadouts.json','valid-edit.json','result.json']},itemsCombat);
Object.assign(module.exports,{ITEMS_COMBAT,legalLoadout,itemReferences,validateItemsCombat,itemsSource,itemsCombat});

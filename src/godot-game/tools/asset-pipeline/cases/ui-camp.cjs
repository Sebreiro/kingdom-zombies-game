'use strict';
const fs=require('node:fs'),path=require('node:path'),equal=require('node:util').isDeepStrictEqual;
const runner=require('../check.cjs'),{ROOT,inside,bytes,document,write,hash,need}=require('../content.cjs');
const workspace=require('../../workspace-paths.cjs');
const buildings=require('../camp-buildings.cjs');
const PACK='src/godot-game/content/packs/ui-camp.json',DATA='src/godot-game/content/ui/camp-panels.json';
const CODE='src/godot-game/inspection/CampLayouts.cs',TEST='src/godot-game/tests/verification/CampLayoutTests.cs';
const PATHS=['content/ui/camp-panels.json','content/config/items.json','content/world/main-assemblies.json','content/world/defense-assemblies.json','content/world/map.json','content/packs/ui-identity.json','assets/ui/InspectionTheme.tres','assets/ui/LiberationSans.ttf','assets/ui/PerfectDOSVGA437.ttf','assets/ui/Fallback.ttf','assets/equipment/items-01-10.png','assets/equipment/items-11-24.png','assets/common/donor-kit.png'];
// What the real tabs and panels read beside the pack: the game texts, the numbers of the buildings, the facts of the
// products (they need the combat and the food document), and the drawings of the items and of the theme. The pack does
// not bind them.
const EXTRA=['content/text/en.json','content/config/buildings.json','content/config/combat.json','content/config/food-wildlife.json','content/animation/fits-a.json','assets/characters/rig/icons.svg','assets/ui/camp/last-camp.svg'];
// The game numbers that the definitions of the document repeat.
const JOBS='src/godot-game/content/config/jobs.json',BUILDINGS='src/godot-game/content/config/buildings.json';
const PEOPLE=['normal','start','cash','crowd','controlled','pending','refused','destroyed','alarm'].map(x=>'people.'+x);
function isolated(){return {...workspace.isolationEnv(ROOT),KZ_PROOF_ROOT:ROOT};}
function sourceInputs(){const files=[PACK,DATA,CODE,TEST,'tools/phase4/cases/ui-camp.cjs','src/godot-game/tools/asset-pipeline/camp-buildings.cjs',...[...PATHS,...EXTRA].map(x=>'src/godot-game/'+x),JOBS,...buildings.FILES];for(const folder of ['src/godot-game/core','src/godot-game/game','src/godot-game/multiplayer-abstractions']){function walk(dir){for(const row of fs.readdirSync(inside(ROOT,dir),{withFileTypes:true})){if(row.isDirectory()&&!['obj','bin','.godot'].includes(row.name))walk(dir+'/'+row.name);else if(row.isFile()&&/\.(cs|csproj)$/.test(row.name))files.push(dir+'/'+row.name);}}walk(folder);}return [...new Set(files)].sort().map(file=>({file,sha256:hash(bytes(ROOT,file))}));}
function validateSource(pack,data){
 need(pack.id==='ui-camp'&&pack.sampleDataOnly===true&&pack.gameplayTransactions===false&&pack.visualReview===null&&equal(pack.completedObligations,[])&&equal(pack.obligations,['UI-16','UI-17','UI-18','UI-19']),'CAMP_SCOPE');
 need(equal(pack.bindings.map(x=>x.path),PATHS),'CAMP_PATHS');for(const binding of pack.bindings)need(hash(bytes(ROOT,'src/godot-game/'+binding.path))===binding.sha256,'CAMP_HASH',binding.path);
 const expected={people:9,sale:4,site:12,rally:7,building:8};for(const [surface,count]of Object.entries(expected))need(data.samples.filter(x=>x.surface===surface).length===count,'CAMP_SAMPLE_ROSTER',surface);
 need(data.id==='camp-panels'&&data.sampleDataOnly===true&&data.gameplayTransactions===false&&new Set(data.samples.map(x=>x.id)).size===40,'CAMP_DATA_SCOPE');
 need(equal(data.definitions.foods.map(x=>[x.id,x.price]),[['IT-08',1],['IT-09',2],['IT-10',4],['IT-28',1]])&&equal(data.definitions.fireside,[8,12,16]),'CAMP_BASELINES');
 need(data.samples.filter(x=>x.surface==='sale').every(x=>equal(x.stock.map(y=>y.id),data.definitions.foods.map(y=>y.id))),'CAMP_SALE_FOODS');
 validatePeople(data);buildings.validateBuildings(data);
 const low=data.samples.find(x=>x.id==='site.repair-low'),high=data.samples.find(x=>x.id==='site.repair-high');need(low.health===90&&high.health===890&&low.structure==='wall-2'&&high.structure==='wall-2'&&data.definitions.structures.find(x=>x.id==='wall-2').repair===40,'CAMP_FIXED_REPAIR');
 return {samples:40,surfaces:5,obligations:pack.obligations,source:'Current creator spec baseline; later camp config not yet delivered'};
}
/** Checks the definitions against the game config and every People sample against the rules of the camp. */
function validatePeople(data){
 const {definitions,samples}=data,people=samples.filter(x=>x.surface==='people'),jobs=document(ROOT,JOBS),built=document(ROOT,BUILDINGS);
 need(equal(samples.slice(0,PEOPLE.length).map(x=>x.id),PEOPLE),'CAMP_PEOPLE_ROSTER');
 for(const key of ['name','description'])need(new Set(people.map(x=>x[key])).size===people.length&&people.every(x=>x[key].length>0),'CAMP_PEOPLE_WORDS',key);
 need(equal(definitions.places,jobs.recruitment.placesByMainTier)&&definitions.recruitPrice===jobs.recruitment.price&&definitions.totalCap===jobs.recruitment.populationCap,'CAMP_PEOPLE_NUMBERS');
 need(equal(definitions.roles,jobs.roles.map(x=>({id:x.roleId,price:x.price,tool:x.requiredItems.length>0}))),'CAMP_PEOPLE_ROLES');
 const sizes=(kind,key)=>built.tiers.filter(x=>x.kind===kind).sort((a,b)=>a.tier-b.tier).map(x=>x[key]);
 need(equal(definitions.buildings.map(x=>[x.id,x.site,x.places??x.workers]),['barracks','sawmill','workshop'].map(kind=>[kind,built.sites.find(x=>x.kind===kind)?.id,sizes(kind,kind==='barracks'?'places':'workers')])),'CAMP_PEOPLE_BUILDINGS');
 for(const sample of samples.filter(x=>x.surface==='people'||x.surface==='building')){
  const guard=x=>x.role==='melee-warrior'||x.role==='warrior-archer',building=id=>sample.buildings.find(x=>x.id===id),barracks=building('barracks');
  need(sample.alarm===['people.alarm','building.alarm'].includes(sample.id)&&(!sample.alarm||sample.people.every(x=>x.slot!==null||guard(x)||['Mustering','Defending'].includes(x.activity))),'CAMP_PEOPLE_ALARM',sample.id);
  const places=definitions.places[sample.completedTier-1]+(barracks?.standing?definitions.buildings[0].places[barracks.tier-1]:0);
  need(sample.people.length<=places||barracks?.standing===false&&barracks.tier>0,'CAMP_PEOPLE_PLACES',sample.id);
  for(const row of definitions.buildings){const now=building(row.id);need(!now||now.tier<=sample.completedTier,'CAMP_PEOPLE_TIER',sample.id+' '+row.id);if(row.role)need(now&&!now.standing||sample.people.filter(x=>x.role===row.role).length<=(now?row.workers[now.tier-1]:0),'CAMP_PEOPLE_HOLDERS',sample.id+' '+row.role);}
 }
}
// What the People tab must show for each People sample: a second reading of the rules of the model and the tab
// (CampJobBoard, CampRosterWording, CampPeopleTab) from the sample alone. The harness compares it with the real tab, so
// a rule that changes in the game must change here too, on purpose. An expected row is a control below CampContent with
// one of six kinds: shows (the whole text), has (one line of the text), off (a button is off), rows (the visible
// children), scrolled (a list was moved) and press (the harness presses the button; the rows after it are read against
// the new selection). The text of a button is its own text and the texts of its labels, one line each.
const STASH='foundation.stash',MAIN='main';
const WHOLE_JOBS=6,WHOLE_PEOPLE=5; // The rows of each list that show whole without scrolling at 1232 x 480.
const TOOLS={hunter:'bow','melee-warrior':'melee','warrior-archer':'bow',worker:'hammer',lumberjack:'axe'};
const LINES={Idle:'idle',Returning:'returning',Depositing:'depositing',WaitingForEquipment:'waiting-equipment',
  CollectingEquipment:'collecting-equipment',RestockingFood:'restocking-food',RestockingArrows:'restocking-arrows',
  Eating:'eating',Hunting:'hunting',Delivering:'delivering',Hauling:'hauling',Clearing:'clearing',Sheltering:'sleeping',
  Mustering:'alarm',Sawing:'sawing',Crafting:'crafting',Foraging:'foraging',Fleeing:'fleeing',Defending:'defending',
  Retreating:'retreating'};

/** Formats a row of the text catalog and refuses a missing row, a wrong argument and plural forms that differ. */
function formatter(catalog){
  const rows=new Map(catalog.map(row=>[row.id,row]));
  return (id,values={})=>{
    const row=rows.get(id);need(row,'PEOPLE_EXPECT_TEXT',id);
    need(!row.plural||Object.values(row.plural).every(form=>form===row.text),'PEOPLE_EXPECT_PLURAL',id);
    const types=row.placeholders??{};
    need(equal(Object.keys(types).sort(),Object.keys(values).sort()),'PEOPLE_EXPECT_ARGUMENTS',id);
    for(const [name,type] of Object.entries(types))
      need(type==='nonnegative-number'?values[name]>=0:(type==='integer')===Number.isInteger(values[name]),'PEOPLE_EXPECT_TYPE',id+' '+name);
    return row.text.replace(/\{([A-Za-z]+)\}/g,(_,name)=>String(values[name]));
  };
}

/** Counts the camp of a sample: the people of each row in list order, the places and the limits. */
function peopleCamp(definitions,sample){
  const of=job=>definitions.buildings.find(row=>row.role===job),now=id=>sample.buildings.find(row=>row.id===id);
  const list=keep=>sample.people.filter(keep).sort((a,b)=>a.ordinal-b.ordinal);
  const lists=Object.fromEntries(definitions.roles.map(role=>[role.id,list(x=>x.slot===null&&x.role===role.id)]));
  const barracks=now('barracks'),housing=definitions.buildings.find(row=>row.id==='barracks');
  return {
    lists:{...lists,controlled:list(x=>x.slot!==null)},
    places:definitions.places[sample.completedTier-1]+(barracks?.standing?housing.places[barracks.tier-1]:0),
    holders:job=>sample.people.filter(x=>x.role===job).length,
    structure:job=>of(job).id,
    // undefined: the job has no building; 0: its building was never built or fell.
    limit:job=>{const row=of(job),built=row&&now(row.id);return row&&(built?.standing?row.workers[built.tier-1]:0);},
    // The site of a building whose people cannot go on.
    stopped:job=>{const row=of(job);return row&&now(row.id)?.waiting?row.site:null;}
  };
}

/** Words the second line of a person, in the order of the rules of the model. */
function peopleActivity(definitions,sample,camp,text,person){
  const kind=person.activity,target=person.target,line=id=>text('camp.activity.'+id);
  if(person.slot!==null){
    const role=text(person.role==='unassigned'?'camp.people.unemployed':'camp.role.'+person.role);
    return text('camp.people.person-controlled',{role,slot:person.slot});
  }
  if(kind==='Delivering'&&person.role==='lumberjack')return line('carrying-wood');
  if(kind==='Hauling'&&target===STASH)return line('delivering');
  const stopped=camp.stopped(person.role);
  if(stopped&&kind==='Idle')return line('no-way');
  if(stopped&&stopped===target&&(kind==='Sawing'||kind==='Crafting'))return line('no-room');
  if(kind==='Defending'&&sample.alarm)return line('alarm');
  if(kind==='Gathering')return text('camp.activity.gathering',{food:text('item.'+target+'.name')});
  if(kind==='Building'||kind==='Repairing'){
    const site=target===MAIN?MAIN:definitions.buildings.find(row=>row.site===target)?.id;
    need(site===MAIN||sample.buildings.some(row=>row.id===site),'PEOPLE_EXPECT_SITE',sample.id+' '+target);
    return text('camp.activity.'+kind.toLowerCase(),{site:text('camp.structure.'+site)});
  }
  if(kind==='Guarding'){
    need(target===null||target===MAIN,'PEOPLE_EXPECT_POST',sample.id+' '+target);
    return text('camp.activity.guarding',{post:text('camp.guard.refuge')});
  }
  need(Object.hasOwn(LINES,kind),'PEOPLE_EXPECT_ACTIVITY',sample.id+' '+kind);
  return line(LINES[kind]);
}

/** Gives the expected rows of one sample: the header, the job list, the people of the selected row, then the walk. */
function peopleRows(definitions,sample,text){
  const answer=sample.answer,pending=answer?.status==='Pending',money=sample.personalCash,rows=[];
  const camp=peopleCamp(definitions,sample),{lists,places}=camp,free=lists.unassigned.length;
  const jobs=definitions.roles.filter(role=>role.id!=='unassigned'),order=['unassigned',...jobs.map(x=>x.id),'controlled'];
  const name=person=>text('camp.survivor.name',{ordinal:person.ordinal});
  const label=id=>text(id==='unassigned'?'camp.people.unemployed':id==='controlled'?'camp.people.players':'camp.role.'+id);
  const counted=id=>text('camp.people.job-count',{role:label(id),count:lists[id].length});
  const add=(control,kind,value)=>rows.push({control,[kind]:value});
  const listed=id=>{
    add('JobPeopleHeading','shows',counted(id));add('PeopleRows','rows',lists[id].length);
    for(const person of lists[id]){
      add('Survivor_'+person.id,'has',name(person));
      add('Survivor_'+person.id,'has',peopleActivity(definitions,sample,camp,text,person));
    }
  };

  // The header. The recruit asks for a place first, then for the money.
  const price=definitions.recruitPrice,population=sample.people.length,crowded=population>=places;
  const status=crowded?text('camp.people.recruit-blocked.population',{population,places})
    :money<price?text('camp.people.recruit-blocked.money',{price,money}):text('camp.people.recruit-note');
  let reason=status;
  if(answer&&!pending){
    // The press took the first idle person without a job in the camp of that moment.
    need(answer.status==='JobChanged'&&answer.plus&&answer.before,'PEOPLE_EXPECT_ANSWER',sample.id);
    const then=sample.people.map(x=>x.id===answer.before.id?answer.before:x);
    const idle=peopleCamp(definitions,{...sample,people:then}).lists.unassigned,clause=line=>line.replace(/\.$/,'');
    const why=text('camp.people.job-changed',{name:name(idle.find(x=>x.activity==='Idle')??idle[0])});
    reason=text('camp.error.not-completed',{action:text('camp.action.job'),reason:clause(why)})+'\n'+status;
  }
  add('RecruitButton','shows',text('camp.people.recruit',{price}));
  add('RecruitButton','off',pending||crowded||money<price);
  add('PopulationCount','shows',text('camp.people.population',{population,places}));
  add('UnemployedCount','shows',counted('unassigned'));
  add('CarriedMoney','shows',text('camp.people.money',{money}));
  add('RecruitReason','shows',reason);

  // The job list. The building, the full job and the money take the place of the price; nobody to take does not.
  add('JobRows','rows',order.length);
  add('JobTitle_unassigned','shows',counted('unassigned'));
  add('JobNote_unassigned','shows',text(free===0?'camp.people.plus-blocked.nobody':'camp.people.unemployed-note'));
  for(const job of jobs){
    const id=job.id,limit=camp.limit(id),count=camp.holders(id);let closed=true,note;
    if(limit===0)note=text('camp.people.plus-blocked.building',{structure:text('camp.structure.'+camp.structure(id))});
    else if(limit!==undefined&&count>=limit)note=text('camp.people.plus-blocked.full');
    else if(free>0&&job.price>money)note=text('camp.people.plus-blocked.money',{price:job.price,money});
    else{
      const stock=sample.stock.find(row=>row.id===id)?.quantity;closed=free===0;
      const requirement=job.tool&&text('camp.people.requirement-item.'+TOOLS[id]);
      note=!job.tool?text('camp.people.job-note',{price:job.price})
        :stock>0?text('camp.people.job-note.tool',{price:job.price,requirement,stock})
          :text('camp.people.job-note.wait',{price:job.price,requirement});
    }
    add('JobTitle_'+id,'shows',limit===undefined?counted(id):text('camp.people.job-count-limit',{role:label(id),count,limit}));
    add('JobNote_'+id,'shows',pending&&answer.row===id?text('camp.pending.job'):note);
    add('JobPlus_'+id,'off',pending||closed);
    add('JobMinus_'+id,'off',pending||lists[id].length===0);
  }
  add('JobTitle_controlled','shows',counted('controlled'));
  add('JobNote_controlled','shows',text('camp.people.players-note'));

  // The people of the selected row, and what the stage scrolled into view.
  const row=sample.row,list=lists[row],picked=list.findIndex(x=>x.id===sample.person),side=row==='unassigned'?'plus':'minus';
  listed(row);
  if(list.length===0){
    const player=lists.controlled.find(x=>x.role===row);
    add('JobPeopleEmpty','shows',row==='unassigned'?text('camp.people.plus-blocked.nobody')
      :row==='controlled'?text('camp.people.players-note')
        :player?text('camp.people.job-blocked.controlled',{slot:player.slot}):text('camp.people.list-empty'));
  }else if(row!=='controlled')add('JobPeopleHint','shows',picked<0?text('camp.people.pick-hint.'+side)
    :text('camp.people.pick.'+side,{name:name(list[picked])}));
  add('Jobs','scrolled',order.indexOf(row)>=WHOLE_JOBS);
  if(list.length>0)add('JobPeople','scrolled',picked>=WHOLE_PEOPLE);

  // The walk presses every row, so the real tab words every person once. The first press takes a refused answer away and
  // leaves a request on its way alone.
  for(const id of order){
    add('JobRow_'+id,'press',true);listed(id);
    if(answer&&id===order[0])add('RecruitReason','shows',status);
    if(pending&&id===order[0])add('JobNote_'+answer.row,'shows',text('camp.pending.job'));
  }
  return rows;
}

/** Returns the expected rows of every People sample by its ID, formatted from the text catalog of the game. */
function peopleExpect(data){
  const text=formatter(document(ROOT,'src/godot-game/'+EXTRA[0]).rows);
  return Object.fromEntries(data.samples.filter(x=>x.surface==='people').map(x=>[x.id,peopleRows(data.definitions,x,text)]));
}
/** Returns the expected rows of every building sample by its ID. */
function buildingExpect(data){return buildings.buildingExpect(data,formatter(document(ROOT,'src/godot-game/'+EXTRA[0]).rows));}
async function compiled(context){
 const dll=inside(ROOT,'src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Verification.Tests.dll'),dir=inside(context.directory,'compiled');fs.mkdirSync(dir);
 const discover=await runner.command(context,'camp-discovery','dotnet',[dll,'--list-tests','--filter-class','*CampLayoutTests','--no-ansi'],{env:isolated()});
 const names=[...discover.stdout.matchAll(/CampLayoutTests\.([A-Za-z0-9_]+)/g)].map(x=>x[1]).sort();
 need(equal(names,['Main_PendingUpgrade_KeepsCompletedCapacity','Map_UnknownPortal_IsHidden','Rally_NoTargetAndActive_HaveDistinctReasons','Reader_GenericArrays_Keeps256Limit','Sale_StashInventory_UsesStashFoodAndMoney','Spectator_UnavailableOwnership_ShowsReason','Warning_Muted_RetainsFullInformation']),'CAMP_DISCOVERY');
 await runner.command(context,'camp-compiled','dotnet',[dll,'--filter-class','*CampLayoutTests','--report-xunit-ctrf','--report-xunit-ctrf-filename','tests.json','--results-directory',dir,'--no-ansi','--progress','off','--parallel','none','--timeout','45s'],{env:isolated()});
 const summary=document(dir,'tests.json').results.summary;need(summary.tests===names.length&&summary.passed===names.length&&summary.failed===0&&summary.skipped===0,'CAMP_COMPILED');return {names,...summary};
}
const LEGACY_MAP_GZIP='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';
const HARNESS=String.raw`using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
namespace KingdomZombies.InventoryProof;
public sealed partial class InventoryHarness:Node{
 private readonly List<object> _outcomes=new();private bool _failed;private Type _type=null!,_gateway=null!;private byte[][] _inputs=null!;private byte[] _pack=null!;
 private void Check(string id,bool pass,object observed){_outcomes.Add(new{id,pass,observed});_failed|=!pass;}
 private static bool Eq(string? x,string? y)=>StringComparer.Ordinal.Equals(x,y);
 private static string Digest(byte[] b)=>Convert.ToHexStringLower(SHA256.HashData(b));
 private static byte[] Read(string file)=>System.IO.File.ReadAllBytes(ProjectSettings.GlobalizePath("res://"+file));
 private static object? Invoke(object subject,string name,params object[] args)=>subject.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(subject,args);
 private static Exception? Failure(Action action){try{action();return null;}catch(TargetInvocationException e){return e.InnerException??e;}catch(Exception e){return e;}}
 private object New(Control root,byte[]? pack=null,byte[][]? inputs=null)=>Activator.CreateInstance(_type,BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{root,Activator.CreateInstance(_gateway,true)!,pack??_pack,inputs??_inputs},null)!;
 private static string Label(Node root,string name)=>root.GetNode<Label>(name).Text;
 private static IEnumerable<Node> Nodes(Node root){foreach(var child in root.GetChildren()){yield return child;foreach(var nested in Nodes(child))yield return nested;}}
 // A wrapper finalized during engine shutdown crashes the process: docs/workflow/engine-defects.md.
 public override void _ExitTree(){GC.Collect();GC.WaitForPendingFinalizers();}
 public override async void _Ready(){try{await Run();}catch(Exception e){Check("fixture-exception",false,e.ToString());}var result=new{pid=OS.GetProcessId(),nonce=OS.GetEnvironment("INVENTORY_NONCE"),failed=_failed,outcomes=_outcomes,assemblySha256=Digest(Read("subjects/KingdomZombies.dll")),coreSha256=Digest(Read("subjects/KingdomZombies.Core.dll"))};System.IO.File.WriteAllText(ProjectSettings.GlobalizePath("res://inventory-results.json"),JsonSerializer.Serialize(result));GD.Print("INVENTORY_NATIVE_COMPLETE "+result.nonce+" "+(_failed?"FAIL":"PASS"));GetTree().Quit(_failed?1:0);}
 private async Task Run(){
  var alc=AssemblyLoadContext.GetLoadContext(GetType().Assembly)!;var core=alc.LoadFromAssemblyPath(ProjectSettings.GlobalizePath("res://subjects/KingdomZombies.Core.dll"));var game=alc.LoadFromAssemblyPath(ProjectSettings.GlobalizePath("res://subjects/KingdomZombies.dll"));_type=game.GetType("KingdomZombies.Inspection.CampLayouts",true)!;_gateway=game.GetType("KingdomZombies.Proofs.MainThreadGateway",true)!;
  Check("actual-production-alc",AssemblyLoadContext.GetLoadContext(core)==alc&&AssemblyLoadContext.GetLoadContext(game)==alc&&_type.IsSealed&&!_type.IsPublic&&!typeof(GodotObject).IsAssignableFrom(_type),game.FullName!);
  _pack=Read("content/packs/ui-camp.json");using var pack=JsonDocument.Parse(_pack);_inputs=pack.RootElement.GetProperty("bindings").EnumerateArray().Select(x=>Read(x.GetProperty("path").GetString()!)).ToArray();using var data=JsonDocument.Parse(_inputs[0]);using var icons=JsonDocument.Parse(_inputs[5]);using var drawn=JsonDocument.Parse(Read("content/animation/fits-a.json"));using var expected=JsonDocument.Parse(Convert.FromBase64String(PeopleExpect));using var built=JsonDocument.Parse(Convert.FromBase64String(BuildingExpect));
  ParserControls();
  // A headless window does not take its size from the project. The game measures its panels on this screen.
  GetTree().Root.Size=new Vector2I(1280,720);var screen=GetViewport().GetVisibleRect().Size;Check("game-screen",screen==new Vector2(1280,720),screen.ToString());
  var root=new Control{Name="CampRoot",Size=new Vector2(1280,720)};var neighbor=new Control{Name="Neighbor",Size=new Vector2(1280,720)};AddChild(root);AddChild(neighbor);var subject=New(root);var other=New(neighbor);
  try{
   Invoke(other,"Open","people.normal");
   foreach(var state in data.RootElement.GetProperty("samples").EnumerateArray()){
    string id=state.GetProperty("id").GetString()!,surface=state.GetProperty("surface").GetString()!;Invoke(subject,"Open",id);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    var panel=root.GetNode<Control>("Camp");var content=panel.GetNode("Scroll/Content");
    Check(id+"-theme",Eq(panel.Theme.ResourcePath,"res://assets/ui/InspectionTheme.tres"),panel.Theme.ResourcePath);
    Check(id+"-identity",Eq(panel.GetMeta("resource_id").AsString(),id),panel.GetMeta("resource_id").AsString());
    Check(id+"-scope",Label(content,"Scope").Contains("world continues",StringComparison.Ordinal),Label(content,"Scope"));
    Check(id+"-local-scroll",panel.GetNode<ScrollContainer>("Scroll").HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled&&panel.Position==new Vector2(24,112)&&panel.Size.X<=1232&&panel.Size.Y<=584,panel.Size.ToString());
    Check(id+"-distinct-composition",Eq(surface,"people")?panel.HasNode("CampContent/Jobs/JobRows")&&panel.HasNode("CampContent/JobPeople/PeopleRows"):Eq(surface,"building")?panel.HasNode(Eq(state.GetProperty("site").GetString(),"main")?"CampContent/MainBell":"SiteScreen/SitePanel/SitePanels/SiteBody/SiteColumn"):content.HasNode(Eq(surface,"sale")?"StashLedger":Eq(surface,"site")?"SiteFacts":"Squad")&&content.HasNode(Eq(surface,"sale")?"Quantity":Eq(surface,"site")?"Work":"Mix"),surface);
    foreach(var label in Nodes(content).OfType<Label>()){Check(id+"-label-"+label.GetPath(),label.Visible&&label.AutowrapMode==TextServer.AutowrapMode.WordSmart&&label.GetThemeFontSize("font_size")>=16&&label.Text.Length>0,new{text=label.Text,width=label.Size.X,height=label.Size.Y,lines=label.GetLineCount()});}
    if(Eq(surface,"people"))await People(panel,content,state,expected.RootElement.GetProperty(id));
    if(Eq(surface,"building"))await Building(panel,content,state,built.RootElement.GetProperty(id));
    if(Eq(surface,"sale"))Sale(content,state,icons.RootElement,drawn.RootElement.GetProperty("icons"));
    if(Eq(surface,"site"))Site(content,state);
    if(Eq(surface,"rally"))Rally(content,state);
    Check(id+"-owner",root.GetChildCount()==(Eq(id,"sale.quantity")?2:1)&&neighbor.GetChildCount()==1,root.GetChildCount());
    if(Eq(id,"sale.quantity")){var modal=root.GetNode<Control>("SaleConfirmation");Check("sale-modal-focus",modal.ZIndex>panel.ZIndex&&modal.GetNode<Button>("Confirmation/Confirm").HasFocus()&&modal.MouseFilter==Control.MouseFilterEnum.Stop,modal.ZIndex);}
   }
   ConstructorControls();
   Invoke(subject,"Open","sale.normal");var before=root.GetNode("Camp");var retiredTexture=root.GetNode("Camp/Scroll/Content/StashLedger").GetChildren().OfType<TextureRect>().First().Texture;
   var stale=Failure(()=>Invoke(subject,"Project",Encoding.UTF8.GetBytes(data.RootElement.GetProperty("samples")[0].GetRawText()),1L));Check("stale-generation",stale is InvalidOperationException&&Eq(stale.Message,"CAMP_NOT_ACTIVE")&&ReferenceEquals(before,root.GetNode("Camp")),stale?.Message??"accepted");
   var wrongThread=await Task.Run(()=>Failure(()=>Invoke(subject,"Open","people.normal")));Check("wrong-thread",wrongThread is InvalidOperationException&&Eq(wrongThread.Message,"THREAD_ACCESS"),wrongThread?.Message??"accepted");
   Invoke(subject,"Open","people.normal");Check("replaced-owner-retired",!GodotObject.IsInstanceValid(before)&&!GodotObject.IsInstanceValid(retiredTexture),"actual controls and owned atlas disposed");
   Invoke(subject,"Close");var closed=Failure(()=>Invoke(subject,"Open","people.normal"));Check("closed-fence",closed is InvalidOperationException&&Eq(closed.Message,"CAMP_NOT_ACTIVE")&&root.GetChildCount()==0,closed?.Message??"accepted");Check("neighbor-preserved",neighbor.GetChildCount()==1&&neighbor.GetNode<Label>("Camp/CampContent/PopulationCount").Visible&&neighbor.GetNode("Camp/CampContent/Jobs/JobRows").GetChildCount()==9,neighbor.GetChildCount());
   var detached=new Control();try{var d=New(detached);var error=Failure(()=>Invoke(d,"Open","people.normal"));Check("detached-rejected",error is InvalidOperationException&&Eq(error.Message,"CAMP_NOT_ACTIVE")&&detached.GetChildCount()==0,error?.Message??"accepted");Invoke(d,"Close");}finally{detached.Free();}
  }finally{Invoke(subject,"Close");Invoke(other,"Close");root.Free();neighbor.Free();}
 }
 private const string PeopleExpect="@PEOPLE_EXPECT@",BuildingExpect="@BUILDING_EXPECT@";
 private static string Words(Node node){var lines=new List<string>();if(node is Button button)lines.Add(button.Text);if(node is Label own)lines.Add(own.Text);lines.AddRange(node.GetChildren().OfType<Label>().Select(x=>x.Text));return string.Join("\n",lines.Where(x=>x.Length>0));}
 private async Task Frames(int count){for(int frame=0;frame<count;frame++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
 private async Task People(Control panel,Node about,JsonElement state,JsonElement expected){
  string id=state.GetProperty("id").GetString()!;var tab=panel.GetNodeOrNull<Control>("CampContent");string? error=about.GetNodeOrNull<Label>("PeopleError")?.Text;
  Check(id+"-opens",tab is not null&&error is null&&tab.Size==new Vector2(1232,480)&&Eq(tab.Theme?.ResourceName,"LastCamp"),error??tab?.Size.ToString()??"no CampContent");if(tab is null||error is not null)return;
  Check(id+"-about",Eq(Label(about,"Title"),state.GetProperty("name").GetString())&&Eq(Label(about,"About"),state.GetProperty("description").GetString())&&about.GetChildCount()==3,Label(about,"About"));
  // The stage scrolls to the selected row and person as soon as the lists are laid out, within ten frames.
  await Frames(10);
  int index=0;
  foreach(var row in expected.EnumerateArray()){
   string name=row.GetProperty("control").GetString()!;var node=tab.FindChild(name,true,false);string kind=row.EnumerateObject().Select(x=>x.Name).Single(x=>!Eq(x,"control"));var wanted=row.GetProperty(kind);bool pass=false;object observed="missing";
   if(node is Control control){switch(kind){
    case "shows":observed=Words(control);pass=control.IsVisibleInTree()&&Eq(Words(control),wanted.GetString());break;
    case "has":observed=Words(control);pass=control.IsVisibleInTree()&&Words(control).Split('\n').Contains(wanted.GetString()!,StringComparer.Ordinal);break;
    case "off":{bool off=control is not BaseButton button||button.Disabled;observed=off;pass=control is BaseButton&&control.IsVisibleInTree()&&off==wanted.GetBoolean();break;}
    case "rows":{int rows=control.GetChildren().OfType<Control>().Count(x=>x.Visible);observed=rows;pass=rows==wanted.GetInt32();break;}
    case "scrolled":{int offset=control is ScrollContainer list?list.ScrollVertical:-1;observed=offset;pass=offset>0==wanted.GetBoolean();break;}
    case "press":{pass=control is Button{Disabled:false}&&control.IsVisibleInTree();observed=pass;if(pass){control.EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);pass=((Button)control).ButtonPressed;}break;}
    default:throw new InvalidDataException("PEOPLE_KIND "+kind);
   }}
   Check(id+"-"+index+"-"+name+"-"+kind,pass,new{wanted=wanted.ToString(),observed});index++;
  }
 }
 private async Task Building(Control panel,Node about,JsonElement state,JsonElement expected){
  string id=state.GetProperty("id").GetString()!;string? error=about.GetNodeOrNull<Label>("BuildingError")?.Text;var focus=GetViewport().GuiGetFocusOwner();
  Check(id+"-about",error is null&&Eq(Label(about,"Title"),state.GetProperty("name").GetString())&&Eq(Label(about,"About"),state.GetProperty("description").GetString())&&about.GetChildCount()==3,error??Label(about,"About"));
  Check(id+"-focus",focus is null||!panel.IsAncestorOf(focus),focus?.Name.ToString()??"none");if(error is not null)return;
  await Frames(2);int index=0;
  foreach(var row in expected.EnumerateArray()){
   string name=row.GetProperty("control").GetString()!;var node=panel.FindChild(name,true,false) as Control;string kind=row.EnumerateObject().Select(x=>x.Name).Single(x=>!Eq(x,"control"));var wanted=row.GetProperty(kind);
   object observed=node is null?"missing":kind switch{"shows"=>Words(node),"tip"=>node.TooltipText,"off"=>node is BaseButton{Disabled:true},_=>"there"};
   bool pass=Eq(kind,"gone")?node is null:node is not null&&node.IsVisibleInTree()&&(Eq(kind,"off")?node is BaseButton&&observed is bool off&&off==wanted.GetBoolean():Eq(observed.ToString(),wanted.GetString()));
   Check(id+"-"+index+"-"+name+"-"+kind,pass,new{wanted=wanted.ToString(),observed});index++;
  }
  if(panel.GetNodeOrNull<Control>("SiteScreen/SitePanel") is { } layer){var place=layer.GetNode<Control>("SitePanels").GetGlobalRect();Check(id+"-place",layer.MouseFilter==Control.MouseFilterEnum.Ignore&&place.Position==new Vector2(808,112)&&place.Size==new Vector2(448,528),place.ToString());}
  if(panel.FindChild("AlarmSign",true,false) is Control sign){var place=sign.GetGlobalRect();Check(id+"-sign",panel.GetGlobalRect().Encloses(place)&&!panel.GetNode<Control>("Scroll").GetGlobalRect().Intersects(place)&&!panel.GetNode<Control>("CampContent").GetGlobalRect().Intersects(place),place.ToString());}
 }
 private void Sale(Node content,JsonElement state,JsonElement icons,JsonElement drawn){
  int quantity=state.GetProperty("selected").GetInt32(),balance=state.GetProperty("stashMoney").GetInt32();string food=state.GetProperty("food").GetString()!;int unit=Eq(food,"IT-08")||Eq(food,"IT-28")?1:Eq(food,"IT-09")?2:4;bool current=state.GetProperty("stockRevision").GetInt32()==state.GetProperty("quotedRevision").GetInt32();
  Check(state.GetProperty("id")+"-quote",Eq(Label(content,"StashMoney"),"Stash money "+balance+" → "+(current?balance+quantity*unit:balance))&&Label(content,"Quote").Contains("Selected "+quantity+" · Unit "+unit+" · Total "+quantity*unit,StringComparison.Ordinal),Label(content,"StashMoney"));
  Check(state.GetProperty("id")+"-quantity",content.GetNode<SpinBox>("Quantity").Value==quantity&&!content.GetNode<SpinBox>("Quantity").Editable,quantity);
  foreach(var stock in state.GetProperty("stock").EnumerateArray()){string id=stock.GetProperty("id").GetString()!;var label=content.GetNode("StashLedger").GetChildren().OfType<Label>().Single(x=>x.HasMeta("resource_id")&&Eq(x.GetMeta("resource_id").AsString(),id));Check(state.GetProperty("id")+"-stock-"+id,Eq(label.Text,"Stash stock "+stock.GetProperty("quantity")),label.Text);var image=content.GetNode("StashLedger").GetChildren().OfType<TextureRect>().Single(x=>Eq(x.GetMeta("resource_id").AsString(),id));bool pixel=icons.GetProperty("items").EnumerateArray().Any(x=>Eq(x.GetProperty("id").GetString(),id));var expected=(pixel?icons:drawn).GetProperty("items").EnumerateArray().Single(x=>Eq(x.GetProperty("id").GetString(),id));var rect=expected.GetProperty(pixel?"atlasRect":"rect").EnumerateArray().Select(x=>x.GetInt32()).ToArray();var atlas=(AtlasTexture)image.Texture;Check(state.GetProperty("id")+"-icon-"+id,Eq(atlas.Atlas.ResourcePath,pixel?"res://"+expected.GetProperty("texture").GetString():drawn.GetProperty("sheet").GetProperty("path").GetString())&&atlas.Region==new Rect2(rect[0],rect[1],rect[2],rect[3]),atlas.Region.ToString());}
  Check(state.GetProperty("id")+"-sale-availability",content.GetNode<Button>("Sell").Disabled==(!current||quantity==0)&&Label(content,"SellReason").Contains(state.GetProperty("reason").GetString()!,StringComparison.Ordinal),Label(content,"SellReason"));
 }
 private void Site(Node content,JsonElement state){
  string id=state.GetProperty("id").GetString()!;Check(id+"-health",Label(content,"SiteFacts/Health").Contains("Health "+state.GetProperty("health")+" / ",StringComparison.Ordinal),Label(content,"SiteFacts/Health"));
  Check(id+"-progress",content.GetNode<ProgressBar>("Work").Value==state.GetProperty("progress").GetInt32()&&Label(content,"Workers").Contains("Completed work "+state.GetProperty("progress"),StringComparison.Ordinal),content.GetNode<ProgressBar>("Work").Value);
  Check(id+"-reason",Eq(Label(content,"PurchaseReason"),state.GetProperty("reason").GetString()),Label(content,"PurchaseReason"));
  if(id.StartsWith("site.repair-",StringComparison.Ordinal))Check(id+"-fixed-fee",Label(content,"SiteFacts/Cash").EndsWith("repair quote 40",StringComparison.Ordinal)&&Label(content,"Policy").Contains("additional damage until full health",StringComparison.Ordinal),Label(content,"SiteFacts/Cash"));
  if(Eq(id,"site.upgrade"))Check("pending-main-capacity-work",Label(content,"PurchaseReason").Contains("with6 places",StringComparison.Ordinal)&&content.GetNode<ProgressBar>("Work").MaxValue==90&&content.GetNode<ProgressBar>("Work").Value==36&&Label(content,"SiteFacts/Cash").EndsWith("upgrade quote 200",StringComparison.Ordinal),Label(content,"PurchaseReason"));
  if(Eq(id,"site.ruin"))Check("rebuild-previous-tier",!content.GetNode<Button>("Purchase").Disabled&&Label(content,"SiteFacts/Cash").EndsWith("rebuild quote 80",StringComparison.Ordinal),Label(content,"SiteFacts/Cash"));
 }
 private void Rally(Node content,JsonElement state){
  string id=state.GetProperty("id").GetString()!;Check(id+"-bindings",Eq(Label(content,"Squad/Side"),"Side "+state.GetProperty("side").GetString())&&Eq(Label(content,"Squad/Ready"),"Combat-ready "+state.GetProperty("ready"))&&Label(content,"Mix/Melee").Contains("Melee "+state.GetProperty("melee"),StringComparison.Ordinal),Label(content,"Squad/Ready"));
  bool active=state.GetProperty("active").GetBoolean(),returning=state.GetProperty("returning").GetBoolean();Check(id+"-recall",content.GetNode<Button>("Recall").Disabled==(!active||returning),Label(content,"Mission"));
  if(Eq(id,"rally.no-target"))Check("no-target-reason",Eq(Label(content,"LaunchReason"),"No surviving portal on this side.")&&content.GetNode<Button>("Launch").Disabled,Label(content,"LaunchReason"));
  if(Eq(id,"rally.active"))Check("active-reason",Eq(Label(content,"LaunchReason"),"An assault is already active on this side.")&&content.GetNode<Button>("Launch").Disabled,Label(content,"LaunchReason"));
 }
 private static byte[] LegacyMap(){using var input=new MemoryStream(Convert.FromBase64String("${LEGACY_MAP_GZIP}"),false);using var zipped=new System.IO.Compression.GZipStream(input,System.IO.Compression.CompressionMode.Decompress);var bytes=new byte[117355];int offset=0;while(offset<bytes.Length){int read=zipped.Read(bytes,offset,bytes.Length-offset);if(read==0)throw new InvalidDataException("LEGACY_CAMP_MAP_SHORT");offset+=read;}if(zipped.ReadByte()!=-1||!StringComparer.Ordinal.Equals(Digest(bytes),"5d0dbde0ed6964996f3c5fbab4334c5c50d732c3e08d82515e2fcd89fe0ad3a1"))throw new InvalidDataException("LEGACY_CAMP_MAP_IDENTITY");return bytes;}
 private void ParserControls(){
  JsonArray Array(int count)=>new JsonArray(Enumerable.Range(0,count).Select(_=>(JsonNode?)JsonValue.Create(0)).ToArray());
  void Constructor(string id,int index,Action<JsonNode> mutate,string? expected,bool rebound=true){
   var inputs=_inputs.Select(x=>(byte[])x.Clone()).ToArray();var data=JsonNode.Parse(inputs[index])!;mutate(data);inputs[index]=Encoding.UTF8.GetBytes(data.ToJsonString());var pack=JsonNode.Parse(_pack)!;if(rebound)pack["bindings"]![index]!["sha256"]=Digest(inputs[index]);var root=new Control();
   try{object? subject=null;var error=Failure(()=>{if(index==4){using var manifest=JsonDocument.Parse(pack.ToJsonString());subject=_type.GetMethod("ReadMap",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{manifest.RootElement,inputs});}else subject=New(root,Encoding.UTF8.GetBytes(pack.ToJsonString()),inputs);});try{Check(id,expected is null?error is null&&subject is not null:error is InvalidDataException&&Eq(error.Message,expected),error?.ToString()??"accepted");Check(id+"-unattached",root.GetChildCount()==0,root.GetChildCount());}finally{if(index!=4&&subject is not null)Invoke(subject,"Close");}}finally{root.Free();}
  }
  using(var map=JsonDocument.Parse(LegacyMap())){int count=map.RootElement.GetProperty("native").GetProperty("nodes").GetArrayLength();Check("parser-production-map275",count==275,count);}
  using(var map=JsonDocument.Parse(_inputs[4])){int count=map.RootElement.GetProperty("native").GetProperty("nodes").GetArrayLength();Check("parser-current-declared-map287",count==287&&StringComparer.Ordinal.Equals(Digest(_inputs[4]),"9052be5e05f05e875204fbfec465058d539fba635cebc8e444cab60a344dea22"),count);}
  Constructor("parser-current-map287-read",4,_=>{},null);
  Constructor("parser-map512",4,x=>x["native"]!["nodes"]=Array(512),null);
  Constructor("parser-map513",4,x=>x["native"]!["nodes"]=Array(513),"CAMP_ARRAY_COUNT");
  Constructor("parser-map-sibling257",4,x=>x["native"]!["other"]=Array(257),"CAMP_ARRAY_COUNT");
  Constructor("parser-map-nested257",4,x=>x["extra"]=new JsonObject{["native"]=new JsonObject{["nodes"]=Array(257)}},"CAMP_ARRAY_COUNT");
  Constructor("parser-map-lookalike257",4,x=>x["native.nodes"]=Array(257),"CAMP_ARRAY_COUNT");
  Constructor("parser-map-child257",4,x=>x["native"]!["nodes"]=new JsonArray(Array(257)),"CAMP_ARRAY_COUNT");
  Constructor("parser-authored257",0,x=>x["extra"]=Array(257),"CAMP_ARRAY_COUNT");
  Constructor("parser-authored129rows",0,x=>{var rows=x["samples"]!.AsArray();while(rows.Count<129){var row=rows[0]!.DeepClone();row["id"]="extra-"+rows.Count;rows.Add(row);}},"CAMP_DUPLICATE_ID");
  Constructor("parser-map-wronghash",4,x=>x["native"]!["nodes"]=Array(512),"CAMP_BINDING_HASH content/world/map.json",false);
  Constructor("parser-restored-production",4,_=>{},null);
  var method=_type.GetMethod("Read",BindingFlags.Static|BindingFlags.NonPublic)!;
  foreach(int size in new[]{256,257}){var error=Failure(()=>method.Invoke(null,new object[]{Encoding.UTF8.GetBytes(Array(size).ToJsonString())}));Check("parser-generic"+size,size==256?error is null:error is InvalidDataException&&Eq(error.Message,"CAMP_ARRAY_COUNT"),error?.ToString()??"accepted");}
 }
 private void ConstructorControls(){
  var mutations=new (string Id,string Code,Action<JsonNode> Mutate)[]{("food-price","CAMP_FOOD_BASELINE",x=>x["definitions"]!["foods"]![0]!["price"]=4),("repair-percent","CAMP_REPAIR_BASELINE",x=>x["definitions"]!["structures"]![4]!["repair"]=1),("negative-stock","CAMP_RANGE quantity",x=>x["samples"]![9]!["stock"]![0]!["quantity"]=-1),("too-many-workers","CAMP_RANGE workers",x=>x["samples"]![13]!["workers"]=4),("pending-tier","CAMP_TIER_DOMAIN",x=>x["samples"]![0]!["pendingTier"]=3),("duplicate-person","CAMP_DUPLICATE_ID",x=>x["samples"]![0]!["people"]![1]!["id"]=x["samples"]![0]!["people"]![0]!["id"]!.GetValue<string>()),("bad-job","CAMP_REFERENCE absent",x=>x["samples"]![0]!["people"]![0]!["role"]="absent"),("ready-excess","CAMP_SQUAD",x=>x["samples"]![25]!["ready"]=99),("job-price","CAMP_ROLE_PRICE",x=>x["definitions"]!["roles"]![5]!["price"]=9),("building-workers","CAMP_BUILDING_BASELINE",x=>x["definitions"]!["buildings"]![1]!["workers"]![0]=3),("day-sleeper","CAMP_PEOPLE_SAMPLE people.normal time survivor-02",x=>x["samples"]![0]!["people"]![1]!["activity"]="Sheltering"),("lost-selection","CAMP_PEOPLE_SAMPLE people.cash person survivor-04",x=>x["samples"]![2]!["person"]="survivor-04"),("missing-food","CAMP_SALE_ROSTER",x=>x["samples"]![9]!["stock"]!.AsArray().RemoveAt(3)),("building-health","CAMP_PEOPLE_SAMPLE building.damaged health",x=>x["samples"]![35]!["detail"]!["health"]=376),("bench-ninth","CAMP_PEOPLE_SAMPLE building.bench queue",x=>x["samples"]![37]!["detail"]!["queue"]!.AsArray().Add("IT-25")),("empty-site-store","CAMP_PEOPLE_SAMPLE building.not-built detail",x=>x["samples"]![32]!["detail"]!["wood"]=1)};
  foreach(var mutation in mutations){var inputs=_inputs.Select(x=>(byte[])x.Clone()).ToArray();var data=JsonNode.Parse(inputs[0])!;mutation.Mutate(data);inputs[0]=Encoding.UTF8.GetBytes(data.ToJsonString());var pack=JsonNode.Parse(_pack)!;pack["bindings"]![0]!["sha256"]=Digest(inputs[0]);var root=new Control();try{var error=Failure(()=>New(root,Encoding.UTF8.GetBytes(pack.ToJsonString()),inputs));Check("constructor-"+mutation.Id,error is InvalidDataException&&Eq(error.Message,mutation.Code)&&root.GetChildCount()==0,error?.Message??"accepted");}finally{root.Free();}}
  foreach(string mode in new[]{"hash","path"}){var pack=JsonNode.Parse(_pack)!;pack["bindings"]![0]![Eq(mode,"hash")?"sha256":"path"]=Eq(mode,"hash")?new string('0',64):"../camp.json";var root=new Control();try{var error=Failure(()=>New(root,Encoding.UTF8.GetBytes(pack.ToJsonString())));Check("independent-"+mode,error is InvalidDataException&&Eq(error.Message,"CAMP_BINDING_HASH content/ui/camp-panels.json")&&root.GetChildCount()==0,error?.Message??"accepted");}finally{root.Free();}}
  var restored=new Control();AddChild(restored);try{var positive=New(restored);try{Invoke(positive,"Open","people.normal");Check("restored-positive",restored.GetChildCount()==1&&restored.GetNode("Camp/CampContent/Jobs/JobRows").GetChildCount()==9&&!restored.HasNode("Camp/Scroll/Content/PeopleError"),restored.GetNode("Camp/CampContent/Jobs/JobRows").GetChildCount());}finally{Invoke(positive,"Close");}}finally{restored.Free();}
 }
}
`;
/** Gives the harness the expected tables of the People samples and of the building samples. */
function peopleHarness(data){
  const table=rows=>()=>Buffer.from(JSON.stringify(rows)).toString('base64');
  return HARNESS.replace('@PEOPLE_EXPECT@',table(peopleExpect(data))).replace('@BUILDING_EXPECT@',table(buildingExpect(data)));
}
async function camp(context){const before=sourceInputs();write(context.directory,'camp-inputs.json',before);const source=validateSource(document(ROOT,PACK),document(ROOT,DATA));const build=await runner.command(context,'camp-strict-build','dotnet',['build',inside(ROOT,'src/godot-game/KingdomZombies.slnx'),'--no-restore','--disable-build-servers','-p:UseSharedCompilation=false','-nodeReuse:false','-p:NuGetAudit=false','-v:q'],{env:isolated()});need(/0 Warning\(s\)[\s\S]*0 Error\(s\)/.test(build.stdout),'CAMP_CLEAN_BUILD');const tests=await compiled(context);const native=await require('./ui-inventory.cjs').native(context,{pack:PACK,paths:[...PATHS,...EXTRA],harness:peopleHarness(document(ROOT,DATA))});need(equal(before,sourceInputs()),'CAMP_SOURCE_DRIFT');return {source,compiled:tests,native,scope:'Source/compiled/native headless only; current hub adoption/policy23,producer31 and actual acceptance32/33 pending'};}
runner.registerCase('layouts.camp',{group:'layouts',title:'Distinct people stash-sale site-work and rally native layouts',importance:'High',rationale:'False money population or paid-work presentation misrepresents essential camp actions',needsGameWindow:false,runGroup:'G0',order:36,requirements:['ASSET-02','ASSET-04'],acceptance:['AC-10','AC-11','AC-19','AC-24'],setup:'Current creator-spec baselines, actual canonical definitions/theme/icons and internal compiled CampLayouts; no gameplay transactions',actions:['Authenticate exact bounded bindings and independent source values','Discover and run all actual compiled CampLayoutTests with zero skips','Project40 saved native states across five genuinely distinct compositions','Observe actual stash stock/proceeds, old completed capacity, fixed low/highHP repair quote and active paid progress','Observe distinct rally target/active/readiness/cash/recall reasons','Reject parent-rebound domain faults before native attachment; separate wrong hash/path and restored positive','Check synchronous thread, stale generation, detached/closed owner, replacement texture disposal and unaffected neighbor'],expected:'All source/compiled/native predicates pass; real input/readability/appearance and gameplay remain separate later evidence',reset:'Fresh authenticated headless process; replace owned tree per sample, revoke acceptance and free exact owned Controls/atlas views; preserve neighbor',evidence:['camp-inputs.json','camp-strict-build.command.json','camp-discovery.command.json','camp-compiled.command.json','inventory-engine.json','inventory-production-assemblies.json','inventory-native-observation.json','result.json']},camp);
Object.assign(module.exports,{PACK,DATA,PATHS,EXTRA,HARNESS,peopleExpect,buildingExpect,peopleHarness,sourceInputs,isolated,compiled,validateSource,camp});

const MAP_PACK='src/godot-game/content/packs/ui-map-warnings.json',MAP_DATA='src/godot-game/content/ui/map-spectator-warnings.json';
const MAP_PATHS=['content/ui/map-spectator-warnings.json','content/world/map.json','content/packs/ui-identity.json','assets/ui/InspectionTheme.tres','assets/ui/LiberationSans.ttf','assets/ui/PerfectDOSVGA437.ttf','assets/ui/Fallback.ttf','assets/common/donor-kit.png'];
const MAP_HARNESS=HARNESS.slice(0,HARNESS.indexOf(' private async Task Run(){')).replace('pack??_pack,inputs??_inputs}','pack??_pack,inputs??_inputs,true}')+String.raw`
 private async Task Run(){
  var alc=AssemblyLoadContext.GetLoadContext(GetType().Assembly)!;var core=alc.LoadFromAssemblyPath(ProjectSettings.GlobalizePath("res://subjects/KingdomZombies.Core.dll"));var game=alc.LoadFromAssemblyPath(ProjectSettings.GlobalizePath("res://subjects/KingdomZombies.dll"));_type=game.GetType("KingdomZombies.Inspection.CampLayouts",true)!;_gateway=game.GetType("KingdomZombies.Proofs.MainThreadGateway",true)!;
  Check("map-production-alc",AssemblyLoadContext.GetLoadContext(core)==alc&&AssemblyLoadContext.GetLoadContext(game)==alc&&_type.IsSealed&&!_type.IsPublic,game.FullName!);
  _pack=Read("content/packs/ui-map-warnings.json");using var pack=JsonDocument.Parse(_pack);_inputs=pack.RootElement.GetProperty("bindings").EnumerateArray().Select(x=>Read(x.GetProperty("path").GetString()!)).ToArray();using var data=JsonDocument.Parse(_inputs[0]);using var identity=JsonDocument.Parse(_inputs[2]);
  var root=new Control{Name="MapRoot",Size=new Vector2(1280,720)};var neighbor=new Control{Name="Neighbor"};AddChild(root);AddChild(neighbor);var subject=New(root);var other=New(neighbor);
  try{
   Invoke(other,"Open","map.minimap");
   foreach(var state in data.RootElement.GetProperty("samples").EnumerateArray()){
    string id=state.GetProperty("id").GetString()!;Invoke(subject,"Open",id);await Frames();Observe(root,state,data.RootElement.GetProperty("definitions"),identity.RootElement,"original");
    Check(id+"-neighbor",neighbor.GetChildCount()==4,neighbor.GetChildCount());
   }
   foreach(string mode in new[]{"definitions","events","both"}){
    var mutated=JsonNode.Parse(_inputs[0])!;
    if(!Eq(mode,"events"))foreach(string key in new[]{"portals","players","defenses","notifications"})Reverse(mutated["definitions"]![key]!.AsArray());
    if(!Eq(mode,"definitions"))foreach(var sample in mutated["samples"]!.AsArray())foreach(string key in new[]{"portals","players","defenses","notifications"})Reverse(sample![key]!.AsArray());
    var inputs=_inputs.Select(x=>(byte[])x.Clone()).ToArray();inputs[0]=Encoding.UTF8.GetBytes(mutated.ToJsonString());var changedPack=JsonNode.Parse(_pack)!;changedPack["bindings"]![0]!["sha256"]=Digest(inputs[0]);var reorderedRoot=new Control();AddChild(reorderedRoot);var reordered=New(reorderedRoot,Encoding.UTF8.GetBytes(changedPack.ToJsonString()),inputs);
    try{foreach(string id in new[]{"map.minimap","fixture.overflow"}){Invoke(reordered,"Open",id);await Frames();var expected=data.RootElement.GetProperty("samples").EnumerateArray().Single(x=>Eq(x.GetProperty("id").GetString(),id));Observe(reorderedRoot,expected,data.RootElement.GetProperty("definitions"),identity.RootElement,"H23-"+mode);}}finally{Invoke(reordered,"Close");reorderedRoot.Free();}
   }
   Invoke(subject,"Open","map.minimap");await Frames();root.GetNode<Button>("Map/Scroll/Content/Next").EmitSignal(Button.SignalName.Pressed);await Frames();Check("follow-next-working",Label(root,"Map/Scroll/Content/Follow").Contains("P2 · Jérôme",StringComparison.Ordinal),Label(root,"Map/Scroll/Content/Follow"));root.GetNode<Button>("Map/Scroll/Content/Previous").EmitSignal(Button.SignalName.Pressed);await Frames();Check("follow-previous-working",Label(root,"Map/Scroll/Content/Follow").Contains("P1 · Élodie",StringComparison.Ordinal),Label(root,"Map/Scroll/Content/Follow"));
   root.GetNode<OptionButton>("InspectionControls/State").EmitSignal(OptionButton.SignalName.ItemSelected,1L);await Frames();Check("fixture-state-selector-working",Eq(root.GetNode("Map").GetMeta("resource_id").AsString(),"fixture.empty"),root.GetNode("Map").GetMeta("resource_id").AsString());
   Invoke(subject,"Open","map.minimap");root.GetNode<Button>("Map/Scroll/Content/Next").EmitSignal(Button.SignalName.Pressed);Invoke(subject,"Open","map.expanded");await Frames();Check("map-obsolete-deferred-rejected",Eq(root.GetNode("Map").GetMeta("resource_id").AsString(),"map.expanded")&&Label(root,"Map/Scroll/Content/Follow").Contains("P1 · Élodie",StringComparison.Ordinal),root.GetNode("Map").GetMeta("resource_id").AsString());
   var retiredRoot=new Control();AddChild(retiredRoot);var retired=New(retiredRoot);try{Invoke(retired,"Open","map.minimap");retiredRoot.GetNode<OptionButton>("InspectionControls/State").EmitSignal(OptionButton.SignalName.ItemSelected,1L);Invoke(retired,"Close");await Frames();Check("map-closed-deferred-rejected",retiredRoot.GetChildCount()==0,retiredRoot.GetChildCount());}finally{Invoke(retired,"Close");retiredRoot.Free();}
   MapConstructorControls();
   Invoke(subject,"Open","map.minimap");var before=root.GetNode("Map");var warning=root.GetNode("Warnings");var snapshot=Encoding.UTF8.GetBytes(data.RootElement.GetProperty("samples")[0].GetRawText());
   var invalidState=JsonNode.Parse(snapshot)!;invalidState["succession"]="";var invalidSnapshot=Failure(()=>Invoke(subject,"Project",Encoding.UTF8.GetBytes(invalidState.ToJsonString()),10000L));Check("map-invalid-snapshot-before-retirement",invalidSnapshot is InvalidDataException&&Eq(invalidSnapshot.Message,"CAMP_TEXT succession")&&ReferenceEquals(before,root.GetNode("Map"))&&ReferenceEquals(warning,root.GetNode("Warnings")),invalidSnapshot?.Message??"accepted");
   var stale=Failure(()=>Invoke(subject,"Project",snapshot,1L));Check("map-stale-generation",stale is InvalidOperationException&&Eq(stale.Message,"CAMP_NOT_ACTIVE")&&ReferenceEquals(before,root.GetNode("Map")),stale?.Message??"accepted");
   var wrongThread=await Task.Run(()=>Failure(()=>Invoke(subject,"Open","map.minimap")));Check("map-wrong-thread",wrongThread is InvalidOperationException&&Eq(wrongThread.Message,"THREAD_ACCESS"),wrongThread?.Message??"accepted");
   Invoke(subject,"Open","map.expanded");Check("map-replaced-disposed",!GodotObject.IsInstanceValid(before)&&!GodotObject.IsInstanceValid(warning),"actual owned controls and warnings retired");Invoke(subject,"Close");var closed=Failure(()=>Invoke(subject,"Open","map.minimap"));Check("map-close-fence",closed is InvalidOperationException&&Eq(closed.Message,"CAMP_NOT_ACTIVE")&&root.GetChildCount()==0&&neighbor.GetChildCount()==4,closed?.Message??"accepted");
  }finally{Invoke(subject,"Close");Invoke(other,"Close");root.Free();neighbor.Free();}
 }
 private async Task Frames(){await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
 private static void Reverse(JsonArray array){var values=array.Select(x=>x!.DeepClone()).Reverse().ToArray();array.Clear();foreach(var value in values)array.Add(value);}
 private void Observe(Control root,JsonElement state,JsonElement definitions,JsonElement identity,string prefix){
  string id=prefix+"-"+state.GetProperty("id").GetString();var panel=root.GetNode<Control>("Map");var content=panel.GetNode("Scroll/Content");
  Check(id+"-theme",Eq(panel.Theme.ResourcePath,"res://assets/ui/InspectionTheme.tres"),panel.Theme.ResourcePath);Check(id+"-status",Eq(Label(content,"Status"),state.GetProperty("reason").GetString()),Label(content,"Status"));
  Check(id+"-independent-scroll",panel.Position.Y==240&&panel.GetNode<ScrollContainer>("Scroll").HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled&&root.GetNode<Control>("InspectionControls").Position.Y==192&&!panel.IsAncestorOf(root.GetNode("InspectionControls")),panel.Position.ToString());
  var terrain=content.GetNode<Control>("Terrain");Check(id+"-mode",terrain.ClipContents&&terrain.CustomMinimumSize.Y==(Eq(state.GetProperty("mode").GetString(),"expanded")?140:64),terrain.CustomMinimumSize.ToString());int from=state.GetProperty("exploredFrom").GetInt32(),to=state.GetProperty("exploredTo").GetInt32();Check(id+"-shared-reveal",Math.Abs(terrain.GetNode<Control>("SharedExplored").Size.X-(to-from)*1000/640f)<0.01&&Label(content,"Legend").Contains("Shared explored "+from+" to "+to,StringComparison.Ordinal),Label(content,"Legend"));Check(id+"-camp-border",Label(content,"Border").Contains("−60 to60",StringComparison.Ordinal),Label(content,"Border"));
  foreach(string key in new[]{"portals","defenses","players"}){
   var events=state.GetProperty(key).EnumerateArray().Where(x=>!Eq(key,"portals")||x.GetProperty("known").GetBoolean()).ToArray();var actual=content.GetNode(key).GetChildren().OfType<Label>().ToArray();Check(id+"-"+key+"-count",actual.Length==events.Length,actual.Length);
   foreach(var row in events){string resource=row.GetProperty("id").GetString()!;var label=actual.Single(x=>Eq(x.GetMeta("resource_id").AsString(),resource));Check(id+"-"+resource+"-visible",label.IsVisibleInTree()&&label.AutowrapMode==TextServer.AutowrapMode.WordSmart&&label.FocusMode==Control.FocusModeEnum.All,label.Text);var marker=terrain.GetChildren().OfType<Control>().Single(x=>x.HasMeta("resource_id")&&Eq(x.GetMeta("resource_id").AsString(),resource));int x=Eq(key,"portals")?definitions.GetProperty(key).EnumerateArray().Single(v=>Eq(v.GetProperty("id").GetString(),resource)).GetProperty("x").GetInt32():row.GetProperty("x").GetInt32();Check(id+"-"+resource+"-position",Math.Abs(marker.Position.X-(x+320)*1000/640f)<0.01,marker.Position.X);
    if(!Eq(key,"portals"))Check(id+"-"+resource+"-quantity",label.Text.EndsWith("Quantity "+row.GetProperty("quantity"),StringComparison.Ordinal),label.Text);
    else Check(id+"-"+resource+"-state",label.Text.Contains(row.GetProperty("state").GetString()!,StringComparison.Ordinal),label.Text);
    if(Eq(key,"players")){var canonical=identity.GetProperty("players").EnumerateArray().Single(v=>Eq(v.GetProperty("id").GetString(),resource));foreach(string field in new[]{"number","name","shape"})Check(id+"-"+resource+"-"+field,label.Text.Contains(canonical.GetProperty(field).GetString()!,StringComparison.Ordinal),label.Text);int points=Eq(resource,"player-1")?4:Eq(resource,"player-2")?3:Eq(resource,"player-3")?4:12;Check(id+"-"+resource+"-canonical-shape",marker.GetNode<Polygon2D>("Shape").Polygon.Length==points&&marker.GetNode<Polygon2D>("Shape").Color==Color.FromHtml(canonical.GetProperty("color").GetString()!),marker.GetNode<Polygon2D>("Shape").Polygon.Length);}
   }
  }
  foreach(var hidden in state.GetProperty("portals").EnumerateArray().Where(x=>!x.GetProperty("known").GetBoolean())){string resource=hidden.GetProperty("id").GetString()!;Check(id+"-hidden-"+resource,Nodes(root).All(x=>(!x.HasMeta("resource_id")||!Eq(x.GetMeta("resource_id").AsString(),resource))&&(x is not Label l||!l.Text.Contains(resource,StringComparison.Ordinal))&&(x is not Control c||!c.TooltipText.Contains(resource,StringComparison.Ordinal))),"omitted across all layers text focus and tooltip");}
  bool eligible=state.GetProperty("eligible").GetBoolean();Check(id+"-spectator-ownership",content.GetNode<Button>("Ownership").Disabled&&content.GetNode<Button>("Ownership").FocusMode==Control.FocusModeEnum.None&&content.GetNode<Button>("Request").Disabled==!eligible,Label(content,"OwnershipReason"));Check(id+"-spectator-reason",Eq(Label(content,"RequestReason"),eligible?"Request an eligible survivor":"No eligible survivor; request waits without ownership actions."),Label(content,"RequestReason"));Check(id+"-succession",Eq(Label(content,"Transfer"),state.GetProperty("succession").GetString()),Label(content,"Transfer"));
  var layer=root.GetNode<Control>("Warnings");Check(id+"-warning-layer",layer.ZIndex==6&&layer.MouseFilter==Control.MouseFilterEnum.Ignore&&panel.ZIndex==0&&root.GetNode<Control>("OrdinaryPanel").ZIndex==5&&Label(root,"OrdinaryPanel/Context").StartsWith(state.GetProperty("ordinaryPanel").GetString()!,StringComparison.Ordinal),layer.ZIndex);var warnings=root.GetNode("Warnings/WarningScroll/Messages").GetChildren().OfType<Label>().ToArray();Check(id+"-warning-count",warnings.Length==state.GetProperty("notifications").GetArrayLength(),warnings.Length);
  foreach(var notification in state.GetProperty("notifications").EnumerateArray()){string resource=notification.GetProperty("id").GetString()!;string full=definitions.GetProperty("notifications").EnumerateArray().Single(x=>Eq(x.GetProperty("id").GetString(),resource)).GetProperty("text").GetString()!;var label=warnings.Single(x=>Eq(x.GetMeta("resource_id").AsString(),resource));Check(id+"-warning-"+resource,Eq(label.Text,full+(state.GetProperty("muted").GetBoolean()?" · Sound muted":""))&&label.AutowrapMode==TextServer.AutowrapMode.WordSmart&&label.MouseFilter==Control.MouseFilterEnum.Ignore&&label.FocusMode==Control.FocusModeEnum.None,label.Text);}
  string fixture=state.GetProperty("fixture").GetString()!;Check(id+"-fixture-"+fixture,Label(root,"InspectionControls/Fixture").Contains(fixture,StringComparison.Ordinal),fixture);
  if(Eq(fixture,"overflow"))Check(id+"-overflow-scroll",root.GetNode<ScrollContainer>("Warnings/WarningScroll").GetVScrollBar().MaxValue>176&&panel.GetNode<ScrollContainer>("Scroll").GetVScrollBar().MaxValue>456,"both actual local scroll ranges exceed viewport");
  if(Eq(fixture,"empty"))Check(id+"-empty",content.GetNode("players").GetChildCount()==0&&content.GetNode("portals").GetChildCount()==0&&Label(content,"Status").Contains("zero known",StringComparison.Ordinal),0);
  if(Eq(fixture,"long-text"))Check(id+"-long-text",Label(content,"Status").Length>500&&content.GetNode<Label>("Status").GetLineCount()>1,content.GetNode<Label>("Status").GetLineCount());
 }
 private void MapConstructorControls(){
  var mutations=new (string Id,string Code,Action<JsonNode> Change)[]{("identity","CAMP_MAP_IDENTITY",x=>x["definitions"]!["players"]![0]!["shape"]="cross"),("position","CAMP_MAP_POSITION",x=>x["definitions"]!["portals"]![0]!["x"]=0),("duplicate","CAMP_DUPLICATE_ID",x=>x["samples"]![0]!["players"]![1]!["id"]="player-1"),("quantity","CAMP_RANGE quantity",x=>x["samples"]![0]!["defenses"]![0]!["quantity"]=-1),("unknown-event","CAMP_REFERENCE absent",x=>x["samples"]![0]!["notifications"]![0]!["id"]="absent"),("bad-exploration","CAMP_MAP_EXPLORED",x=>x["samples"]![0]!["exploredFrom"]=200)};
  foreach(var mutation in mutations){var data=JsonNode.Parse(_inputs[0])!;mutation.Change(data);var inputs=_inputs.Select(x=>(byte[])x.Clone()).ToArray();inputs[0]=Encoding.UTF8.GetBytes(data.ToJsonString());var pack=JsonNode.Parse(_pack)!;pack["bindings"]![0]!["sha256"]=Digest(inputs[0]);var root=new Control();try{var error=Failure(()=>New(root,Encoding.UTF8.GetBytes(pack.ToJsonString()),inputs));Check("map-rebound-"+mutation.Id,error is InvalidDataException&&Eq(error.Message,mutation.Code)&&root.GetChildCount()==0,error?.Message??"accepted");}finally{root.Free();}}
  var invalid=JsonNode.Parse(_pack)!;invalid["bindings"]![0]!["sha256"]=new string('0',64);var invalidRoot=new Control();try{var error=Failure(()=>New(invalidRoot,Encoding.UTF8.GetBytes(invalid.ToJsonString())));Check("map-independent-wronghash",error is InvalidDataException&&Eq(error.Message,"CAMP_BINDING_HASH content/ui/map-spectator-warnings.json"),error?.Message??"accepted");}finally{invalidRoot.Free();}
  var restored=new Control();AddChild(restored);try{var subject=New(restored);try{Invoke(subject,"Open","map.minimap");Check("map-restored-positive",restored.GetChildCount()==4,restored.GetChildCount());}finally{Invoke(subject,"Close");}}finally{restored.Free();}
 }
}
`;
async function mapWarnings(context){
 const fingerprint=()=>[...sourceInputs(),...[MAP_PACK,MAP_DATA].map(file=>({file,sha256:hash(bytes(ROOT,file))}))];const before=fingerprint();write(context.directory,'map-warning-inputs.json',before);const pack=document(ROOT,MAP_PACK),data=document(ROOT,MAP_DATA);
 need(pack.id==='ui-map-warnings'&&pack.sampleDataOnly===true&&pack.gameplayTransactions===false&&pack.visualReview===null&&equal(pack.completedObligations,[])&&equal(pack.obligations,['UI-20','UI-21','UI-26']),'MAP_SCOPE');need(equal(pack.bindings.map(x=>x.path),MAP_PATHS),'MAP_PATHS');for(const binding of pack.bindings)need(hash(bytes(ROOT,'src/godot-game/'+binding.path))===binding.sha256,'MAP_HASH',binding.path);
 need(data.samples.length===35&&new Set(data.samples.map(x=>x.id)).size===35&&data.heldout.id==='heldout.H23','MAP_SAMPLES');const fixtureNames=['empty','loading','error','populated','partial','overflow','long-text'];need(equal(Object.keys(data.backstops),fixtureNames.map(x=>'UIH.UI-FIXTURE-PREVIEW.'+x)),'MAP_BACKSTOPS');for(const name of fixtureNames)need(data.samples.some(x=>x.id===data.backstops['UIH.UI-FIXTURE-PREVIEW.'+name]&&x.fixture===name),'MAP_BACKSTOP_STATE',name);
 need(equal(data.definitions.players,document(ROOT,'src/godot-game/content/packs/ui-identity.json').players),'MAP_CANONICAL_IDENTITIES');const notificationIds=['nightfall','retaliation','damage','portal','order','cash','equipment','inventory','target','save','connection'];need(equal(data.definitions.notifications.map(x=>x.id),notificationIds),'MAP_NOTIFICATIONS');for(const id of notificationIds)for(const muted of [false,true])need(data.samples.some(x=>x.id==='warning.'+id+(muted?'.muted':'.audible')&&x.muted===muted&&x.notifications.length===1&&x.notifications[0].id===id),'MAP_WARNING_SAMPLE',id);
 const build=await runner.command(context,'map-warning-strict-build','dotnet',['build',inside(ROOT,'src/godot-game/KingdomZombies.slnx'),'--no-restore','--disable-build-servers','-p:UseSharedCompilation=false','-nodeReuse:false','-p:NuGetAudit=false','-v:q'],{env:isolated()});need(/0 Warning\(s\)[\s\S]*0 Error\(s\)/.test(build.stdout),'MAP_CLEAN_BUILD');const tests=await compiled(context),native=await require('./ui-inventory.cjs').native(context,{pack:MAP_PACK,paths:MAP_PATHS,harness:MAP_HARNESS});need(equal(before,fingerprint()),'MAP_SOURCE_DRIFT');return {samples:35,compiled:tests,native,H23:['independent-definitions','independent-events','both'],backstops:Object.keys(data.backstops),scope:'Source/compiled/native headless only; actual appearance/input/readability and full-hub acceptance remain04-23/32/33'};
}
runner.registerCase('layouts.map-warnings',{group:'layouts',title:'Shared explored map spectator succession and panel-independent muted warnings',importance:'Critical',rationale:'Unexplored information leaks hidden warnings or false ownership misrepresent current shared state',needsGameWindow:false,runGroup:'G0',order:37,requirements:['ASSET-02','ASSET-04'],acceptance:['AC-10','AC-11','AC-13','AC-19','AC-24'],setup:'Exact source-bound map and canonical four-player identities, packaged theme and actual internal CampLayouts; inspection only',actions:['Authenticate exact pack dependencies and all35 source examples','Execute all7 real compiled behavior tests with zero skips','Project shared minimap/expanded mask known active/destroyed portals defenses and canonical numbered named shaped colored players','Prove unknown portals absent from every native layer text tooltip and focus tree','Observe all11 notifications audible and muted with full text above ordinary panels','Independently reverse all definitions and events and then both under H23, retaining IDs quantities layers and identity','Individually execute all7 UI-FIXTURE-PREVIEW backstops with controls outside viewport','Activate native follow Previous/Next and fixture selector; reject rebound bad definitions/events plus stale thread and closed owners'],expected:'All current source/compiled/native observations pass without appearance gameplay ownership or actual32/33 acceptance credit',backstops:[{id:'H23',observation:'independent-definitions-events-and-both-native',renderedCheckpoint:'map-warnings-H23'},...['empty','loading','error','populated','partial','overflow','long-text'].map(name=>({id:'UIH.UI-FIXTURE-PREVIEW.'+name,observation:'individually-authored-and-native-observed',renderedCheckpoint:'fixture-preview-'+name}))],reset:'Fresh authenticated owned headless process; replace exact Controls per sample; revoke acceptance before teardown; preserve neighbor',evidence:['map-warning-inputs.json','map-warning-strict-build.command.json','camp-discovery.command.json','camp-compiled.command.json','inventory-native-observation.json','result.json']},mapWarnings);
Object.assign(module.exports,{MAP_PACK,MAP_DATA,MAP_PATHS,MAP_HARNESS,mapWarnings});

'use strict';
// The building samples of the camp document (surface "building"): their numbers against the game config, and the texts
// that the real site panel, the real Main building tab and the real alarm sign must show for each of them. This is a
// second reading of the rules of the host and the client, from the sample and the config alone. The case layouts.camp
// compares it with the real controls, so a rule that changes in the game must change here too, on purpose.
const equal=require('node:util').isDeepStrictEqual;
const {ROOT,document,need}=require('./content.cjs');
const CONFIG='src/godot-game/content/config/';
/** The config files that this module reads; the case binds them as inputs. */
const FILES=['buildings','structures','food-wildlife','combat'].map(name=>CONFIG+name+'.json');
const BUILDINGS=['not-built','being-built','night','damaged','destroyed','bench','main','alarm'].map(x=>'building.'+x);
const MOST_WORKERS=3; // The workers that can build one site at the same time.

const load=()=>Object.fromEntries(FILES.map(file=>[file.slice(CONFIG.length,-5),document(ROOT,file)]));
const levels=(tiers,kind)=>tiers.filter(x=>x.kind===kind).sort((a,b)=>a.tier-b.tier);
/** Gives the shown building: its definition, its row in the sample and its state by the word of the host. */
function shown(sample){
  const now=sample.buildings.find(x=>x.id===sample.site),main=sample.site==='main';
  const state=main||now?.standing?'Completed':!now?'Unbuilt':now.tier===0?'Frame':'Destroyed';
  return {main,now,state,tier:main?sample.completedTier:now?.tier??0,ordered:state==='Frame'||main&&sample.pendingTier>0};
}

/** Compares the foods and the numbers of the buildings in the definitions with the game config. */
function validateNumbers(definitions,config){
  need(equal(definitions.foods,config['food-wildlife'].food.map(x=>({id:x.itemRef,label:x.name,price:x.salePrice}))),'CAMP_FOOD_CONFIG');
  for(const row of definitions.buildings){
    const tiers=levels(config.buildings.tiers,row.id),of=key=>tiers.map(x=>x[key]);
    need(equal([row.health,row.price,row.repair,row.work],['maximumHealth','price','repairFee','workerSeconds'].map(of))
      &&equal(of('rebuildPrice'),row.price)&&equal(of('rebuildWorkerSeconds'),row.work)
      &&equal(row.wood??tiers.map(()=>undefined),of('woodStore')),'CAMP_BUILDING_CONFIG',row.id);
  }
  const bench=definitions.buildings.find(x=>x.id==='workshop'),made=config.buildings.workshop;
  need(bench.queue===made.queueLimit&&equal(bench.recipes,made.recipes.map(x=>x.product)),'CAMP_BENCH_CONFIG');
  const main=definitions.structures.filter(x=>x.kind==='main').map(x=>[x.id,x.health,x.price,x.repair,x.work]);
  need(equal(main,levels(config.structures.tiers,'main').map(x=>[x.structureId,x.maximumHealth,x.price,x.repairFee,x.workerSeconds])),'CAMP_MAIN_CONFIG');
}

/** Checks the numbers of the config, the list of the building samples and the state of each shown building. */
function validateBuildings(data){
  const config=load(),{definitions,samples}=data,list=samples.filter(x=>x.surface==='building');
  validateNumbers(definitions,config);
  need(equal(samples.slice(-BUILDINGS.length).map(x=>x.id),BUILDINGS)&&list.length===BUILDINGS.length,'CAMP_BUILDING_ROSTER');
  for(const key of ['name','description'])need(new Set(list.map(x=>x[key])).size===list.length&&list.every(x=>x[key].length>0),'CAMP_BUILDING_WORDS',key);
  for(const sample of list){
    const {main,state,tier,now}=shown(sample),detail=sample.detail;
    const level=levels(main?config.structures.tiers:config.buildings.tiers,main?'main':sample.site)[Math.max(tier,1)-1];
    if(state==='Completed')need(detail.health>0&&detail.health<=level.maximumHealth,'CAMP_BUILDING_HEALTH',sample.id);
    if(state==='Frame')need(detail.health===level.maximumHealth*config.structures.construction.unfinishedHealthFraction,'CAMP_BUILDING_FRAME',sample.id);
    if(sample.site!=='workshop'||state!=='Completed')continue;
    // A master who has no room lacks the wood of the next product or stands before a full shelf; else he would work.
    const recipe=id=>config.buildings.workshop.recipes.find(x=>x.product===id);
    const finished=detail.products.reduce((sum,x)=>sum+Math.ceil(x.quantity/recipe(x.id).quantity),0);
    need(detail.wood<=level.woodStore&&finished<=level.productStore,'CAMP_BENCH_STORE',sample.id);
    need(now.waiting!=='Room'||finished===level.productStore||detail.wood<recipe(detail.queue[0]).wood&&detail.stashWood>0,'CAMP_BENCH_WAIT',sample.id);
  }
  return list.length;
}

/** Gives the purchases that the host offers at the shown building, in the order of the client. */
function offers(sample,tiers){
  const {main,state,tier}=shown(sample),money=sample.personalCash,rows=[];
  const add=(kind,level,price,blocked)=>rows.push({kind,level,price,status:main&&sample.pendingTier>0?'order'
    :!main&&level>sample.completedTier?'tier':blocked??(money<price?'money':'accepted')});
  if(state==='Unbuilt')add('build',1,tiers[0].price);
  if(state==='Destroyed')add('rebuild',tier,tiers[tier-1].rebuildPrice);
  if(state==='Completed'){
    if(tier<tiers.length){if(!(main&&sample.pendingTier>0))add('upgrade',tier+1,tiers[tier].price);}
    else if(tiers.length>1)rows.push({kind:'upgrade',price:null,status:'highest'});
    add('repair',0,tiers[tier-1].repairFee,sample.detail.health>=tiers[tier-1].maximumHealth?'full':undefined);
  }
  return rows;
}

/** Words the purchases: the text and the state of every button, its note, and the line without a button. */
function orderRows(sample,tiers,text,add,names){
  const {main,state,tier,ordered}=shown(sample),money=sample.personalCash,rows=offers(sample,tiers);
  const nothing=!ordered&&state==='Completed'&&tier===tiers.length&&rows.every(x=>['full','highest'].includes(x.status));
  for(const kind of ['build','upgrade','repair','rebuild']){
    const row=nothing?undefined:rows.find(x=>x.kind===kind),button=names.order+kind,note=names.note+kind;
    if(!row){add(button,'gone',true);continue;}
    const price=row.price,label={build:()=>text('camp.order.build',{structure:text('camp.structure.'+sample.site),price}),
      upgrade:()=>text('camp.order.upgrade',{tier:row.level,price}),repair:()=>text('camp.order.repair',{fee:price}),
      rebuild:()=>text('camp.order.rebuild',{tier:row.level,price})}[kind];
    const reason={accepted:()=>({build:()=>null,upgrade:()=>text('camp.explain.upgrade',{old:tier}),repair:()=>text('camp.explain.repair'),
      rebuild:()=>text('camp.explain.rebuild.building',{tier:row.level})})[kind](),
    money:()=>text('camp.money.need.stash',{price,money}),tier:()=>text('camp.blocked.main-tier',{tier:row.level}),
    order:()=>text('camp.blocked.order'),full:()=>text('camp.blocked.full-health'),highest:()=>null}[row.status]();
    add(button,'shows',price===null?text('camp.blocked.highest-tier'):label());
    add(button,'off',row.status!=='accepted');
    if(reason===null&&!main)add(note,'gone',true);else add(note,'shows',reason??'');
  }
  const empty=nothing?text('camp.orders.none'):ordered&&rows.length===0?text('camp.blocked.order'):null;
  if(empty===null&&!main)add(names.empty,'gone',true);else add(names.empty,'shows',empty??'');
}

/** Words the paid work of the shown building. */
function workRows(sample,tiers,text,add,names){
  const {main,ordered}=shown(sample),site=main?'main':tiers.site,done=sample.detail.work;
  if(!ordered){
    if(main)add(names.line,'shows',text('camp.work.none'));else add(names.line,'gone',true);
    for(const name of [names.workers,names.waiting])add(name,'gone',true);
    return;
  }
  const tier=main?sample.pendingTier:1,total=tiers[tier-1].workerSeconds;
  const workers=sample.people.filter(x=>x.activity==='Building'&&x.target===site).length;
  add(names.line,'shows',main?text('camp.work.upgrade',{tier,done,total}):text('camp.work.construction',{done,total}));
  add(names.workers,'shows',text('camp.site.workers',{workers,maxWorkers:MOST_WORKERS}));
  need(workers>0||sample.alarm||sample.time==='night','CAMP_BUILDING_WAIT',sample.id);
  if(workers>0)add(names.waiting,'gone',true);else add(names.waiting,'shows',text(sample.alarm?'camp.wait.alarm':'camp.wait.night'));
}

/** Words the bench of the workshop: the state, the counts, the queue, the products with their fact and the shelf. */
function benchRows(sample,config,text,add){
  const detail=sample.detail,facts=config.buildings.workshop,wood=levels(config.buildings.tiers,'workshop')[0].woodStore;
  const name=id=>text('item.'+id+'.name'),recipe=id=>facts.recipes.find(x=>x.product===id),full=detail.queue.length===facts.queueLimit;
  need(sample.buildings.find(x=>x.id==='workshop').waiting==='Room','CAMP_BENCH_EXPECT',sample.id);
  add('BenchState','shows',text('camp.workshop.no-room'));
  add('BenchQueue','shows',text(full?'camp.workshop.queue.full':'camp.workshop.queue',{count:detail.queue.length,limit:facts.queueLimit}));
  add('BenchWood','shows',text('camp.site.store',{count:detail.wood,limit:wood}));
  add('BenchStash','shows',text('camp.workshop.stash-wood',{stock:detail.stashWood}));
  add('BenchDetail','shows',text(full?'camp.workshop.queue-full':'camp.workshop.hint'));
  for(let place=0;place<facts.queueLimit;place++){
    const product=detail.queue[place];add('Queue_'+place,'off',product===undefined);
    add('Queue_'+place,'tip',product?text('camp.workshop.take',{count:recipe(product).quantity,name:name(product)}):text('camp.workshop.slot.empty'));
  }
  for(const {product,quantity,wood:cost} of facts.recipes){
    // The first line of the item details: the damage of a weapon, the stamina that a stop costs for a shield.
    const of=table=>config.combat[table].find(x=>x.itemRef===product),values={count:quantity,name:name(product),wood:cost};
    const fact=of('attacks')?'Damage '+of('attacks').damage:of('shields')?'Stamina '+of('shields').staminaCost+' per block':null;
    const make=fact===null?text('camp.workshop.add',values):text('camp.workshop.add.fact',{...values,fact});
    // The caption and the title; the three letters of a missing picture would be a third line.
    add('Craft_'+product,'shows',text('camp.workshop.tile.wood',{wood:cost})+'\n'+name(product));
    add('Craft_'+product,'off',full);
    add('Craft_'+product,'tip',full?make+'\n'+text('camp.workshop.queue-full'):make);
    const ready=detail.products.find(x=>x.id===product)?.quantity;
    add('Ready_'+product,'shows',ready?text('camp.workshop.shelf.count',{count:ready}):'');
  }
}

/** Words what a camp building is, what happens in it and its numbers. */
function siteLines(definitions,sample,tiers,text){
  const {now,state,tier}=shown(sample),site=sample.site,id=definitions.buildings.find(x=>x.id===site).site;
  const at=activity=>sample.people.filter(x=>x.activity===activity&&x.target===id).length,night=sample.time==='night';
  const gives=level=>site==='barracks'?text('camp.barracks.gives',{tier:level.tier,places:level.places})
    :site==='sawmill'?text('camp.sawmill.gives',{tier:level.tier,workers:level.workers,limit:level.woodStore})
      :text('camp.workshop.gives',{workers:level.workers,limit:definitions.buildings.find(x=>x.id===site).queue});
  let line=null,lines=[];
  if(state==='Frame')line='camp.site.frame.building';
  if(state==='Destroyed')line='camp.blocked.destroyed';
  if(state!=='Completed'){
    if(state==='Destroyed'&&site!=='barracks')lines.push(text('camp.'+site+'.lost'));
    lines.push(text('camp.'+site+'.about'),gives(tiers[Math.max(tier,1)-1]));
  }else if(site==='barracks'){
    const inside=at('Sheltering');need(night&&inside>0&&!sample.alarm,'CAMP_BUILDING_STATE',sample.id);
    line='camp.barracks.night';lines=[text('camp.site.places',{places:tiers[tier-1].places}),text('camp.site.inside',{count:inside})];
  }else if(site==='sawmill'){
    const inside=at('Sawing'),workers=sample.people.filter(x=>x.role==='lumberjack').length;
    need(inside>0&&!now.waiting,'CAMP_BUILDING_STATE',sample.id);line='camp.sawmill.working';
    lines=[text('camp.site.lumberjacks',{workers,maxWorkers:tiers[tier-1].workers}),text('camp.site.inside',{count:inside}),
      text('camp.site.store',{count:sample.detail.wood,limit:tiers[tier-1].woodStore})];
  }
  if(state==='Completed'&&tier<tiers.length)lines.push(gives(tiers[tier]));
  return {line:line&&text(line),lines};
}

/** Gives the expected rows of a sample that shows the site panel. */
function panelRows(definitions,config,sample,text,add){
  const {state,tier}=shown(sample),site=sample.site,tiers=levels(config.buildings.tiers,site);
  tiers.site=definitions.buildings.find(x=>x.id===site).site;
  const {line,lines}=siteLines(definitions,sample,tiers,text),maybe=(name,value)=>value?add(name,'shows',value):add(name,'gone',true);
  add('CloseSite','shows',text('camp.site.close'));
  maybe('SiteTier',['Completed','Destroyed'].includes(state)&&tiers.length>1&&text('camp.site.status.building',{structure:text('camp.structure.'+site),tier}));
  maybe('SiteState',line);
  maybe('SiteHealth',state!=='Unbuilt'&&text('camp.site.health',{current:sample.detail.health??0,maximum:tiers[Math.max(tier,1)-1].maximumHealth}));
  lines.forEach((value,index)=>add('SiteBenefit_'+index,'shows',value));add('SiteBenefit_'+lines.length,'gone',true);
  if(site==='workshop'&&state==='Completed')benchRows(sample,config,text,add);else add('BenchState','gone',true);
  workRows(sample,tiers,text,add,{line:'WorkLine',workers:'WorkWorkers',waiting:'WorkWaiting'});
  orderRows(sample,tiers,text,add,{order:'Order_camp-',note:'OrderNote_camp-',empty:'OrdersEmpty'});
  add('SiteFeedback','shows','');
}

/** Gives the expected rows of a sample that shows the Main building tab, and the sign of the HUD with an alarm. */
function mainRows(definitions,config,sample,text,add){
  const tiers=levels(config.structures.tiers,'main'),tier=sample.completedTier;
  const inside=sample.people.filter(x=>x.activity==='Sheltering'&&x.target==='main').length;
  add('MainTier','shows',text('camp.site.status',{structure:text('camp.structure.main'),tier,tierName:text('structure.main-'+tier+'.name')}));
  add('MainHealth','shows',text('camp.site.health',{current:sample.detail.health,maximum:tiers[tier-1].maximumHealth}));
  add('MainBenefit_0','shows',text('camp.site.places',{places:definitions.places[tier-1]}));
  add('MainBenefit_1','shows',text('camp.site.inside',{count:inside}));
  add('MainBenefit_2','shows',text('camp.site.stash-pages'));
  add('MainBell','shows',text(sample.alarm?'camp.bell.on':'camp.bell.ring'));add('MainBell','off',sample.alarm);
  add('MainBellState','shows',text(sample.alarm?'camp.bell.state.alarm':'camp.bell.state.calm'));
  workRows(sample,tiers,text,add,{line:'MainWorkLine',workers:'MainWorkers',waiting:'MainWaiting'});
  orderRows(sample,tiers,text,add,{order:'MainOrder_camp-',note:'MainOrderNote_camp-',empty:'MainOrdersEmpty'});
  add('MainFeedback','shows','');
  if(sample.alarm)add('AlarmSign','shows','!\n'+text('camp.bell.on'));else add('AlarmSign','gone',true);
}

/**
 * Returns the expected rows of every building sample by its ID. A row is a control below the hub panel with one of four
 * kinds: shows (the whole text), tip (the whole tooltip), off (a button is off) and gone (the control is not there).
 */
function buildingExpect(data,text){
  const config=load();
  return Object.fromEntries(data.samples.filter(x=>x.surface==='building').map(sample=>{
    const rows=[],add=(control,kind,value)=>rows.push({control,[kind]:value});
    (sample.site==='main'?mainRows:panelRows)(data.definitions,config,sample,text,add);
    return [sample.id,rows];
  }));
}
module.exports={FILES,validateBuildings,buildingExpect};

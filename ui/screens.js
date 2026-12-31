'use strict';
let previousContext=null, pendingContext=null, pendingSince=0, pinned=null;
function popTab(p){
  if(!host||pinned||editing)return;
  if(!p.id){p.id=crypto.randomUUID();save()}
  send('popout',{id:p.id,label:p.name});
}
function tabButton(p,activate){
  const b=button(p.name,activate);
  b.classList.toggle('active',p===page);
  if(host&&!pinned){
    b.title='Right-click to open in a separate window';
    b.oncontextmenu=e=>{e.preventDefault();if($('chooser').open)$('chooser').close();popTab(p)};
  }
  return b;
}
function pinPanel(id){
  pinned=id;
  config=readLayout();
  const display=mfdPages.find(k=>instrumentWindow(k).id===id);
  document.body.classList.toggle('singleMfd',!!display);
  const group=displayGroups.read().find(g=>g.id===id);
  document.body.classList.toggle('groupMfd',!!group);
  if(group){
    document.body.dataset.count=group.displays.length;
    document.body.style.setProperty('--columns',group.displays.length);
  }
  page=display?{id,name:instrumentWindow(display).label,items:[{kind:'mfd',display,x:1,y:1,w:12,h:4,solo:true}]}:
    group?{id,name:displayGroups.window(group).label,items:group.displays.map(display=>({kind:'mfd',display,x:1,y:1,w:3,h:4}))}:
    config.pages.find(p=>p.id===id);
  if(!page){send('close');return false}
  for(const k of ['auto','edit','style'])$(k).hidden=true;
  $('connect').disabled=true;
  $('connect').title='Connection managed in the main window';
  return true;
}
function selectPage(next){
  if(['flight','ground'].includes(next.id)&&page!==next)doorSample=null;
  page=next;
  render();
}
// Ursa pilot and copilot can have actor and weapon data with no VehicleFrame.
// CrewRole can lag behind a seat change. Keep the SDK's turret/foot contexts.
function resolveRoverSeat(frame){
  if(frame.stance!=='Seated'||frame.vehicleType||frame.ship)return;
  const seat=/^RSI_Ursa_Rover_SCItem_Seat_(Pilot|CoPilot)(?:_\d+)?$/i.exec(frame.seat);
  if(!seat)return;
  frame.roverSeat=seat[1].toLowerCase()==='pilot'?'Driver':'Passenger';
  frame.context??='ground';
}
function groundContent(p){
  // Adapt only stock instruments. Leave saved panel definitions and editing alone.
  if(!data.roverSeat||editing||page.id!=='ground')return;
  if(p.kind==='custom'&&p.label==='Vehicle'&&p.readings?.join()==='vehicleType,hull,doors,locks'){
    return data.armament?.length?content({kind:'loadout'}):content({kind:'custom',label:'Local status',readings:['jurisdiction','armistice','crime']});
  }
  if(p.label||p.format)return;
  if(p.kind==='drive'){
    return '<div class="title">'+vector.icon('controls')+'<span>RSI Ursa Rover</span><small>Seat detected</small></div>'+
      stack([pair('Station',data.roverSeat),pair('Location',data.location||'—'),pair('Vehicle telemetry','Unavailable','caution')]);
  }
  const kind=({heading:'oxygen',gforce:'temperature',fuel:data.contract?'brief':'events'})[p.kind];
  if(kind)return content({kind});
}
function followContext(){
  if(pinned||mode!=='Live'||!config.auto||editing||document.querySelector('dialog[open],.workbench input:focus')||
     !data.context||previousContext===data.context){
    pendingContext=null;
    return;
  }
  // Follow the first live frame immediately. Wait out brief transitional states during seat animations.
  if(previousContext!==null){
    if(pendingContext!==data.context){pendingContext=data.context;pendingSince=performance.now()}
    if(performance.now()-pendingSince<350)return;
  }
  pendingContext=null;
  previousContext=data.context;
  const next=config.pages.find(p=>p.id===data.context&&!p.hidden);
  if(next&&page!==next)selectPage(next);
}
// The open screen's name doubles as the menu of every screen.
function chooseScreen(){
  $('separate').checked=false;
  $('separate').parentElement.hidden=!host||editing;
  $('choices').replaceChildren(...config.pages.filter(p=>!p.hidden).map(p=>{
    return tabButton(p,()=>{$('chooser').close();if($('separate').checked)popTab(p);else selectPage(p)});
  }));
  show('chooser');
}
function screenTab(p){
  const b=tabButton(p,()=>p===page&&!pinned?chooseScreen():selectPage(p));
  if(p===page&&!pinned){
    b.setAttribute('aria-haspopup','dialog');
    b.title='All screens'+(host?'. Right-click to open this one in a separate window':'');
  }
  return b;
}
function initScreens(){
  // A new width moves the strip, which would leave another screen's name showing.
  new ResizeObserver(()=>$('tabs').querySelector('.active')?.scrollIntoView({block:'nearest',inline:'nearest'})).observe($('tabs'));
  $('auto').onclick=()=>{config.auto=!config.auto;previousContext=null;save();followContext()};
}
// The Deck screen was removed. Take it out of saved layouts and keep any panel the player added to it.
function dropDeck(saved){
  if(!saved?.pages?.some(p=>!p.hidden))return;
  const gone=i=>['deck','favorites'].includes(i.kind);
  for(const holder of [...saved.pages,...saved.shipControls||[]])
    if(holder.items?.some(gone)){
      holder.items=holder.items.filter(i=>!gone(i));
      holder.emptied=!holder.items.length;
    }
  saved.pages=saved.pages.filter(p=>!(p.id==='deck'&&p.emptied));
  for(const holder of [...saved.pages,...saved.shipControls||[]])delete holder.emptied;
  if(saved.pages.length&&saved.pages.every(p=>p.hidden))saved.pages[0].hidden=false;
}
function readLayout(){
  try{
    const saved=JSON.parse(localStorage.getItem(key)??localStorage.getItem('edge-systems.layout.v2'));
    dropDeck(saved);
    if(saved?.pages?.some(p=>!p.hidden)){
      if(saved.name==='EDGE SYSTEMS')saved.name=defaults.name;
      const recipes=saved.pages.find(p=>p.id==='blueprints');
      // Only the untouched old layout moves to the one-screen version.
      if(recipes&&JSON.stringify(recipes.items)===originalBlueprints)recipes.items=structuredClone(defaults.pages.find(p=>p.id==='blueprints').items);
      const controls=saved.pages.find(p=>p.id==='controls');
      if(controls&&!controls.items.length)controls.items=starterKeys();
      return saved;
    }
    const old=JSON.parse(localStorage.getItem('edge-systems.layout.v1'));
    if(old?.pages?.some(p=>!p.hidden)){
      if(old.name==='EDGE SYSTEMS')old.name=defaults.name;
      // Legacy pages had no IDs. Do not guess which renamed or custom tab belongs to a context.
      for(const p of old.pages){
        p.id=defaults.pages.find(d=>d.name===p.name)?.id;
        if(p.id==='controls'&&!p.items.length)p.items=starterKeys();
        if(p.id==='foot'){
          if(JSON.stringify(p.items)===originalFoot)p.items=structuredClone(defaults.pages[1].items);
          else {p.id='custom-foot';p.name='My On Foot'}
        }
      }
      for(const p of defaults.pages)if(!old.pages.some(o=>o.id===p.id))old.pages.push(structuredClone(p));
      return old;
    }
  }catch{}
  return structuredClone(defaults);
}

let originalFoot,originalBlueprints;
function installScreens(){
  Object.assign(fields,{
    doors:['Doors'],locks:['Locks'],esp:['ESP'],cruise:['Cruise'],gsafe:['G-safe'],limiter:['Speed limiter'],
    vehicleType:['Vehicle type'],travel:['Quantum drive'],spool:['Spool','%',100],calibration:['Calibration','%',100],
    crime:['CrimeStat'],armistice:['Armistice'],jurisdiction:['Jurisdiction'],radiation:['Radiation','rad/s'],
    stance:['Stance'],role:['Crew role'],seat:['Seat'],balance:['aUEC'],intoxication:['Drug level'],density:['Density','kg/m³'],
    gravGen:['Gravity'],shieldGen:['Shield gen'],emitters:['Emitters'],proximity:['Proximity'],stability:['Stability'],
    wind:['Wind comp'],gravityComp:['Gravity comp'],precision:['Precision lines'],lag:['Lag pips'],
    singlePip:['Single pip'],fadePips:['Fading pips'],magnified:['Magnified UI'],convergence:['Fallback convergence'],
    advancedHud:['Advanced HUD'],hudLabels:['HUD labels'],flightNight:['Light amplification'],
    night:['Turret night vision'],preset:['Fire group'],gimbals:['Gimbals locked'],stagger:['Staggered fire'],
    fps:['Client FPS','fps'],serverFps:['Server FPS','fps'],ping:['Ping','ms'],loss:['Packet loss','%',100],
    mainMs:['Main thread','ms'],renderMs:['Render','ms'],frameMs:['Frame time','ms'],gpu:['GPU time','ms'],
    vram:['Video memory','MiB'],budget:['Memory budget','MiB'],hitches:['Server hitches']
  });
  for(const [id,w] of Object.entries({...screenWidgets,...toolWidgets}))groups[id]=w.name;
  groups.mfd='Selectable MFD';
  Object.assign(demo,{
    doors:'Closed',locks:'Locked',esp:'On',cruise:'Off',gsafe:'On',limiter:'On',vehicleType:'Spaceship',
    travel:'Aligning',spool:96,calibration:79,places:['Stanton','ArcCorp','Area18'],jurisdiction:'ArcCorp',
    crime:0,armistice:'Off',radiation:0,faces:[93,65,78,92],alerts:[1,1,1,1,1,1,1,1,3,1],
    stance:'OnFoot',role:'Pilot',seat:'Flight',balance:138600,intoxication:0,density:0.36,
    gravGen:'On',shieldGen:'On',emitters:'On',proximity:'On',stability:'On',wind:'Off',gravityComp:'On',precision:'Off',lag:'On',
    preset:'Group 1',gimbals:'Off',stagger:'On',night:'Off',
    singlePip:'Off',fadePips:'On',magnified:'Off',convergence:'On',advancedHud:'On',hudLabels:'On',flightNight:'Off',
    armament:['Laser repeater','Laser repeater','Ballistic cannon','Distortion cannon'].map((name,i)=>({name,selected:i<2,ready:i<3,powered:true})),
    pods:[{name:'Decoy',count:24},{name:'Noise',count:6}],
    events:[{time:'09:42:08',name:'ActorEnterSeat',ship:'Crusader C1 Spirit'},{time:'09:38:54',name:'ActorSpawn'}].reverse(),
    heldContracts:[
      {title:'Priority delivery',time:'09:39:20',state:'Active',done:2,total:3,open:['Deliver the cargo to the receiving station on Hurston.']},
      {title:'Survey the belt',time:'09:31:05',state:'Active',done:0,total:2,open:['Scan three asteroids','Return to ARC-L1']},
      {title:'Relay repair',time:'09:12:44',state:'Active',done:1,total:2,open:['Replace the damaged fuse']},
      {title:'Supply run',time:'08:50:10',state:'Complete',done:2,total:2,open:[],ended:'09:30:12'}],
    contract:{title:'Priority delivery',giver:'Local dispatch',objective:'Deliver the cargo to the receiving station on Hurston.',done:2,total:3},
    fps:94,serverFps:28,ping:32,loss:0,mainMs:8.7,renderMs:5.9,frameMs:10.6,gpu:9.1,vram:9271,budget:15360,hitches:2,shard:'Demo server 01',debugEnabled:true
  });
  const [flight,foot,systems,controls]=defaults.pages;
  controls.items=starterKeys();
  [flight.id,foot.id,systems.id,controls.id]=['flight','foot','systems','controls'];
  const screen=(id,name,...items)=>({id,name,items});
  const column=(kind,x,w=4)=>panel(kind,x,1,w,4);
  originalFoot=JSON.stringify(foot.items);
  originalBlueprints=JSON.stringify([column('recipes',1),column('materials',5),column('refinery',9)]);
  foot.items=[column('personal',1,3),...['oxygen','temperature','water','food','air','outside','pressure','gravity','radiation','jurisdiction']
    .map((kind,i)=>panel(kind,[4,6,8,10,11,4,6,8,9,11][i],1+Math.floor(i/5),i===3||i===7?1:2)),
    panel('condition',4,3,3,2),panel('events',7,3,3,2),panel('brief',10,3,3,2)];
  const readings=(label,x,y,w,h,...names)=>({...panel('custom',x,y,w,h),label,readings:names});
  defaults.pages=[flight,foot,
    screen('ground','Ground',panel('drive',1,1,4,2),panel('heading',5,1,2,2),panel('gforce',7,1,2,2),
      panel('fuel',9,1,4,2),readings('Vehicle',1,3,4,2,'vehicleType','hull','doors','locks'),
      panel('suit',5,3,4,2),readings('Conditions',9,3,4,2,'outside','gravity','air','pressure')),
    screen('mfd','MFD',...['defence','systems','assists','loadout'].map((display,i)=>({...column('mfd',1+3*i,3),display}))),
    systems,
    screen('weapons','Weapons',column('loadout',1,5),column('defence',6,3),panel('pods',9,1,4,2),
      readings('Fire control',9,3,4,2,'preset','gimbals','stagger','night')),
    screen('nav','Navigation',column('route',1),panel('jump',5,1,4,2),panel('fuel',5,3,4,2),column('position',9)),
    screen('contracts','Contracts',column('mission',1,5),column('position',6),column('events',10,3)),
    screen('alerts','Alerts',column('warnings',1,5),column('defence',6,3),column('events',9)),
    screen('mining','Mining',column('scan',1),column('fracture',5),column('refinery',9)),
    screen('blueprints','Blueprints',column('recipes',1,6),column('materials',7,3),column('refinery',10,3)),
    screen('keybinds','Keybinds',column('bindings',1,12)),
    screen('social','Social',column('crew',1,7),column('position',8,5)),
    screen('org','Org',column('operations',1,7),column('crew',8,5)),
    screen('performance','Performance',column('timings',1),column('network',5),column('memory',9)),
    controls];
}
const empty=text=>'<div class="empty">'+escapeText(text)+'</div>';
const pair=(label,value,style='')=>'<div class="pair"><span>'+escapeText(label)+'</span><b class="'+style+'">'+escapeText(value??'—')+'</b></div>';
const stack=rows=>'<div class="bars">'+rows.join('')+'</div>';
const list=rows=>'<div class="scroll">'+rows.join('')+'</div>';
function instruments(names){
  return stack(names.map(k=>controlRow(k,fields[k][0],data[k]==null||data[k]===''?'—':(k==='stance'?suitHud.stance()||'—':typeof data[k]==='number'?metric(k):data[k])+(fields[k][1]?' '+fields[k][1]:''))));
}
const metric=(k)=>data[k]==null?'—':Number(data[k].toFixed(2)).toLocaleString('en-US');
function performancePanel(names){
  if(!data.debugEnabled)return empty('Enable Game Telemetry Debug Info in Star Citizen to see this display.');
  return stack(names.map(k=>pair(fields[k][0],metric(k)+' '+(data[k]!=null?fields[k][1]||'':''))));
}
function defence(){
  if(data.hull==null&&data.shields==null&&!data.faces?.length)return empty('No vehicle integrity data');
  const names=['Front','Rear','Left','Right'];
  return shieldScope()+'<div class="integrity">'+bar('hull')+(data.faces?.length===1&&!navShieldsOff()?bar('shields').replace('Shields','Shields · '+shieldType()):bar('shields'))+'</div><div class="shieldFaces">'+
    (data.faces?.length===1?[]:data.faces||[]).map((n,i)=>'<div>'+pair(names[i]||'Face '+(i+1),fmt(n)+'%',shieldTone(n))+track(n,true,shieldTone(n))+'</div>').join('')+'</div>';
}
function loadout(){
  if(!data.armament?.length)return empty('No weapon controls reported');
  return (data.preset?'<div class="caption">'+fmt(data.preset)+'</div>':'')+list(data.armament.map((w,i)=>
    '<div class="weapon"><small>'+String(i+1).padStart(2,'0')+' · '+(w.selected?'In group':'Standby')+(weaponSize(w.name)?' · '+weaponSize(w.name):'')+'</small>'+
    pair(weaponName(w.name),w.ready?'Ready':w.powered?'Blocked':'Off',w.ready?'ok':'caution')+'</div>'));
}
function route(){
  if(!data.travel&&!data.destination)return empty('No quantum drive data');
  const done=flightHud.trip(),q=quantumStatus();
  return '<div class="caption">'+fmt(q?.words||data.travel)+'</div><strong class="feature">'+fmt(q?.place||data.destination||'No destination')+'</strong>'+
    stack([pair('Remaining',data.distance==null?'—':metric('distance')+' km'),pair('ETA',data.eta==null?'—':metric('eta')+' s'),...(data.travel==='Traveling'?[pair('Speed',speedNow().text+(speedNow().value==null?'':' km/s'))]:[]),...(q?.phase==='align'?[quantumLevels(q)]:[]),
      ...(done==null?[]:['<div>'+pair('Travelled',Math.round(done)+'%')+tripBar()+'</div>']),bar('quantum')]);
}
function position(){
  return '<div class="caption">Location hierarchy</div><strong class="feature">'+
    (data.places||[]).map(escapeText).join(' / ')+(data.places?.length?'':fmt(data.location))+'</strong>'+
    instruments(['jurisdiction','armistice','crime']);
}
// The SDK reports only the tracked contract. The optional log reader adds the rest from this session.
// One timeline from the game's own events plus the optional log reader. Colors: good, note, bad.
const eventText={
  ActorSpawn:['Spawned into the world',''],ActorDead:['You died','bad'],ActorRespawn:['Respawned','good'],
  ActorDowned:['You are down. Medical help needed','bad'],ActorLeaveSeat:['Left the seat',''],ActorEnterSeat:['Took a seat','']
};
const seconds=time=>time.split(':').reduce((n,p)=>n*60+ +p,0);
function sessionEvents(now=seconds(new Date().toLocaleTimeString('en-GB'))){
  const rows=[],add=(time,text,tone='')=>{if(time)rows.push({time,text,tone})};
  const log=data.journal?.status==='Local log'?data.journal:null;
  for(const e of [...data.events||[]].reverse()){
    const [text,tone]=eventText[e.name]||[e.name.replace(/^Actor/,'').replace(/([a-z])([A-Z])/g,'$1 $2'),''];
    add(e.time,e.name==='ActorEnterSeat'&&e.ship?'Boarded '+e.ship:text,tone);
  }
  const left=(data.events||[]).filter(e=>e.name==='ActorLeaveSeat').map(e=>seconds(e.time));
  for(const e of log?.flights||[]){
    const value=logName(e.value),place=placeName(e.value);
    if(e.label==='Route selected')add(e.time,'Quantum route set'+(place?' to '+place:''),'info');
    else if(e.label==='Quantum arrival')add(e.time,place?'Arrived at '+place:'Quantum jump finished','good');
    else if(e.label==='Jump cut short')add(e.time,e.value==='Cancelled'?'You cancelled the jump':'Jump cut short. '+e.value,e.value==='Cancelled'?'':'note');
    // The game reports leaving a seat as well. Show it once.
    else if(e.label==='Left controls'&&!left.some(t=>Math.abs(t-seconds(e.time))<=3))add(e.time,'Left the controls of '+value);
  }
  for(const e of log?.injuries||[])add(e.time,e.label+' injured. '+e.value,e.value==='Tier 1'?'bad':'note');
  for(const c of heldContracts()){
    if(c.title!=='Accepted earlier')add(c.time,'Contract accepted. '+c.title,'info');
    if(c.ended)add(c.ended,'Contract '+c.state.toLowerCase()+'. '+c.title,{Complete:'good',Failed:'bad'}[c.state]||'note');
  }
  // Times carry no date. Sorting by age keeps the order right across midnight.
  const age=r=>(now-seconds(r.time)+86400+60)%86400;
  return rows.map((r,i)=>[r,age(r),i]).sort((a,b)=>a[1]-b[1]||a[2]-b[2]).slice(0,40).map(r=>r[0]);
}
function eventList(){
  const rows=sessionEvents();
  return rows.length?list(rows.map(e=>'<div class="eventRow '+e.tone+'"><span>'+escapeText(e.text)+'</span><time>'+clockText(e.time)+'</time></div>')):empty('Nothing has happened yet this session');
}
const heldContracts=()=>data.journal?.status==='Local log'?data.journal.contracts||[]:data.heldContracts||[];
function contractList(){
  const all=heldContracts(),same=t=>(t||'').trim().toLowerCase()===(data.contract?.title||'').trim().toLowerCase();
  if(!all.length)return '<div class="held"><div class="caption">'+(data.journal?.status==='Local log'?'No other contracts in this session\'s log':'Tap '+mode+' at the top and turn on the log reader to list every contract')+'</div></div>';
  const active=all.filter(c=>c.state==='Active').length;
  // Several contracts can share a name. The game does not say which of them is tracked.
  const single=all.filter(c=>c.state==='Active'&&same(c.title)).length===1;
  return '<div class="held"><div class="caption">'+active+' active this session</div><div class="scroll">'+all.map(c=>{
    const on=c.state==='Active',tracked=on&&single&&same(c.title);
    return '<div class="heldRow'+(on?'':' ended')+(tracked?' tracked':'')+'">'+
      pair(c.title,on?(tracked?'Tracked':c.total?c.done+' / '+c.total:'Active'):c.state,on?'':c.state==='Complete'?'ok':c.state==='Failed'?'danger':'off')+
      (on&&!tracked?c.open.slice(0,2).map(t=>'<p>'+escapeText(t)+'</p>').join(''):'')+'</div>';
  }).join('')+'</div></div>';
}
function mission(){
  const c=data.contract;
  if(!c)return heldContracts().length?contractList():empty('Track a contract in the game to see its current objective here.')+contractList();
  return '<div class="scroll"><div class="caption">'+fmt(c.giver)+'</div><strong class="feature">'+fmt(c.title)+'</strong>'+
    '<p>'+fmt(c.objective||'No active objective')+'</p></div><div>'+pair('Objectives',c.done+' / '+c.total)+track(c.total?100*c.done/c.total:0)+'</div>'+
    (c.ends?pair('Deadline',new Date(c.ends).toLocaleString(undefined,{hour12:halfDay()})):'')+contractList();
}
function warnings(){
  const names=['Power','Weapons','Thrusters','Shields','Cooling','Quantum','Radar','Proximity','Hit','Missile'];
  if(!data.alerts)return empty('No vehicle warning panel available');
  return '<div class="warningsGrid">'+data.alerts.map((n,i)=>i===2&&thrustersHeld()?'<div class="item">'+names[i]+'<b class="off">Off in quantum</b></div>':'<div class="item">'+names[i]+'<b class="'+(n>=5?'danger':n>=3?'caution':n===1?'ok':'off')+'">'+
    (['—','Nominal','Off','Minor • flash','Minor','Major • flash','Major'][n]||'—')+'</b></div>').join('')+'</div>';
}
const screenWidgets={
  landing:{name:'Landing',size:[3,4],draw:landingPanel},
  service:{name:'Ship service',size:[3,4],draw:()=>service.display()},
  comms:{name:'Comms',size:[3,4],draw:()=>commsPanel()},
  personal:{name:'Personal systems',size:[3,4],draw:()=>suitHud.draw()},
  condition:{name:'Status',size:[3,2],draw:()=>instruments(['intoxication','stance','balance','crime','armistice'])},
  brief:{name:'Current objective',size:[3,2],draw:()=>data.contract?list(['<div class="caption">'+fmt(data.contract.title)+'</div>',fmt(data.contract.objective),pair('Progress',data.contract.done+' / '+data.contract.total)]):empty('No tracked contract')},
  assists:{name:'Flight configuration',size:[3,3],draw:()=>instruments(['coupled','cruise','gsafe','esp','limiter','proximity','stability','wind','gravityComp'])},
  gunnery:{name:'Weapon configuration',size:[3,3],draw:()=>instruments(['preset','gimbals','stagger','night','precision','lag'])},
  defence:{name:'Hull & shield faces',size:[3,4],draw:defence},
  loadout:{name:'Weapon readiness',size:[3,3],draw:loadout},
  pods:{name:'Countermeasures',size:[3,2],draw:()=>data.pods?.length?list(data.pods.map(p=>controlRow(p.name.toLowerCase(),p.name,p.count))):empty('No countermeasures reported')},
  route:{name:'Quantum route',size:[3,4],draw:route},
  jump:{name:'Drive alignment',size:[3,2],draw:()=>stack([bar('spool'),bar('calibration')])},
  position:{name:'Local space',size:[3,4],draw:position},
  mission:{name:'Contracts',size:[3,4],draw:mission},
  warnings:{name:'Annunciators',size:[3,4],draw:warnings},
  events:{name:'Session events',size:[3,2],draw:eventList},
  timings:{name:'Frame timing',size:[3,3],draw:()=>performancePanel(['fps','frameMs','mainMs','renderMs','gpu'])},
  network:{name:'Network & server',size:[3,3],draw:()=>(data.debugEnabled?pair('Server',data.shard||'Not reported'):'')+performancePanel(['ping','loss','serverFps','hitches'])},
  memory:{name:'Video memory',size:[3,3],draw:()=>performancePanel(['vram','budget'])+(data.budget?track(data.vram*100/data.budget,true):'')}
};
const mfdPages=['systems','flight','fuel','suit','drive','defence','loadout','pods','route','jump','events','network','assists','gunnery','warnings','condition','comms','service','landing'];
const mfdNames={systems:'Power management',defence:'Ship status',loadout:'Weapons',assists:'Configuration'};
function instrumentWindow(k){return {id:'instrument:'+k,label:mfdNames[k]||groups[k]}}
// Up to eight saved groups. Stable slots let the host reuse remembered positions.
const displayGroups=(()=>{
  const key='edge-systems.displayGroups.v1',slots=8,most=4;
  let chosen=[];
  function read(){
    try{
      const saved=JSON.parse(localStorage.getItem(key));
      if(!Array.isArray(saved))return [];
      return saved.filter(g=>/^group:[1-8]$/.test(g?.id)&&Array.isArray(g.displays)).map(g=>
        ({id:g.id,displays:g.displays.filter(k=>mfdPages.includes(k)).slice(0,most)})).filter(g=>g.displays.length);
    }catch{return []}
  }
  function write(groups){
    try{localStorage.setItem(key,JSON.stringify(groups));return true}
    catch{notify('Display groups could not be saved.');return false}
  }
  function store(id,displays){
    return write(read().map(g=>g.id===id?{id,displays}:g));
  }
  const names=g=>g.displays.map(k=>instrumentWindow(k).label).join(' + ');
  const window=g=>({id:g.id,label:'Group '+g.id.slice(6)});
  function draw(){
    const groups=read(),full=groups.length>=slots;
    $('groupOptions').replaceChildren(...mfdPages.map(k=>{
      const at=chosen.indexOf(k);
      const b=button(instrumentWindow(k).label,()=>{
        if(at>=0)chosen.splice(at,1);
        else if(chosen.length<most)chosen.push(k);
        draw();
      });
      b.setAttribute('aria-pressed',String(at>=0));
      b.classList.toggle('selected',at>=0);
      b.disabled=at<0&&chosen.length>=most;
      if(at>=0){const n=document.createElement('b');n.textContent=at+1;b.append(n)}
      return b;
    }));
    $('groupInfo').textContent=full?'All '+slots+' groups are in use. Remove one to add another.':
      'Choose 2 to '+most+' displays in the order you want them. '+chosen.length+' selected.';
    $('groupOpen').disabled=full||chosen.length<2;
    $('savedTitle').hidden=!groups.length;
    $('savedGroups').replaceChildren(...groups.map(g=>{
      const row=document.createElement('div');row.className='row';
      const open=button(window(g).label+' · '+names(g),()=>{$('groupPicker').close();send('popout',window(g))});
      const remove=button('Remove',()=>{write(read().filter(o=>o.id!==g.id));draw()});
      remove.ariaLabel='Remove '+window(g).label;
      row.append(open,remove);return row;
    }));
  }
  function init(){
    $('groupDisplays').onclick=()=>{
      if(!host||pinned||editing)return;
      $('instrument').close();chosen=[];draw();show('groupPicker');
    };
    $('groupOpen').onclick=()=>{
      const groups=read();
      const slot=Array.from({length:slots},(_,i)=>'group:'+(i+1)).find(id=>!groups.some(g=>g.id===id));
      if(!slot||chosen.length<2)return;
      const group={id:slot,displays:chosen};
      if(!write([...groups,group]))return;
      $('groupPicker').close();
      send('popout',window(group));
    };
  }
  return {key,read,store,window,init};
})();
function openInstrument(k){
  if(!host||editing||!mfdPages.includes(k)||pinned?.startsWith('instrument:'))return;
  if(pinned)send('instrument',{display:k});
  else send('popout',instrumentWindow(k));
}
function instrumentShortcut(b,k){
  if(!host||editing)return;
  b.title='Right-click to open this display separately';
  b.oncontextmenu=e=>{e.preventDefault();if($('instrument').open)$('instrument').close();openInstrument(k)};
}
function mfdContent(p){
  const body='<div class="mfdBody">'+vector.display(p)+'</div>';
  if(p.solo)return body;
  return body+'<button aria-label="Change display">'+
    escapeText(mfdNames[p.display]||groups[p.display]||'Change display')+' ▾</button>'+
    '<button class="mfdPrev" aria-label="Previous display">‹</button><button class="mfdNext" aria-label="Next display">›</button>';
}
function stepMfd(p,step){
  p.display=mfdPages[(mfdPages.indexOf(p.display||'systems')+step+mfdPages.length)%mfdPages.length];
  keepDisplay();
}
// Pop-outs never write the layout. A group keeps its own displays.
function keepDisplay(){
  if(pinned?.startsWith('group:'))displayGroups.store(pinned,page.items.map(p=>p.display));
  if(pinned)render();else save();
}
const tuning=new WeakMap();
const settingsRows={
  Flight:['coupled','cruise','gsafe','esp','limiter','proximity','stability','wind','gravityComp'],
  Weapons:['gimbals','stagger','lag','precision','singlePip','fadePips','convergence','magnified'],
  HUD:['advancedHud','hudLabels','flightNight','night']
};
function mfdSettings(p){
  const section=tuning.get(p)||'Flight';
  const tabs=Object.keys(settingsRows).map(name=>'<button data-tune="'+name+'" aria-pressed="'+(name===section)+'">'+name+'</button>').join('');
  const options=settingsRows[section].map(k=>{
    const label=fields[k][0],available=controlName(k),state=data[k],tag=available?'button':'div';
    return '<'+tag+' class="pair '+(available?'interactive" data-control="'+k+'"':'"')+'><span>'+label+'</span><b>'+
      fmt(state)+(state==null?'':'<i class="switchLamp '+(state==='On'?'lit':'')+'"></i>')+'</b></'+tag+'>';
  }).join('');
  return '<div class="title">'+vector.icon('esp')+'Control settings</div><div class="tuneTabs">'+tabs+'</div><div class="tuneList">'+options+'</div>';
}
function mfdShip(){
  if(data.hull==null&&data.shields==null&&!data.faces?.length)return empty('No vehicle integrity data');
  const gauge=(k,label)=>'<div class="sideGauge '+readingTone(k)+'"><b>'+metric(k)+(data[k]==null?'':'%')+
    '</b><div><i style="height:'+pct(data[k])+'%"></i></div>'+label+'</div>';
  const ready=data.armament?.length?data.armament.filter(w=>w.ready).length+' / '+data.armament.length:'—';
  const faces=(data.faces?.length===1?[]:data.faces||[]).map((n,i)=>'<span class="'+shieldTone(n)+'">'+
    ['Fwd','Aft','Port','Stbd'][i]+' '+fmt(n)+'%</span>').join('');
  return '<div class="title">'+vector.icon('shields')+'Integrity <small>Weapons ready '+ready+'</small>'+
    '<button class="shipView" aria-label="Switch ship view">'+(followShip?'Follow':'Top')+' ⇄</button></div>'+
    '<div class="shipReadouts">'+pair('Gimbals',data.gimbals==null?'—':data.gimbals==='On'?'Fixed':'Free')+pair('Group',data.preset||'—')+'</div>'+
    '<div class="statusScope">'+gauge('hydrogen','H₂')+shieldScope(followShip)+gauge('quantum','QT')+'</div>'+
    '<div class="integrity">'+bar('hull')+bar('shields')+'</div><div class="sectorLine">'+(faces||'<span>'+shieldType()+'</span>')+'</div>';
}
function mfdBody(p){
  if(!p.display||p.display==='systems')return powerPanel();
  if(p.display==='defence')return mfdShip();
  if(p.display==='assists')return mfdSettings(p);
  if(p.display==='loadout')return '<div class="title">'+vector.icon('weapons')+'Weapon readiness</div>'+
    '<div class="weaponModes">'+instruments(['gimbals','stagger'])+'</div>'+loadout()+counterBar();
  return content({kind:p.display});
}
function chooseInstrument(p){
  $('separateInstrument').checked=false;
  $('separateInstrument').parentElement.hidden=!host;
  $('groupDisplays').hidden=!host||!!pinned;
  $('instruments').replaceChildren(...mfdPages.map(k=>{
    const b=button(instrumentWindow(k).label,()=>{
      $('instrument').close();
      if($('separateInstrument').checked)return openInstrument(k);
      p.display=k;
      keepDisplay();
    });
    instrumentShortcut(b,k);
    b.classList.toggle('selected',p.display===k);return b;
  }));
  show('instrument');
}

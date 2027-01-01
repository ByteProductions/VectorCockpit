'use strict';
let catalog=[], points=[], listFailed=false, counterKeys={};
function fallbackKey(name){
  if(mode!=='Live'||actions.includes(name))return;
  if(name===controlNames.decoy)return counterKeys.decoy;
  if(name===controlNames.noise)return counterKeys.noise;
  if(powerAssignments.has(name))return counterKeys.power?.[name];
}
function canHold(name){return catalog.some(a=>a.name===name&&a.holdable)}
// A candidate is only enabled if this connection's ListTriggerableActions returned its exact name.
const controlNames={
  lights:'v_lights',vtol:'v_vtol_toggle',coupled:'v_ifcs_vector_decoupling_toggle',gear:'v_toggle_landing_system',
  ready:'v_flightready',atc:'v_atc_request',power:'v_power_toggle',engines:'v_power_toggle_thrusters',shieldGen:'v_power_toggle_shields',weapons:'v_power_toggle_weapons',
  cruise:'v_ifcs_throttle_swap_mode',esp:'v_ifcs_toggle_esp',gsafe:'v_ifcs_toggle_gforce_safety',limiter:'v_ifcs_speed_limiter_toggle',
  stability:'v_ifcs_stability_toggle',proximity:'v_ifcs_proximity_assist_toggle',gravityComp:'v_ifcs_gravity_compensation_toggle',
  wind:'v_ifcs_wind_compensation_toggle',gimbals:'v_weapon_gimbals_state_toggle',precision:'v_weapon_pip_prec_line_toggle',
  singlePip:'v_weapon_pip_combination_type_toggle',fadePips:'v_weapon_pip_fade_toggle',
  advancedHud:'v_flight_advanced_hud_toggle',flightNight:'v_light_amplification_toggle',
  lag:'v_weapon_pip_toggle_lead_lag',stagger:'v_weapon_staggered_fire_toggle',decoy:'v_weapon_countermeasure_decoy_launch',
  noise:'v_weapon_countermeasure_noise_launch',doors:'v_toggle_all_doors',locks:'v_toggle_all_doorlocks',
  mode:'v_master_mode_cycle',travel:'v_toggle_qdrive_engagement'
};
// Direct commands with no matching telemetry reading.
const flightCommands={ping:'v_invoke_ping',scan:'v_set_scan_mode',starmap:'v_starmap'};
const commsCommands={
  v_atc_request:'Request ATC',v_atc_loading_area_request:'Request loading area',
  v_target_hail:'Hail current target',v_toggle_docking_request:'Toggle docking request'
};
const powerRows=[
  ['weapons','Weapons','weapons'],['engines','Engines','engine'],['shieldGen','Shields','shields']
];
const powerSteps=[['decrease','−'],['increase','+'],['max','Max']];
const powerReset='v_engineering_assignment_reset';
const allocationId=(system,step)=>'v_engineering_assignment_'+system+'_'+step;
const powerAssignments=new Map(powerRows.flatMap(([,label,id])=>powerSteps.map(([step])=>
  [allocationId(id,step),label+' '+step])).concat([[powerReset,'Reset assignments']]));
const demoCommands=[...new Set(['Demo lights','Demo gear','Demo ping',...Object.values(controlNames),...['wave','greet','salute','bow','attention','atease','point','come','wait','agree','disagree','launch','sit','whistle','cheer','clap','dance','laugh','flex','gloat','taunt','rude','threaten','chicken','blah','angry','bored','cry','gasp','sleep','burp','smell','flirt','failure'].map(n=>'emote_'+n),'toggle_flashlight','visor_wipe',...Object.keys(commsCommands),'v_invoke_ping','v_starmap','v_set_scan_mode','v_scanning_trigger_scan','v_inc_scan_focus_level','v_dec_scan_focus_level','v_set_flight_mode','v_set_guns_mode','v_set_quantum_mode','v_set_mining_mode',
  'v_toggle_mining_laser_type','v_mining_use_consumable1','v_eject','v_emergency_exit','v_self_destruct',...powerAssignments.keys()])];

function powerAvailable(name){
  return !editing && powerAssignments.has(name) && (mode==='Demo'||mode==='Live'&&data.powerSeat) &&
    !!(actions.includes(name)||fallbackKey(name));
}
// Sample values are confined to Demo. Live telemetry supplies switch states only.
const powerColumns=[...powerRows,['cooling','Cooling'],['sensors','Radar'],['life','Life']];
const exampleLevels=[5,4,4,2,1,2],exampleCaps=[6,6,6,3,2,3];
let demoLevels=exampleLevels.slice();
function simulatePower(name){
  if(name===powerReset)demoLevels=exampleLevels.slice();
  else if(powerAssignments.has(name)){
    const i=powerRows.findIndex(([, ,id])=>name.startsWith('v_engineering_assignment_'+id+'_'));
    const step=name.split('_').at(-1);
    demoLevels[i]=step==='max'?exampleCaps[i]:Math.max(0,Math.min(exampleCaps[i],demoLevels[i]+(step==='increase'?1:-1)));
  }else{
    const k=['power','lights','doors','locks',...powerRows.map(([k])=>k)].find(k=>controlNames[k]===name);
    if(!k)return;
    const toggle={On:'Off',Off:'On',Closed:'Opened',Opened:'Closed',Locked:'Unlocked',Unlocked:'Locked'};
    if(Object.hasOwn(toggle,data[k]))data={...data,[k]:toggle[data[k]]};
  }
  refresh(true);
}
function powerPanel(){
  const sample=mode==='Demo';
  const levels=sample?powerColumns.map(([k],i)=>data.power==='On'&&data[k]==='On'?demoLevels[i]:0):null;
  function switchTile(k,label,body=''){
    const enable=controlName(k),tag=Object.hasOwn(controlNames,k)?'button':'div';
    const attr=enable?' interactive" data-control="'+k+'" aria-label="Toggle '+label+'"':tag==='button'?'" disabled':'"';
    return '<'+tag+' class="powerSwitch '+(data[k]==='On'?'lit':'unlit')+attr+'>'+body+
      '<span>'+label+'</span><b>'+fmt(data[k])+'</b></'+tag+'>';
  }
  function adjustment(name,label){
    const key=fallbackKey(name),available=powerAvailable(name);
    const title=powerAssignments.get(name)+(key?' · Key '+key:actions.includes(name)?'':' · Unassigned');
    return '<button data-power="'+name+'" aria-label="'+title+'" title="'+title+'" '+
      (available?'class="interactive"':'disabled')+'><span>'+label+'</span>'+(key?'<small>'+escapeText(key)+'</small>':'')+'</button>';
  }
  const meters=powerColumns.map(([k,label],i)=>{
    const bars=Array.from({length:sample?exampleCaps[i]:4},(_,j)=>
      '<i class="'+((sample?j<levels[i]:data[k]==='On')?'energized':'')+'"></i>').join('');
    const icon=vector.icon(({shieldGen:'shields',sensors:'radar'})[k]||k);
    return switchTile(k,label,'<div class="cellStack" aria-hidden="true">'+bars+'</div>'+icon);
  }).join('');
  const steps=powerRows.map(([,label,id])=>'<div class="priorityPad" role="group" aria-label="'+label+'">'+powerSteps.map(([step,sign])=>
    adjustment(allocationId(id,step),sign)).join('')+'</div>').join('');
  const aux=['gravGen','emitters'].map(k=>'<span>'+ (k==='gravGen'?'Gravity':'Emitters')+' <b class="'+
    (data[k]==='On'?'on':'off')+'">'+fmt(data[k])+'</b></span>').join('');
  const output=sample?'Demo · '+levels.reduce((a,b)=>a+b,0)+' / '+exampleCaps.reduce((a,b)=>a+b,0):
    data.power==null?'No data':'On / off only';
  const canSetKeys=mode==='Live'&&!pinned&&!editing;
  return '<div class="title powerTitle">'+vector.icon('power')+'<span>Power management</span><small>'+output+'</small></div>'+
    '<div class="powerBank">'+switchTile('power','Plant')+adjustment(powerReset,'Reset priority')+meters+steps+
    '<div class="powerSupport">'+aux+(canSetKeys?'<button data-setup-power>Power keys</button>':'')+'</div></div>';
}
function commsPanel(){
  const keys=Object.entries(commsCommands).map(([name,label])=>{
    const enabled=!editing&&data.context!=='foot'&&actions.includes(name);
    const status=enabled?(mode==='Demo'?'Demo':'Review'):data.context==='foot'?'On foot':
      !actions.length?'Read only':'Unlisted';
    return '<button class="pair '+(enabled?'interactive" data-comms="'+name+'"':'" disabled')+'><span>'+label+'</span><b>'+status+'</b></button>';
  });
  return '<div class="caption">Local space</div>'+pair(data.location||'—',data.jurisdiction||'—')+
    '<div class="commsKeys">'+keys.join('')+'</div><div class="commsNote">Contacts, channels and call status are unavailable in telemetry.</div>';
}
function starterKeys(){
  const keys=[['Flight ready','ready'],['Gear','gear'],['VTOL','vtol'],['Lights','lights'],
    ['Coupled','coupled'],['Master mode','mode'],['Speed limiter','limiter'],['G-safe','gsafe'],
    ['ATC','v_atc_request'],['Radar ping','v_invoke_ping'],['Scan mode','v_set_scan_mode'],['Star map','v_starmap']];
  return keys.map(([label,k],i)=>({...panel('action',i%4*3+1,1+Math.floor(i/4),3,1),label,command:controlNames[k]||k}));
}
function keyStatus(p){
  const field=Object.keys(controlNames).find(k=>controlNames[k]===p.command);
  const enabled=actions.includes(p.command)&&!blocked(p.command)&&(!p.hold||canHold(p.command));
  const label=!enabled?(blocked(p.command)?'Landed':actions.length?'Unavailable':'Read only'):
    (field&&data[field]!=null?data[field]:p.hold?p.hold+' ms':actionLabel(p.command));
  return {enabled,label};
}
// A seat change can leave a transitional door flag in the first few frames.
// Sample the stream only. Redrawing a panel never counts as another reading.
let doorSample=null;
function sampleDoors(now){
  const {ship,seat,context,mode:master,doors}=data;
  if(!ship||context==='foot'||!['Opened','Closed'].includes(doors)){
    doorSample=null;
    return;
  }
  const last=doorSample;
  if(!last||last.ship!==ship||last.seat!==seat||last.context!==context||last.master!==master||now-last.at>1000){
    doorSample={ship,seat,context,master,at:now,value:doors,since:now,count:1,ready:false,seenClosed:false};
    return;
  }
  last.at=now;
  if(last.value!==doors){
    last.value=doors;
    last.since=now;
    last.count=0;
    last.ready=false;
  }
  last.count++;
  // Require half a second of matching telemetry on entry. Once established,
  // two successive reports are enough to follow a normal open/close cycle.
  last.ready=last.count>=2&&(last.seenClosed||now-last.since>=500);
  if(last.ready&&doors==='Closed')last.seenClosed=true;
}
function doorState(k){
  if(k==='doors'&&mode==='Live'&&(!doorSample?.ready||performance.now()-doorSample.at>1000))return null;
  const states=k==='doors'?['Opened','Closed']:['Locked','Unlocked'];
  return states.includes(data[k])?data[k]:null;
}
// A successful action request does not establish the state of the door locks.
let lockCheck=null;
function startLockCheck(){
  const before=doorState('locks');
  lockCheck=before?{before,ship:data.ship,seat:data.seat,deadline:performance.now()+2500}:null;
}
function lockNotice(message){
  if(!lockCheck)return message;
  if(message===controlNames.locks+' • Ok'){
    lockCheck.accepted=true;
    return message+' · Waiting for lock status';
  }
  if(message.startsWith(controlNames.locks+' • ')||message.startsWith('Action failed.'))lockCheck=null;
  return message;
}
function updateLockCheck(){
  if(!lockCheck)return;
  const state=doorState('locks');
  if(data.ship!==lockCheck.ship||data.seat!==lockCheck.seat||data.context==='foot'){
    lockCheck=null;
  }else if(state&&state!==lockCheck.before){
    if(lockCheck.warning||$('toast').textContent===controlNames.locks+' • Ok · Waiting for lock status')
      notify((lockCheck.accepted?controlNames.locks+' • Ok · ':'')+'Game reports '+state);
    lockCheck=null;
  }else if(!lockCheck.warning&&performance.now()>=lockCheck.deadline){
    lockCheck.warning=true;
    notify((lockCheck.accepted?'Command accepted':'No action response')+' · No lock change reported');
  }
}
function controlName(k,ground=false){
  if(editing||!['Live','Demo'].includes(mode)||data.context==='foot')return;
  if(Object.hasOwn(flightCommands,k)){
    const name=flightCommands[k];
    return data.ship&&actions.includes(name)?name:undefined;
  }
  if(ground&&mode==='Live'){
    if(page.id!=='ground'||data.context!=='ground'||data.stance!=='Seated')return;
    // Without vehicle state only direct SDK toggles are meaningful. Never infer an on/off command.
    if(data.roverSeat&&['power','engines','shieldGen','weapons','lights','doors','locks'].includes(k)){
      return actions.includes(controlNames[k])?controlNames[k]:undefined;
    }
  }
  if((k==='decoy'||k==='noise')&&!podCount(k))return;
  if(k==='ready'||k==='atc'){
    if(!data.ship)return;
  }else if(k!=='decoy'&&k!=='noise'&&data[k]==null)return;
  if((k==='doors'||k==='locks')&&!doorState(k))return;
  if(['gear','vtol'].includes(k)&&!['Deployed','Retracted'].includes(data[k]))return;
  let name=controlNames[k];
  if(['power','engines','weapons','shieldGen'].includes(k)&&!actions.includes(name)){
    const suffix={power:'',engines:'_thrusters',weapons:'_weapons',shieldGen:'_shields'}[k];
    name='v_power_set'+suffix+(data[k]==='On'?'_off':'_on');
  }
  if(k==='gsafe'&&!actions.includes(name))name=data.gsafe==='On'?'v_ifcs_gsafe_off':'v_ifcs_gsafe_on';
  if(k==='gear'&&!actions.includes(name))name=data.gear==='Deployed'?'v_retract_landing_system':'v_deploy_landing_system';
  return name&&(actions.includes(name)||fallbackKey(name))&&!blocked(name)?name:undefined;
}
function podCount(k){
  return (data.pods||[]).filter(p=>p.name.toLowerCase()===k).reduce((sum,p)=>sum+p.count,0);
}
function counterBar(){
  if(!data.ship||data.context==='foot')return '';
  const tiles=['decoy','noise'].map(k=>{
    const available=data.pods?.some(p=>p.name.toLowerCase()===k);
    const count=podCount(k),active=controlName(k);
    const state=active?(fallbackKey(active)?'Key '+fallbackKey(active):'Launch'):!available?'No data':!count?'Empty':actions.length?'Unlisted':'Read only';
    return '<button class="pair '+(active?'interactive" data-control="'+k+'"':'" disabled')+'><span>'+k+
      '<small>'+state+'</small></span><b>'+(available?count:'—')+'</b></button>';
  });
  return '<div class="counterBar">'+tiles.join('')+'</div>';
}
function blocked(name){
  return data.landed==='On'&&(name==='v_retract_landing_system'||(name==='v_toggle_landing_system'&&data.gear!=='Retracted'));
}
function doorControls(ground=false){
  return '<div class="doorControls">'+['doors','locks'].map(k=>{
    const state=doorState(k), check=k==='locks'&&lockCheck;
    const enabled=controlName(k,ground);
    const checking=k==='doors'&&mode==='Live'&&data.context!=='foot'&&data.ship&&['Opened','Closed'].includes(data.doors)&&!state;
    const uncertain=k==='doors'&&mode==='Live'&&state==='Opened'&&!doorSample.seenClosed;
    const reading=checking?'Checking':uncertain?'Open ?':enabled&&!state?'Toggle':fmt(state)+(state&&check?.warning?' ?':'');
    const label=fields[k][0]+(check&&!check.warning?' …':'');
    const action=k==='doors'?'Toggle all doors':'Toggle all door locks';
    const status=uncertain?'Game reports open on entry. Individual doors cannot be verified. ':check?.warning?'Change unconfirmed. ':check?'Waiting for status. ':'';
    const attrs=enabled?'class="interactive" data-control="'+k+'" title="'+status+action+'" aria-label="'+label+' '+reading+'. '+status+action+'"':'disabled';
    return '<button '+attrs+'><span>'+label+'</span><b class="'+(state==='Opened'||state==='Unlocked'||check?.warning?'caution':'')+'">'+reading+'</b></button>';
  }).join('')+'</div>';
}
function controlRow(k,label,value){
  if(!Object.hasOwn(controlNames,k)||!controlName(k))return pair(label,value,readingTone(k));
  return '<button class="pair interactive" data-control="'+escapeText(k)+'"><span>'+escapeText(label)+'</span><b>'+escapeText(value)+'</b></button>';
}
function matrix(kind,names){
  const tiles=names.map(n=>{
    const body=(Object.hasOwn(flightCommands,n)?flightKeys.labels[n]:fields[n]?.[0]||flightKeys.labels[n])+(Object.hasOwn(flightCommands,n)?'':'<b class="'+(['On','Deployed'].includes(data[n])?'on':'off')+'">'+fmt(data[n])+'</b>');
    return controlName(n)?'<button class="item interactive" data-control="'+n+'">'+body+'</button>':'<div class="item">'+body+'</div>';
  });
  const buttons=kind==='flight'?['atc','ready'].filter(k=>controlName(k)).map(k=>
    '<button class="interactive" data-control="'+k+'">'+(k==='atc'?'Call ATC':'Flight ready')+'</button>').join(''):'';
  return '<div class="matrix '+(kind==='flight'?'two':'')+'">'+tiles.join('')+'</div>'+(buttons?'<div class="ready">'+buttons+'</div>':'');
}
const actionGroups=[
  ['On foot',/emote_|visor|helmet|flashlight/i],['Power',/power|engineering_assignment/],
  ['Mining',/mining|volatile_cargo/],['Salvage',/salvage|tractor_beam/],['Weapon systems',/weapon|turret|missile/],
  ['Landing & access',/landing|atc_|doors|ports|docking|exit|eject/],['Navigation',/scan|quantum|qdrive|ping|hail/],
  ['Flight',/ifcs|flight|vtol|master_mode|lights|v_set_/]
];
function groupOf(name){return actionGroups.find(([,pattern])=>pattern.test(name))?.[0]||'Other'}
function actionLabel(name){return name.replace(/^v_/,'').replaceAll('_',' ')}
function drawActions(){
  const category=$('category').value, filter=$('filter').value.toLowerCase();
  const visible=actions.filter(n=>(!category||groupOf(n)===category)&&(n+' '+actionLabel(n)).toLowerCase().includes(filter));
  $('commandList').replaceChildren(...visible.map(name=>{
    const b=button(actionLabel(name),e=>{
      if(!e.isTrusted)return;
      $('palette').close();requestCommand(name,true);
    });
    b.title=name;b.disabled=blocked(name);return b;
  }));
  $('actionInfo').textContent=actions.length?(mode==='Demo'?'Simulated actions':'Game-reported actions')+' · '+visible.length+' of '+actions.length+
    ' · Toggles run immediately. The game may reject actions outside the current mode.':
    'Read only. Enable Game Telemetry Actions in the game and game buttons when connecting.';
  $('enable').hidden=actions.length>0||!!pinned;
  $('flightKeys').hidden=!!pinned||!!remote;
}
function openActions(group=''){
  const categories=[...new Set(actions.map(groupOf))].sort();
  $('category').replaceChildren(new Option('All actions',''),...categories.map(n=>new Option(n,n)));
  if(categories.includes(group))$('category').value=group;
  $('filter').value='';drawActions();show('palette');
}
function needsConfirmation(name,review){
  if(/eject|self.?destruct|jettison|emergency|helmet|open_all|unlock_all|repair_all/i.test(name))return true;
  if(Object.hasOwn(commsCommands,name))return review;
  if(/(^|_)toggle(_|$)/i.test(name)||[controlNames.lights,controlNames.cruise,controlNames.mode].includes(name))return false;
  return review;
}
function requestCommand(name,review=false,hold=0,suit=false){
  if(editing||!(actions.includes(name)||fallbackKey(name))||blocked(name))return;
  if(tapLock.stop())return;
  if(hold&&!canHold(name)){notify('This action cannot be held on this connection.');return}
  const atConnection=connection;
  const execute=()=>{
    if(atConnection!==connection||editing||tapLock.on()||!(actions.includes(name)||fallbackKey(name))||blocked(name))return;
    if(mode==='Live'){
      if(name===controlNames.locks)startLockCheck();
      send('tap',{name,hold,suit});
    }
    if(mode==='Demo'){simulatePower(name);notify('Simulated • '+actionLabel(name))}
  };
  if(!needsConfirmation(name,review)){
    execute();return;
  }
  $('question').textContent=actionLabel(name)+'?';
  $('effect').textContent=(mode==='Demo'?'Simulation only. ':'One game action. ')+name;
  $('confirmToggle').onclick=e=>{
    if(!e.isTrusted)return;
    $('confirmAction').close();execute();
  };
  show('confirmAction');
}
// The seven switches on the right of the Vector Flight deck.
const flightKeys=(()=>{
  const labels={gear:'Gear',vtol:'VTOL',lights:'Lights',coupled:'Coupled',limiter:'Limiter',cruise:'Cruise',esp:'ESP',
    gsafe:'G-safe',stability:'Stability',proximity:'Proximity',gravityComp:'Gravity comp',wind:'Wind comp',
    mode:'Master mode',travel:'Quantum drive',advancedHud:'Adv. HUD',flightNight:'Night light',
    gimbals:'Gimbals',stagger:'Stagger',precision:'Precision',lag:'Lag pips',singlePip:'Single pip',fadePips:'Fade pips',
    ping:'Radar ping',scan:'Scan mode',starmap:'Star map'};
  const stock=['gear','vtol','lights','coupled','limiter','cruise','esp'];
  // On a paired device this is the choice made on the PC. It is never saved there.
  let chosen=[],fromPc=null,told='';
  const known=list=>Array.isArray(list)?[...new Set(list)].filter(k=>Object.hasOwn(labels,k)).slice(0,stock.length):[];
  function current(){
    const saved=known(fromPc||config.flightKeys);
    return saved.length?saved:stock;
  }
  function receive(keys){fromPc=keys}
  // The main window tells paired devices once per change.
  function share(){
    const keys=current(),next=keys.join();
    if(!host||pinned||next===told)return;
    told=next;
    send('flightKeys',{keys});
  }
  function draw(){
    $('keyOptions').replaceChildren(...Object.entries(labels).map(([k,label])=>{
      const at=chosen.indexOf(k);
      const b=button(label,()=>{
        if(at>=0)chosen.splice(at,1);
        else if(chosen.length<stock.length)chosen.push(k);
        draw();
      });
      b.setAttribute('aria-pressed',String(at>=0));
      b.classList.toggle('selected',at>=0);
      b.disabled=at<0&&chosen.length>=stock.length;
      if(at>=0){const n=document.createElement('b');n.textContent=at+1;b.append(n)}
      return b;
    }));
    $('keyCount').textContent=chosen.length+' of '+stock.length+' selected. '+(chosen.length>=stock.length?
      'Tap a selected control to free its place.':'Tap in the order you want them.')+' Availability depends on your ship and connection.';
    $('keySave').disabled=!chosen.length;
  }
  function init(){
    $('flightKeys').hidden=!!pinned||!!remote;
    $('flightKeys').onclick=()=>{
      if(pinned||editing)return;
      $('palette').close();chosen=[...current()];draw();show('keyPicker');
    };
    $('keyReset').onclick=()=>{chosen=[...stock];draw()};
    $('keySave').onclick=()=>{
      if(!chosen.length)return;
      config.flightKeys=chosen;
      $('keyPicker').close();save();
    };
  }
  return {init,current,labels,receive,share,fromPc:()=>!!fromPc};
})();
const keyChoices='edge-systems.keyChoices.v1';
function readKeyChoices(){
  function read(k){try{return JSON.parse(localStorage.getItem(k))}catch{return null}}
  const saved=read(keyChoices);
  if(saved)return saved;
  // Older versions stored empty fields even when nobody touched the selector.
  const old={...read('edge-systems.counterKeys'),...read('edge-systems.powerKeys')};
  return Object.fromEntries(Object.entries(old).filter(([,value])=>value));
}
function keyFields(){
  return ['decoy','noise',...powerAssignments.keys()].map(id=>[id,$(powerAssignments.has(id)?id:id+'Key')]);
}
function loadKeyHints({options,hints}){
  const saved=readKeyChoices(),used=new Set(Object.values(saved));
  for(const id of ['useKeys','usePowerKeys'])$(id).checked=localStorage.getItem('edge-systems.'+id)!=='off';
  for(const el of document.querySelectorAll('.bindingSource'))el.textContent=hints.source;
  for(const [id,select] of keyFields()){
    const hint=hints.items[controlNames[id]||id];
    const manual=Object.hasOwn(saved,id);
    const taken=!manual&&!!hint.key&&used.has(hint.key);
    const suggested=taken?'':hint.key;
    select.replaceChildren(new Option('Unassigned',''),...options.map(k=>new Option(k,k)));
    const choice=manual?saved[id]:suggested;
    select.value=options.includes(choice)?choice:'';
    select.dataset.manual=String(manual);
    const note=select.parentElement.querySelector('.keyHint')||document.createElement('small');
    note.className='keyHint';
    note.textContent=taken?hint.key+' already assigned':hint.note;
    select.after(note);
    select.onchange=()=>{select.dataset.manual='true'};
  }
}
function saveKeyChoices(){
  const saved={};
  for(const [id,select] of keyFields()){
    if(select.dataset.manual==='true')saved[id]=select.value;
  }
  localStorage.setItem(keyChoices,JSON.stringify(saved));
  for(const id of ['useKeys','usePowerKeys'])localStorage.setItem('edge-systems.'+id,$(id).checked?'on':'off');
}
function selectedKeys(){
  const pods=$('useKeys').checked,bank=$('usePowerKeys').checked;
  const power=bank?Object.fromEntries([...powerAssignments.keys()].map(id=>[id,$(id).value]).filter(([,k])=>k)):{};
  return {decoy:pods?$('decoyKey').value:'',noise:pods?$('noiseKey').value:'',power};
}
function uniqueKeys(keys){
  const used=[keys.decoy,keys.noise,...Object.values(keys.power)].filter(Boolean);
  return used.length===new Set(used).size;
}
function initControls(){
  for(const [action,label] of powerAssignments){
    const field=document.createElement('label'), select=document.createElement('select');
    select.id=action;
    field.append(label,select);
    $('powerBindings').append(field);
  }
  $('inspect').onclick=()=>{
    $('palette').close();$('query').value='';
    show('inventory');drawInventory();
    if(mode==='Live')send('inspect');
  };
  $('rescan').onclick=()=>send('inspect');
  $('query').oninput=$('inventoryKind').onchange=drawInventory;
  $('commands').onclick=()=>openActions(({foot:'On foot',mining:'Mining',systems:'Power',weapons:'Weapon systems',nav:'Navigation'})[page.id]);
  $('category').onchange=drawActions;
  $('filter').oninput=drawActions;
  $('enable').onclick=()=>{$('palette').close();settingsView.open('set-connection')};
  $('grid').addEventListener('click',e=>{
    if(!e.isTrusted||editing)return;
    if(e.target.closest('[data-setup-power]')&&!pinned){
      settingsView.open('set-keys');
      $('powerFallback').scrollIntoView({block:'start'});
      return;
    }
    const assignment=e.target.closest('[data-power]')?.dataset.power;
    if(assignment&&powerAvailable(assignment))return requestCommand(assignment);
    const call=e.target.closest('[data-comms]')?.dataset.comms;
    if(call&&Object.hasOwn(commsCommands,call)&&data.context!=='foot')return requestCommand(call,true);
    const b=e.target.closest('[data-control]');
    if(b)requestCommand(controlName(b.dataset.control,!!b.closest('.gKeys')));
  });
}
function drawInventory(){
  const fieldsView=$('inventoryKind').value==='points',source=fieldsView?points:catalog;
  const query=$('query').value.trim().toLowerCase();
  const rows=source.filter(r=>[r.Path,r.name,r.category,r.Kind].join(' ').toLowerCase().includes(query));
  $('rescan').disabled=mode!=='Live';
  $('totals').textContent=mode!=='Live'?'Connect to Star Citizen to inspect the game.':
    fieldsView?rows.length+' of '+points.length+' field paths · '+points.filter(p=>p.Available).length+' in reported blocks. Non-optional fields may be defaults.':
    listFailed?'The game did not return an action list.':rows.length+' of '+catalog.length+' action IDs · '+catalog.filter(a=>a.holdable).length+' support holds · '+(actions.length?'Buttons enabled':'Read only');
  $('entries').innerHTML=rows.map(r=>fieldsView?pair(r.Path,r.Kind+' · '+(r.Available?'Present':'Absent'),r.Available?'ok':'off'):
    pair(r.name,r.category+(r.holdable?' · Hold':' · Tap'))).join('');
}

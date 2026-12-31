'use strict';
// Two touch wheels share one drawing. The inner ring picks a group, the outer ring runs one action.
// Every action must be in the list the game returned for this connection.
const wheelMarks={
  greet:'M9 28V12q0-3 2-3t2 3v5-10q0-3 2-3t2 3v9-7q0-3 2-3t2 3v8q3-4 5-2l-6 9q-3 4-9 4',
  signal:'M4 14h13V7l11 9-11 9v-7H4Z',
  cheer:'M16 3l3 9 9 1-7 6 3 9-8-5-8 5 3-9-7-6 9-1Z',
  taunt:'M5 5h22v16H16l-7 7v-7H5ZM11 13h.1M16 13h.1M21 13h.1',
  mood:'M4 16a12 12 0 1 0 24 0 12 12 0 1 0-24 0M11 13v-2m10 2v-2M11 21q5-4 10 0',
  other:'M7 16h.1M16 16h.1M25 16h.1',
  modes:'M16 3v8M16 21v8M3 16h8M21 16h8M16 11a5 5 0 1 0 .1 0',
  emergency:'M16 3 2 28h28ZM16 12v7m0 4v1',
  used:'M16 3l4 9 9 1-7 6 2 10-8-5-8 5 2-10-7-6 9-1Z'
};
// Original line icons, one per action, on the same 32 unit grid as the deck icons.
const emoteMarks={
  wave:'M9 28V12q0-3 2-3t2 3v5-10q0-3 2-3t2 3v9-7q0-3 2-3t2 3v8q3-4 5-2l-6 9q-3 4-9 4M3 11q0-4 4-7M26 4q4 2 4 6',
  greet:'M3 12l7-4 6 3 6-3 7 4M3 21l5 1 6 5q2 1 4-1l8-6 3 1M16 11l-5 6q2 3 5 0l3-1 7 5',
  salute:'M13 7a6 6 0 1 0 .1 0M4 29q0-8 9-8t9 8M18 9l10-5M28 4v6',
  bow:'M23 8a4 4 0 1 0 .1 0M20 14q-11-3-12 6v9M12 17l2 8',
  attention:'M16 3a4 4 0 1 0 .1 0M12 13h8M12 13v9M20 13v9M14 15v15M18 15v15',
  atease:'M16 3a4 4 0 1 0 .1 0M16 12v9M16 13l-7 4 5 4M16 13l7 4-5 4M16 21l-5 9M16 21l5 9',
  point:'M4 14h13V7l11 9-11 9v-7H4Z',
  come:'M27 5q1 15-18 15M15 13l-7 7 7 7',
  wait:'M16 4a12 12 0 1 0 .1 0M16 9v8l5 3',
  agree:'M5 14h5v14H5ZM10 15l5-11q4 0 3 5l-1 4h9q2 0 2 3l-3 10q-1 2-3 2H10',
  disagree:'M5 18h5V4H5ZM10 17l5 11q4 0 3-5l-1-4h9q2 0 2-3L25 6q-1-2-3-2H10',
  launch:'M16 3q7 6 5 17H11Q9 9 16 3ZM11 14l-5 6v5l5-4M21 14l5 6v5l-5-4M14 24v5M18 24v5',
  sit:'M11 3a4 4 0 1 0 .1 0M11 12v9h10v8M5 14v13h8',
  whistle:'M5 18a7 7 0 1 0 14 0 7 7 0 1 0-14 0M12 11h16v5h-9M10 3v4M16 2v5M22 3v4',
  cheer:'M16 7a4 4 0 1 0 .1 0M16 16v7M16 17 7 5M16 17l9-12M16 23l-5 7M16 23l5 7',
  clap:'M7 27l-3-9L14 7q3 0 2 3l-5 6M11 29l15-13q1-4-2-3l-9 8M20 2v5M27 5l-3 4M14 1v3',
  dance:'M19 2a4 4 0 1 0 .1 0M17 11l-3 9 6 4-2 6M14 20l-7 8M17 12l8 3 3-5M17 12l-9 1-2-6',
  laugh:'M4 16a12 12 0 1 0 24 0 12 12 0 1 0-24 0M9 13l3-2 2 2M18 13l2-2 3 2M9 17h14q-1 7-7 7t-7-7Z',
  flex:'M4 27V15q0-4 4-3l4 4q2-4 1-11h5q2 7 0 11 10-2 10 6 0 5-8 5Z',
  gloat:'M4 10l6 6 6-10 6 10 6-6-2 16H6Z',
  taunt:'M5 5h22v16H16l-7 7v-7H5ZM11 13h.1M16 13h.1M21 13h.1',
  rude:'M5 5h22v16H16l-7 7v-7H5ZM12 9l8 8M20 9l-8 8',
  threaten:'M8 11h17v10q0 6-6 6h-5q-6 0-6-6ZM13 11v6M17 11v6M21 11v6M8 18H4v-5h4',
  chicken:'M20 5q-6 0-6 6Q5 11 4 19q3 6 11 6 9 0 9-11l5-2-5-3q0-4-4-4ZM13 25v5M18 25v4M20 10h.1',
  blah:'M5 5h22v16H16l-7 7v-7H5ZM10 10h12M10 15h8',
  angry:'M4 16a12 12 0 1 0 24 0 12 12 0 1 0-24 0M9 10l4 3M23 10l-4 3M11 23q5-6 10 0',
  bored:'M4 16a12 12 0 1 0 24 0 12 12 0 1 0-24 0M9 13h5M18 13h5M11 21h10',
  cry:'M4 16a12 12 0 1 0 24 0 12 12 0 1 0-24 0M11 12h.1M21 12h.1M11 23q5-5 10 0M10 16v4M22 16v4',
  gasp:'M4 16a12 12 0 1 0 24 0 12 12 0 1 0-24 0M11 12h.1M21 12h.1M16 17a3 3 0 1 0 .1 0',
  sleep:'M4 6h9L4 17h9M18 14h9l-9 12h9',
  burp:'M10 17a5 5 0 1 0 .1 0M20 10a4 4 0 1 0 .1 0M26 4a2 2 0 1 0 .1 0',
  smell:'M9 28q-5-6 0-12t0-12M17 28q-5-6 0-12t0-12M25 28q-5-6 0-12t0-12',
  flirt:'M16 28 5 17Q-1 7 8 6q5 0 8 5 3-5 8-5 9 1 3 11Z',
  failure:'M16 4a12 12 0 1 0 .1 0M11 11l10 10M21 11 11 21'
};
const actionMarks={
  doors:'M8 4h16v24H8ZM20 16h.1',
  locks:'M8 14h16v14H8ZM11 14V9a5 5 0 0 1 10 0v5M16 19v4',
  v_transform_cycle:'M5 10h20l-5-5M27 22H7l5 5',
  v_atc_loading_area_request:'M4 10l12-6 12 6v13l-12 6-12-6ZM4 10l12 6 12-6M16 16v13',
  v_toggle_docking_request:'M4 7h8v18H4M28 7h-8v18h8M12 16h8',
  v_inc_scan_focus_level:'M14 4a10 10 0 1 0 .1 0M21 22l7 7M14 10v8M10 14h8',
  v_dec_scan_focus_level:'M14 4a10 10 0 1 0 .1 0M21 22l7 7M10 14h8',
  v_set_salvage_mode:'M5 27 19 13M16 5l11 11-4 4L12 9Z',
  turret:'M7 27h18v-6H7ZM11 21v-7h9v7M20 17l9-8',
  v_toggle_mining_laser_type:'M3 16h15M22 7l-4 9 4 9M24 16h5M25 9l3-2M25 23l3 2',
  module:'M6 9h20v14H6ZM11 4v5M21 4v5M11 23v5M21 23v5',
  v_salvage_focus_all_heads:'M6 5v22M16 5v22M26 5v22',
  v_salvage_focus_fracture:'M19 3 10 15h7l-5 14',
  v_salvage_focus_disintegrate:'M5 5h9v9H5ZM19 8h4v4h-4ZM8 19h4v4H8ZM18 18h3v3h-3ZM26 15h2v2h-2ZM24 25h2v2h-2Z',
  v_eject:'M16 4 5 18h22ZM5 25h22',
  v_emergency_exit:'M14 4H5v24h9M12 16h16M22 10l6 6-6 6',
  v_self_destruct:'M16 2l3 8 8-4-4 8 7 2-7 3 4 8-8-4-3 8-3-8-8 4 4-8-7-3 7-2-4-8 8 4Z',
  v_jettison_volatile_cargo:'M9 3h14v12H9ZM16 19v10M10 23l6 6 6-6'
};
const sharedMarks={mode:'speed',ready:'heading',gsafe:'shields',stability:'esp',proximity:'radar',gravityComp:'gear',wind:'cruise',shieldGen:'shields',
  advancedHud:'mfd',flightNight:'lights',gimbals:'weapons',stagger:'weapons',precision:'weapons',lag:'weapons',singlePip:'weapons',fadePips:'weapons',
  starmap:'nav',travel:'arrow',v_ifcs_reset_gmeter_max:'reset',v_engineering_assignment_reset:'reset',v_scanning_trigger_scan:'scan',v_target_hail:'atc',
  v_set_flight_mode:'speed',v_set_guns_mode:'weapons',v_set_scan_mode:'scan',v_set_quantum_mode:'arrow',v_set_mining_mode:'mining',v_set_refuel_mode:'fuel',
  v_salvage_toggle_gimbal_mode:'weapons'};
const glyphLines=k=>vector.glyph(k).replace(/^<svg[^>]*>|<\/svg>$/g,'');
function actionMark(id){
  const drawn=actionMarks[id]||(id.startsWith('v_enter_remote_turret')?actionMarks.turret:id.startsWith('v_mining_use_consumable')?actionMarks.module:'');
  if(drawn)return '<path d="'+drawn+'"/>';
  const assigned=/^v_engineering_assignment_(weapons|engine|shields)_increase$/.exec(id)?.[1];
  return glyphLines(assigned?(assigned==='engine'?'engines':assigned):sharedMarks[id]||id);
}
const wheelColors={flight:'#70def0',assists:'#7fb0ff',power:'#ffd84d',weapons:'#ff9a6b',landing:'#5fe0ae',scan:'#b3a4ff',modes:'#6fd3c4',work:'#dcb06c',emergency:'#ff6a75',
  greet:'#5fe0ae',signal:'#7fb0ff',cheer:'#ffd84d',taunt:'#ff9a6b',mood:'#c9a0ff',used:'#edf9ff'};
// Counts stay on this PC. The order is fixed while a wheel is open so nothing moves under a finger.
const wheelUse=(()=>{
  const key='edge-systems.wheelUse.v1';
  function read(){
    try{const saved=JSON.parse(localStorage.getItem(key));return saved&&typeof saved==='object'&&!Array.isArray(saved)?saved:{}}catch{return {}}
  }
  return {
    top(id){return Object.entries(read()[id]||{}).filter(([,n])=>Number.isFinite(n)).sort((a,b)=>b[1]-a[1]).map(([name])=>name)},
    add(id,name){
      const all=read();
      all[id]={...all[id],[name]:(Number(all[id]?.[name])||0)+1};
      try{localStorage.setItem(key,JSON.stringify(all))}catch{}
    }
  };
})();
const wheelPoint=(r,a)=>(r*Math.sin(a*Math.PI/180)).toFixed(1)+' '+(-r*Math.cos(a*Math.PI/180)).toFixed(1);
function wheelWedge(inner,outer,from,to){
  return 'M'+wheelPoint(outer,from)+'A'+outer+' '+outer+' 0 0 1 '+wheelPoint(outer,to)+
    'L'+wheelPoint(inner,to)+'A'+inner+' '+inner+' 0 0 0 '+wheelPoint(inner,from)+'Z';
}
function wheelLines(label){
  if(label.length<=10||!label.includes(' '))return [label];
  const words=label.split(' ');
  let first=words.shift();
  while(words.length>1&&(first+' '+words[0]).length<=11)first+=' '+words.shift();
  return [first,words.join(' ')];
}
function radialWheel(id,{ready,groups,run,note}){
  let chosen='',stamp='',shown='',ranked=[];
  const dialog=()=>$(id);
  function available(){
    const list=groups().filter(g=>g.items.length);
    // Emergency actions are never offered as a shortcut.
    const safe=list.filter(g=>!g.risky).flatMap(g=>g.items),used=ranked.map(k=>safe.find(i=>i.id===k)).filter(Boolean).slice(0,6);
    if(used.length>=3)list.push({key:'used',label:'Most used',icon:'<path d="'+wheelMarks.used+'"/>',items:used});
    return list;
  }
  function draw(tapped=false){
    const list=available();
    if(!ready()||!list.length){close();return}
    const group=list.find(g=>g.key===chosen)||list[0];
    chosen=group.key;
    const next=JSON.stringify([list.map(g=>g.key),group,note()]);
    if(next===stamp)return;
    // A background update must not replace the wedge under a finger. A finished tap may.
    if(stamp&&!tapped&&dialog().querySelector('[data-pick]:active'))return;
    stamp=next;
    const step=360/list.length;
    const color=g=>'--g:'+(wheelColors[g.key]||'var(--a)');
    const inner=list.map((g,i)=>{
      const middle=i*step,half=Math.min(step,60)/2-.8,at=wheelPoint(136,middle).split(' ').map(Number);
      return '<g role="button" tabindex="0" data-pick="group" data-group="'+g.key+'" class="'+(g===group?'chosen ':'')+(g.risky?'risky':'')+'" aria-pressed="'+(g===group)+'" style="'+color(g)+'">'+
        '<path class="wedge" d="'+wheelWedge(86,186,middle-half,middle+half)+'"/><svg class="mark" x="'+(at[0]-15)+'" y="'+(at[1]-27)+'" width="30" height="30" viewBox="0 0 32 32">'+g.icon+'</svg>'+
        '<text x="'+at[0]+'" y="'+(at[1]+21)+'">'+escapeText(g.label)+'</text></g>';
    }).join('');
    // Actions fan out around their group, so each group always opens in the same place.
    const items=group.items,width=Math.min(42,360/items.length),centre=list.indexOf(group)*step;
    const outer=items.map((item,i)=>{
      const middle=centre+(i-(items.length-1)/2)*width,at=wheelPoint(258,middle).split(' ').map(Number);
      const lines=wheelLines(item.label),rows=lines.length+(item.state?1:0),head=item.icon?32:0,top=at[1]-(rows*20+head)/2+head+15;
      return '<g role="button" tabindex="'+(item.off?-1:0)+'" data-pick="action" data-'+(id==='gestures'?'emote':'wheel')+'="'+escapeText(item.id)+'" class="'+
        (item.off?'off ':'')+(item.lit?'lit ':'')+(group.risky?'risky':'')+'" aria-disabled="'+!!item.off+'" style="--i:'+i+';'+color(group)+'">'+
        '<path class="wedge" d="'+wheelWedge(196,322,middle-width/2+.6,middle+width/2-.6)+'"/>'+
        (item.icon?'<svg class="mark" x="'+(at[0]-14)+'" y="'+(top-15-head).toFixed(1)+'" width="28" height="28" viewBox="0 0 32 32">'+item.icon+'</svg>':'')+
        lines.map((line,n)=>'<text x="'+at[0]+'" y="'+(top+n*20).toFixed(1)+'">'+escapeText(line)+'</text>').join('')+
        (item.state?'<text class="state" x="'+at[0]+'" y="'+(top+lines.length*20).toFixed(1)+'">'+escapeText(item.state)+'</text>':'')+'</g>';
    }).join('');
    const svg=dialog().querySelector('.dial');
    svg.classList.toggle('fresh',shown!==chosen);
    shown=chosen;
    svg.classList.toggle('many',list.length>9);
    svg.innerHTML='<circle class="rim" r="326"/><circle class="rim" r="191"/>'+inner+outer;
    dialog().querySelector('.wheelGroup').textContent=group.label;
    dialog().querySelector('.wheelNote').textContent=note();
  }
  function pick(e){
    const wedge=e.target.closest('[data-pick]');
    if(!wedge||!e.isTrusted||!ready())return;
    if(wedge.dataset.pick==='group'){chosen=wedge.dataset.group;draw(true);return}
    const key=wedge.dataset.wheel||wedge.dataset.emote;
    const group=available().find(g=>g.key===chosen),item=group?.items.find(i=>i.id===key);
    if(item&&!item.off&&!tapLock.stop()){
      if(!group.risky)wheelUse.add(id,key);
      run(item);if(dialog().open)draw(true);
    }
  }
  function open(){
    if(!ready()||!groups().some(g=>g.items.length)||tapLock.stop())return;
    stamp=shown='';ranked=wheelUse.top(id);
    show(id);draw();
  }
  function close(){if(dialog().open)dialog().close()}
  function init(){
    const svg=dialog().querySelector('.dial');
    svg.addEventListener('click',pick);
    svg.addEventListener('keydown',e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();pick(e)}});
  }
  return {init,open,close,seated:()=>!remote&&ready(),update:()=>{if(dialog().open)draw()}};
}

const emoteGroups=[
  ['greet','Greet',['wave','greet','salute','bow','attention','atease']],
  ['signal','Signal',['point','come','wait','agree','disagree','launch','sit','whistle']],
  ['cheer','Celebrate',['cheer','clap','dance','laugh','flex','gloat']],
  ['taunt','Taunt',['taunt','rude','threaten','chicken','blah','angry']],
  ['mood','Mood',['bored','cry','gasp','sleep','burp','smell','flirt','failure']]
];
const emoteItem=name=>({id:name,label:({emote_atease:'at ease'})[name]||name.slice(6).replaceAll('_',' '),
  icon:Object.hasOwn(emoteMarks,name.slice(6))?'<path d="'+emoteMarks[name.slice(6)]+'"/>':''});
// The wheels and the Deck share these lists.
const emoteActions={
  groups(){
    const names=suitHud.emotes(),known=new Set();
    const list=emoteGroups.map(([key,label,all])=>({key,label,icon:'<path d="'+wheelMarks[key]+'"/>',
      items:all.map(n=>'emote_'+n).filter(n=>names.includes(n)&&known.add(n)).map(emoteItem)}));
    // A later game update may add emotes. Keep every one reachable.
    const rest=names.filter(n=>!known.has(n));
    for(let i=0;i<rest.length;i+=10)list.push({key:'other'+i,label:rest.length>10?'More '+(i/10+1):'More',
      icon:'<path d="'+wheelMarks.other+'"/>',items:rest.slice(i,i+10).map(emoteItem)});
    return list;
  },
  run(item){requestCommand(item.id,false,0,true)}
};
const emoteWheel=radialWheel('gestures',{
  ready:()=>suitHud.ready(),
  note:()=>'One tap plays the emote and closes the wheel.',
  groups:emoteActions.groups,
  run(item){emoteWheel.close();emoteActions.run(item)}
});

// A string is a control with its own availability rules. A pair is a plain game action.
const shipGroups=[
  ['flight','Flight','speed',['mode','coupled','vtol','cruise','limiter','gsafe','esp',['v_transform_cycle','Transform']]],
  ['assists','Assists','coupled',['stability','proximity','gravityComp','wind','advancedHud','flightNight',['v_ifcs_reset_gmeter_max','Reset G meter']]],
  ['power','Power','power',['power','engines','shieldGen','weapons',
    [allocationName('weapons'),'Weapons +'],[allocationName('engine'),'Engines +'],[allocationName('shields'),'Shields +'],['v_engineering_assignment_reset','Reset priority']]],
  ['weapons','Weapons','weapons',['decoy','noise','gimbals','stagger','precision','lag','singlePip','fadePips']],
  ['landing','Landing','gear',['ready','gear','lights','atc',['v_atc_loading_area_request','Loading area'],['v_toggle_docking_request','Docking'],'doors','locks']],
  ['scan','Scan & QT','scan',['ping',['v_scanning_trigger_scan','Scan'],['v_inc_scan_focus_level','Focus +'],['v_dec_scan_focus_level','Focus -'],
    ['v_target_hail','Hail target'],'starmap','travel']],
  ['modes','Seat mode','',[['v_set_flight_mode','Flight'],['v_set_guns_mode','Guns'],['v_set_scan_mode','Scan'],['v_set_quantum_mode','Quantum'],['v_set_mining_mode','Mining'],
    ['v_set_salvage_mode','Salvage'],['v_set_refuel_mode','Refuel'],['v_enter_remote_turret_1','Turret 1'],['v_enter_remote_turret_2','Turret 2'],['v_enter_remote_turret_3','Turret 3']]],
  ['work','Industry','mining',[['v_toggle_mining_laser_type','Laser type'],['v_mining_use_consumable1','Module 1'],['v_mining_use_consumable2','Module 2'],['v_mining_use_consumable3','Module 3'],
    ['v_salvage_toggle_gimbal_mode','Salvage gimbal'],['v_salvage_focus_all_heads','All heads'],['v_salvage_focus_fracture','Fracture'],['v_salvage_focus_disintegrate','Break down']]],
  ['emergency','Emergency','',[['v_eject','Eject'],['v_emergency_exit','Emergency exit'],['v_self_destruct','Self destruct'],['v_jettison_volatile_cargo','Jettison cargo']]]
];
function allocationName(system){return 'v_engineering_assignment_'+system+'_increase'}
const shipLabel=entry=>({ready:'Flight ready',atc:'Call ATC',power:'Plant',engines:'Engines',shieldGen:'Shields',weapons:'Weapons',
  decoy:'Decoy',noise:'Noise',doors:'All doors',locks:'Door locks'})[entry]||flightKeys.labels[entry];
const shipActions={
  ready:()=>!editing&&['Live','Demo'].includes(mode)&&!!data.ship&&data.context!=='foot'&&!(mode==='Live'&&data.stance!=='Seated'),
  groups:()=>shipGroups.map(([key,label,icon,entries])=>({key,label,risky:key==='emergency',
    icon:icon?glyphLines(icon):'<path d="'+wheelMarks[key]+'"/>',
    items:entries.flatMap(entry=>{
      if(typeof entry!=='string'){
        const [name,text]=entry,power=powerAssignments.has(name);
        if(!actions.includes(name)&&!fallbackKey(name))return [];
        return [{id:name,label:text,icon:actionMark(name),off:power?!powerAvailable(name):blocked(name)}];
      }
      const name=controlName(entry),stock=controlNames[entry]||flightCommands[entry];
      if(!name&&!actions.includes(stock))return [];
      const pod=entry==='decoy'||entry==='noise',value=pod?String(podCount(entry)):data[entry];
      const state=stock&&blocked(stock)?'Landed':typeof value==='string'?value:'';
      return [{id:entry,icon:actionMark(entry),label:shipLabel(entry),state,lit:['On','Deployed'].includes(value),off:!name}];
    })})),
  run(item){
    const name=Object.hasOwn(controlNames,item.id)||Object.hasOwn(flightCommands,item.id)?controlName(item.id):item.id;
    // Calls that reach other people keep the review step used on the Comms display.
    if(name)requestCommand(name,Object.hasOwn(commsCommands,name)&&name!==controlNames.atc);
  }
};
const shipWheel=radialWheel('shipWheel',{
  ready:()=>!pinned&&shipActions.ready(),
  note:()=>$('toast').textContent||'Tap a group, then an action. One tap sends one action.',
  groups:shipActions.groups,
  run:shipActions.run
});
const wheels={
  init(){
    emoteWheel.init();shipWheel.init();
    const tap=e=>{
      if(!e.isTrusted||!e.target.closest('.shipTap')||!shipWheel.seated())return;
      if(actions.length)shipWheel.open();
      else notify('Game buttons are off. Turn them on when you connect to use the ship wheel.');
    };
    $('grid').addEventListener('click',tap);
    $('grid').addEventListener('keydown',e=>{if(e.key==='Enter'||e.key===' ')tap(e)});
  },
  update(){
    emoteWheel.update();shipWheel.update();
  }
};

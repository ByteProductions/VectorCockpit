'use strict';
// Manual inputs and local planning records live apart from telemetry and layouts.
const bookKey='edge-systems.planner.v1';
let book={crew:[],operations:[],recipes:[],refinery:[]};
try {Object.assign(book,JSON.parse(localStorage.getItem(bookKey)))}catch{}
function storeBook(){
  try{localStorage.setItem(bookKey,JSON.stringify(book))}catch{notify('Could not save this entry')}
  refreshBook();
}
function refreshBook(){
  document.querySelectorAll('.workbench').forEach(el=>toolWidgets[el.parentElement.className].mount(el));
  if($('refineryView').open)refinery.mount($('orderList'));
  refinery.tick();
}
function input(name,type='text',value=''){
  const l=document.createElement('label'),i=document.createElement('input');
  l.textContent=name;i.type=type;i.value=value;i.maxLength=120;i.autocomplete='off';
  if(type==='number'){i.min=0;i.step='any'}
  l.append(i);return l;
}
const tables={
  crew:['Crew member','Callsign','Role','Ship','Squad'],
  operations:['Operation','Operation name','When (local)','Rally point','Roles needed'],
  recipes:['Blueprint','Item','Materials · e.g. Gold x 0.5 SCU, Hadanite x 7','Mission or source','Location','Craft time']
};
function entry(k,record,draft){
  if(k==='refinery')return refinery.edit(record);
  $('entry').classList.remove('orderForm');
  $('orderTotals').hidden=true;
  $('inputs').oninput=null;
  const [name,...fields]=tables[k],values=record?.values||draft?.values||[];
  $('entryTitle').textContent=[name,(record||draft)?.source].filter(Boolean).join(' · ');
  $('entryError').textContent='';
  $('inputs').replaceChildren(...fields.map((f,i)=>input(f,k==='operations'&&i===1?'datetime-local':'text',values[i]??'')));
  if(k==='recipes'){
    for(const field of $('inputs').children)field.lastChild.maxLength=4096;
    $('inputs').children[1].style.gridColumn='1 / -1';
  }
  $('record').onclick=()=>{
    const v=[...$('inputs').querySelectorAll('input')].map(i=>i.value.trim());
    if(!v[0]||((k==='recipes'||k==='operations')&&!v[1])||(k==='recipes'&&!materials(v[1]).length)){
      $('entryError').textContent='Enter a name and the required details.';return;
    }
    const r=record||{done:[],complete:false,source:draft?.source};
    r.values=v;
    if(!record)book[k].unshift(r);
    if(k==='recipes')blueprints.pick(r);
    $('entry').close();storeBook();
  };
  show('entry');
}
function requirements(text){
  const parts=new Map();
  for(const part of text.split(',')){
    const [,name,amount]=part.trim().match(/^(.+?)\s+[x×]\s*(\d+(?:\.\d+)?(?:\s+SCU)?)$/i)||[null,part.trim(),''];
    if(name)parts.set(name.trim(),amount);
  }
  return parts;
}
function materials(text){return [...requirements(text).keys()]}
function targets(){
  return [...new Set(book.recipes.filter(r=>!r.complete).flatMap(r=>materials(r.values[1]).filter(m=>!r.done.includes(m))))];
}
function notebook(el,k){
  const [name]=tables[k],rows=document.createElement('div');
  rows.className='scroll';
  const add=button('+ '+name,()=>entry(k));
  el.replaceChildren(add,rows);
  const filter=input('Search '+name.toLowerCase(),'search');
  if(book[k].length)el.insertBefore(filter,rows);
  function draw(){
    const query=filter.lastChild.value.toLowerCase();
    rows.replaceChildren();
    for(const r of book[k].filter(r=>r.values.join(' ').toLowerCase().includes(query))){
      const [first,...rest]=r.values,div=document.createElement('div');
      div.className='record';
      const edit=button(first,()=>entry(k,r));edit.title='Edit '+first;
      div.append(edit);
      const detail=document.createElement('div');
      detail.textContent=rest.filter(Boolean).join(' · ');div.append(detail);
      if(k!=='crew')div.append(button(r.complete?'Reopen':'Mark complete',()=>{r.complete=!r.complete;storeBook()}));
      if(r.complete)div.classList.add('finished');
      rows.append(div);
    }
    if(!rows.childElementCount)rows.innerHTML=empty(query?'No results':{
      crew:'Build a local roster by callsign, role, ship and squad. No public presence or invitations.',
      operations:'Schedule a local operation with a rally point and roles. No messages are sent.'
    }[k]);
  }
  filter.oninput=draw;draw();
}
// Ship mining reference and threshold sources are documented in README.md.
const ores={Quantanium:3170,Stileron:3185,Savrilium:3200,Ouratite:3370,Riccite:3385,Lindinium:3400,Beryl:3540,Taranite:3555,Borase:3570,Gold:3585,Bexalite:3600,Laranite:3825,Aslarite:3840,Titanium:3855,Tungsten:3870,Agricium:3885,Torite:3900,Hephaestanite:4180,Tin:4195,Quartz:4210,Corundum:4225,Copper:4240,Silicon:4255,Iron:4270,Aluminum:4285,Ice:4300};
// Unmodified head reference [size, max power, resistance modifier %, optimal range m].
const heads={
  'Arbor MH1':[1,1890,25,60],'Helix I':[1,3150,-30,15],'Hofstede S1':[1,2100,-30,45],
  'Impact I':[1,2100,10,45],'Klein S1':[1,2220,-45,45],'Lancet MH1':[1,2520,0,30],'Pitman':[1,3150,25,40],
  'Arbor MH2':[2,2400,25,90],'Helix II':[2,4080,-30,30],'Hofstede S2':[2,3360,-30,60],
  'Impact II':[2,3360,10,60],'Klein S2':[2,3600,-45,60],'Lancet MH2':[2,3600,0,45]
};
const oreNamed=name=>Object.keys(ores).find(o=>o.toLowerCase()===name.toLowerCase());
const laserKey='edge-systems.mining.head';
const scanState={};
function miner(s){
  if(s.stance!=='Seated'||s.vehicleType!=='Spaceship'||!s.ship||s.context==='foot')return;
  // The cargo OX shares its schematic with the mining Golem.
  const label=fleet.lookup(s.ship)?.label;
  if(label==='Golem'&&/golem[\W_]*ox/i.test(s.ship))return;
  if(['Prospector','MOLE','Golem','Hyūn','Arrastra','Orion'].includes(label))return label;
}
const headCode=name=>name.toLowerCase().replace(/_\d{6,}$/,'').replace(/[\s_-]/g,'').replace(/mining(?:laser|head)$/,'');
const headCodes=new Map(Object.keys(heads).map(name=>[headCode(name),name]));
function identifyHead(name){return headCodes.get(headCode(name||''))}
let headKey=laserKey,reportedHeads=[],overrideHead=null;
function syncMining(){
  const seated=mode==='Live'&&data.stance==='Seated'&&data.vehicleType==='Spaceship'&&data.context!=='foot';
  const ship=seated&&miner(data);
  const names=seated?[...new Set((data.armament||[]).map(w=>identifyHead(w.name)).filter(Boolean))].sort():[];
  const tab=config.pages.find(p=>p.id==='mining'&&!p.hidden);
  $('miningButton').hidden=editing||!!pinned||!tab||page.id!=='flight'||!(ship||names.length||seated&&data.context==='mining');
  const slot=ship==='MOLE'?(data.seat||'').replace(/_\d{6,}$/,''):'';
  const variant=ship&&fleet.teach(data.ship)?ship+' Teach':ship;
  const nextKey=seated&&data.ship?laserKey+'.'+(variant||data.ship)+'.'+slot:laserKey;
  if(nextKey===headKey&&names.join()===reportedHeads.join())return;
  if(document.querySelector('#orePad[open],#laserPicker[open],.fracture input:focus,.fracture button:active'))return;
  headKey=nextKey;reportedHeads=names;overrideHead=null;
  document.querySelectorAll('.fracture .workbench').forEach(fracture);
}
function readHead(){
  if(overrideHead)return overrideHead;
  if(reportedHeads.length===1)return reportedHeads[0];
  try{const name=localStorage.getItem(headKey);if(Object.hasOwn(heads,name))return name}catch{}
  return 'Manual';
}
function miningField(label,key){
  const wrap=document.createElement('div'),field=input(label,'number',scanState[key]);
  const box=field.lastChild;
  wrap.className='miningField';
  box.dataset.reading=key;
  box.inputMode=key==='rs'?'numeric':'decimal';
  if(key==='rs'){box.min=1;box.step=1}
  if(key==='raw'||key==='effective')box.max=99.99;
  box.oninput=()=>{scanState[key]=box.value};
  wrap.append(field,numberPad(box,label,key));
  return wrap;
}
function numberPad(box,label,key){
  const pad=button('123',()=>{
    let value='',fresh=true;
    const draw=()=>{
      $('oreValue').textContent=fresh?box.value||'—':value||'—';
      $('oreApply').disabled=value==='.';
    };
    $('oreTitle').textContent=label;
    $('oreKeys').replaceChildren(...'789456123.0⌫'.split('').map(c=>{
      const digit=button(c,()=>{
        if(fresh&&c==='⌫')value=box.value;
        fresh=false;
        if(c==='⌫')value=value.slice(0,-1);
        else if(value.length<10&&!(c==='.'&&value.includes('.')))value+=c;
        draw();
      });
      digit.dataset.digit=c;digit.disabled=c==='.'&&box.step==='1';return digit;
    }));
    $('oreClear').onclick=()=>{fresh=false;value='';draw()};
    $('oreApply').onclick=()=>{
      if(!fresh){
        box.value=value.endsWith('.')?value.slice(0,-1):value;
        box.dispatchEvent(new Event('input',{bubbles:true}));
      }
      $('orePad').close();
    };
    draw();show('orePad');
  });
  pad.dataset.pad=key;pad.setAttribute('aria-label','Keypad for '+label);
  return pad;
}
function signatures(rs){
  if(!Number.isSafeInteger(rs)||rs<=0)return [];
  const wanted=targets().map(n=>n.toLowerCase());
  return Object.entries(ores).filter(([,base])=>rs%base===0).map(([name,base])=>{
    const count=rs/base;
    return '<button class="rockHit" data-ore="'+name+'">'+vector.oreArt+'<strong>'+(wanted.includes(name.toLowerCase())?'★ ':'')+name+'</strong><span><b>'+count+(count===1?' rock':' rocks')+'</b><small>'+count+' × '+base+'</small></span></button>';
  });
}
// What one to six rocks of each ore scan as. Blueprint targets come first.
function rockTable(rs){
  const wanted=targets().map(n=>n.toLowerCase()),counts=[1,2,3,4,5,6];
  const rows=Object.entries(ores).map(([name,base])=>({name,base,target:wanted.includes(name.toLowerCase())})).sort((a,b)=>b.target-a.target);
  return '<div class="rockHead"><span>Rocks</span>'+counts.map(n=>'<span>'+n+'</span>').join('')+'</div>'+rows.map(r=>
    '<button class="rockRow'+(r.target?' target':'')+'" data-ore="'+r.name+'"><span>'+(r.target?'★ ':'')+r.name+'</span>'+
    counts.map(n=>'<span'+(n*r.base===rs?' class="hit"':'')+'>'+n*r.base+'</span>').join('')+'</button>').join('');
}
function scan(el){
  const field=miningField('RS number · type it from your scanner','rs');
  const answer=document.createElement('div'),results=document.createElement('div');
  answer.className='rockAnswer';results.className='scroll rockTable';
  const note=document.createElement('div');note.className='sourceNote';
  note.textContent='Values from a community chart built into the app. Not read from the game.';
  el.replaceChildren(field,answer,results,note);
  const draw=()=>{
    const box=field.querySelector('input');
    const blank=box.value===''&&!box.validity.badInput,rs=box.valueAsNumber,matches=signatures(rs);
    answer.innerHTML=matches.length?(matches.length>1?'<div class="caption">'+matches.length+' possible ores</div>':'')+matches.join(''):
      '<div class="rockNone">'+(blank?'Enter the RS number, or find it below':'No exact match. Check the number or scan a single rock.')+'</div>';
    results.innerHTML=rockTable(rs);
    const hit=results.querySelector('.hit')?.parentElement;
    results.scrollTop=hit?hit.offsetTop-results.firstElementChild.offsetHeight*2:0;
  };
  el.onclick=e=>{
    const ore=e.target.closest('[data-ore]')?.dataset.ore;
    if(!Object.hasOwn(ores,ore))return;
    entry('refinery');$('inputs').children[1].lastChild.value=ore;
  };
  field.oninput=draw;draw();
}
function breakEstimate(mass,resistance,power){
  if(![mass,resistance,power].every(Number.isFinite)||!(mass>0&&resistance>=0&&resistance<100&&power>0))return null;
  const required=mass/(5*(1-resistance/100)),percent=required*100/power;
  return Number.isFinite(percent)?{required,percent,resistance}:null;
}
function planRock(mass,resistance,name,manual){
  const head=Object.hasOwn(heads,name)?heads[name]:null;
  const power=head?head[1]:manual;
  if(!breakEstimate(mass,resistance,power))return null;
  const adjusted=resistance*(100+(head?.[2]??0))/100;
  const base=breakEstimate(mass,adjusted,power);
  const sabir=breakEstimate(mass,adjusted*.5,power);
  const optimax=breakEstimate(mass,adjusted*.7,power);
  const recommend=base?.percent<=100?'No gadget needed':sabir?.percent<=100?'Try Sabir':'More power needed';
  const verdict=base?.percent<=85?'Can break':base?.percent<=100?'Only just':sabir?.percent<=100?'Needs a gadget':'Can\'t break';
  return {base,sabir,optimax,recommend,power,verdict};
}
function powerShare(r){
  return r?(r.percent>100&&r.percent<100.1?'>100':r.percent.toFixed(1))+'%':'Out of range';
}
function pickHead(current,choose){
  $('laserReport').textContent=reportedHeads.length?'SDK weapon list · '+reportedHeads.join(', ')+' · Modules unknown':
    mode==='Live'&&miner(data)==='Golem'?'Golem stock head · Pitman S1 · Equipment and modules unverified':
    mode==='Live'&&miner(data)==='MOLE'&&fleet.teach(data.ship)?"Teach's stock heads · 1× Helix II + 2× Klein S2 · Seat and modules unverified":
    mode==='Live'?'No named head reported · Choose your setup manually':'Manual planning · No live equipment data';
  const compare=current!=='Manual'&&scanState.raw!==''&&planRock(+scanState.mass,+scanState.raw,current);
  $('laserTitle').textContent=compare?'Stock heads · power required':'Mining head';
  $('laserOptions').replaceChildren(...['Manual',...Object.keys(heads)].map(name=>{
    const opt=button(name,()=>{$('laserPicker').close();choose(name)});
    const head=heads[name],detail=document.createElement('small');
    detail.textContent=head?'S'+head[0]+' · '+head[1]+' · '+(head[2]>0?'+':'')+head[2]+'%':'Custom power';
    if(head&&compare){
      const r=planRock(+scanState.mass,+scanState.raw,name).base;
      detail.textContent='S'+head[0]+' · '+powerShare(r);
      if(name!==current)detail.className=r?.percent<=100?'ok':'caution';
    }
    if(reportedHeads.includes(name))opt.prepend('SDK · ');
    opt.append(detail);opt.dataset.laser=name;opt.classList.toggle('selected',name===current);
    return opt;
  }));
  show('laserPicker');
}
function fracture(el){
  const controls=document.createElement('div'),result=document.createElement('div');
  controls.className='fields';result.className='scroll';
  const name=readHead(),head=heads[name];
  const choose=button(name+' ▾',()=>pickHead(name,next=>{
    try{localStorage.setItem(headKey,next)}catch{notify('Could not save laser selection');return}
    overrideHead=reportedHeads.length===1&&reportedHeads[0]!==next?next:null;
    document.querySelectorAll('.fracture .workbench').forEach(fracture);
  }));
  choose.className='laserChoice';
  const laser=document.createElement('div');
  const source=reportedHeads.length===1&&!overrideHead?'SDK list':reportedHeads.length>1?'Multiple':head?'Saved':'Manual';
  laser.className='headField';laser.append('Head · '+source,choose);
  controls.append(laser,miningField('Rock mass','mass'),miningField(head?'Raw resistance %':'Effective resistance %',head?'raw':'effective'));
  if(head){
    const stats=document.createElement('div');stats.className='laserStats';
    stats.innerHTML='<b>'+head[1]+' power · '+head[3]+' m</b><span>Resistance '+(head[2]>0?'+':'')+head[2]+'%</span>';
    controls.append(stats);
  }else controls.append(miningField('Effective power','power'));
  el.replaceChildren(controls,result);
  function draw(){
    const values=[...controls.querySelectorAll('input')].map(i=>i.valueAsNumber);
    const plan=planRock(values[0],values[1],name,values[2]);
    if(!plan){
      result.innerHTML=empty(head?'Enter mass and raw resistance from the scan before applying head or gadget effects.':'Enter mass, effective resistance and total effective power. For stock head estimates, tap Manual.')+
        '<div class="caption">Resistance must be 0 to less than 100%.</div>';return;
    }
    const {base,sabir,optimax,recommend,power,verdict}=plan;
    const fits=base?.percent<=100;
    const suggested=!fits&&sabir?.percent<=100?sabir:base;
    result.innerHTML='<div class="advice '+({'Can break':'ok','Only just':'close','Needs a gadget':'caution'}[verdict]||'danger')+'"><strong>'+verdict+'</strong><b>'+powerShare(suggested)+'</b></div>'+
      track(suggested?.percent??100,true,verdict==='Can break'?'':verdict==='Can\'t break'?'levelCritical':'levelLow')+
      '<div class="adviceNote">'+recommend+' · '+(suggested===sabir&&!fits?'laser power with Sabir fitted':'share of laser power')+'</div>'+
      '<div class="mineDetail">No gadget · '+(base?powerShare(base)+' · '+Math.ceil(base.required)+' / '+power+' power · '+base.resistance.toFixed(1)+'% resistance':'Adjusted resistance ≥ 100%')+'</div>'+
      '<div class="mineOptions">'+[["Sabir",sabir,"+15% instability"],["OptiMax",optimax,"−30% window"]].map(([label,r,cost])=>
        '<div><span>'+label+'</span><b class="'+(r?.percent<=100?'ok':'caution')+'">'+powerShare(r)+'</b><small>'+cost+'</small></div>').join('')+'</div>'+
      '<div class="mineDetail">Estimate from community figures, not the game · one gadget at a time</div>';
  }
  controls.oninput=draw;draw();
}
// One shopping list across every unfinished blueprint. SCU and piece counts stay separate.
function gathering(){
  const rows=new Map();
  for(const r of book.recipes.filter(r=>!r.complete))for(const [name,amount] of requirements(r.values[1])){
    if(r.done.includes(name))continue;
    const id=name.toLowerCase(),row=rows.get(id)||{name,ore:oreNamed(name),scu:0,count:0,open:false,uses:[]},n=parseFloat(amount);
    if(!(n>0))row.open=true;
    else if(/scu/i.test(amount))row.scu+=n;
    else row.count+=n;
    row.uses.push(r.values[0]);rows.set(id,row);
  }
  return [...rows.values()].sort((a,b)=>!!b.ore-!!a.ore||b.uses.length-a.uses.length);
}
function gatherList(el){
  const rows=gathering();
  if(!rows.length){el.innerHTML=empty(book.recipes.length?'Everything on your list is gathered.':'Track a blueprint and its materials add up here.');return}
  const inner=r=>{
    const total=[r.scu&&+r.scu.toFixed(3)+' SCU',r.count&&'× '+ +r.count.toFixed(3)].filter(Boolean).join(' + ');
    return '<span><b>'+escapeText(r.name)+'</b><small>'+escapeText(r.uses.join(', '))+'</small></span><span><b>'+(total?total+(r.open?' +':''):'Amount not set')+'</b>'+(r.ore?'<small>RS '+ores[r.ore]+'</small>':'')+'</span>';
  };
  el.innerHTML='<div class="gatherCount"><strong>'+rows.length+'</strong> to gather</div><div class="scroll">'+rows.map(r=>r.ore?
    '<button class="gatherRow" data-ore="'+r.ore+'">'+inner(r)+'</button>':'<div class="gatherRow">'+inner(r)+'</div>').join('')+'</div>'+
    '<div class="sourceNote">Your own list. The app cannot see your inventory. RS is one rock, from a community chart.</div>';
  el.onclick=e=>{
    const ore=e.target.closest('[data-ore]')?.dataset.ore;
    if(!Object.hasOwn(ores,ore))return;
    entry('refinery');$('inputs').children[1].lastChild.value=ore;
  };
}
function parseBinds(xml){
  if(/<!DOCTYPE|<!ENTITY/i.test(xml))throw Error();
  const doc=new DOMParser().parseFromString(xml,'application/xml');
  if(doc.documentElement.nodeName!=='ActionMaps'||doc.querySelector('parsererror'))throw Error();
  return [...doc.querySelectorAll('actionmap > action > rebind')].map(n=>[
    n.parentElement.parentElement.getAttribute('name'),n.parentElement.getAttribute('name'),n.getAttribute('input')?.trim()
  ]).filter(r=>r.every(Boolean));
}
let binds=[];
function bindings(el){
  const file=input('Open exported ActionMaps XML · read only','file'),search=input('Find by map, action or input','search');
  file.lastChild.accept='.xml';const row=document.createElement('div');row.className='fields';row.append(file,search);
  const results=document.createElement('div');results.className='scroll';
  function draw(){
    const q=search.lastChild.value.toLowerCase();
    results.innerHTML=binds.filter(r=>r.join(' ').toLowerCase().includes(q)).map(([map,action,key])=>pair(map+' / '+action,key)).join('')||
      empty(binds.length?'No matching bindings':'Select an exported game profile. Only its explicit rebind entries appear here. Nothing is written to the game.');
  }
  search.oninput=draw;
  file.onchange=async()=>{
    const f=file.lastChild.files[0];if(!f)return;
    try{if(f.size>2*1024*1024)throw Error();const parsed=parseBinds(await f.text());if(!parsed.length)throw Error();binds=parsed;draw()}
    catch{file.lastChild.value='';notify('Choose an ActionMaps XML with bindings under 2 MiB.')}
  };
  el.replaceChildren(row,results);draw();
}
const toolWidgets={
  refinery:{name:'Refinery manager',size:[3,4],mount:refinery.mount},
  scan:{name:'RS lookup',size:[3,4],mount:scan},fracture:{name:'Fracture estimate',size:[4,4],mount:fracture},
  materials:{name:'Still to gather',size:[3,3],mount:gatherList},
  bindings:{name:'Keybind reference',size:[6,4],mount:bindings}
};
toolWidgets.recipes={name:'Blueprints',size:[6,4],mount:el=>blueprints.board(el)};
for(const [id,name] of Object.entries({crew:'Crew roster · local',operations:'Operations · local'}))
  toolWidgets[id]={name,size:[3,4],mount:el=>notebook(el,id)};

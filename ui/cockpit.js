'use strict';
const $ = id => document.getElementById(id);
const host = window.chrome?.webview;
const send = (type, data = {}) => host?.postMessage({type, connection, ...data});
const key = 'edge-systems.layout.v3';
const fields = {
  speed:['Velocity','m/s',1400], altitude:['Altitude','m'], radar:['Terrain','m'],
  heading:['Heading','°',360], climb:['Vertical speed','m/s'], gforce:['G-load','G',12],
  hydrogen:['Hydrogen','%',100], quantum:['Quantum','%',100], boost:['Boost','%',100],
  hull:['Hull','%',100], shields:['Shields','%',100], health:['Health','%',100],
  oxygen:['Oxygen','%',100], food:['Nutrition','%',100], water:['Hydration','%',100],
  pulse:['Heart rate','bpm',200], temperature:['Core temp','°C'], gravity:['Gravity','G'],
  pressure:['Pressure','atm'], outside:['Ambient','°C'], air:['Atmosphere'],
  gear:['Gear'], vtol:['VTOL'], coupled:['Coupled'], lights:['Lights'], mode:['Master mode'],
  power:['Plant'], engines:['Engines'], weapons:['Weapons'], cooling:['Coolers'],
  sensors:['Sensors'], life:['Life support'], location:['Location'], destination:['Destination'],
  eta:['Quantum ETA','s'], distance:['Distance','km']
};
const groups = {vehicle:'Active vehicle',drive:'Velocity',fuel:'Propellant',systems:'Power systems',
  flight:'Flight status',suit:'Suit vitals',survival:'Life signs',custom:'Custom readings',action:'Touch button'};
const demo = {ship:'Crusader C1 Spirit',maker:'Crusader Industries',mode:'SCM',hull:96,shields:82,
  speed:328,boost:74,altitude:7462,radar:4271,heading:271,climb:-4.6,gforce:2.4,hydrogen:85,quantum:62,
  gear:'Retracted',vtol:'Deployed',lights:'Off',coupled:'On',power:'On',engines:'On',weapons:'On',
  cooling:'On',sensors:'On',life:'On',health:98,oxygen:100,food:70,water:83,pulse:76,temperature:36.8,
  gravity:1,pressure:1,outside:16,air:'Safe',location:'ArcCorp',destination:'Hurston',eta:48,distance:806104};
const panel = (kind,x,y,w=2,h=1) => ({kind,x,y,w,h});
const defaults = {name:'VECTOR COCKPIT',font:'Bahnschrift',accent:'#70def0',base:'#06131f',pages:[
  {name:'Flight',items:[panel('vehicle',1,1,3,4),panel('drive',4,1,3,2),panel('altitude',7,1),
    panel('heading',9,1),panel('climb',7,2),panel('gforce',9,2),panel('fuel',11,1,2,2),
    panel('systems',4,3,4,2),panel('suit',8,3,3,2),panel('flight',11,3,2,2)]},
  {name:'On foot',items:[panel('survival',1,1,4,4),panel('pulse',5,1,3,2),panel('temperature',8,1,3,2),
    panel('air',11,1,2,2),panel('location',5,3,5,2),panel('gravity',10,3,3),panel('pressure',10,4,3)]},
  {name:'Systems',items:[panel('systems',1,1,5,2),panel('flight',6,1,3,2),panel('fuel',9,1,4,2),
    panel('destination',1,3,5,2),panel('distance',6,3,3,2),panel('eta',9,3,2,2),panel('radar',11,3,2,2)]},
  {name:'Controls',items:[]}
]};
installScreens();
let config = readLayout();
config.auto ??= true;
let page = config.pages.find(p=>!p.hidden), editing=false, data=demo, mode='Demo', actions=[], message='';
let timer, connection=0, savedLink=false, retryTimer, retryableLink=false;
function notify(s) {
  $('toast').textContent=s;
  clearTimeout(timer);
  timer=setTimeout(()=>$('toast').textContent='',3200);
}
function save(){
  if(editing&&['flight','ground'].includes(page.id))page.vector=false;
  try {localStorage.setItem(key,JSON.stringify(config))} catch {notify('Layout could not be saved to this profile.')}
  render();
}
const escapeText = s => String(s??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const title = p => p.label || groups[p.kind] || fields[p.kind]?.[0] || 'Panel';
const fmt = (v,k) => typeof v==='number' ? v.toLocaleString('en-US',{maximumFractionDigits:['pressure','gravity','temperature','gforce','climb','outside','radiation','loss','density','gpu','frameMs','mainMs','renderMs'].includes(k)?3:0}) : escapeText(v||'—');
const pct = v=> Math.max(0,Math.min(100,v||0));
const icons = {
  personal:'M10 1a4 4 0 1 0 .01 8A4 4 0 0 0 10 1M2 18v-2q8-10 16 0v2Z',
  oxygen:'M10 2a8 8 0 1 1-.1 0M10 6v8M6 10h8',
  temperature:'M8 12V4a2 2 0 1 1 4 0v8a4 4 0 1 1-4 0M14 5h4m-4 4h3',
  water:'M10 2Q4 10 4 12a6 6 0 0 0 12 0Q16 10 10 2Z',
  food:'M3 2v6h6V2M6 2v16M16 18V2q-4 3-4 9h4',
  air:'M2 7h11a3 3 0 1 0-3-3M2 10h15M2 13h9a3 3 0 1 1-3 3',
  gravity:'M10 1v13M4 8l6 6 6-6M2 18h16',
  radiation:'M10 9a1 1 0 1 0 .01 0M6 10H1Q1 5 6 2l2 5M14 10h5q0-5-5-8l-2 5M8 13l-3 5h10l-3-5',
  events:'M6 5h13M6 10h13M6 15h13M1 5h2M1 10h2M1 15h2',
  outside:'M6 12V4a2 2 0 1 1 4 0v8a4 4 0 1 1-4 0M15 3v6m-3-3h6',
  pressure:'M3 15a8 8 0 1 1 14 0M10 12l4-5M3 15h3m8 0h3',
  jurisdiction:'M10 2 3 5v5q0 5 7 8 7-3 7-8V5ZM7 10h6',
  location:'M10 18Q4 11 4 8a6 6 0 0 1 12 0q0 3-6 10M10 6a2 2 0 1 0 .1 0',
  gforce:'M10 2v16M5 7l5-5 5 5M3 13h4m6 0h4',
  radar:'M2 17h16M10 2v10m-4-4 4 4 4-4',
  condition:'M4 2h12v16H4ZM7 7l2 2 4-4M7 14h6',
  destination:'M5 18V2h11l-3 4 3 4H5',
  distance:'M2 10h16M5 7l-3 3 3 3m10-6 3 3-3 3',
  eta:'M10 2a8 8 0 1 0 .1 0M10 5v5l4 2',
  custom:'M3 5h14M3 10h14M3 15h14M7 3v4m6 1v4m-4 1v4',
  action:'M10 2v10M6 8l4 4 4-4M3 17h14',
  brief:'M3 2h14v16H3ZM6 6h8M6 10h8M6 14h5',
  vehicle:'M2 13 10 3l8 10-8-3zM10 10v8',drive:'m2 15 8-8 8 8M4 9l6-6 6 6',
  altitude:'m1 16 6-11 5 8 3-5 4 8z',heading:'M10 1a9 9 0 1 0 .01 0M6 14l2-6 6-2-2 6z',
  climb:'M10 1v18m-5-13 5-5 5 5M5 14l5 5 5-5',fuel:'M3 18V2h9v16M1 18h13M3 8h9m0 2h3v5q3 3 3-1V6l-3-3',
  suit:'M10 17 3 10C-3 3 7 0 10 6c3-6 13-3 7 4z',systems:'M11 1 3 12h6l-1 7 9-11h-6z',
  flight:'M10 1 2 4v5q0 6 8 10 8-4 8-10V4zM6 9l3 3 5-6'
};
// Use the same whole percentages the HUD displays. Missing telemetry is not zero.
const reserves=new Set(['health','oxygen','food','water','hull','shields','hydrogen','quantum','boost']);
function levelTone(n){
  if(!Number.isFinite(n))return '';
  const percent=Math.round(n);
  return percent<20?'levelCritical':percent<50?'levelLow':'';
}
// NAV can take the shield system offline. Keep charge and power readings independent.
function navShieldsOff(s=data){
  const shld=s.alerts?.[3];
  return s.mode==='Navigation'&&s.shields===0&&(s.faces||[]).every(n=>n===0)&&
    !(shld>=3)&&(shld===2||s.shieldGen==='Off'||s.emitters==='Off');
}
const shieldLabel=()=>navShieldsOff()?'Shields · NAV':'Shields';
const shieldTone=n=>navShieldsOff()?'shieldStandby':levelTone(n);
function readingTone(k){
  if(k==='shields')return shieldTone(data.shields);
  if(k==='air'&&data.air==='Unsafe'||k==='intoxication'&&data[k]===3)return 'levelCritical';
  if(k==='air'&&data.air==='Safe')return 'levelGood';
  if((k==='radiation'||k==='intoxication'||k==='crime')&&data[k]>0)return 'levelLow';
  return reserves.has(k)?levelTone(data[k]):'';
}
function bar(k){
  const n=data[k],tone=readingTone(k);
  const label=k==='shields'?shieldLabel():fields[k][0];
  return '<div><div class="pair"><span>'+label+'</span><b class="'+tone+'">'+fmt(n,k)+(n==null?'':'%')+'</b></div>'+track(n,false,tone)+'</div>';
}
function track(n,blue=false,tone=''){
  return '<div class="track"><div class="'+(tone||(n!=null&&n<20?'low':blue?'':'normal'))+'" style="width:'+pct(n)+'%"></div></div>';
}
function arc(n){
  return `<svg class="dial" viewBox="0 0 110 100" fill="none"><g transform="rotate(140 55 55)" stroke-width="6">
    <circle cx="55" cy="55" r="43" stroke="#213644" pathLength="360" stroke-dasharray="260 360"/>
    <circle cx="55" cy="55" r="43" stroke="var(--a)" pathLength="360" stroke-dasharray="${pct(n)*2.6} 360"/>
    <circle cx="55" cy="55" r="51" stroke="var(--muted)" pathLength="360" stroke-width="3" stroke-dasharray="1 9"/></g>
    <path d="m47 62 8-18 8 18-8-5z" fill="var(--a)"/></svg>`;
}
// Original generic airframe diagram. It is an indicator, not a model of the current ship.
const half = `<path fill="currentColor" fill-opacity=".12" d="M0 12 10 47 16 86 29 103 34 88 39 86 44 117 102 174 108 164 111 165 113 194 83 186 47 166 45 195 32 207 25 196 20 166 14 177 10 209 0 204Z"/>
<path d="M0 31 7 58 8 118 0 134M0 44 6 72 0 82M0 84 9 106 16 86M0 148 27 117 29 103 16 112 11 142 12 172M0 196 7 198 8 159 0 161M21 166 21 136 31 123 32 195M25 196 29 154 38 147 45 195M31 126 36 95 42 129 39 163M45 124 49 157 108 189M48 135 92 174 58 157 48 145M57 156 59 165M77 171 83 171M87 179 103 174M31 184 41 182 42 193 31 196M21 145 12 158M0 184H7M18 181 24 190"/>
<path stroke-width="2" d="M2 201 9 203M28 198 40 196M46 145 66 164M106 180l4 10"/>
<path opacity=".6" d="m10 65 7 47 7 6-4 8-9-7M30 136 22 147M37 112l-2 24m-2-21 7 4M32 170h9M32 176h9M26 192l5 1M15 141l7-8M16 145l5-6M56 147l15 14M62 158l7 1M0 93l6 15-6 10M0 165h6m-6 5h6m-6 5h6"/>`;
const ship = `<g opacity=".35">
<circle cx="160" cy="118" r="95" stroke-dasharray="2 6" stroke-width="4"/><circle cx="160" cy="118" r="87"/>
<circle cx="160" cy="118" r="65" stroke-dasharray="40 15"/><path d="M6 118H314M160 0V235M16 60v-20h20M304 60v-20h-20M16 176v20h20M304 176v20h-20"/></g>
<g transform="translate(160 4)" stroke-width="1.1">${half}<g transform="scale(-1 1)">${half}</g></g>
<path d="M42 94l-5 6 5 6m236 0 5-6-5-6M150 222h20" stroke-width="2"/>`;
function content(p){
  const k=p.kind;
  if(k==='mfd')return mfdContent(p);
  const head='<div class="title"><svg viewBox="0 0 20 20"><path d="'+(icons[k]||icons.heading)+'"/></svg><span>'+escapeText(title(p))+'</span>'+
    (k==='vehicle'?'<div class="tag">'+fmt(data.mode)+'</div><button class="shipView" title="Switch between estimated movement and fixed top view">'+(followShip?'Follow':'Top')+'</button>':'')+'</div>';
  if(screenWidgets[k])return head+screenWidgets[k].draw();
  if(toolWidgets[k])return head+'<section class="workbench"></section>';
  if(k==='vehicle') return head+shipHud();
  if(k==='custom') return head+instruments(p.readings);
  if(['suit','survival','fuel'].includes(k)) {
    const rows=k==='fuel'?['hydrogen','quantum']:k==='suit'?['health','food','water']:['health','oxygen','food','water'];
    return head+'<div class="bars">'+rows.map(bar).join('')+'</div>';
  }
  if(k==='systems'||k==='flight'){
    const names=k==='systems'?['power','engines','weapons','cooling','sensors','life','gravGen','shieldGen','emitters']:['gear','vtol','lights','coupled'];
    return head+matrix(k,names);
  }
  if(k==='action'){
    const state=keyStatus(p);
    return head+'<button class="action" '+(editing||!state.enabled?'disabled':'')+'>'+escapeText(state.label)+'</button>';
  }
  const metricName=k==='drive'?'speed':k, jump=metricName==='speed'&&data.travel==='Traveling'?speedNow():null;
  const v=jump?jump.value:data[metricName], unit=jump?jump.unit:fields[metricName][1], max=jump?0:fields[metricName][2];
  const amount=max?100*v/max:0, dial=k==='drive'||p.format==='dial';
  const tone=readingTone(metricName);
  return head+'<div class="read '+(dial?'large':'')+(typeof v==='string'?' words':'')+'"><b class="'+tone+'">'+(jump?jump.text:fmt(v,metricName))+'</b><small>'+escapeText(unit)+'</small>'+(dial?arc(amount):'')+'</div>'+
    (k==='drive'?bar('boost'):p.format==='bar'?track(amount,true,tone):secondary(k));
}
function button(text,fn){
  const b=document.createElement('button');
  b.textContent=text; b.onclick=fn;
  return b;
}
function refresh(afterTap=false){
  vector.header();
  syncMining();
  service.update();
  suitHud.journal();
  wheels.update();
  flightStrip();
  for(const card of $('grid').querySelectorAll('article')){
    const p=vector.items()[card.dataset.index];
    if(editing || toolWidgets[p.kind]) continue;
    if(p.kind==='personal'){suitHud.update(card);continue}
    if(p.kind==='action'){
      const b=card.querySelector('button'),state=keyStatus(p);
      b.disabled=!state.enabled;
      if(b.textContent!==state.label)b.textContent=state.label;
      continue;
    }
    // Replacing a pressed button during a telemetry update can swallow its touch release.
    if(!afterTap&&card.querySelector('button:active,.shipTap:active'))continue;
    const html=vector.draw(p);
    if(card.lastContent!==html){
      const top=card.querySelector('.scroll')?.scrollTop;
      if(p.kind==='mfd')card.querySelector('.mfdBody').innerHTML=vector.display(p);
      else card.innerHTML=html;
      if(top&&card.querySelector('.scroll'))card.querySelector('.scroll').scrollTop=top;
      card.lastContent=html;
    }
  }
  $('source').textContent=mode;
  $('connect').classList.toggle('live',mode==='Live');
  $('status').textContent=editing?'Drag to move or swap · Tap to edit':mode==='Demo'?'Sample data  /  Offline preview':message||'Telemetry connected';
  $('summary').textContent=editing?'': [data.location,data.ship,data.mode].filter(Boolean).join('    /    ');
  footerStatus();
  flightHud.draw(performance.now());
  updateMotion();
}
// Readings arrive as 24-hour text. The chosen style changes only how they are shown.
const halfDay=()=>config.clock==='12';
function clockText(text,seconds=true){
  const [,h,m,s]=/^(\d\d):(\d\d)(?::(\d\d))?$/.exec(text??'')||[];
  if(h==null)return text??'';
  const tail=':'+m+(seconds&&s?':'+s:'');
  return halfDay()?(h%12||12)+tail+(h<12?' AM':' PM'):h+tail;
}
const textScale=()=>[115,130].includes(config.textSize)?config.textSize:100;
function render(){
  decks.prepare();
  vector.prepare();
  for(const [prop,id] of [['--bg','base'],['--a','accent'],['--font','font']]) document.documentElement.style.setProperty(prop,config[id]);
  document.documentElement.style.setProperty('--text',textScale()/100);
  $('brand').textContent=config.name;
  $('tabs').replaceChildren(...(pinned?[page]:config.pages.filter(p=>!p.hidden)).map(screenTab));
  $('tabs').querySelector('.active')?.scrollIntoView({block:'nearest',inline:'nearest'});
  $('auto').setAttribute('aria-pressed',String(!!config.auto));
  $('auto').textContent=config.auto?'Auto on':'Auto off';
  $('auto').disabled=editing;
  $('commands').disabled=editing;
  $('edit').textContent=editing?'Done':'Edit panels';
  $('edit').classList.toggle('selected',editing);
  $('grid').classList.toggle('editing',editing);
  $('grid').replaceChildren();
  if(!pinned&&page.id==='controls'&&!decks.items().some(p=>!p.hidden&&p.y+p.h>4)){
    const add=button('+ Add a custom key',()=>{editing=true;render();library()});
    add.style.cssText='grid-area:4/1/5/13;height:100%';$('grid').append(add);
  } else if(!pinned&&!vector.items().some(p=>!p.hidden)){
    const add=button('+ Add a widget or button',()=>{editing=true;render();library()});
    add.style.cssText='grid-area:2/4/4/10;height:100%';$('grid').append(add);
  }
  vector.items().forEach((p,index)=>{
    if(p.hidden)return;
    const card=document.createElement('article');
    card.className=p.kind==='action'?'command-panel':p.kind;card.dataset.index=index;
    card.style.gridArea=p.y+' / '+p.x+' / span '+p.h+' / span '+p.w;
    card.innerHTML=card.lastContent=vector.draw(p);
    if(toolWidgets[p.kind])toolWidgets[p.kind].mount(card.querySelector('section'));
    if(editing) moveHandler(card,p);
    else if(p.kind==='mfd'){
      if(!p.solo){
        const picker=card.querySelector(':scope > button');
        picker.onclick=()=>chooseInstrument(p);
        instrumentShortcut(picker,p.display||'systems');
        card.querySelector('.mfdPrev').onclick=()=>stepMfd(p,-1);
        card.querySelector('.mfdNext').onclick=()=>stepMfd(p,1);
      }
      card.querySelector('.mfdBody').onclick=e=>{
        const section=e.target.closest('[data-tune]')?.dataset.tune;
        if(section&&Object.hasOwn(settingsRows,section)){tuning.set(p,section);refresh(true)}
      };
    }
    else if(p.kind==='action') card.onclick=e=>{
      if(!e.isTrusted||!card.isConnected||!keyStatus(p).enabled)return;
      requestCommand(p.command,false,p.hold||0);
    };
    $('grid').append(card);
  });
  $('add').hidden=!editing;
  refresh();
  lock();
}
function lock(){send('lock',{value:!editing})}
// Opening a command list or displaying a search box is not a request to type.
document.addEventListener('pointerdown',e=>{
  if(!e.isTrusted||!e.isPrimary||e.button!==0)return;
  const field=e.target.closest('input,select,textarea')||e.target.closest('label')?.control;
  if(field&&!field.disabled&&!['checkbox','radio','button','submit'].includes(field.type))
    send('lock',{value:false,typing:true});
},true);
document.addEventListener('focusout',e=>{
  if(e.target.matches('input,select,textarea')&&!e.relatedTarget?.matches('input,select,textarea'))lock();
});
function show(id){$(id).showModal();lock()}
for(const d of document.querySelectorAll('dialog')){
  d.onclose=()=>{ $('phrase').value=''; lock(); };
  d.querySelector('[data-close]').onclick=()=>d.close();
}
function overlap(a,b){return a.x<b.x+b.w&&b.x<a.x+a.w&&a.y<b.y+b.h&&b.y<a.y+a.h}
function fits(p,ignore=[]){
  return p.x>=1&&p.y>=1&&p.x+p.w<=13&&p.y+p.h<=5&&!decks.items().some(o=>!o.hidden&&!ignore.includes(o)&&overlap(p,o));
}
function moveHandler(card,p){
  card.tabIndex=0;
  card.onkeydown=e=>{if(e.key==='Enter')editor(p)};
  card.onpointerdown=e=>{
    if(!e.isPrimary||e.button!==0)return;
    card.setPointerCapture(e.pointerId);
    const target=ev=>document.elementFromPoint(ev.clientX,ev.clientY)?.closest('article');
    const clear=()=>document.querySelector('.target')?.classList.remove('target');
    card.onpointermove=ev=>{clear();target(ev)?.classList.add('target')};
    card.onlostpointercapture=()=>{clear();card.onpointermove=null;card.onpointerup=null};
    card.onpointerup=ev=>{
      const t=target(ev);clear();
      if(Math.hypot(ev.clientX-e.clientX,ev.clientY-e.clientY)<10) return editor(p);
      const other=t&&decks.items()[t.dataset.index];
      if(other&&other!==p&&p.w===other.w&&p.h===other.h){
        [p.x,other.x]=[other.x,p.x];[p.y,other.y]=[other.y,p.y];save();return;
      }
      const r=$('grid').getBoundingClientRect();
      const moved={...p,x:p.x+Math.round((ev.clientX-e.clientX)*12/r.width),y:p.y+Math.round((ev.clientY-e.clientY)*4/r.height)};
      if(fits(moved,[p])){Object.assign(p,moved);save()}
      else notify('Use a free space or swap panels of the same size.');
    };
  };
}
function library(){
  $('hidden').replaceChildren(...decks.items().filter(p=>p.hidden).map(p=>button('Show '+title(p),()=>{$('library').close();editor(p)})));
  if(!$('hidden').childElementCount)$('hidden').textContent='No hidden panels on this tab.';
  show('library');
}
const addButton=button('+ Panel',library);addButton.id='add';$('edit').before(addButton);
$('newPanel').onclick=()=>{$('library').close();editor()};
$('edit').onclick=()=>{
  if(!editing)vector.beginEdit();
  editing=!editing;render();
};
for(const [id,n] of Object.entries({x:12,w:12,y:4,h:4})){
  for(let i=1;i<=n;i++) $(id).add(new Option(i,i));
  $(id).onchange=preview;
}
for(const [k,v] of Object.entries(groups))$('kind').add(new Option(v,k));
for(const [k,[v]] of Object.entries(fields))$('kind').add(new Option(v,k));
const selectors=['speed','altitude','shields','health'].map((initial,i)=>{
  const label=document.createElement('label'), select=document.createElement('select');
  label.textContent='Reading '+(i+1);
  for(const [k,[name]] of Object.entries(fields))select.add(new Option(name,k));
  label.append(select);$('customFields').append(label);
  return {select,initial};
});
let current;
function editor(original){
  current=original;
  const p=original||panel('speed',1,1,2,1);
  for(const id of ['kind','x','y','w','h'])$(id).value=p[id];
  $('label').value=p.label||'';
  $('format').value=p.format||'number';
  selectors.forEach(({select,initial},i)=>select.value=p.readings?.[i]||initial);
  $('hide').hidden=!original||original.hidden;
  $('command').replaceChildren(...actions.map(n=>new Option(n,n)));
  if(p.command&&!actions.includes(p.command))$('command').add(new Option(p.command+' (offline)',p.command));
  if(p.command)$('command').value=p.command;
  $('hold').value=p.hold||0;
  if(!original||p.hidden&&!fits(p,[original]))place();
  preview();show('panel');
}
function place(){
  for(let y=1;y<=4;y++)for(let x=1;x<=12;x++){
    if(fits({...draft(),x,y},[current])){$('x').value=x;$('y').value=y;return}
  }
}
function draft(){
  const kind=$('kind').value;
  return {kind,label:$('label').value.trim(),command:kind==='action'?$('command').value:'',
    hold:kind==='action'&&canHold($('command').value)?Number($('hold').value):0,
    display:kind==='mfd'?current?.display||'systems':undefined,
    readings:kind==='custom'?selectors.map(({select})=>select.value):undefined,
    format:fields[kind]?.[2]?$('format').value:'number',x:+$('x').value,y:+$('y').value,w:+$('w').value,h:+$('h').value,hidden:false};
}
const minSize={vehicle:[3,4],drive:[2,2],systems:[3,2],flight:[2,2],fuel:[2,2],suit:[2,2],survival:[2,3],custom:[3,2],action:[2,1]};
$('kind').onchange=()=>{
  const [w,h]=minSize[$('kind').value]||[2,1];
  $('w').value=Math.max(w,+$('w').value);$('h').value=Math.max(h,+$('h').value);
  if(!fits(draft(),[current]))place();
  preview();
};
for(const [k,v] of Object.entries({...screenWidgets,...toolWidgets}))minSize[k]=v.size;
minSize.mfd=[3,4];
$('command').onchange=()=>{$('hold').value='0';preview()};
function preview(){
  const p=draft(),[w,h]=minSize[p.kind]||[1,1];
  $('actionLabel').hidden=p.kind!=='action';
  $('holdLabel').hidden=p.kind!=='action'||!canHold(p.command);
  $('customFields').hidden=p.kind!=='custom';
  $('displayLabel').hidden=!fields[p.kind]?.[2];
  let error='';
  if(p.w<w||p.h<h)error='This widget needs at least '+w+' × '+h+' cells.';
  else if(!fits(p,[current]))error='Choose free cells. Hide or shrink another panel if necessary.';
  else if(p.kind==='action'&&!p.command)error='Connect with game buttons enabled to choose a command.';
  $('problem').textContent=error;
  $('apply').disabled=!!error;
  $('map').replaceChildren();
  for(let y=1;y<=4;y++)for(let x=1;x<=12;x++){
    const cell={x,y,w:1,h:1};
    const b=button('',()=>{$('x').value=x;$('y').value=y;preview()});
    b.setAttribute('aria-label','Column '+x+', row '+y);
    b.className=overlap(p,cell)?error?'bad':'chosen':fits(cell,[current])?'':'used';
    $('map').append(b);
  }
}
$('apply').onclick=()=>{
  preview();if($('apply').disabled)return;
  if(current)Object.assign(current,draft());else decks.items().push(draft());
  $('panel').close();save();
};
$('hide').onclick=()=>{current.hidden=true;$('panel').close();save()};
let tabs;
function drawTabs(){
  $('pages').replaceChildren();
  tabs.forEach((p,i)=>{
    const row=document.createElement('div');row.className='row';
    const check=document.createElement('input');check.type='checkbox';check.checked=!p.hidden;check.ariaLabel='Show '+p.name;
    check.onchange=()=>{p.hidden=!check.checked};
    const input=document.createElement('input');input.type='text';input.value=p.name;input.maxLength=14;input.ariaLabel='Tab name '+(i+1);
    input.oninput=()=>p.name=input.value.trim();
    const up=button('↑',()=>{[tabs[i-1],tabs[i]]=[tabs[i],tabs[i-1]];drawTabs()});
    up.disabled=i===0;up.ariaLabel='Move '+p.name+' left';
    row.append(check,input,up);$('pages').append(row);
  });
  $('newTab').disabled=tabs.length>=32;
}
$('style').onclick=()=>{
  $('serviceFuel').value=config.serviceFuel??25;
  $('textSize').value=textScale();
  $('clockStyle').value=halfDay()?'12':'24';
  for(const k of ['voice','restoreWindows'])$(k).checked=config[k]===true;
  for(const k of ['largeAlerts','lowAltitude','updates'])$(k).checked=config[k]!==false;
  for(const k of ['name','font','accent','base'])$(k).value=config[k];
  tabs=structuredClone(config.pages);drawTabs();show('settings');
};
$('newTab').onclick=()=>{tabs.push({name:'Custom '+(tabs.length+1),items:[]});drawTabs();$('settings').scrollTop=$('settings').scrollHeight};
$('saveStyle').onclick=()=>{
  if(!tabs.some(t=>!t.hidden)||tabs.some(t=>!t.name)){alert('Name each tab and keep at least one visible.');return}
  for(const k of ['name','font','accent','base'])config[k]=$(k).value.trim()||defaults[k];
  for(const k of ['voice','restoreWindows','largeAlerts','lowAltitude','updates'])config[k]=$(k).checked;
  config.serviceFuel=Number($('serviceFuel').value);
  config.textSize=Number($('textSize').value);
  config.clock=$('clockStyle').value;
  if(!config.voice)send('voice',{cue:'stop'});
  config.pages=tabs;page=tabs.find(p=>!p.hidden&&p.id===page.id&&p.name===page.name)||tabs.find(p=>!p.hidden);
  $('settings').close();save();tick();
};
$('fill').onclick=()=>host?send('fill'):document.fullscreenElement?document.exitFullscreen():document.documentElement.requestFullscreen();
$('exit').onclick=()=>send('close');
function checkUpdate(manual){
  if(manual){$('updateInfo').textContent='Checking…';$('updateCheck').disabled=true}
  send('update',{manual});
}
function showUpdate({manual,result}){
  const newer=result.state==='newer';
  $('updateCheck').disabled=false;
  $('updateInfo').textContent=result.state==='failed'?'Could not reach GitHub. Try again later.':
    (newer?'Version '+result.version+' is available':'Version '+result.current+' is up to date')+' · '+fmt(result.downloads)+(result.downloads===1?' download':' downloads');
  if(result.state==='failed')return;
  $('updateReady').hidden=!newer;
  if(!newer)return;
  $('updateReady').textContent='Update '+result.version;
  $('updateText').textContent='Version '+result.version+' is available. You have '+result.current+'.';
}
$('updateCheck').onclick=()=>checkUpdate(true);
$('updateCheck').disabled=!host;
$('updateReady').onclick=()=>show('updateView');
$('updateOpen').onclick=()=>{send('release');$('updateView').close()};
$('exit').hidden=!host;
let rememberedButtons=false,keySetup,committedKeys;
$('controls').onchange=()=>{
  $('keyboardOptions').disabled=!$('controls').checked;
};
$('connect').onclick=()=>{
  $('logOpt').checked=localStorage.getItem('edge-systems.journal')==='yes';
  $('controls').checked=rememberedButtons;
  if(keySetup)loadKeyHints(keySetup);
  $('controls').onchange();
  $('linkInfo').textContent=host?(savedLink?'Saved link available · 127.0.0.1:2942':'Local only  /  127.0.0.1:2942'):'Open VectorCockpit.exe for live data. Browser preview is offline.';
  $('live').disabled=$('phrase').disabled=$('controls').disabled=!host;
  show('link');
};
function setSource(next,info=''){
  flightHud.reset();
  service.reset();
  motion.key=null;
  if(!pinned&&config.voice&&mode==='Live')send('voice',{cue:'stop'});
  if($('deckDialog').open)$('deckDialog').close();
  suitHud.reset();
  demoLevels=exampleLevels.slice();
  clearTimeout(retryTimer);
  lockCheck=null;
  doorSample=null;
  catalog=[];points=[];listFailed=false;counterKeys={};
  previousContext=null;
  connection++;
  mode=next;message=info;data=next==='Demo'?demo:{};
  actions=next==='Demo'?demoCommands:[];
  for(const id of ['confirmAction','palette','inventory'])if($(id).open)$(id).close();
  render();
}
$('demo').onclick=()=>{$('link').close();setSource('Demo');send('demo')};
function connectGame(reuse,controls=false,keys,restore=false){
  if(restore&&rememberedButtons)keys=committedKeys;
  retryableLink=reuse;
  setSource('Connecting','Waiting for the game…');
  send('connect',{connection,reuse,remember:$('remember').checked,passphrase:reuse?'':$('phrase').value,controls,keys,
    restore,rememberButtons:controls,journal:localStorage.getItem('edge-systems.journal')==='yes'});
}
$('live').onclick=()=>{
  if(!$('phrase').value&&!savedLink){$('linkInfo').textContent='Paste the game passphrase first.';return}
  const chosen=selectedKeys();
  if($('controls').checked&&!uniqueKeys(chosen)){
    $('linkInfo').textContent='Choose unique keys for the enabled sections.';return;
  }
  saveKeyChoices();
  localStorage.setItem('edge-systems.journal',$('logOpt').checked?'yes':'no');
  committedKeys=uniqueKeys(chosen)?chosen:undefined;
  connectGame(!$('phrase').value,$('controls').checked,$('controls').checked?committedKeys:undefined);
  $('phrase').value='';$('link').close();
};
$('forget').onclick=()=>show('forgetLink');
$('forgetYes').onclick=()=>{send('forget');$('forgetLink').close()};
function retrySaved(){
  if(!savedLink||mode!=='Offline')return;
  if(editing||document.querySelector('dialog[open]'))retryTimer=setTimeout(retrySaved,5000);
  else connectGame(true,false,undefined,true);
}
host?.addEventListener('message',({data:envelope})=>{
  if(envelope.type==='instrument'&&!pinned){openInstrument(envelope.display);return}
  if(envelope.type==='update'){showUpdate(envelope);return}
  if(envelope.type==='notice'){notify(envelope.info);return}
  if(envelope.type==='panel'){
    if(!pinned&&!pinPanel(envelope.tab))return;
    setSource(envelope.mode);
    connection=envelope.connection;
    return;
  }
  if(envelope.type==='link'){
    if(envelope.startup){
      $('updateInfo').textContent='Version '+envelope.version;
      if(config.updates!==false)checkUpdate(false);
      if(config.restoreWindows===true){
        const tabs=config.pages.filter(p=>p.id&&!p.hidden).map(p=>({id:p.id,label:p.name}));
        send('restore',{tabs:tabs.concat(mfdPages.map(instrumentWindow),displayGroups.read().map(displayGroups.window))});
      }
      keySetup={options:envelope.options,hints:envelope.hints};
      loadKeyHints(keySetup);
      const selected=selectedKeys();
      committedKeys=uniqueKeys(selected)?selected:undefined;
    }
    savedLink=envelope.saved;
    rememberedButtons=savedLink&&!!envelope.buttons;
    if(!$('link').open||!savedLink){$('controls').checked=rememberedButtons;$('controls').onchange()}
    $('forget').hidden=!savedLink;
    $('phrase').placeholder=savedLink?'Saved · paste only to replace':'Paste from the game';
    if(envelope.info){
      if($('link').open)$('linkInfo').textContent=envelope.info;else notify(envelope.info);
      retryableLink=savedLink&&envelope.stored;
    }
    if(envelope.startup&&savedLink&&mode==='Demo')connectGame(true,false,undefined,true);
    return;
  }
  if(envelope.connection!==connection)return;
  const m=envelope.payload;
  if(m.type==='frame'){
    mode='Live';message='';data=m.data;
    resolveRoverSeat(data);
    const now=performance.now();
    const cue=flightHud.sample(data,now);
    service.sample(data,now);
    if(cue&&!pinned&&config.voice===true)send('voice',{cue});
    decks.sync();
    suitHud.sample(now);sampleDoors(now);updateLockCheck();sampleMotion(data,now);followContext();refresh();
  }
  if(m.type==='points'){points=m.points;drawInventory()}
  if(m.type==='actions'){
    catalog=m.catalog;listFailed=!!m.failed;counterKeys=m.keys||{};
    if(JSON.stringify(actions)!==JSON.stringify(m.actions)){actions=m.actions;suitHud.close();render()}
    if($('palette').open)drawActions();
    if($('inventory').open)drawInventory();
    if(!document.querySelector('dialog[open]'))notify(m.failed?'Action list unavailable. Read only.':actions.length+' game actions available');
  }
  if(m.type==='offline'){
    const retry=m.retry&&savedLink&&retryableLink;
    setSource('Offline',m.message);
    if(retry)retryTimer=setTimeout(retrySaved,10000);else notify(m.message);
  }
  if(m.type==='notice')notify(lockNotice(m.message));
});
function tick(){
  flightHud.draw(performance.now());
  if(service.expire(performance.now()))refresh();
  if(motion.key&&performance.now()-motion.sample>1000){motion.key=null;updateMotion()}
  document.querySelector('time').textContent=clockText(new Date().toLocaleTimeString('en-GB'));
  refinery.tick();
  if(doorSample&&performance.now()-doorSample.at>1000){doorSample=null;refresh()}
}
window.addEventListener('storage',e=>{
  if(e.key===headKey)document.querySelectorAll('.fracture .workbench').forEach(fracture);
  if(e.key==='edge-systems.shipView'){followShip=e.newValue!=='top';refresh()}
  if((e.key===key||e.key===displayGroups.key&&pinned?.startsWith('group:'))&&pinned&&pinPanel(pinned))render();
  if(e.key===bookKey&&e.newValue){
    if($('entry').open){$('orePad').close();$('entry').close();notify('Planner changed in another window. Reopen the entry to edit.')}
    book=JSON.parse(e.newValue);
    refreshBook();
  }
});
$('grid').addEventListener('click',e=>{if(!editing&&e.target.closest('.shipView'))toggleShipView()});
vector.init();
$('refineryReady').onclick=()=>refinery.open();
$('miningButton').onclick=()=>{
  const tab=config.pages.find(p=>p.id==='mining'&&!p.hidden);
  if(tab)selectPage(tab);
};
service.init();
decks.init();
initScreens();
displayGroups.init();
flightKeys.init();
initControls();
suitHud.init();
wheels.init();
tick();setInterval(tick,1000);
setSource('Demo');
send('startup');

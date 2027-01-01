'use strict';
// The stream overlay page. It draws with the dash's own ship and shield code, but it only ever receives the short
// list built in overlay.js and checked in StreamOverlay.cs.
const $=id=>document.getElementById(id);
const config={},mode='Live',shipWheel={seated:()=>false};
let data={},last={},heard=0,contact=0,feed,tint='';
const flares=new Map(),banner={code:'',raw:'',from:-1e9};
let jumped=-1e9;
const words={hit:'Taking hits',shields:'Shields down',hull:'Hull critical',missile:'Missile lock',incoming:'Incoming missile',jump:'Jump cut short',quantum:'Quantum jump'};
const put=(id,text)=>{if($(id).textContent!==text)$(id).textContent=text};
const percent=n=>n==null?'—':n+'%';

function level(id,bar,n,tone=levelTone(n)){
  put(id,percent(n));
  if($(id).className!==tone)$(id).className=tone;
  if($(bar).className!==tone)$(bar).className=tone;
  $(bar).style.width=pct(n)+'%';
}
// An alert stays long enough to read. Only missiles stay for as long as they are current.
function alertNow(v,now){
  const on=v.live&&v.alert!=null;
  if(v.live&&v.phase==='travel'&&last.live&&last.phase!=='travel')jumped=now;
  const code=on?v.alert||(now-jumped<4000?'quantum':''):'';
  const age=now-banner.from;
  if(!code)banner.raw='';
  else if(code!==banner.raw&&!(code==='hit'&&banner.code!=='hit'&&age<3000)){
    banner.raw=code;
    if(code!==banner.code||age>=3000){banner.code=code;banner.from=now}
  }
  const held=now-banner.from,current=code===banner.code;
  const visible=on&&!!banner.code&&(held<3000||current&&(['missile','incoming'].includes(code)||held<6000));
  if(visible){
    put('alertText',words[banner.code]);
    put('alertNote',banner.code==='hit'&&v.shields>0&&!v.standby?'Shields holding':'');
    $('alert').classList.toggle('jump',banner.code==='quantum');
  }
  $('alert').classList.toggle('on',visible);
}
function flare(v,now){
  const a=last.faces,b=v.faces,names=b?.length===1?['bubble']:['front','back','left','right'];
  // Shields also fall when a jump or NAV mode takes them down. That is not a hit.
  if(a&&b&&a.length===b.length&&![v,last].some(x=>x.standby||x.phase))
    b.forEach((n,i)=>{if(Number.isFinite(a[i])&&Number.isFinite(n)&&n<a[i])flares.set(names[i],now)});
}
function glow(now){
  for(const [side,at] of flares)if(now-at>=850)flares.delete(side);
  for(const el of document.querySelectorAll('.shieldArc')){
    const at=flares.get(el.dataset.face);
    if(at==null){el.classList.remove('lossFlash');continue}
    if(el.flash===at)continue;
    el.flash=at;el.style.setProperty('--loss-delay',(at-now)+'ms');el.classList.add('lossFlash');
  }
}
function receive(v){
  const now=performance.now();
  heard=now;
  if(v.cover)put('coverText',v.cover==='map'?'Star map open':'Stand by');
  document.body.classList.toggle('covered',!!v.cover);
  document.body.classList.toggle('live',!!v.live);
  $('sample').hidden=!v.sample;
  alertNow(v,now);
  if(!v.live){last=v;motion.key=null;return}
  $('ship').classList.toggle('part',v.ship!=null);
  $('pace').classList.toggle('part',v.boost!==undefined);
  if(v.tint&&v.tint!==tint){
    tint=v.tint;lightHull(tint);
    const style=document.documentElement.style;
    style.setProperty('--a',tint);style.setProperty('--aim','#70def0');
  }
  if(v.ship!=null){
    // The drawing code reads the game's own words.
    data={ship:v.ship,hull:v.hull,shields:v.shields,faces:v.faces||[],speed:v.speed,thrust:v.thrust,boosting:v.boosting,
      spool:v.spool,calibration:v.aim,travel:{align:'Aligning',travel:'Traveling'}[v.phase]||'Idle',
      mode:v.standby?'Navigation':'SCM',shieldGen:v.standby?'Off':'On'};
    document.body.dataset.quantum=data.travel;
    flare(v,now);
    Object.assign(motion,{key:v.ship,sample:now,turn:v.turn||0,climb:v.climb||0,surge:v.surge||0});
    if(v.turn)motion.changed=now;
    if(v.surge)motion.impulse=now;
    const known=fleet.lookup(v.ship),html=shieldScope(true,known?null:'');
    if($('scope').last!==html){$('scope').innerHTML=$('scope').last=html}
    updateMotion();
    glow(now);
    put('name',v.ship);put('maker',v.maker||'');
    level('hull','hullBar',v.hull);
    level('shields','shieldBar',v.shields,v.standby?'':levelTone(v.shields));
  }
  if(v.boost!==undefined){
    const jump=v.speed==null;
    put('speed',jump?v.phase==='travel'||v.phase===undefined?'Jump':'—':v.speed.toLocaleString('en-US'));
    $('speed').className=jump?'words':'';
    $('unit').hidden=jump;
    level('boost','boostBar',v.boost);
  }
  last=v;
}
function listen(){
  feed?.close();
  contact=performance.now();
  feed=new EventSource('events');
  const alive=()=>{contact=performance.now()};
  feed.onopen=alive;
  feed.addEventListener('ping',alive);
  feed.onmessage=e=>{alive();receive(JSON.parse(e.data))};
}
setInterval(()=>{
  const now=performance.now();
  if(last.live&&now-heard>2000)receive({live:false,cover:last.cover});
  // Vector was closed or restarted. Keep trying, so the overlay returns by itself.
  if(now-contact>4000)listen();
  glow(now);
},250);
listen();

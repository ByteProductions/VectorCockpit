'use strict';
const start=Date.now();
// Every speed readout uses this, so none shows the frozen reading during a jump.
function speedNow(){
  if(data.travel!=='Traveling')return {value:data.speed,text:fmt(data.speed,'speed'),unit:'m/s'};
  const v=flightHud.speed();
  return {value:v,text:v==null?'—':(v<100?+v.toFixed(1):+v.toPrecision(3)).toLocaleString('en-US'),unit:'km/s'};
}
function flightStrip(){
  const strip=$('mfdStrip');
  strip.hidden=page.id!=='mfd'||editing;
  if(strip.hidden)return;
  const items=['speed','altitude','heading','climb','gforce','hydrogen','boost','mode','gear'];
  const html='<div><small>'+fmt(data.maker)+'</small>'+fmt(data.ship)+'</div>'+items.map(k=>
    '<div class="'+readingTone(k)+'"><small>'+fields[k][0]+'</small>'+(k==='speed'?speedNow().text+(speedNow().value==null?'':' '+speedNow().unit):fmt(data[k],k)+(data[k]==null?'':' '+(fields[k][1]||'')))+'</div>').join('');
  if(strip.last!==html){strip.innerHTML=html;strip.last=html}
}
// One plain line from the reported lamps and levels. It never claims more than "no faults reported".
const lampNames=['Power','Weapons','Thrusters','Shields','Cooling','Quantum','Radar','Proximity','Hit','Missile'];
// A jump switches the normal thrusters off, so their lamp is expected until it ends.
const thrustersHeld=(s=data)=>s.travel==='Traveling'&&s.alerts?.[2]>=3;
function gunState(s){
  const guns=s.armament||[],off=guns.filter(g=>!g.powered&&!g.ready).length,blocked=guns.filter(g=>g.powered&&!g.ready).length;
  return !guns.length?'no cause given':[off&&off+' off',blocked&&blocked+' blocked'].filter(Boolean).join(', ')||'all guns ready';
}
function systemState(s=data){
  if(!s.alerts&&s.health==null)return ['',''];
  const red=new Set(),amber=new Set();
  (s.alerts||[]).forEach((n,i)=>{if(n>=3&&!(i===2&&thrustersHeld(s)))(n>=5?red:amber).add(lampNames[i])});
  for(const k of ['hull','shields','hydrogen','quantum','health','oxygen','water','food']){
    const tone=k==='shields'&&navShieldsOff(s)?'':levelTone(s[k]);
    if(tone)(tone==='levelCritical'?red:amber).add(fields[k][0]);
  }
  if(s.radiation>0)amber.add('Radiation');
  const names=[...(red.size?red:amber)];
  if(!names.length)return ['No faults reported',''];
  // The game sends the weapon lamp without a reason. Add what the guns themselves report.
  const at=names.indexOf('Weapons');
  if(at>=0)names.splice(0,names.length,'Weapons ('+gunState(s)+')',...names.filter(n=>n!=='Weapons'));
  return [(red.size?'Warning':'Caution')+' · '+names.slice(0,2).join(', ')+(names.length>2?' +'+(names.length-2):''),red.size?'levelCritical':'levelLow'];
}
function footerStatus(){
  const [words,tone]=editing?['','']:systemState(),line=$('systemState');
  if(line.textContent!==words)line.textContent=words;
  if(line.className!==tone)line.className=tone;
  if(words&&mode==='Live'&&!message)$('status').textContent='';
  const lamps=$('annunciators');
  const walking=page.id==='foot'&&(data.context==='foot'||mode==='Demo');
  const html=data.alerts&&!editing&&!walking?['PWR','WPN','THR','SHLD','COOL','QTM','RDR','PROX','HIT','MISL'].map((name,i)=>{
    const n=i===2&&thrustersHeld()?2:data.alerts[i];
    return '<span class="'+(n>=5?'danger':n>=3?'caution':n===1?'ok':'off')+'">'+name+'</span>';
  }).join(''):'';
  if(lamps.last!==html){lamps.innerHTML=html;lamps.last=html}
  if(walking&&!editing)$('summary').textContent=[data.location,suitHud.stance()].filter(Boolean).join(' / ');
  const roverDemo=mode==='Demo'&&page.id==='ground'&&$('grid').classList.contains('vectorGround');
  if(roverDemo)$('summary').textContent=[data.location,'RSI Ursa Rover'].filter(Boolean).join(' / ');
  const stats=[walking?'':roverDemo?'Driver':data.role,walking||roverDemo||seatName(data.seat)===data.role+' seat'?'':seatName(data.seat),data.fps==null?'':metric('fps')+' FPS',data.ping==null?'':metric('ping')+' ms'].filter(Boolean);
  $('stats').textContent=editing?'':stats.join('  ·  ')+'   /   '+Math.floor((Date.now()-start)/60000)+' min';
}
// Projector pad, light and rising motes under the ship. Decoration only.
const projector='<g class="holo" aria-hidden="true"><path class="beam" d="M122 200 82 52H238L198 200Z"/><path class="beam" d="M138 200 116 74H204L182 200Z"/>'+
  '<ellipse cx="160" cy="200" rx="58" ry="8.5"/><ellipse cx="160" cy="200" rx="44" ry="6" stroke-dasharray="3 4"/><ellipse class="lens" cx="160" cy="200" rx="24" ry="3.2"/>'+
  '<path class="holoScan" d="M92 0H228"/>'+[[-52,0],[-31,5],[-12,2],[9,7],[27,3.5],[49,8.5]].map(([x,t])=>
    '<circle class="mote" cx="'+(160+x)+'" cy="196" r="1.1" style="--late:-'+t+'s"/>').join('')+'</g>';
// Two rings close as the drive reports spool and calibration. The chevrons meet at full calibration.
function alignment(){
  const amount=k=>Number.isFinite(data[k])?pct(data[k]):0;
  const dial=(k,r,color)=>'<circle cx="160" cy="118" r="'+r+'" pathLength="100" stroke="#233e50" stroke-width="5"/>'+
    '<circle cx="160" cy="118" r="'+r+'" pathLength="100" stroke="'+color+'" stroke-width="5" stroke-dasharray="'+amount(k)+' 100" transform="rotate(-90 160 118)"/>';
  const gap=52+(100-amount('calibration'))*.22;
  return '<g class="aligning'+(amount('spool')===100&&amount('calibration')===100?' locked':'')+'">'+dial('spool',84,'#8298ff')+dial('calibration',77,'var(--aim,var(--a))')+
    [45,135,225,315].map(turn=>'<path d="M-6 -7 0 0 6 -7" stroke-width="2.4" transform="translate(160 118) rotate('+turn+') translate(0 -'+gap.toFixed(1)+')"/>').join('')+'</g>';
}
// One ring fills with the distance covered. It needs the full trip length, so a jump joined late shows none.
function jumpRing(){
  const n=flightHud.trip();
  return Number.isFinite(n)?'<g class="jumpRing"><circle cx="160" cy="118" r="84" stroke="#233e50" stroke-width="5"/>'+
    '<circle cx="160" cy="118" r="84" pathLength="100" stroke="var(--a)" stroke-width="5" stroke-dasharray="'+pct(n).toFixed(1)+' 100" transform="rotate(-90 160 118)"/></g>':'';
}
function tripBar(){
  const n=data.travel==='Traveling'?flightHud.trip():null;
  return Number.isFinite(n)?'<div class="tripBar"><i style="width:'+pct(n).toFixed(1)+'%"></i></div>':'';
}
// The log names a chosen target before the drive starts aligning. Leaving the seat or arriving ends it.
function pickedTarget(s=data){
  const last=s.journal?.status==='Local log'?s.journal.flights.find(e=>['Route selected','Quantum arrival','Left controls'].includes(e.label)):null;
  return last?.label==='Route selected'?placeName(last.value):'';
}
// What the drive is doing now. The game names a target only while aligning or travelling.
function quantumStatus(s=data){
  const level=k=>Number.isFinite(s[k])?Math.floor(pct(s[k])):null, spool=level('spool'), aim=level('calibration');
  const nav=s.mode==='Navigation', picked=pickedTarget(s), cut=s===data?flightHud.cut():null;
  if(cut&&s.travel!=='Traveling')return {phase:cut.why==='Cancelled'?'wait':'cut',place:cut.to||'Quantum jump',from:'Stopped at '+cut.done+'%',words:cut.why||'Jump cut short'};
  // The drive can charge and calibrate while the game still calls it idle.
  const working=s.travel==='Aligning'||nav&&s.travel==='Idle'&&(aim>0||spool>0&&spool<100);
  if(s.travel==='Traveling')return {phase:'travel',place:s.destination||'Unnamed destination',words:'In quantum'};
  if(working)return {phase:'align',spool,aim,ready:spool===100&&aim===100,place:s.destination||picked||'Unnamed target',
    words:spool!=null&&spool<100?'Spooling':aim!=null&&aim<100?'Calibrating':spool===100&&aim===100?'Ready to jump':'Aligning'};
  if(s.travel==='Cooldown')return {phase:'wait',place:'Quantum drive',words:'Cooling down'};
  if(!nav||!['Idle','Off'].includes(s.travel))return null;
  if(s.travel==='Off')return {phase:'wait',place:'Quantum drive',words:'Off'};
  return {phase:'wait',spool,aim,place:picked||'Quantum drive',from:picked?'Last selected':'',words:s.modeReady===false?'NAV spooling':'Ready'};
}
// Colored to match the two rings around the ship.
function quantumLevels(q){
  const one=(kind,name,n)=>'<span class="'+kind+'">'+name+' <b>'+(n==null?'—':n+'%')+'</b></span>';
  return '<div class="driveLevels">'+one('spool','Spool',q.spool)+one('aim','Calibrate',q.aim)+'</div>';
}
const shieldType=()=>({1:'360°',2:'Front / back',4:'Quadrant'})[data.faces?.length]||'';
// A faceted wall section around the ship. Chamfered ends keep neighbours apart.
function shieldWall(center,span,charge){
  const closed=span===360;
  const steps=Math.max(4,Math.round(span/13)),point=(r,a)=>(160+r*Math.cos(a*Math.PI/180)).toFixed(1)+' '+(118+r*Math.sin(a*Math.PI/180)).toFixed(1);
  const edge=(r,width)=>Array.from({length:steps+1},(_,i)=>point(r,center-width/2+width*i/steps));
  const outer=edge(110,span),inner=edge(96,closed?360:span-9);
  return '<path class="wall'+(charge?'':' spent')+'" d="M'+outer.join('L')+(closed?'ZM':'L')+[...inner].reverse().join('L')+'Z" fill-rule="evenodd" style="--charge:'+(charge/100).toFixed(2)+'"/>'+
    '<path class="wallSeams" d="'+outer.slice(1,-1).map((p,i)=>'M'+p+'L'+inner[i+1]).join('')+'"/>';
}
function shieldScope(follow=false,diagram=null){
  const levels=data.faces||[];
  // SDK order is front, back, left, right. Screen angles start at three o'clock.
  const angles=({1:[-90],2:[-90,90],4:[-90,90,180,0]})[levels.length]||[];
  // One charge covers every side, so it is one closed wall.
  const bubble=angles.length===1,span=bubble?360:angles.length?360/angles.length-(angles.length===2?16:10):0;
  const ring=angles.map((center,i)=>{
    if(levels[i]==null)return '';
    const n=pct(levels[i]), hue='var(--'+(navShieldsOff()?'muted':levelTone(n)||'a')+')';
    const gauge=(color,amount,width,kind='')=>'<circle'+kind+' cx="160" cy="118" r="113" pathLength="360" stroke="'+color+
      '" stroke-width="'+width+'" transform="rotate('+(center-amount/2)+' 160 118)" stroke-dasharray="'+amount+' 360"/>';
    return '<g class="shieldArc'+(bubble?' bubble':'')+'" style="color:'+hue+'" data-face="'+(angles.length===1?'bubble':['front','back','left','right'][i])+'">'+
      gauge(n===0&&!navShieldsOff()?'#983846':'#2a4454',span,4,' class="charge"')+(n?gauge(hue,span*n/100,4):'')+
      shieldWall(center,span,n)+(bubble&&n?'<circle class="bubbleSkin" cx="160" cy="118" r="103"/>':'')+
      '<g class="shieldWave" aria-hidden="true">'+gauge('#ffb75d',span,4)+
      '<g transform="translate(160 118) scale(.93) translate(-160 -118)">'+gauge('#fff3ca',span*.7,2)+'</g></g></g>';
  }).join('');
  const profile=diagram==null?fleet.lookup(data.ship):null;
  let model;
  if(diagram!=null){
    model=diagram;
  }else if(!profile){
    model='<text x="160" y="121" fill="currentColor" stroke="none" font-size="11" text-anchor="middle">'+
      (data.ship?'Diagram unavailable':'No vehicle')+'</text>';
  }else if(follow){
    model=speedLines+'<g class="airframe" stroke-linejoin="round"></g>';
  }else{
    const damage=hullDamage();
    if(profile.topDamage!==damage||profile.topTint!==hullTint){
      profile.topDamage=damage;profile.topTint=hullTint;
      profile.top=projectedShip(0,Math.PI/2-.64,false,profile.faces,0,0,damage);
    }
    model='<g stroke-linejoin="round">'+profile.top+'</g>';
  }
  const trails=data.travel==='Traveling'?quantumLines:'';
  const base=profile?projector:'';
  const lock=diagram==null&&quantumStatus()?.phase==='align'?alignment():diagram==null&&data.travel==='Traveling'?jumpRing():'';
  const waves='<circle class="eventWave" data-event="lost" cx="160" cy="118" r="70"/><circle class="eventWave" data-event="arrival" cx="160" cy="118" r="70"/>';
  return '<svg class="scope" data-hull="'+escapeText(profile?.label)+'" viewBox="0 0 320 235" stroke="currentColor" fill="none">'+base+trails+model+lock+ring+waves+
    (diagram==null&&shipWheel.seated()?'<g class="shipTap" role="button" tabindex="0" aria-label="Open ship wheel"><title>Open ship wheel</title><circle cx="160" cy="118" r="84"/>'+
      '<path d="M89 65V52H102M231 65V52H218M89 171V184H102M231 171V184H218"/><text x="160" y="180">Tap for wheel</text></g>':'')+'</svg>';
}
function arrivedLine(){
  const place=flightHud.arrived();
  return place?'<div class="routeLine arrived">'+pair(place,'Arrived')+'</div>':'';
}
function shipHud(){
  const q=quantumStatus(),fuel='QT <span class="'+readingTone('quantum')+'">'+metric('quantum')+'%</span>';
  const route=arrivedLine()||(q?'<div class="routeLine '+q.phase+(q.ready?' ready':'')+'">'+pair(q.place,q.words)+(q.phase==='align'||q.phase==='wait'&&q.spool!=null?quantumLevels(q):'<div class="sub">'+
    (q.phase==='travel'?metric('distance')+' km  ·  '+(data.eta==null?'—':metric('eta')+' s')+'  ·  ':q.from?q.from+'  ·  ':'')+fuel+'</div>')+'</div>':'');
  const faces=(data.faces||[]).map((n,i)=>'<span class="'+shieldTone(n)+'">'+
    (data.faces.length===1?'ALL':['F','B','L','R'][i])+' '+fmt(n)+'%</span>').join(' ');
  return counterBar()+route+'<div class="shipAccess"><span class="sub">Gear<br>'+fmt(data.gear)+'</span>'+doorControls()+'</div>'+
    shieldScope(followShip)+'<div class="name">'+fmt(data.ship)+'</div><div class="maker">'+fmt(data.maker)+'</div>'+
    '<div class="integrity">'+bar('hull')+bar('shields')+'</div><div class="faces">'+faces+'</div>';
}
// Reference scales. The game reports no safe range, so only body temperature marks the usual human one.
const scales={temperature:[34,37,40],outside:[-100,0,100],gravity:[0,1,2],pressure:[0,1,2]};
function secondary(k){
  if(k==='altitude')return '<div class="sub">Radar '+metric('radar')+' m   ·   Atmo '+metric('density')+'</div>';
  if(k==='heading'&&data.heading!=null){
    const h=data.heading;
    return '<div class="tape">'+[-30,-15,0,15,30].map(n=>'<span>'+Math.round((h+n+360)%360)+'</span>').join('')+'</div>';
  }
  if(k==='climb'&&data.climb!=null)return '<div class="sub">'+(data.climb>0?'Ascending':data.climb<0?'Descending':'Level')+'</div>';
  if(k==='gforce')return track(Math.abs(data.gforce||0)*100/12,true);
  if(scales[k]&&Number.isFinite(data[k])){
    const [low,middle,high]=scales[k];
    return '<div class="scale"><i style="left:'+pct(100*(data[k]-low)/(high-low))+'%"></i><span>'+low+'</span><span>'+middle+'</span><span>'+high+'</span></div>';
  }
  if(['oxygen','food','water'].includes(k))return track(data[k],false,readingTone(k));
  return '';
}

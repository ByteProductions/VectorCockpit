'use strict';
// Vector is a presentation of the existing widgets. All commands still go through controls.js.
const vector=(()=>{
const paths={
 cooling:'M16 2v28M4 9l24 14M4 23 28 9M10 5l6 5 6-5M10 27l6-5 6 5M4 15l7-2-2-7M28 17l-7 2 2 7',
 radar:'M28 12a13 13 0 1 1-8-8M22 16a6 6 0 1 1-6-6M16 16 29 3M14 16h4',
 life:'M3 16h7l4-11 5 22 3-11h7M5 12a12 12 0 0 1 6-7M21 27a12 12 0 0 0 6-7',
 full:'M4 12V4h8m8 0h8v8m0 8v8h-8m-8 0H4v-8',
 engines:'M17 3 10 16h6l-1 7 9-13h-6l2-7ZM6 17l-3 7m7-1-2 6m14-10-3 8M26 16l-2 5',
 shields:'M16 3 5 7v8q1 9 11 14 10-5 11-14V7L16 3Zm0 5-6 2v5q0 5 6 9 6-4 6-9v-5Z',
 weapons:'M12 7a10 10 0 0 0-5 5m13-5a10 10 0 0 1 5 5M7 20a10 10 0 0 0 5 5m8 0a10 10 0 0 0 5-5M16 2v10m0 8v10M2 16h10m8 0h10M15 15h2v2h-2Z',
 gear:'M5 5h22M16 5v11m-9-5 6 5h6l6-5M11 16v6m10-6v6M7 25a4 4 0 1 0 8 0 4 4 0 0 0-8 0Zm10 0a4 4 0 1 0 8 0 4 4 0 0 0-8 0Z',
 vtol:'M3 25h26M16 21V4M9 11l7-7 7 7M4 19v-6m24 6v-6',
 lights:'M14 7q13 1 14 9-1 8-14 9Q9 16 14 7ZM4 10h4M2 16h5m-3 6h4',
 coupled:'M13 11l5-5a6 6 0 0 1 8 8l-5 5M19 21l-5 5a6 6 0 0 1-8-8l5-5m0 8 10-10',
 limiter:'M5 25A14 14 0 1 1 27 25M8 23h16M14 19l8-9-4 11ZM6 17h3m4-10 1 3m10 7h3',
 cruise:'M3 16h26M5 10h12m-1-6 7 6-7 6M5 22h12m-1-6 7 6-7 6',
 esp:'M3 8h5V3m16 0v5h5M3 24h5v5m16 0v-5h5M16 9l7 7-7 7-7-7Z',
 decoy:'M16 14V3m-6 13L3 8m19 8 7-8M13 20l3-4 3 4-3 9ZM5 19l2-2 3 3-2 5Zm22 0-2-2-3 3 2 5Z',
 noise:'M12 10a8 8 0 0 0 0 12m8-12a8 8 0 0 1 0 12M8 5a14 14 0 0 0 0 22M24 5a14 14 0 0 1 0 22M16 13v6',
 reset:'M6 11a12 12 0 1 1-1 10M6 4v8h8',
 speed:'M3 14 16 4l13 10M3 24l13-10 13 10', heading:'M16 2 4 28l12-6 12 6Z',power:'M16 3v13M9 7a12 12 0 1 0 14 0', fuel:'M12 3 4 18a12 12 0 0 0 24 0L20 3ZM10 20q1 5 6 5', arrow:'M4 16h24M19 7l9 9-9 9'
};
const icon=k=>'<svg aria-hidden="true" class="ic" viewBox="0 0 32 32"><path d="'+paths[k]+'"/></svg>';

const glyphs={
 mfd:'M3 5h26v22H3ZM15 5v22M3 15h26',
 nav:'M3 26C3 17 25 14 28 4M6 6l4 4m-4 0 4-4M23 22a4 4 0 1 0 0 .1ZM3 26h6',
 alerts:'M16 3 2 28h28ZM16 12v7m0 4v1',
 mining:'M15 4 4 13l4 12 13 4 8-13-4-9ZM4 13l10 5 11-11M14 18l7 11M15 4l-1 14M8 25l6-7',
 blueprints:'M4 3h24v26H4ZM4 10h24M10 10v19m6-6 6-7m-5 0h5v5',
 keybinds:'M2 8h28v17H2ZM7 13h1m4 0h1m4 0h1m4 0h1M7 17h1m4 0h1m4 0h1m4 0h1M11 21h10',
 social:'M13 6a5 5 0 1 0 .01 0M3 27q0-9 10-9t10 9M22 7a5 5 0 0 1 0 9m2 4q5 1 5 7',
 org:'M11 3h10v8H11ZM4 21h8v8H4Zm16 0h8v8h-8ZM16 11v5m-8 5v-5h16v5',
 performance:'M2 17h7l5-12 5 22 4-10h7',controls:'M3 3h10v10H3ZM19 3h10v10H19ZM3 19h10v10H3ZM19 19h10v10H19Z',
 personal:'M16 3a5 5 0 1 0 .01 0M5 27v-8l11-4 11 4v8m-11-8v8m-4-4h8',
 brief:'M6 4h20v24H6Zm5 7h10m-10 5h10m-10 5h6',
 ping:'M4 16a12 12 0 1 0 12-12v12L27 5m-9 19a8 8 0 0 1-10-8',
 atc:'M16 6v23M8 29h16M8 8a10 10 0 0 0 0 13M24 8a10 10 0 0 1 0 13M5 4a15 15 0 0 0 0 21M27 4a15 15 0 0 1 0 21',
 scan:'M3 12V4h8m10 0h8v8M3 20v8h8m10 0h8v-8M3 16h26'
};
function glyph(k){return glyphs[k]?'<svg class="ic" viewBox="0 0 32 32"><path d="'+glyphs[k]+'"/></svg>':icon(k)}

function ring(cx,cy,r,level,start,length,w,color){
  const circle=(val,c)=>'<circle fill="none" cx="'+cx+'" cy="'+cy+'" r="'+r+'" stroke="'+c+'" stroke-width="'+w+'" transform="rotate('+start+' '+cx+' '+cy+')" pathLength="360" stroke-dasharray="'+val+' 360"/>';
  return circle(length,'var(--line)')+circle(length*level/100,color||'var(--a)');
}
function ticks(x,y,r,count,span=360,start=0){
 return Array.from({length:count},(_,i)=>'<path d="M'+(x+r)+' '+y+'h'+(i%5===0?15:6)+'" stroke="currentColor" opacity="'+(i%5===0?.85:.48)+'" stroke-width="2" transform="rotate('+(start+i*span/count)+' '+x+' '+y+')"/>').join('');
}

function routePlot(){
 const globe=(x,y,r)=>'<g transform="translate('+x+' '+y+') rotate(-18)" stroke="currentColor" stroke-width="1.6" fill="none"><circle r="'+r+'" fill="#103447"/>'+
 [.32,.67,.92].map(v=>'<ellipse rx="'+v*r+'" ry="'+r+'"/>').join('')+
 [-.7,-.36,0,.36,.7].map(v=>'<ellipse cy="'+r*v+'" rx="'+r*Math.sqrt(1-v*v)+'" ry="'+r*.105+'"/>').join('')+'</g>';
 return '<svg class="routePlot" viewBox="0 0 750 175"><path d="M90 122Q350 -34 650 84" fill="none" stroke="currentColor" stroke-width="2" stroke-dasharray="8 7"/>'+
 globe(90,117,41)+globe(643,84,70)+'<path d="M320 30 371 38 324 58 333 42Z" fill="var(--hot)"/><ellipse cx="643" cy="84" rx="103" ry="22" fill="none" transform="rotate(-18 643 84)" stroke="currentColor" stroke-width="2"/></svg>';
}
function localPlot(){
 return '<svg class="routePlot" viewBox="0 0 750 175" fill="none" stroke="currentColor" stroke-width="2"><g transform="translate(375 88) rotate(-7)">'+
 [308,237,150,80].map((x,i)=>'<ellipse rx="'+x+'" ry="'+x*.208+'" opacity=".5" stroke-dasharray="'+(i%2?'5 5':'none')+'"/>').join('')+
 '<circle r="48" fill="#0d2939"/><path d="M-47 -12Q0 6 47 -12M-47 10Q0 28 47 10M-38 28Q0 42 38 28M-38 -29Q0 -14 38 -29"/><ellipse rx="26" ry="48"/><path d="M0 48V-48"/>'+
 '<circle cx="-150" r="7" fill="currentColor"/><circle cx="223" cy="16" r="5" fill="currentColor"/><g transform="translate(64 -30)" stroke="var(--hot)"><circle r="14"/><circle r="4" fill="var(--hot)"/><path d="M-22 0H-10M10 0H22M0 -22V-10M0 10V22"/></g></g></svg>';
}
function scopeDial(n,unit,percent){
 return '<div class="gauge"><svg viewBox="0 0 320 200" color="var(--a)">'+ticks(160,132,109,65,250,145)+ring(160,132,100,percent,145,250,7)+'</svg><strong>'+n+'<small>'+unit+'</small></strong></div>';
}
function crystal(){
 return '<svg class="crystal" viewBox="0 0 220 158" fill="#11516b" fill-opacity=".45" stroke="currentColor" stroke-width="1.6">'+ticks(110,80,64,60)+
 '<path d="M51 82 65 43 113 22 161 45 174 87 137 134 90 128Z M65 43 91 67 113 22 139 67 161 45 148 90 137 134 102 104 90 128 75 93 51 82 91 67 139 67 148 90 174 87 M91 67 102 104 139 67 M75 93 91 67 M102 104 148 90"/></svg>';
}

const tileSymbols={loadout:'weapons',defence:'shields',assists:'limiter',pods:'decoy',mission:'brief',position:'nav',route:'nav',scan:'scan',fracture:'mining',refinery:'mining',operations:'org',crew:'social',recipes:'blueprints',materials:'mining',warnings:'alerts',bindings:'keybinds',timings:'performance',network:'ping',memory:'mfd',jump:'speed',comms:'atc',deck:'controls',favorites:'controls'};

let flying=false,driving=false;
const stock=()=>JSON.stringify(page.items)===JSON.stringify(defaults.pages.find(p=>p.id===page.id)?.items);
const groundItems=[
 ['gDrive',1,1,3,1],['gTerrain',1,2,3,1],['gScope',4,1,6,2],['gArms',10,1,3,1],
 ['gTask',10,2,3,1],['gStatus',1,3,12,1],['gKeys',1,4,12,1]
].map(([kind,x,y,w,h])=>({kind,x,y,w,h}));
function prepare(){
 const deck=page.id==='flight'||page.id==='ground';
 const enabled=deck&&!editing&&(page.vector??stock())&&!remote?.stacked();
 flying=enabled&&page.id==='flight';
 driving=enabled&&page.id==='ground';
 document.body.dataset.screen=page.id;
 $('grid').classList.toggle('vectorFlight',flying);
 $('grid').classList.toggle('vectorGround',driving);
 $('layout').hidden=!deck||editing||!!pinned||!!remote?.stacked();
 $('layout').textContent=enabled?'Grid':'Vector';
 $('layout').title=enabled?'Show your editable grid':'Show the Vector deck';
 const visible=config.pages.filter(p=>!p.hidden);
 $('ordinal').textContent=pinned?'':String(visible.indexOf(page)+1).padStart(2,'0')+' / '+visible.length;
 $('prev').hidden=$('next').hidden=!!pinned||visible.length<2;
}
function items(){return driving?groundItems:flying?defaults.pages[0].items:decks.items()}
function init(){
 function step(n){
  const visible=config.pages.filter(p=>!p.hidden);
  selectPage(visible[(visible.indexOf(page)+n+visible.length)%visible.length]);
 }
 $('prev').onclick=()=>step(-1);
 $('next').onclick=()=>step(1);
 $('layout').onclick=()=>{page.vector=!(flying||driving);save()};
}
function beginEdit(){
 if(flying||driving)notify('Editing your grid · Tap Vector after saving to return to the deck');
}
function header(){
 const suit=page.id==='foot';
 const words=suit?['Suit telemetry',suitHud.stance(),data.location||'']:
  driving&&mode==='Demo'?['RSI Ursa Rover','Driver','Simulated']:
  data.roverSeat?['RSI Ursa Rover',data.context==='weapons'?'Remote turret':data.roverSeat,'Seat detected']:
  [data.ship||'—',data.mode||'',data.maker||''];
 [...$('craftTitle').children].forEach((el,i)=>{
  if(el.textContent!==words[i])el.textContent=words[i];
  el.hidden=!words[i];
 });
}
function number(k,unit=''){
 return metric(k)+(data[k]==null?'':'<small>'+unit+'</small>');
}
const pctText=v=>v==null?'—':fmt(v)+'%';
const marks='<svg viewBox="0 0 320 235" class="marks" aria-hidden="true">'+
 ticks(160,118,99,100)+'<circle cx="160" cy="118" r="92" fill="none" stroke="currentColor"/>'+
 '<path d="M0 67H43L87 111M320 67H277L233 111M0 178H46L84 192M320 178H274L236 192" stroke="currentColor" fill="none"/></svg>';
function scope(diagram=null){
 const faces=data.faces||[];
 const [front,rear,left,right]=faces;
 const label=(name,n,cls)=>'<div class="sector '+cls+' '+(cls==='hull'?levelTone(n):shieldTone(n))+'" style="--n:'+pct(n)+'%">'+name+'<b class="'+(cls==='hull'?levelTone(n):shieldTone(n))+'">'+pctText(n)+'</b>'+(cls==='shield'&&shieldType()?'<small>'+shieldType()+'</small>':'')+'</div>';
 const face=(name,n,cls)=>'<span class="face '+cls+' '+shieldTone(n)+'">'+name+' '+pctText(n)+'</span>';
 const sides=faces.length===4?label('Port',left,'port')+label('Starboard',right,'starboard'):'';
 const ends=faces.length>=2?face('Fwd',front,'fore')+face('Aft',rear,'aft'):'';
 const field=diagram==null&&data.travel==='Traveling'?quantumField:'';
 return '<div class="vScope">'+field+marks+shieldScope(followShip,diagram)+label('Hull',data.hull,'hull')+label(shieldLabel(),data.shields,'shield')+sides+ends+
  (diagram==null?'<button class="shipView" aria-label="Switch ship view">'+(followShip?'Follow':'Top')+' ⇄</button>':'')+'</div>';
}
function vehicle(){
 const q=quantumStatus();
 const route=flightHud.arrived()?'<div class="vRoute arrived"><div class="driveLine">'+glyph('nav')+'<b>'+fmt(flightHud.arrived())+'</b><strong>Arrived</strong></div></div>':
  q?'<div class="vRoute '+q.phase+(q.ready?' ready':'')+'"><div class="driveLine">'+glyph('nav')+'<b>'+fmt(q.place)+'</b>'+(q.from?'<span>'+q.from+'</span>':'')+
   (q.phase==='travel'?'<span>'+number('distance',' km')+' · '+number('eta',' s')+'</span>':'')+(q.phase==='align'||q.phase==='wait'&&q.spool!=null&&!q.from?quantumLevels(q):'')+'<strong>'+q.words+'</strong></div></div>':'';
 return scope()+
  '<div class="vPods"><div class="vLabel">'+icon('decoy')+'Countermeasures</div>'+
   (counterBar().replace('<span>decoy',icon('decoy')+'<span>decoy').replace('<span>noise',icon('noise')+'<span>noise')||'<span>Unavailable</span>')+'</div>'+route;
}
const leverSymbols={shieldGen:'shields',ready:'heading',gsafe:'shields',stability:'esp',proximity:'radar',
 gravityComp:'gear',wind:'cruise',mode:'reset',travel:'arrow',advancedHud:'mfd',flightNight:'lights',
 gimbals:'weapons',stagger:'weapons',precision:'weapons',lag:'weapons',singlePip:'weapons',fadePips:'weapons',starmap:'nav'};
function lever(k,label=fields[k]?.[0]||'Flight ready',ground=false){
 const active=controlName(k,ground), tag=active?'button':'div',v=data[k]??(ground&&active?'Toggle':null);
 const symbol=leverSymbols[k]||k;
 return '<'+tag+' class="lever '+(['On','Deployed'].includes(v)?'lit':'')+'"'+(active?' data-control="'+k+'"':'')+'>'+
  glyph(symbol)+'<div>'+label+(k==='ready'||k==='atc'||Object.hasOwn(flightCommands,k)?'':'<small>'+fmt(v)+'</small>')+'</div></'+tag+'>';
}
function strip(names){
 return names.map(k=>'<span>'+fields[k][0]+' <b class="'+readingTone(k)+'">'+fmt(data[k],k)+(data[k]!=null?fields[k][1]||'':'')+'</b></span>').join('');
}
function reserveMeter(k){
 const tone=readingTone(k);
 return track(data[k],false,tone)+'<b class="'+tone+'">'+pctText(data[k])+'</b>';
}
const lab=(s,symbol)=>'<div class="vLabel">'+(symbol?glyph(symbol):'')+s+'</div>';
function flight(k){
 switch(k){
 case 'vehicle':return vehicle();
 case 'drive':return lab('Velocity','speed')+'<b>'+(data.travel==='Traveling'?speedNow().text+(speedNow().value==null?'':'<small>km/s</small>'):number('speed','m/s'))+'</b><div class="vBoost">Boost'+reserveMeter('boost')+'</div>';
 case 'heading':{
  const h=data.heading;
  if(h==null)return lab('Heading —','heading');
  const deg=n=>Math.round((h+n+360)%360)%360;
  return '<small>'+deg(-30)+' · '+deg(-15)+'</small>'+icon('heading')+deg(0)+'° '+['N','NE','E','SE','S','SW','W','NW'][Math.round(h/45)%8]+'<small>'+deg(15)+' · '+deg(30)+'</small>';
 }
 case 'altitude':return lab('Altitude')+'<b>'+number(k,'m')+'</b>'+
  '<div class="vAux"><span>Radar <b>'+number('radar',' m')+'</b></span><span>Density <b>'+number('density',' kg/m³')+'</b></span>'+doorControls()+'</div>';
 case 'climb':return lab('V. speed')+'<b>'+(data.climb>0?'+':'')+number(k,'m/s')+'</b>';
 case 'gforce':return lab('G-load')+'<b>'+number(k,'G')+'</b>';
 case 'fuel':return lab('Propellant','fuel')+['hydrogen','quantum'].map(n=>'<div class="vTank">'+fields[n][0]+reserveMeter(n)+'</div>').join('');
 case 'systems':return '<div class="vPower">'+lever('power')+strip(['cooling','sensors','life','gravGen','emitters'])+'</div>'+
  '<div class="vKeys">'+lever('engines')+lever('shieldGen','Shields')+lever('weapons')+'</div>';
 case 'suit':return strip(['health','food','water']);
 case 'flight':return lever('atc','Call ATC')+lever('ready')+'<div class="vKeys" style="--keys:'+flightKeys.current().length+'">'+flightKeys.current().map(n=>lever(n,flightKeys.labels[n])).join('')+'</div>';
 }
}

// Original overhead Ursa schematic. The wheels and body are fixed reference marks.
const ursa='<g class="ursa" transform="translate(160 118)" stroke-linejoin="round" stroke-width="1.2">'+
 [-1,1].map(side=>'<g transform="scale('+side+' 1)">'+
  [-48,13,49].map(y=>'<g transform="translate(43 '+y+')"><path fill="currentColor" fill-opacity=".12" d="M-7 -13 -4 -16H6L9 -13V13L6 16H-4L-7 13Z"/>'+
    '<path stroke-width=".8" d="M-5 -15V15M6 -15V15M-4 -10H5M-4 -5H5M-4 0H5M-4 5H5M-4 10H5M-8 -5H-15V5H-8"/></g>').join('')+
  '<path fill="currentColor" fill-opacity=".11" d="M0 -74H21L31 -65 34 -34 39 -27V-10L33 -5V62L23 73H0"/>'+
  '<path d="M0 -68H17L26 -60 27 -43 20 -36H0M3 -63H16L22 -57 23 -47 18 -42H3ZM0 -30H25L28 -24V-9L21 -3H0M0 3H22V54H0M27 4V47M0 61H22L17 68H0M24 12H31M24 40H31"/>'+
  '<path opacity=".6" d="M6 9H17V27H6ZM6 33H17V49H6ZM25 -35 33 -28V-14L29 -10M12 -72V-68M27 54V62"/></g>').join('')+
 '<path d="M-7 -27V-50H-4V-27M4 -27V-50H7V-27"/><circle cy="-17" r="12" fill="var(--bg)"/><path d="M-8 -20 -4 -25H4L8 -20V-13L4 -9H-4L-8 -13ZM-4 -17H4"/>'+
 '<path stroke-width="2.5" d="M-24 -66 -30 -60M24 -66 30 -60M-24 68H-17M17 68H24"/></g>';
function groundDeck(k){
 const rover=data.roverSeat||mode==='Demo'||/\bursa\b/i.test(data.ship||'');
 const station=data.roverSeat||(mode==='Demo'?'Driver':data.role==='Pilot'?'Driver':data.role);
 switch(k){
 case 'gDrive':
  return lab(data.roverSeat?'Crew station':'Ground speed','speed')+
   '<strong>'+(data.roverSeat?station:mode==='Demo'?'18<small>m/s</small>':number('speed','m/s'))+'</strong>'+
   '<div class="gLine">'+(data.roverSeat?pair('Speed','—'):pair('Heading',data.heading==null?'—':fmt(data.heading)+'°'))+pair('Fuel',pctText(data.hydrogen),readingTone('hydrogen'))+'</div>';
 case 'gTerrain':
  return lab('Surface','nav')+'<b class="gPlace">'+fmt(data.location)+'</b>'+
   '<div class="gLine">'+strip(['outside','gravity','pressure','air'])+'</div>';
 case 'gScope':
  return scope(rover?ursa:'<text x="160" y="121" fill="currentColor" stroke="none" text-anchor="middle" font-size="11">'+fmt(data.vehicleType)+'</text>')+
   '<div class="gName">'+fmt(data.roverSeat||mode==='Demo'?'RSI Ursa Rover':data.ship)+' · '+fmt(station)+'</div>';
 case 'gArms':{
  const guns=mode==='Demo'?data.armament?.slice(0,2):data.armament;
  return lab('Weapons','weapons')+(guns?.length?list(guns.map(w=>
   pair(weaponName(w.name),w.ready?'Ready':w.powered?'Blocked':'Off',w.ready?'ok':'caution'))):empty('No weapon controls reported'));
 }
 case 'gTask':return data.contract?lab('Objective','brief')+screenWidgets.brief.draw():lab('Session events','brief')+screenWidgets.events.draw();
 case 'gStatus':return (data.roverSeat?'<span class="caution">Vehicle telemetry · Unavailable</span>':strip(['gforce','sensors','life']))+
   strip(['health','oxygen','food','water']);
 case 'gKeys':return '<div class="vKeys">'+lever('power','Power',true)+lever('engines','Engines',true)+lever('shieldGen','Shields',true)+
   lever('weapons','Weapons',true)+lever('lights','Lights',true)+doorControls(true)+'</div>';
 }
}
const routeArt=routePlot(),localArt=localPlot(),oreArt=crystal();
function augment(id,html,p){
 const symbol=tileSymbols[id];
 if(symbol)html=html.replace(/<svg viewBox="0 0 20 20">.*?<\/svg>/,glyph(symbol));
 if((id==='position'||id==='route')&&p.h>=4){
  html=html.replace('</strong>','</strong>'+(id==='route'?routeArt:localArt));
 }
 if(data.debugEnabled&&p.h>=4&&['timings','network','memory'].includes(id)){
  const [n,unit,max]=id==='timings'?[data.fps,'FPS',120]:id==='network'?[data.ping,'ms',100]:[data.budget&&data.vram!=null?100*data.vram/data.budget:null,'%',100];
  if(Number.isFinite(n))html=html.replace('</div>','</div>'+scopeDial(Math.round(n),unit,pct(n*100/max)));
 }
 return html;
}
function display(p){return augment(p.display,mfdBody(p),p)}
function draw(p){
 if(flying)return flight(p.kind);
 if(driving)return groundDeck(p.kind);
 if(p.kind==='mfd')return mfdContent(p);
 const ground=groundContent(p);
 if(ground)return ground;
 const html=augment(p.kind,content(p),p);
 if(p.kind!=='action')return html;
 const field=Object.keys(controlNames).find(k=>controlNames[k]===p.command);
 const key=({ready:'heading',shieldGen:'shields',gsafe:'shields'})[field]||field;
 const symbol=paths[key]?key:({v_atc_request:'atc',v_invoke_ping:'ping',v_set_scan_mode:'scan',v_starmap:'nav'})[p.command]||'controls';
 return html.replace(/<svg viewBox="0 0 20 20">.*?<\/svg>/,glyph(symbol));
}
return {init,prepare,items,header,beginEdit,draw,display,oreArt,icon,glyph};
})();

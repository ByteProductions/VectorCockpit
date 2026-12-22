'use strict';
const start=Date.now();
function flightStrip(){
  const strip=$('mfdStrip');
  strip.hidden=page.id!=='mfd'||editing;
  if(strip.hidden)return;
  const items=['speed','altitude','heading','climb','gforce','hydrogen','boost','mode','gear'];
  const html='<div><small>'+fmt(data.maker)+'</small>'+fmt(data.ship)+'</div>'+items.map(k=>
    '<div class="'+readingTone(k)+'"><small>'+fields[k][0]+'</small>'+fmt(data[k],k)+(data[k]==null?'':' '+(fields[k][1]||''))+'</div>').join('');
  if(strip.last!==html){strip.innerHTML=html;strip.last=html}
}
function footerStatus(){
  const lamps=$('annunciators');
  const walking=page.id==='foot'&&(data.context==='foot'||mode==='Demo');
  const html=data.alerts&&!editing&&!walking?['PWR','WPN','THR','SHLD','COOL','QTM','RDR','PROX','HIT','MISL'].map((name,i)=>{
    const n=data.alerts[i];
    return '<span class="'+(n>=5?'danger':n>=3?'caution':n===1?'ok':'off')+'">'+name+'</span>';
  }).join(''):'';
  if(lamps.last!==html){lamps.innerHTML=html;lamps.last=html}
  if(walking&&!editing)$('summary').textContent=[data.location,suitHud.stance()].filter(Boolean).join(' / ');
  const roverDemo=mode==='Demo'&&page.id==='ground'&&$('grid').classList.contains('vectorGround');
  if(roverDemo)$('summary').textContent=[data.location,'RSI Ursa Rover'].filter(Boolean).join(' / ');
  const stats=[walking?'':roverDemo?'Driver':data.role,walking||roverDemo?'':data.seat,data.fps==null?'':metric('fps')+' FPS',data.ping==null?'':metric('ping')+' ms'].filter(Boolean);
  $('stats').textContent=editing?'':stats.join('  ·  ')+'   /   '+Math.floor((Date.now()-start)/60000)+' min';
}
function shieldScope(follow=false,diagram=null){
  const levels=data.faces||[];
  // SDK order is front, back, left, right. Screen angles start at three o'clock.
  const angles=({1:[-90],2:[-90,90],4:[-90,90,180,0]})[levels.length]||[];
  const span=angles.length?360/angles.length-5:0;
  const ring=angles.map((center,i)=>{
    if(levels[i]==null)return '';
    const n=pct(levels[i]), hue='var(--'+(levelTone(n)||'a')+')';
    const gauge=(color,amount,width)=>'<circle cx="160" cy="118" r="109" pathLength="360" stroke="'+color+
      '" stroke-width="'+width+'" transform="rotate('+(center-amount/2)+' 160 118)" stroke-dasharray="'+amount+' 360"/>';
    return '<g class="shieldArc" data-face="'+(angles.length===1?'bubble':['front','back','left','right'][i])+'">'+
      gauge(n===0&&!navShieldsOff()?'#983846':'#2a4454',span,8)+(n?gauge(hue,span*n/100,8):'')+'</g>';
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
    profile.top??=projectedShip(0,Math.PI/2-.64,false,profile.faces);
    model='<g stroke-linejoin="round">'+profile.top+'</g>';
  }
  const trails=data.travel==='Traveling'?quantumLines:'';
  return '<svg class="scope" data-hull="'+escapeText(profile?.label)+'" viewBox="0 0 320 235" stroke="currentColor" fill="none">'+trails+model+ring+'</svg>';
}
function shipHud(){
  const route=data.destination?'<div class="routeLine">'+pair(data.destination,data.eta==null?'—':metric('eta')+' s')+
    '<div class="sub">'+fmt(data.travel)+'  ·  '+metric('distance')+' km  ·  QT <span class="'+readingTone('quantum')+'">'+metric('quantum')+'%</span></div></div>':'';
  const faces=(data.faces||[]).map((n,i)=>'<span class="'+shieldTone(n)+'">'+
    (data.faces.length===1?'ALL':['F','B','L','R'][i])+' '+fmt(n)+'%</span>').join(' ');
  return counterBar()+route+'<div class="shipAccess"><span class="sub">Gear<br>'+fmt(data.gear)+'</span>'+doorControls()+'</div>'+
    shieldScope(followShip)+'<div class="name">'+fmt(data.ship)+'</div><div class="maker">'+fmt(data.maker)+'</div>'+
    '<div class="integrity">'+bar('hull')+bar('shields')+'</div><div class="faces">'+faces+'</div>';
}
function secondary(k){
  if(k==='altitude')return '<div class="sub">Radar '+metric('radar')+' m   ·   Atmo '+metric('density')+'</div>';
  if(k==='heading'&&data.heading!=null){
    const h=data.heading;
    return '<div class="tape">'+[-30,-15,0,15,30].map(n=>'<span>'+Math.round((h+n+360)%360)+'</span>').join('')+'</div>';
  }
  if(k==='climb'&&data.climb!=null)return '<div class="sub">'+(data.climb>0?'Ascending':data.climb<0?'Descending':'Level')+'</div>';
  if(k==='gforce')return track(Math.abs(data.gforce||0)*100/12,true);
  if(['oxygen','food','water'].includes(k))return track(data[k],false,readingTone(k));
  return '';
}

'use strict';
const quantumLines='<g class="quantumLines" aria-hidden="true">'+Array.from({length:36},(_,i)=>
  '<path transform="rotate('+i*10+' 160 118)" d="M160 89V14" stroke-dasharray="'+
    (i%3===0?'18 57':i%3===1?'4 71':'10 65')+'" style="--offset:'+i*29%75+'"/>'
).join('')+'</g>';
// Faster streaks outside the central scope fit the wide Flight layout.
const quantumField='<svg class="quantumField" aria-hidden="true" viewBox="-320 -118 640 236" preserveAspectRatio="none">'+
  [-1,1].map(side=>'<g transform="scale('+side+' 1)">'+Array.from({length:28},(_,i)=>{
    const y=(i*83%223)-111;
    return '<path d="M94 '+y*.31+'L315 '+y+'" pathLength="100" stroke-dasharray="'+
      (i%3===0?'17 83':'6 94')+'" style="--offset:'+((i*i*17+i*37+side*i*7)%100)+'"/>';
  }).join('')+'</g>').join('')+'</svg>';
// MISL reports severity only. A flashing major light is read as a launch and anything else as a lock.
// The SDK does not confirm that, so a steady major light keeps the full red warning.
// The game can leave the light on with nothing in flight, so an unchanged light counts as current for a minute.
const missileLimit=60000;
function flightMonitor(){
  let last, warning, shareable='', nextSpeech=0;
  let trip, arrival, cut, shieldsLost=false, since=0, launched=false, low='', lit=null, charge=null;
  const changes=new Map(), spoken=new Map(), bursts=new Map();
  function reset(){
    last=warning=null;shareable='';changes.clear();spoken.clear();bursts.clear();nextSpeech=0;
    trip=arrival=cut=null;shieldsLost=launched=false;low='';
  }
  // True while the light is new. Coming on, turning major or starting to flash restarts the minute.
  // Changing seat or mode does not, so this outlives a reset.
  function currentMissile(s,level,now){
    if(!level){lit=null;return false}
    const flashing=s.alerts[9]===5;
    if(!lit||lit.ship!==s.ship||now-lit.at>10000||level>lit.level||flashing&&!lit.flashing)lit={ship:s.ship,from:now};
    Object.assign(lit,{level,flashing,at:now});
    return now-lit.from<missileLimit;
  }
  // Suit oxygen matters where the game reports no breathable air, in or out of a seat.
  const suffocating=s=>s.air==='Unsafe'&&Number.isFinite(s.oxygen)&&Math.round(s.oxygen)<20?['oxygen','Oxygen low',2]:null;
  // Seconds until the radar range closes at the current descent rate. Each step clears a little later
  // than it starts, so a reading on the edge does not flicker.
  function sinking(s){
    const hold=kind=>low===kind||low==='pullup'?1.1:1;
    const flying=config.lowAltitude!==false&&s.landed==='Off'&&s.travel!=='Traveling'&&Number.isFinite(s.radar)&&s.radar>=0;
    const left=flying&&s.climb<-20/hold('terrain')?s.radar/-s.climb:Infinity;
    // With the gear down the descent is a landing, so only Pull up still speaks.
    const landing=['Deployed','Deploying'].includes(s.gear);
    return left<5*hold('pullup')?'pullup':!landing&&left<10*hold('terrain')?'terrain':'';
  }
  // Some ships report an empty boost reserve they never fill, so a real charge has to be seen first.
  // Like the missile light, this outlives a reset. A new ship starts over.
  function draining(s){
    if(charge?.ship!==s.ship)charge={ship:s.ship,seen:false,level:''};
    const ready=s.landed!=='On'&&s.power!=='Off'&&s.engines!=='Off'&&Number.isFinite(s.boost);
    if(ready&&s.boost>=30)charge.seen=true;
    charge.level=!ready||!charge.seen||config.boostAlerts===false?'':
      s.boostLocked||s.boost<=(charge.level==='boostout'?5:1)?'boostout':s.boost<(charge.level?30:25)?'boostlow':'';
    return charge.level;
  }
  const jumpLog=s=>s.journal?.status==='Local log'?s.journal.flights.find(e=>e.label==='Jump cut short'):null;
  const stampOf=e=>e?e.time+e.value:'';
  // A cancelled jump needs no warning. The log can take a second to say so.
  function broken(s,now){
    if(!cut)return null;
    const entry=jumpLog(s);
    if(!cut.why&&entry&&stampOf(entry)!==cut.log)cut.why=entry.value;
    if(cut.why==='Cancelled'||!cut.why&&s.journal?.status==='Local log'&&now-cut.at<1600)return null;
    return ['jump',cut.why==='Possible interdiction'?cut.why:'Jump cut short',2];
  }
  function track(s,now){
    const left=Number.isFinite(s.distance)&&s.distance>=0?s.distance:null;
    if(s.travel==='Traveling'){
      // Progress needs the full distance, so a jump already under way shows none.
      cut=null;
      if(!trip||s.destination&&trip.to&&trip.to!==s.destination)trip={to:s.destination,seen:!!last?.travel&&last.travel!=='Traveling'||mode==='Demo',start:0,left:null,log:stampOf(jumpLog(s)),pace:[]};
      trip.to??=s.destination;
      if(left!=null){
        const pace=trip.pace,previous=pace.at(-1);
        // Readings can repeat between game updates, so only a new distance counts.
        if(previous&&left>previous.left)pace.length=0;
        if(!pace.length||left<pace.at(-1).left)pace.push({at:now,left});
        while(pace.length>2&&now-pace[1].at>1500)pace.shift();
        trip.start=Math.max(trip.start,left);trip.left=left;
      }
    }else if(trip){
      if(trip.seen&&trip.to&&trip.left!=null&&trip.start>0&&trip.left/trip.start<.03){
        arrival={to:trip.to,at:now};bursts.set('arrival',now);
      }else if(trip.seen&&trip.left!=null&&trip.start>0&&trip.left/trip.start>=.03&&['Idle','Aligning','Cooldown','Off'].includes(s.travel)){
        cut={to:trip.to,at:now,done:Math.round(100*(1-trip.left/trip.start)),log:trip.log,why:''};
      }
      trip=null;
    }
    if(arrival&&(now-arrival.at>8000||s.travel==='Aligning'))arrival=null;
    if(cut&&now-cut.at>12000)cut=null;
  }
  // The game's own speed stops updating in a jump. This is km/s from the distance left, or null until it is known.
  function jumpSpeed(){
    const pace=trip?.pace,a=pace?.[0],b=pace?.at(-1);
    return a&&b.at-a.at>=300&&last&&last.at-b.at<=2500?1000*(a.left-b.left)/(b.at-a.at):null;
  }
  function announce(previous,now){
    if(warning&&warning[0]!==previous?.[0])since=now;
    if(!warning||warning[0]===previous?.[0]||now<nextSpeech&&!['incoming','pullup','jump','boostout'].includes(warning[0]))return;
    const cue=warning[0];
    if(now<(spoken.get(cue)??0))return;
    spoken.set(cue,now+12000);
    nextSpeech=now+2500;
    return cue;
  }
  function sample(s,now){
    if(s.vehicleType!=='Spaceship'||!s.ship||s.context==='foot'||s.stance!=='Seated'){
      if(last&&(!last.foot||now-last.at>1000))reset();
      const previous=warning;
      last={foot:true,at:now};
      warning=suffocating(s);
      return announce(previous,now);
    }
    const id=JSON.stringify([s.ship,s.seat,s.mode]);
    const craft=JSON.stringify([s.ship,s.seat]);
    if(last&&(last.id!==id||now-last.at>1000)){
      // Losing NAV mode can be part of the interruption, so a jump outlives a mode change.
      const kept=last.craft===craft&&now-last.at<=1000?[trip,arrival,cut]:null;
      reset();
      if(kept)[trip,arrival,cut]=kept;
    }
    const faces=s.faces||[];
    const powered=s.power!=='Off'&&s.shieldGen!=='Off'&&s.emitters!=='Off'&&!navShieldsOff(s)&&s.travel!=='Traveling'&&s.travel!=='Aligning';
    const falling=(a,b)=>Number.isFinite(a)&&Number.isFinite(b)&&a>b;
    if(!powered||last?.faces.length!==faces.length){
      for(const k of changes.keys())if(k!=='hull')changes.delete(k);
    }
    if(powered&&last?.powered&&faces.length===last.faces.length&&[1,2,4].includes(faces.length)){
      faces.forEach((n,i)=>{
        if(falling(last.faces[i],n))changes.set(faces.length===1?'bubble':['front','back','left','right'][i],now);
      });
    }
    if(falling(last?.hull,s.hull))changes.set('hull',now);
    if(last?.hull>0&&s.hull===0)bursts.set('lost',now);
    for(const [k,t] of bursts)if(now-t>=1500)bursts.delete(k);
    track(s,now);
    const flat=faces.length>0&&faces.every(n=>n===0);
    if(!powered||!flat)shieldsLost=false;
    else if(last?.powered&&last.faces.some(n=>n>0))shieldsLost=true;
    for(const [k,t] of changes)if(now-t>=850)changes.delete(k);
    const level=i=>s.alerts?.[i]>=5?2:s.alerts?.[i]>=3?1:0;
    const light=level(9),missile=currentMissile(s,light,now)?light:0,hit=level(8),prox=level(7);
    // Once launched, it stays incoming until the light leaves major, even if the flashing stops.
    launched=missile===2&&(launched||s.alerts[9]===5);
    low=sinking(s);
    const boost=draining(s);
    const previous=warning,cutShort=broken(s,now);
    // For the stream overlay: the same order without the warnings that hint at where the player is.
    shareable=missile?launched?'incoming':'missile':s.hull!=null&&s.hull<=25?'hull':cutShort?'jump':shieldsLost?'shields':hit?'hit':'';
    warning=missile?[launched?'incoming':'missile',launched?'Incoming missile':'Missile lock',missile]:low==='pullup'?['pullup','Pull up',2]:(
      s.hull!=null&&s.hull<=25?['hull','Hull critical',2]:cutShort||(
      shieldsLost?['shields','Shields down',2]:suffocating(s)||(
      low?['terrain','Terrain',1]:hit?['hit','Projectile hit',hit]:prox?['proximity','Proximity',prox]:
      boost?[boost,boost==='boostout'?'Boost depleted':'Boost low',1]:light?['light','Missile light still on',1]:null)));
    last={id,craft,at:now,faces,hull:s.hull,powered,travel:s.travel};
    return announce(previous,now);
  }
  function draw(now){
    if(last&&now-last.at>1000)reset();
    const badge=$('flightWarning'),label=warning?.[1]||'';
    if(badge.textContent!==label)badge.textContent=label;
    badge.hidden=!warning||editing;
    $('status').hidden=!badge.hidden;
    const tone=warning?.[2]===2?'danger':'caution';
    if(badge.className!==tone)badge.className=tone;
    const banner=$('alertBanner');
    // A current missile stays up. Lasting conditions step back to the footer.
    const large=warning?.[2]===2&&warning[0]!=='hit'&&warning[0]!=='proximity'&&!editing&&!pinned&&config.largeAlerts!==false&&
      (['incoming','missile'].includes(warning[0])||now-since<4000);
    if(banner.hidden===!!large)banner.hidden=!large;
    if(large&&banner.firstChild.textContent!==label)banner.firstChild.textContent=label;
    const missile=['incoming','missile'].includes(warning?.[0])?tone:'';
    if(document.body.dataset.missile!==missile)document.body.dataset.missile=missile;
    const phase=last?.travel||'';
    if(document.body.dataset.quantum!==phase)document.body.dataset.quantum=phase;
    if(phase==='Traveling')for(const el of document.querySelectorAll('.quantumLines,.quantumField')){
      if(!el.style.getPropertyValue('--phase'))el.style.setProperty('--phase',-(now%680)+'ms');
    }
    if(bursts.size||document.querySelector('.eventWave.on')){
      for(const el of document.querySelectorAll('.eventWave')){
        const t=bursts.get(el.dataset.event),on=t!=null&&now-t<1500;
        if(on&&!el.classList.contains('on'))el.style.setProperty('--loss-delay',(t-now)+'ms');
        el.classList.toggle('on',on);
      }
    }
    if(changes.size||document.querySelector('.lossFlash')){
      for(const el of document.querySelectorAll('.shieldArc,.vScope .hull,.integrity>div:first-child')){
        const t=changes.get(el.dataset.face||'hull');
        if(t==null||now-t>=850){el.classList.remove('lossFlash');continue}
        if(!el.classList.contains('lossFlash')||el.flash!==t){
          el.flash=t;
          el.style.setProperty('--loss-delay',(t-now)+'ms');
          el.classList.add('lossFlash');
        }
      }
    }
  }
  return {sample,reset,draw,shareable:()=>shareable,charged:s=>charge?.ship===s.ship&&charge.seen,arrived:()=>arrival?.to||null,speed:jumpSpeed,
    cut:()=>cut?{to:cut.to,done:cut.done,why:cut.why}:null,
    trip:()=>trip?.seen&&trip.start>0&&trip.left!=null?100*(1-trip.left/trip.start):null};
}
const flightHud=flightMonitor();

// Landing is a surface contact flag, not evidence of a station or its services.
function landingMonitor(){
  let last;
  function reset(){last=null}
  function expire(now){
    if(!last||now-last.at<=1000)return false;
    reset();return true;
  }
  function sample(s,now){
    expire(now);
    if(!s.ship||s.vehicleType!=='Spaceship'||s.stance!=='Seated'||s.context==='foot'){reset();return}
    const same=last&&last.ship===s.ship&&last.seat===s.seat&&last.landed===s.landed;
    const since=same?last.since:now;
    last={ship:s.ship,seat:s.seat,landed:s.landed,since,at:now,stable:s.landed==='On'&&now-since>=750};
  }
  function readings(s,limit){
    const rows=[];
    for(const [id,label] of [['hull','Repair'],['hydrogen','Refuel Hydrogen'],['quantum','Refuel Quantum']]){
      const value=s[id];
      const n=Number.isFinite(value)&&value>=0&&value<=100?Math.round(value):null;
      const reason=n==null?'':id==='hull'?(n<100?'Repair':''):(n<=limit?'Refuel':'');
      const prior=n==null&&Number.isFinite(s.lastFuel?.[id])?Math.round(s.lastFuel[id]):null;
      rows.push({id,label,n,reason,prior});
    }
    for(const label of ['Decoy','Noise']){
      const pods=s.pods?.filter(p=>p.name===label);
      const n=pods?.length&&pods.every(p=>Number.isInteger(p.count)&&p.count>=0)?pods.reduce((sum,p)=>sum+p.count,0):null;
      rows.push({id:label.toLowerCase(),label,n,reason:n===0?'Restock':''});
    }
    return rows;
  }
  function countServices(rows){
    return new Set(rows.filter(r=>r.reason).map(r=>r.reason==='Restock'?'restock':r.id)).size;
  }
  function summary(){
    const demo=mode==='Demo',limit=Number.isFinite(config.serviceFuel)?config.serviceFuel:25;
    if(!demo&&!last)return null;
    const rows=readings(data,limit),count=countServices(rows);
    const phase=demo?'Demo':last.stable?'Landed':last.landed==='On'?'Checking landing':last.landed==='Off'?'In flight':'Seat active';
    return {rows,count,phase,limit,reminder:!demo&&last.stable?count:0};
  }
  // What to finish before leaving. Empty in flight and when nothing is due.
  function leaving(){
    const info=summary();
    return info?.reminder?[...new Set(info.rows.filter(r=>r.reason).map(r=>r.reason==='Restock'?'Restock':r.label))].join(', '):'';
  }
  function display(info=summary()){
    if(!info)return empty('Waiting for seated ship telemetry');
    const {rows,count,phase,limit}=info;
    const total=rows.filter(r=>r.n!=null).length;
    const result=count?count+' to check':total?'No alerts':'No readings';
    const [hull,hydrogen,quantum,...pods]=rows;
    function gauge({id,label,n,reason,prior}){
      const tone=n==null?'missing':reason?n<=10?'danger':'caution':'';
      const note=prior!=null?'Last known':n==null?'No data':id==='hull'?(reason?'Damaged':'Intact'):(reason?'Low':'In range');
      const value=n??prior;
      return '<div class="serviceRow '+tone+'" data-check="'+id+'">'+
        vector.icon(id==='hull'?'shields':'fuel')+'<span class="serviceLabel">'+label+'</span><b>'+(value==null?'—':value+'%')+'</b><small>'+note+'</small></div>';
    }
    const counters=pods.map(({id,label,n})=>
      '<span data-check="'+id+'" class="'+(n===0?'danger':n==null?'missing':'')+'">'+label+' <b>'+(n??'—')+'</b></span>').join('');
    return '<div class="serviceList"><div class="serviceHead"><span>'+phase+'</span><b>'+result+'</b></div>'+
      gauge(hull)+'<div class="serviceRow restock">'+vector.icon('weapons')+
      '<span class="serviceLabel'+(pods.some(p=>p.reason)?' danger':'')+'">Restock</span>'+counters+
      '<small>Ammo &amp; missiles · Check in game</small></div>'+gauge(quantum)+gauge(hydrogen)+
      '<div class="serviceNote">Fuel alert ≤ '+limit+'% · Check service availability in game.</div></div>';
  }
  function update(){
    const b=$('serviceButton'),dialog=$('serviceDialog');
    b.hidden=editing||!['flight','mfd'].includes(page.id);
    const info=summary();
    const count=info?.reminder||0;
    b.classList.toggle('due',count>0);
    const badge=b.querySelector('b');
    if(badge.textContent!==String(count))badge.textContent=String(count);
    b.title=count?'Landed · '+count+' service '+(count===1?'check':'checks'):'View ship service readings';
    if(!dialog.open)return;
    if(b.hidden||!info){dialog.close();return}
    const html=display(info);
    if(dialog.last!==html){$('serviceReadings').innerHTML=html;dialog.last=html}
    if($('serviceShip').textContent!==data.ship)$('serviceShip').textContent=data.ship||'—';
  }
  function init(){
    $('serviceButton').onclick=()=>{
      if(!summary()){notify('Waiting for seated ship telemetry');return}
      $('serviceFloat').hidden=!host;
      show('serviceDialog');update();
    };
    $('serviceFloat').onclick=()=>{$('serviceDialog').close();openInstrument('service')};
  }
  return {reset,sample,expire,readings,countServices,summary,leaving,display,update,init};
}
const service=landingMonitor();
// The dashboard only knows about calls made with its own buttons, so the reminder rides on the game's answer.
function departNotice(message){
  const due=message===controlNames.atc+' • Ok'?service.leaving():'';
  return due?message+' · Before you go: '+due:message;
}

function landingPanel(){
  if(!service.summary())return empty('Waiting for seated ship telemetry');
  const height=Number.isFinite(data.radar)&&data.radar>=0?data.radar:null;
  const rate=data.climb,landed=data.landed==='On';
  const descending=rate<0;
  const warn=data.landed==='Off'&&descending&&height!=null&&height<=100&&data.gear==='Retracted';
  const phase=landed?'Landed':warn?'Gear up':descending?'Descending':rate>0?'Climbing':rate===0?'Level':'No vertical speed';
  const marker=height==null?'':'<i style="left:'+pct(height)+'%"></i>';
  const key=(k,label)=>{
    const action=controlName(k);
    const status=k==='atc'?(action?'Call':'Unavailable'):fmt(data[k]);
    return '<button '+(action?'class="interactive" data-control="'+k+'"':'disabled')+'><span>'+label+'</span><b>'+status+'</b></button>';
  };
  return '<div class="landingPanel"><div class="landingPhase '+(warn?'danger':landed?'ok':'')+'">'+phase+'</div>'+
    '<div class="landingNumbers"><div class="landingHeight">Radar · m<b>'+(height==null?'—':metric('radar'))+'</b></div>'+
    '<div>Vertical · m/s<b>'+(rate>0?'+':'')+metric('climb')+'</b></div></div>'+
    '<div class="landingScale">'+marker+'<span>0</span><span>50</span><span>100+ m</span></div>'+
    '<div class="landingKeys">'+key('gear','Gear')+key('vtol','VTOL')+key('lights','Lights')+key('atc','ATC')+'</div></div>';
}

// Keep the actual tab in config.pages. Only its editable item list is scoped to the ship.
const decks=(()=>{
  let active=null,chosen='',editingControls=false;
  function ship(){
    return mode==='Live'&&data.stance==='Seated'&&data.context!=='foot'?(data.ship||'').trim().replace(/\s+/g,' '):'';
  }
  function find(name){return config.shipControls?.find(p=>p.ship.toLowerCase()===name.toLowerCase())}
  function current(){
    const p=ship()&&find(ship());
    return p?.enabled?p:null;
  }
  function prepare(){
    const controls=page.id==='controls',b=$('controlProfile');
    if(!controls)active=null;
    else if(!editingControls||!editing)active=current();
    editingControls=controls&&editing;
    b.hidden=!controls||!!pinned;
    b.disabled=editing||!ship();
    b.textContent=active?'Ship layout':'Shared layout';
    b.title=active?active.ship:ship()?'Customize controls for '+ship():'Take a seat to create a layout';
    b.classList.toggle('selected',!!active);
  }
  function sync(){
    if($('deckDialog').open&&chosen!==ship())$('deckDialog').close();
    if(page.id!=='controls'||editing)return;
    if(current()!==active)render();
    else if(!pinned&&$('controlProfile').disabled===!!ship())prepare();
  }
  function init(){
    $('controlProfile').onclick=()=>{
      chosen=ship();
      if(!chosen||editing||pinned)return;
      $('deckName').textContent=chosen;
      $('deckSwitch').textContent=active?'Use shared layout':find(chosen)?'Use saved ship layout':'Copy shared layout for this ship';
      show('deckDialog');
    };
    $('deckSwitch').onclick=()=>{
      $('deckDialog').close();
      if(!chosen||chosen!==ship()||page.id!=='controls'||editing||pinned)return;
      const p=find(chosen);
      if(p)p.enabled=!p.enabled;
      else (config.shipControls??=[]).push({ship:chosen,enabled:true,items:structuredClone(page.items)});
      save();
    };
  }
  return {init,prepare,sync,items:()=>active?.items??page.items};
})();

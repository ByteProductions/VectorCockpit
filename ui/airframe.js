'use strict';
// Original faceted airframe. Model coordinates are right, up, forward.
const airframe=(()=>{
  const faces=[];
  function plate(tone,...vertices){faces.push({tone,vertices})}
  // Six-sided cross sections along the spine.
  function body(offset,sections){
    let last;
    for(const [z,w,base,h] of sections){
      const rim=[[-w,0],[-w*.6,.85],[w*.6,.85],[w,0],[w*.62,-.6],[-w*.62,-.6]]
        .map(([x,y])=>[offset+x,base+y*h,z]);
      if(last)for(let i=0;i<6;i++){
        const j=(i+1)%6;
        plate([2,3,2,1,0,1][i],last[i],rim[i],rim[j],last[j]);
      }
      last=rim;
    }
    plate(0,...last);
  }
  body(0,[[106,1,0,2],[68,9,1,6],[30,17,1,11],[4,21,1,12],[-26,19,2,13],[-58,13,1,10],[-66,11,0,8]]);
  body(0,[[55,1,7,1],[30,8,10,7],[14,9,11,9],[3,8,12,4]]);
  for(const side of [-1,1]){
    const V=(x,y,z)=>[side*x,y,z];
    // Swept wing with separate spar, flaperon and tip.
    plate(2,V(12,1,35),V(47,0,2),V(94,-4,-45),V(31,3,-20));
    plate(1,V(31,3,-20),V(94,-4,-45),V(91,-4,-56),V(34,1,-42));
    plate(3,V(15,1,29),V(33,4,0),V(31,3,-42),V(13,3,-53));
    plate(3,V(45,1,-32),V(80,-2,-44),V(72,-3,-49),V(47,0,-43));
    plate(2,V(88,-3,-41),V(93,3,-30),V(95,2,-54),V(91,-4,-56));
    body(side*34,[[32,2,1,2],[8,8,2,8],[-22,11,2,10],[-46,10,1,9],[-64,8,1,8]]);
    plate(2,V(33,9,-23),V(45,31,-49),V(47,31,-57),V(36,8,-53));
    plate(3,V(33,9,-23),V(31,8,-49),V(45,31,-49));
    for(let i=0;i<3;i++){
      const z=-25-i*6;
      plate(0,V(29,11,z),V(39,11,z),V(39,11,z-3),V(29,11,z-3));
    }
    for(const [x,y,w,h,z] of [[34,2,6,4,-65],[6,1,4,3,-67]]){
      plate(4,V(x-w,y-h,z),V(x+w,y-h,z),V(x+w,y+h,z),V(x-w,y+h,z));
      plate(5,V(x-w,y,z),V(x+w,y,z),V(x,y-1,z-10));
    }
  }
  return faces;
})();
const motion={key:null,bank:0,pitch:0,turn:0,climb:0,surge:0,frame:0,last:0};
const reduceShipMotion=matchMedia('(prefers-reduced-motion: reduce)');
// A speed cue, independent of attitude. No direction of travel is supplied.
const speedLines='<g class="speedLines" aria-hidden="true">'+[-1,1].map(side=>
  [38,56,72].map((dx,i)=>'<path d="M'+(160+side*dx)+' '+(67+i*7)+'v'+(100-i*14)+
    '" stroke-dasharray="5 35" style="--phase:'+((i*13+side*6)%40)+'"/>').join('')).join('')+'</g>';
let followShip=localStorage.getItem('edge-systems.shipView')!=='top';
function sampleMotion(v,now){
  const active=mode==='Live'&&v.context!=='foot'&&v.vehicleType==='Spaceship'&&v.landed!=='On';
  const key=active?v.ship:null;
  const reset=!key||motion.key!==key||motion.seat!==v.seat||now-motion.sample>1000||now<motion.sample;
  const heading=Number.isFinite(v.heading)&&v.heading>=0&&v.heading<=360?v.heading:null;
  const speed=Number.isFinite(v.speed)&&v.speed>=0?v.speed:null;
  const dt=Math.max(.04,(now-motion.sample)/1000);
  if(reset){
    Object.assign(motion,{key,seat:v.seat,bank:0,pitch:0,turn:0,changed:now,surge:0});
  }else if(heading===null||motion.heading===null){
    motion.turn=0;
  }else if(heading!==motion.heading){
    // Heading describes rotation even in a stationary hover. Include the first
    // change after a long straight leg, and take the short path across north.
    const delta=(heading-motion.heading+540)%360-180;
    motion.turn=Math.abs(delta)<65?Math.tanh(delta/(dt*26))*.82:0;
    motion.changed=now;
  }
  // A short change in viewing angle on speed changes, including straight-line braking.
  // Hold across repeated SDK readings, then let the view settle.
  if(reset||speed===null||motion.speed===null||v.travel==='Traveling'||motion.travel!==v.travel){
    motion.surge=0;
  }else if(Math.abs(speed-motion.speed)>.08){
    motion.surge=Math.tanh((speed-motion.speed)/(dt*24));
    motion.impulse=now;
  }
  motion.speed=speed;
  motion.travel=v.travel;
  motion.heading=heading;
  if(now-motion.changed>260)motion.turn=0;
  // The flight path angle, held for as long as the climb or dive lasts. A slow vertical
  // descent is usually lift thrust, not a nose-down attitude, so limit it at low speed.
  const path=active&&Number.isFinite(v.climb)&&speed>.5?Math.asin(Math.max(-1,Math.min(1,v.climb/speed))):0;
  const range=v.gear==='Deployed'?.35:.35+.85*Math.max(0,Math.min(1,(speed-25)/55));
  motion.climb=Math.max(-range,Math.min(range,path));
  motion.sample=now;
}
// Two-sided key light. The hand-built mirrored panels have mixed winding.
let hullLight,hullTint;
const channels=hex=>hex.slice(1).match(/../g).map(n=>parseInt(n,16));
// A brand color replaces the hue of the hull and keeps how light or dark each panel is.
function lightHull(tint){
  const bright=([r,g,b])=>.3*r+.59*g+.11*b,ink=tint&&channels(tint);
  const recolor=rgb=>ink?ink.map(n=>n*bright(rgb)/bright(ink)):rgb;
  const shine=recolor([29,59,69]);
  hullTint=tint||'';
  hullLight=['#071c29','#0b3147','#12516a','#22728a'].map(hex=>{
    const rgb=recolor(channels(hex));
    return Array.from({length:16},(_,i)=>'rgb('+rgb.map((n,j)=>
      Math.min(255,Math.round(n*(.65+i*.06)+shine[j]*(i/15)**5))).join(',')+')');
  });
}
lightHull();
const burntLight=['#2a0d12','#5e1a20','#96302c','#c4513a'].map(hex=>{
  const rgb=hex.slice(1).match(/../g).map(n=>parseInt(n,16));
  return Array.from({length:16},(_,i)=>'rgb('+rgb.map(n=>Math.round(n*(.65+i*.06))).join(',')+')');
});
// The game reports one hull percentage, not where hits landed. Scatter the same share of
// panels evenly, in a fixed order, so damage reads as an amount and never as a location.
const scatter=i=>(Math.imul(i+1,2654435761)>>>0)/4294967296;
const hullDamage=()=>Number.isFinite(data.hull)?1-pct(Math.round(data.hull))/100:0;
function facetColor(tone,[a,b,c],light4=hullLight){
  const x=b[0]-a[0],y=b[1]-a[1],z=b[2]-a[2];
  const u=c[0]-a[0],v=c[1]-a[1],w=c[2]-a[2];
  const nx=y*w-z*v,ny=z*u-x*w,nz=x*v-y*u;
  const light=Math.abs(.47*nx+.79*ny+.38*nz)/(Math.hypot(nx,ny,nz)||1);
  return light4[tone][Math.round(light*15)];
}
function projectedShip(bank,pitch,boost,mesh=airframe,yaw=0,thrust=0,damage=0){
  const cb=Math.cos(bank),sb=Math.sin(bank),cp=Math.cos(.64+pitch),sp=Math.sin(.64+pitch);
  const cy=Math.cos(yaw),sy=Math.sin(yaw);
  function project([x,y,z]){
    const w=x*cb+y*sb,h=y*cb-x*sb;
    const u=w*cy+z*sy,forward=z*cy-w*sy;
    const depth=forward*cp-h*sp,k=400/(490+depth);
    return [160+u*k,109-(h*cp+forward*sp)*k,depth];
  }
  const lost=damage>=1;
  return mesh.map(({vertices,tone},index)=>{
    const points=vertices.map(project);
    if(tone===5&&thrust>0){
      const [x,y,z]=vertices[2];
      points[2]=project([x,y,z-thrust*16]);
    }
    if(lost){
      const x=points.reduce((n,p)=>n+p[0],0)/points.length-160,y=points.reduce((n,p)=>n+p[1],0)/points.length-109;
      const push=.12+scatter(index)*.3;
      for(const p of points){p[0]+=x*push;p[1]+=y*push}
    }
    const path=points.map(([x,y])=>x.toFixed(1)+','+y.toFixed(1)).join(' ');
    const color=tone===5?(boost?'#ffb54d':'#56ecff'):tone===4?'#ebffff':facetColor(tone,points,scatter(index)<damage?burntLight:hullLight);
    const jet=tone===5?' class="jet" stroke="'+color+'"':'';
    if(lost)return {depth:0,shape:tone>3?'':'<polygon class="wreck" points="'+path+'"/>'};
    return {depth:points.reduce((n,p)=>n+p[2],0)/points.length,
      shape:'<polygon'+jet+' points="'+path+'" fill="'+color+'" stroke-width="'+(tone===5?1.7:.68)+'"/>'};
  }).sort((a,b)=>b.depth-a.depth).map(f=>f.shape).join('');
}
function drawMotion(now){
  motion.frame=0;
  if(!followShip)return;
  // Cap geometry work while interpolating, even on high refresh rate monitors.
  if(now-motion.last<31&&motion.svg&&motion.ship===data.ship&&motion.mode===mode){
    motion.frame=requestAnimationFrame(drawMotion);
    return;
  }
  const nodes=document.querySelectorAll('.airframe');
  if(!nodes.length)return;
  const profile=fleet.lookup(data.ship);
  if(!profile)return;
  const demoView=mode==='Demo'&&!reduceShipMotion.matches&&data.speed>0&&data.landed!=='On';
  const fresh=mode==='Live'&&motion.key&&now-motion.sample<1000;
  const turning=fresh&&now-motion.changed<=260?motion.turn:0;
  const push=fresh&&now-motion.impulse<260?motion.surge:0;
  const t=now*Math.PI/5000;
  const transit=data.travel==='Traveling';
  const thrust=demoView ? .55+.4*Math.cos(2*t) : fresh?Math.max(0,Math.min(1,data.thrust||0)):0;
  const boost=!!(fresh&&data.boosting);
  const bank=demoView?Math.sin(t)*(transit ? .16 : .62):turning;
  const pitch=demoView ? .09+.21*Math.sin(2*t+.6) : fresh?
    Math.max(-1.25,Math.min(.93,motion.climb+push*.22+thrust*.13+(boost ? .08 : 0))):0;
  const smooth=demoView||!fresh||reduceShipMotion.matches?1:1-Math.exp(-Math.min(100,Math.max(0,now-motion.last))/135);
  const elapsed=now-motion.last;
  motion.last=now;
  motion.ship=data.ship;
  motion.mode=mode;
  // Ease out of a turn slowly. The game reports heading, never the roll angle itself.
  const settle=smooth<1&&Math.abs(bank)<Math.abs(motion.bank)?1-Math.exp(-Math.min(100,Math.max(0,elapsed))/900):smooth;
  motion.bank+=(bank-motion.bank)*settle;
  motion.pitch+=(pitch-motion.pitch)*smooth;
  const yaw=motion.bank*.96+(demoView ? .22*Math.cos(t) : 0);
  const damage=hullDamage();
  const stamp=[profile.label,motion.bank.toFixed(3),motion.pitch.toFixed(3),yaw.toFixed(3),boost,thrust.toFixed(2),damage].join('/');
  if(motion.stamp!==stamp){
    motion.stamp=stamp;
    motion.svg=projectedShip(motion.bank,motion.pitch,boost,profile.faces,yaw,thrust,damage);
  }
  for(const el of nodes)if(el.pose!==stamp){el.innerHTML=motion.svg;el.pose=stamp}
  if(demoView||Math.abs(bank-motion.bank)+Math.abs(pitch-motion.pitch)>.003||turning||push)
    motion.frame=requestAnimationFrame(drawMotion);
}
function updateMotion(){
  const moving=followShip&&(mode==='Demo'||mode==='Live'&&motion.key&&performance.now()-motion.sample<1000)&&
    data.travel!=='Traveling'&&Number.isFinite(data.speed)&&data.speed>3;
  for(const el of document.querySelectorAll('.speedLines')){
    el.style.display=moving?'inline':'none';
    if(moving){
      const period=Math.round(1150/(1+Math.min(1200,data.speed)/240));
      if(el.period!==period){
        el.period=period;
        el.style.setProperty('--period',period+'ms');
        el.style.setProperty('--delay',-(performance.now()%period)+'ms');
      }
    }
  }
  // Refreshing a panel replaces its drawing. Keep the projector in step with the clock.
  for(const el of document.querySelectorAll('.holo')){
    if(!el.style.getPropertyValue('--at'))el.style.setProperty('--at',-(performance.now()%12000)+'ms');
  }
  if(!motion.frame&&followShip)drawMotion(performance.now());
  if(motion.frame&&followShip){
    // A live instrument refresh may have replaced the SVG between paint frames.
    for(const el of document.querySelectorAll('.airframe:empty')){
      if(el.ownerSVGElement.dataset.hull===motion.stamp?.split('/')[0]){
        el.innerHTML=motion.svg;el.pose=motion.stamp;
      }
    }
  }
}
function toggleShipView(){
  followShip=!followShip;
  localStorage.setItem('edge-systems.shipView',followShip?'follow':'top');
  refresh(true);
}
reduceShipMotion.addEventListener('change',updateMotion);

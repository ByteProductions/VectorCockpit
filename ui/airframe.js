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
const motion={key:null,bank:0,pitch:0,turn:0,climb:0,frame:0,last:0};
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
  if(reset){
    Object.assign(motion,{key,seat:v.seat,bank:0,pitch:0,turn:0,changed:now});
  }else if(heading===null||motion.heading===null){
    motion.turn=0;
  }else if(heading!==motion.heading){
    // Heading describes rotation even in a stationary hover. Include the first
    // change after a long straight leg, and take the short path across north.
    const dt=Math.max(.04,(now-motion.sample)/1000);
    const delta=(heading-motion.heading+540)%360-180;
    motion.turn=Math.abs(delta)<65?Math.tanh(delta/(dt*30))*.76:0;
    motion.changed=now;
  }
  motion.heading=heading;
  if(now-motion.changed>260)motion.turn=0;
  motion.climb=active&&Number.isFinite(v.climb)&&v.speed>.5?
    Math.max(-.48,Math.min(.62,Math.atan2(v.climb,Math.max(4,v.speed))*.95)):0;
  motion.sample=now;
}
function projectedShip(bank,pitch,boost,mesh=airframe,yaw=0,thrust=0){
  const cb=Math.cos(bank),sb=Math.sin(bank),cp=Math.cos(.64+pitch),sp=Math.sin(.64+pitch);
  const cy=Math.cos(yaw),sy=Math.sin(yaw);
  function project([x,y,z]){
    const w=x*cb+y*sb,h=y*cb-x*sb;
    const u=w*cy+z*sy,forward=z*cy-w*sy;
    const depth=forward*cp-h*sp,k=400/(490+depth);
    return [160+u*k,109-(h*cp+forward*sp)*k,depth];
  }
  const colors=['#071c29','#0b3147','#12516a','#22728a','#ebffff',boost?'#ffb54d':'#56ecff'];
  return mesh.map(({vertices,tone})=>{
    const points=vertices.map(project);
    if(tone===5&&thrust>0){
      const [x,y,z]=vertices[2];
      points[2]=project([x,y,z-thrust*11]);
    }
    const path=points.map(([x,y])=>x.toFixed(1)+','+y.toFixed(1)).join(' ');
    return {depth:points.reduce((n,p)=>n+p[2],0)/points.length,
      shape:'<polygon points="'+path+'" fill="'+colors[tone]+'" stroke-width="'+(tone===5?1.7:.75)+'"/>'};
  }).sort((a,b)=>b.depth-a.depth).map(f=>f.shape).join('');
}
function drawMotion(now){
  motion.frame=0;
  const nodes=document.querySelectorAll('.airframe');
  if(!nodes.length)return;
  const profile=fleet.lookup(data.ship);
  if(!profile)return;
  const demoView=mode==='Demo';
  const fresh=mode==='Live'&&motion.key&&now-motion.sample<1000;
  const turning=fresh&&now-motion.changed<=260?motion.turn:0;
  const bank=demoView?.21:turning,pitch=fresh?motion.climb:0;
  const thrust=fresh?Math.round(Math.max(0,Math.min(1,data.thrust||0))*20)/20:0;
  const smooth=1-Math.exp(-Math.min(90,Math.max(0,now-motion.last))/115);
  motion.last=now;
  motion.bank+=(bank-motion.bank)*smooth;
  motion.pitch+=(pitch-motion.pitch)*smooth;
  const stamp=[profile.label,motion.bank.toFixed(3),motion.pitch.toFixed(3),data.boosting,thrust].join('/');
  if(motion.stamp!==stamp){
    motion.stamp=stamp;
    motion.svg=projectedShip(motion.bank,motion.pitch,data.boosting,profile.faces,demoView?0:motion.bank*.72,thrust);
  }
  for(const el of nodes)if(el.pose!==stamp){el.innerHTML=motion.svg;el.pose=stamp}
  if(Math.abs(bank-motion.bank)+Math.abs(pitch-motion.pitch)>.003||turning)
    motion.frame=requestAnimationFrame(drawMotion);
}
function updateMotion(){
  const moving=followShip&&mode==='Live'&&motion.key&&performance.now()-motion.sample<1000&&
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
  if(!motion.frame&&followShip)drawMotion(performance.now());
  else if(motion.frame&&followShip){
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

'use strict';
// The simulator has no persistent storage, native bridge or online catalog.
const sampleStore=(()=>{
  const values=new Map([['edge-systems.mining.head','Helix I']]);
  return {getItem:key=>values.get(key)??null,setItem:(key,value)=>values.set(key,String(value))};
})();
const sampleRecipes=[
  {id:'relay',name:'Survey relay',kind:'Equipment',time:'9 minutes',
    parts:[['Agricium','0.36 SCU'],['Copper','1.2 SCU'],['Hadanite','7']],missions:['Signal recovery']},
  {id:'coupler',name:'Drive coupler',kind:'Component',time:'14 minutes',
    parts:[['Titanium','1.4 SCU'],['Iron','3 SCU']],available:true},
  {id:'sensor',name:'Range sensor',kind:'Equipment',time:'6 minutes',
    parts:[['Gold','0.22 SCU'],['Quartz','0.8 SCU']],missions:['Mapping the belt']}
];
function sampleBook(){
  const item=(...values)=>({values,complete:false,done:[]});
  const now=Date.now();
  return {
    crew:[item('Kestrel','Pilot','C1 Spirit','Atlas'),item('Echo','Miner','MOLE','Atlas'),item('Finch','Scout','Arrow','Scout')],
    operations:[item('Belt survey','2030-06-15T18:00','ARC-L1','Scout, mining crew, hauler')],
    recipes:[{...item('Survey relay','Agricium x 0.36 SCU, Copper x 1.2 SCU, Hadanite x 7','Signal recovery','','9 minutes'),source:'Demo',done:['Hadanite']}],
    refinery:[{...item('ARC-L1','Agricium','0','24','Dinyx Solventation','4','3.8','340','2400','0'),
      start:now-15*60000,until:now+9*60000}]
  };
}
function bindings(el){
  el.innerHTML='<div class="caption">Sample bindings · No keyboard input is sent</div>'+
    list([['Launch decoy','H'],['Deploy noise','J'],['Weapons priority','F5'],['Engine priority','F6'],
      ['Shield priority','F7'],['Reset priority','F8']].map(([label,key])=>pair(label,key)));
}
function simulateAction(name){
  const k=Object.keys(controlNames).find(k=>controlNames[k]===name);
  if(!k||['power','engines','weapons','shieldGen'].includes(k))return simulatePower(name);
  if(k==='decoy'||k==='noise'){
    const pod=data.pods.find(p=>p.name.toLowerCase()===k);
    if(pod?.count)pod.count--;
    if(k==='decoy')data.alerts[9]=1;
  }else if(k==='ready'){
    Object.assign(data,{power:'On',engines:'On',weapons:'On',shieldGen:'On'});
  }else{
    const pairs={Deployed:'Retracted',Retracted:'Deployed',On:'Off',Off:'On',Locked:'Unlocked',
      Unlocked:'Locked',Opened:'Closed',Closed:'Opened',SCM:'NAV',NAV:'SCM',Aligning:'Traveling',Traveling:'Aligning'};
    if(Object.hasOwn(pairs,data[k]))data[k]=pairs[data[k]];
  }
  flightHud.sample(data,performance.now());refresh(true);
}

function startDemo(){
  Object.assign(scanState,{rs:'6340',mass:'12000',raw:'60'});
  const initial=structuredClone(demo);
  const scenarios={
    flight:{},alert:{travel:'Off',shields:35,faces:[55,12,31,42],hull:76},
    quantum:{mode:'Navigation',travel:'Traveling',climb:0,shields:0,shieldGen:'Off',emitters:'Off',faces:[0,0,0,0]},
    mfd:{travel:'Off'},landing:{travel:'Off',speed:18,radar:62,climb:-5,hydrogen:19,gear:'Retracted'},
    foot:{stance:'OnFoot',pulse:94,health:78,oxygen:43,outside:-12,air:'Unsafe',journal:{status:'Local log',flights:[],
      equipment:[['Rack 1','Sample rifle'],['Sidearm','Sample pistol'],['Right hand','Sample multi-tool']].map(([label,value])=>({time:'09:38:54',label,value})),
      injuries:[{time:'09:41:30',label:'Left Arm',value:'Tier 1'}]}},
    mining:{ship:'MISC Prospector',maker:'Musashi Industrial & Starflight Concern',travel:'Off',speed:0,climb:0}
  };
  let scenario,started;
  window.chooseScenario=id=>{
    if(!Object.hasOwn(scenarios,id))return;
    const wanted=['alert','flight','quantum'].includes(id)?'flight':id==='landing'?'mfd':id;
    const target=config.pages.find(p=>p.id===wanted&&!p.hidden);
    if(!target){notify('Show this screen in Settings → Screens first.');return false}
    document.querySelectorAll('dialog[open]').forEach(d=>d.close());
    if(editing)$('edit').click();
    scenario=id;started=performance.now();
    data={...structuredClone(initial),stance:'Seated',landed:'Off',...scenarios[id]};
    data.alerts=Array(10).fill(1);
    if(id==='alert')data.alerts[9]=5;
    const slot=target.items.find(p=>p.kind==='mfd'&&!p.hidden);
    if(slot&&id==='landing')slot.display='landing';
    if(slot&&id==='mfd')slot.display='defence';
    flightHud.reset();demoLevels=exampleLevels.slice();
    if(id==='alert')flightHud.sample({...data,faces:[55,65,31,42]},started);
    flightHud.sample(data,started);selectPage(target);
    return true;
  };
  window.chooseScenario('flight');
  const reduced=matchMedia('(prefers-reduced-motion: reduce)');
  setInterval(()=>{
    if(document.hidden||editing||document.querySelector('dialog[open]'))return;
    const now=performance.now(),t=(now-started)/1000;
    if(!reduced.matches){
      if(['flight','alert','mfd'].includes(scenario)){
        const phase=now*Math.PI/5000;
        data.speed=Math.round(328+22*Math.sin(2*phase));
        data.heading=Math.round(271-30*Math.cos(phase));
        data.altitude=Math.round(7462-34*Math.cos(2*phase+.6));
        data.climb=Number((42.73*Math.sin(2*phase+.6)).toFixed(1));
      }
      if(scenario==='quantum'){
        data.eta=initial.eta-Math.floor(t)%initial.eta;
        data.distance=Math.round(initial.distance*data.eta/initial.eta);
      }
      data.pulse=Math.round((scenario==='foot'?94:76)+4*Math.sin(t*.8));
    }
    flightHud.sample(data,now);suitHud.sample(now);
    if(!document.querySelector('button:active'))refresh();
  },400);
}

'use strict';
// The whole suit uses one health colour. Local log history never drives a live gauge.
const suitHud=(()=>{
 const armor='<path d="M0 4 10 6 14 12 14 24 10 32 0 35V4M0 37 11 34 17 39 29 42 36 54 33 75 26 83 19 77 16 91 21 106 21 120 13 137 0 131Z"/>'+
  '<path d="M31 46 39 52 41 70 38 80 42 87 48 108 47 119 51 130 47 141 42 139 39 129 38 116 30 96 28 80 23 73Z"/>'+
  '<path d="M2 126 19 115 23 122 24 147 19 166 21 175 20 192 17 215 20 225 18 231 3 231 2 218 5 207 3 184 4 170 2 157Z"/>'+
  '<path class="plate" d="M2 51 18 44 24 53 17 71 3 76 1 71ZM26 46 34 45 40 53 40 62 32 67 27 61ZM34 88 41 85 47 107 44 112 38 109ZM4 133 18 123 21 131 18 154 9 161 5 155ZM6 169 12 163 18 168 17 178 9 181ZM7 185 17 181 14 208 8 214Z"/>'+
  '<path fill="none" d="M0 9 11 11 13 20M0 29 5 29 11 25M5 29 7 34M0 40 9 39 20 44M0 48 14 43M27 65 23 78M29 71 40 66M30 76 39 73M30 82 38 80M36 92 42 90M38 114 47 112M39 119 48 117M41 124 49 122M45 126 46 137M0 80 16 75M0 85 16 80M0 92 14 88 18 91M0 98 17 94M0 106 20 100M0 112 20 107M0 121 20 113M0 130 16 117M8 141 19 134M8 145 18 138M3 162 9 166M21 159 17 164M4 178 9 182M17 180 21 179M11 186 10 204M4 215 17 212M3 220 18 218M2 226H20"/>';
 const graphic='<svg class="suitArt" viewBox="-92 -4 184 244" aria-hidden="true" stroke="currentColor" fill="none">'+
  '<g opacity=".36" stroke-width=".65"><circle cy="116" r="79" stroke-dasharray="1 4"/><path d="M-87 116H87M-82 54h26l14 10M82 54H56L42 64M-82 182h29l21-14M82 182H53l-21-14"/><ellipse cy="232" rx="46" ry="5"/></g>'+
  '<circle class="orbit" cy="116" r="83" pathLength="100" stroke-dasharray="15 10 2 23" stroke-width="1.2"/>'+
  '<g class="plates" stroke-width=".75" stroke-linejoin="round">'+armor+'<g transform="scale(-1 1)">'+armor+'</g>'+
  '<path d="M-12 14Q0 10 12 14L11 23 5 26H-5L-11 23Z" fill="#04121d"/><path d="M-9 17 5 16M-8 19H1" opacity=".6"/>'+
  '<path d="M-8 53 0 50 8 53 6 60H-6ZM-5 105H5V113H-5Z" fill="#081723"/></g>'+
  '<g class="carried"></g><path class="suitScan" d="M-46 0H46"/>'+
  '<circle class="heartHalo" cx="11" cy="61" r="10" fill="currentColor" stroke="none"/><circle cx="11" cy="61" r="2" fill="currentColor"/><g class="wounds"></g></svg>';
 // The figure faces you, so its left side is on the right of the drawing.
 const bodyParts={Head:[0,17],Chest:[0,68],Torso:[0,96],'Left Arm':[36,84],'Right Arm':[-36,84],'Left Leg':[13,166],'Right Leg':[-13,166]};
 const longGun='<path d="M0 -8V-34H3V-8L6 -4V20L3 24V44H-3V30L-6 26V0L-3 -8Z"/>';
 const gear={'Rack 1':'<g transform="translate(-31 42) rotate(-16)">'+longGun+'</g>','Rack 2':'<g transform="translate(31 42) rotate(16)">'+longGun+'</g>',
  Sidearm:'<path d="M-26 124h9v5h-4v12h-6v-12Z"/>',Melee:'<path d="M20 124h5v9l-2 13-3-13Z"/>'};
 const steady='M0 18H36L40 14 44 18H50L53 21 58 3 63 27 66 18H75Q80 10 85 18H120';
 let dismissed='';
 const quick=[
   ['toggle_flashlight','Light','M4 20 15 9l6 6-11 11H4ZM14 11l5 5M21 8l4-4M25 12l5-1M17 5l1-4'],
   ['visor_wipe','Wipe visor','M3 9Q16 2 29 9l-4 14q-9 4-18 0ZM8 17q8-6 16 0M16 24l6-8'],
   ['emotes','Emotes','M4 16a12 12 0 1 0 24 0 12 12 0 1 0-24 0M11 13v-3m10 3v-3M10 19q6 7 12 0']
 ];
 const history=[];
 let book='equipment',lastBook='';
 const stance=()=>({OnFoot:'On foot',Eva:'EVA',Seated:'Seated'})[data.stance]||'';
 const ready=()=>!editing&&(mode==='Demo'||(mode==='Live'&&data.suitReady));
 const emotes=()=>actions.filter(n=>/^emote_[a-z0-9_]+$/i.test(n));
 function draw(){
   const buttons=quick.map(([id,label,path])=>'<button disabled data-suit="'+id+'"><svg viewBox="0 0 32 32" class="ic"><path d="'+path+'"/></svg>'+label+'</button>').join('');
   return '<div class="suitLine"><span></span><b></b></div><div class="suitHand" hidden></div><div class="suitBody">'+
    '<div class="pulseBlock"><svg class="pulseIcon" viewBox="0 0 20 20"><path d="'+icons.suit+'"/></svg><b></b><small>BPM</small>'+
    '<svg class="beatLine" viewBox="0 0 120 30" aria-hidden="true"><path pathLength="100"/></svg>'+
    '<svg class="trend" viewBox="0 0 120 40" preserveAspectRatio="none" aria-label="Recent heart rate"><polyline fill="none" stroke="currentColor" stroke-width="2"/></svg>'+
    '<small class="sampleNote"></small></div>'+graphic+'<div class="suitKeys">'+buttons+'</div></div><div class="suitLog" hidden><span></span><button data-dismiss>Clear</button></div>'+
    '<div class="suitHealth">'+bar('health')+'</div>';
 }
 // The log records an injury when it happens, never when it is treated.
 function injuries(){
   const log=data.journal,found=new Map();
   if(log?.status!=='Local log')return [];
   for(const e of log.injuries){
     const stamp=[e.time,e.label,e.value].join('/');
     if(stamp===dismissed)break;
     const tier=/^Tier ([123])$/.exec(e.value)?.[1];
     if(bodyParts[e.label]&&tier&&!found.has(e.label))found.set(e.label,{part:e.label,tier,time:e.time,stamp});
   }
   return [...found.values()];
 }
 function dismiss(){dismissed=injuries()[0]?.stamp||dismissed;refresh(true)}
 function overlay(card){
   const hurt=injuries(),items=data.journal?.status==='Local log'?data.journal.equipment:[];
   const stamp=JSON.stringify([hurt,items,config.clock]);
   if(card.suitStamp===stamp)return;
   card.suitStamp=stamp;
   card.querySelector('.carried').innerHTML=items.map(e=>gear[e.label]||'').join('');
   card.querySelector('.wounds').innerHTML=hurt.map(({part,tier})=>'<g class="wound tier'+tier+'" transform="translate('+bodyParts[part].join(' ')+')">'+
     '<circle class="woundWave" r="9"/><circle r="8"/><text y="3.6">'+tier+'</text></g>').join('');
   const hand=card.querySelector('.suitHand'),held=items.filter(e=>/hand$/.test(e.label));
   hand.hidden=!held.length;
   hand.textContent=held.length?'In hand · '+held.map(e=>logName(e.value)).join(', '):'';
   const log=card.querySelector('.suitLog');
   log.hidden=!hurt.length;
   log.firstChild.textContent=hurt.length?'Logged '+clockText(hurt[0].time,false)+' · '+hurt.map(e=>e.part+' T'+e.tier).join(', '):'';
 }
 function reset(){
   dismissed='';
   history.length=0;close();$('journalView').close();
   $('journalRows').replaceChildren();lastBook='';
 }
 function close(){if($('gestures').open)$('gestures').close()}
 function sample(now){
   if(!ready())close();
   if(!(data.pulse>0)){history.length=0;return}
   const last=history.at(-1);
   if(last&&now-last.at>1500)history.length=0;
   if(!history.length||now-last.at>=480)history.push({at:now,bpm:data.pulse});
   while(history.length&&now-history[0].at>30000)history.shift();
 }
 function update(card){
   const active=ready(),pulse=data.pulse>0?Math.round(data.pulse):data.pulse===0&&data.health===0?0:null;
   const body=card.querySelector('.suitBody');
   body.className='suitBody '+readingTone('health');
   body.classList.toggle('beating',!!pulse);
   body.classList.toggle('flatline',pulse===0);
   body.classList.toggle('exposed',data.air==='Unsafe');
   const wave=card.querySelector('.beatLine path'),shape=pulse?steady:pulse===0?'M0 18H120':'';
   if(wave.getAttribute('d')!==shape)wave.setAttribute('d',shape);
   overlay(card);
   if(pulse)body.style.setProperty('--beat',60/pulse+'s');
   card.querySelector('.suitLine span').textContent=data.location||'—';
   card.querySelector('.suitLine b').textContent=stance()||'—';
   card.querySelector('.pulseBlock b').textContent=pulse??'—';
   const last=history.at(-1);
   card.querySelector('.trend polyline').setAttribute('points',history.map(p=>
      (120-(last.at-p.at)*.004).toFixed(1)+','+(39-Math.min(220,p.bpm)*.17).toFixed(1)).join(' '));
   card.querySelector('.sampleNote').textContent=mode==='Demo'?'Sample':history.length>1?'30 s trend':'';
   const health=card.querySelector('.suitHealth');
   if(health.reading!==data.health){health.innerHTML=bar('health');health.reading=data.health}
   for(const b of card.querySelectorAll('[data-suit]')){
     const id=b.dataset.suit;
     b.disabled=!active||!(id==='emotes'?emotes().length:actions.includes(id));
     b.classList.toggle('interactive',!b.disabled);
   }
 }
 function journal(){
   const log=data.journal;
   $('journalButton').hidden=!log||editing;
   if(!log){if($('journalView').open)$('journalView').close();return}
   if(!$('journalView').open)return;
   const rows=log[book],stamp=JSON.stringify([log.status,book,rows,config.clock]);
   if(stamp===lastBook)return;
   lastBook=stamp;
   for(const b of $('journalTabs').children)b.classList.toggle('selected',b.dataset.book===book);
   $('journalInfo').textContent=log.status==='Local log'?({
     equipment:'Last recorded attachments. Items can move without another log entry.',
     flights:'Recent local ship events. Fuel estimates use unspecified game units.',
     injuries:'Injury notifications. Treatment may have changed your condition.'
   })[book]:log.status;
   $('journalRows').innerHTML=rows.length?rows.map(e=>pair(e.label+' · '+clockText(e.time),book==='injuries'?e.value:['Route selected','Quantum arrival'].includes(e.label)?placeName(e.value)||'Unnamed point':logName(e.value))).join(''):empty('No matching entries');
 }
 function init(){
   $('grid').addEventListener('click',e=>{
     if(e.target.closest('[data-dismiss]')){dismiss();return}
     const id=e.target.closest('[data-suit]')?.dataset.suit;
     if(!id||!e.isTrusted||!ready())return;
     if(id==='emotes'&&emotes().length)emoteWheel.open();
     else if(actions.includes(id))requestCommand(id,false,0,true);
   });
   $('journalButton').onclick=()=>{book=page.id==='foot'?'equipment':'flights';show('journalView');journal()};
   for(const b of $('journalTabs').children)b.onclick=()=>{book=b.dataset.book;journal()};
 }
 return {init,ready,emotes,draw,update,reset,close,sample,stance,journal};
})();

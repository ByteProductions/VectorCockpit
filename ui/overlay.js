'use strict';
// What the stream overlay may show. Readings never leave this window as they are: this builds a short message
// with no place, heading, height, money or player name, and the PC app checks it again before OBS can see it.
const streamOverlay=(()=>{
  const clamp=n=>Number.isFinite(n)?Math.max(-1.25,Math.min(1.25,n)):0;
  const whole=n=>Number.isFinite(n)?Math.round(pct(n)):null;
  let state={on:false},timer,began=0;
  const ask=(action,more)=>send('stream',{action,...more});

  function values(now){
    if(mode!=='Live'||!data.ship||data.vehicleType!=='Spaceship'||data.context==='foot'||data.stance!=='Seated')return {live:false};
    const brand=brands.find(),phase=quantumStatus()?.phase,off=[data.power,data.shieldGen,data.emitters].includes('Off');
    return {live:true,
      // Our own name for the hull. The game's text could hold a name the player typed.
      ship:fleet.lookup(data.ship)?.label||'Ship',maker:brand?.[0]||'',
      tint:brand&&config.brandColors!==false?brands.color(brand):config.accent,
      hull:whole(data.hull),shields:whole(data.shields),faces:(data.faces||[]).map(whole),standby:off||navShieldsOff(),
      turn:now-motion.changed<=260?clamp(motion.turn):0,climb:Math.round(clamp(motion.climb)*4)/4,surge:now-motion.impulse<260?clamp(motion.surge):0,
      thrust:clamp(data.thrust),boosting:!!data.boosting,
      phase:['align','travel'].includes(phase)?phase:'',spool:whole(data.spool),aim:whole(data.calibration),
      // The game's speed freezes in a jump, so none is sent.
      speed:phase!=='travel'&&Number.isFinite(data.speed)?Math.round(data.speed):null,
      // Some ships report an empty reserve they never fill.
      boost:flightHud.charged(data)?whole(data.boost):null,
      // Pull up, Terrain, Proximity and Oxygen hint at where the player is, so they are left out.
      alert:flightHud.shareable()};
  }
  function sample(now){
    if(!state.on||!host||pinned)return;
    const next=values(now);
    if(timer){if(!next.live)return;stopTry()}
    ask('values',{values:next});
  }

  // Made-up flying for placing the overlay in OBS: a turn, a hit from the right, a jump, then shields down.
  function pretend(t){
    const jump=t>12&&t<17,away=t>=17&&t<23,down=t>=25,hit=t>5&&t<9;
    const right=down?0:hit?Math.round(90-(t-5)*12):90;
    return {live:true,sample:true,ship:'Spirit',maker:'Crusader',tint:'#78cbff',hull:down?82:96,shields:down?0:hit?Math.round((270+right)/4):90,
      faces:down?[0,0,0,0]:[90,90,90,right],standby:false,turn:jump||away?0:.5*Math.sin(t*.9),climb:jump||away?0:.3*Math.sin(t*.6),surge:0,thrust:.6,boosting:t>2&&t<5,
      phase:jump?'align':away?'travel':'',spool:jump?pct((t-12)*30):0,aim:jump?pct((t-13)*28):0,
      speed:away?null:Math.round(320+180*Math.sin(t*.5)),boost:t<5?Math.round(pct(100-t*12)):80,alert:down?'shields':hit?'hit':''};
  }
  function stopTry(){clearInterval(timer);timer=null;draw()}
  function toggleTry(){
    if(timer){stopTry();ask('values',{values:{live:false}});return}
    began=performance.now();
    timer=setInterval(()=>{
      const t=(performance.now()-began)/1000;
      if(t<30&&state.on){ask('values',{values:pretend(t)});return}
      stopTry();ask('values',{values:{live:false}});
    },100);
    draw();
  }

  function draw(){
    $('streamOn').checked=!!state.on;
    $('streamProblem').textContent=state.problem||'';
    $('streamReady').hidden=!state.link;
    $('streamLink').textContent=state.link||'';
    $('streamState').textContent=state.watching?'OBS is connected':'Waiting for OBS';
    $('streamState').className=state.watching?'good':'';
    $('streamShip').checked=state.ship!==false;$('streamSpeed').checked=state.speed!==false;$('streamAlerts').checked=state.alerts!==false;
    $('streamCover').checked=state.cover!==false;
    const watched=(state.keys||[]).length>0;
    $('streamKey').textContent=watched?'Watching '+state.keys.join(' and '):'Vector cannot watch your star map key. It has to be a single keyboard key. You can cover the stream by hand.';
    $('streamKey').className=watched?'':'caution';
    $('streamHold').textContent=state.covered?'Clear the cover':'Cover the stream now';
    $('streamCovered').hidden=!state.covered;
    $('streamTry').textContent=timer?'Stop the sample':'Show a sample for 30 seconds';
  }
  function init(){
    if(!host||pinned)return;
    $('streamOn').onchange=()=>ask($('streamOn').checked?'on':'off');
    $('streamCopy').onclick=()=>{ask('copy');notify('Link copied')};
    $('streamNew').onclick=()=>ask('new');
    $('streamTry').onclick=toggleTry;
    $('streamHold').onclick=()=>ask(state.covered?'clear':'hold');
    $('streamCovered').onclick=()=>ask('clear');
    for(const id of ['streamShip','streamSpeed','streamAlerts','streamCover'])$(id).onchange=()=>
      ask('choose',{ship:$('streamShip').checked,speed:$('streamSpeed').checked,alerts:$('streamAlerts').checked,cover:$('streamCover').checked});
  }
  return {init,values,sample,receive(s){state=s;if(!s.on&&timer)stopTry();draw()}};
})();

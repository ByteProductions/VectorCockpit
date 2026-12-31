'use strict';
// Header tools that work on every screen: the tap lock, the contracts drawer and window on top.

// Blocks every button that acts on the game, in every window of this app. Screens and settings still work.
const tapLock=(()=>{
  const key='edge-systems.tapLock',hold=700;
  let on=false,timer,held=false;
  function draw(){
    const b=$('tapLock');
    b.hidden=editing||!(on||actions.length||Object.keys(counterKeys).length);
    b.setAttribute('aria-pressed',String(on));
    b.title=on?'Buttons are locked. Hold to unlock':'Lock the game buttons against stray taps';
    b.setAttribute('aria-label',b.title);
    b.querySelector('span').textContent=on?'Locked':'Lock';
    document.body.classList.toggle('tapLocked',on);
  }
  function set(value){
    on=value;
    try{localStorage.setItem(key,on?'yes':'no')}catch{}
    // A question left open must not send its action after the lock goes on.
    if(on&&$('confirmAction').open)$('confirmAction').close();
    draw();
    notify(on?remote?'Game buttons locked on this device':'Game buttons locked in every window':'Game buttons unlocked');
  }
  // Called right before an action. Says why nothing happened.
  function stop(){
    if(on)notify('Buttons are locked. Hold the padlock at the top to unlock.');
    return on;
  }
  function init(){
    const b=$('tapLock');
    const release=()=>{clearTimeout(timer);b.classList.remove('holding')};
    try{on=localStorage.getItem(key)==='yes'}catch{}
    b.onpointerdown=e=>{
      held=false;
      if(!on||!e.isTrusted||!e.isPrimary||e.button!==0)return;
      b.classList.add('holding');
      timer=setTimeout(()=>{held=true;release();set(false)},hold);
    };
    b.onpointerup=b.onpointercancel=b.onpointerleave=release;
    b.oncontextmenu=e=>e.preventDefault();
    b.onclick=e=>{
      if(!e.isTrusted)return;
      // Lifting the finger after a hold also counts as a tap. It must not lock again.
      if(held){held=false;return}
      if(!on)set(true);
      else if(e.detail===0)set(false); // Keyboard
      else stop();
    };
    window.addEventListener('storage',e=>{
      if(e.key!==key)return;
      on=e.newValue==='yes';
      if(on&&$('confirmAction').open)$('confirmAction').close();
      draw();
    });
  }
  return {init,draw,stop,on:()=>on};
})();

// The Contracts panel over any screen. It does not block the screen beside it.
const contractDrawer=(()=>{
  let open=false,last='';
  function draw(){
    const can=!pinned&&!editing&&page.id!=='contracts',shown=open&&can;
    $('drawerButton').hidden=!can;
    $('drawerButton').setAttribute('aria-expanded',String(shown));
    $('contractDrawer').hidden=!shown;
    if(!shown)return;
    place();
    const html=mission();
    if(html===last)return;
    const body=$('drawerBody'),tops=[...body.querySelectorAll('.scroll')].map(e=>e.scrollTop);
    body.innerHTML=last=html;
    body.querySelectorAll('.scroll').forEach((e,i)=>{e.scrollTop=tops[i]||0});
  }
  function place(){
    const r=$('grid').getBoundingClientRect();
    Object.assign($('contractDrawer').style,{top:r.top+'px',height:r.height+'px',right:innerWidth-r.right+'px'});
  }
  function toggle(value=!open){open=value;draw()}
  function init(){
    $('drawerButton').onclick=()=>toggle();
    $('drawerClose').onclick=()=>toggle(false);
    new ResizeObserver(()=>{if(!$('contractDrawer').hidden)place()}).observe($('grid'));
  }
  return {init,draw,toggle};
})();

// The app owns the real state, so the button only shows what it reports back.
const windowTop=(()=>{
  function receive(on){
    $('onTop').setAttribute('aria-pressed',String(on));
    $('onTop').title=on?'This window stays on top. Tap to stop':'Keep this window on top';
    $('onTop').setAttribute('aria-label',$('onTop').title);
  }
  function init(){
    $('onTop').hidden=!host;
    receive(false);
    $('onTop').onclick=()=>send('top',{value:$('onTop').getAttribute('aria-pressed')!=='true'});
  }
  return {init,receive};
})();

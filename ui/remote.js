'use strict';
// Loaded only on a paired phone, tablet or second PC. Reads the feed from Vector Cockpit on the home network.
// The page has no desktop host. The one thing it can send is a press of a game button, which the PC checks and runs.
document.documentElement.classList.add('remote');
window.vectorRemote=(()=>{
  const screens=['flight','foot','ground','mfd','systems','weapons','nav','deck','contracts','alerts','mining','performance'];
  let hear=()=>{}, feed, heard=0, down=false, checking=false;
  const lost=message=>{
    if(!down)hear({data:{type:'source',mode:'Offline',connection:-1,message}});
    down=true;
  };
  function open(){
    feed?.close();
    heard=performance.now();
    feed=new EventSource('/events');
    feed.onmessage=e=>{heard=performance.now();down=false;hear({data:JSON.parse(e.data)})};
    feed.addEventListener('ping',()=>{heard=performance.now()});
    feed.onerror=()=>{lost('Lost the link to your PC · Reconnecting');if(feed.readyState===2)check()};
  }
  // A refused feed means the PC app closed or this device was removed.
  async function check(){
    if(checking)return;
    checking=true;
    try{
      const answer=await fetch('/remote.js',{cache:'no-store'});
      if(answer.status===401)location.replace('/');
      else open();
    }catch{setTimeout(()=>{checking=false;check()},4000);return}
    checking=false;
  }
  // The feed speaks at least every two seconds. Old readings must not stay up as if they were live.
  function watch(){
    if(!feed||performance.now()-heard<6000||checking)return;
    lost('Lost the link to your PC · Reconnecting');
    feed.close();check();
  }
  document.addEventListener('visibilitychange',()=>{if(!document.hidden)watch()});
  // Suggest the home screen once. Apple gives the new icon its own sign-in, so it asks for a code.
  function suggest(){
    const agent=navigator.userAgent,apple=/iPhone|iPad/.test(agent)||/Macintosh/.test(agent)&&navigator.maxTouchPoints>1;
    const seen='edge-systems.homeTip';
    if(!apple&&!/Android/.test(agent)||navigator.standalone||matchMedia('(display-mode:standalone)').matches)return;
    try{if(localStorage.getItem(seen))return}catch{}
    const tip=document.createElement('aside'),words=document.createElement('span');
    const done=button('Got it',()=>{tip.remove();try{localStorage.setItem(seen,'yes')}catch{}});
    tip.id='homeTip';
    words.innerHTML='<b>Open it like an app</b> '+(apple?'Tap Share, then Add to Home Screen. The new icon asks for a code from your PC once.':'Open the browser menu, then tap Add to Home screen.');
    tip.append(words,done);
    $('grid').before(tip);
  }
  // Upright, nearly square and very small screens stack their panels. Wider ones use the desktop layout.
  const small=matchMedia('(max-aspect-ratio:5/4),(max-width:760px),(max-height:340px)');
  const arrange=()=>document.documentElement.classList.toggle('stacked',small.matches);
  arrange();
  // Planner tabs keep their entries on the PC, so they are left out here.
  function layout(config){
    config.pages=config.pages.filter(p=>screens.includes(p.id));
    for(const p of config.pages)p.items=p.items.filter(i=>!['refinery','action'].includes(i.kind));
    // Mining gives the space of its missing planner to the other two panels.
    const pair=config.pages.find(p=>p.id==='mining')?.items;
    if(pair?.length===2)pair.forEach((p,i)=>{p.x=1+6*i;p.w=6});
    return config;
  }
  // Sent once and never repeated: a press that arrives late or twice could undo itself.
  async function tap(press){
    let status=0;
    try{status=(await fetch('/tap',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(press),signal:AbortSignal.timeout(3000)})).status}catch{}
    if(status===204)return;
    notify(status===409?'The game connection changed. Try again.':status===401?'This device was removed on your PC.':'Your PC did not answer. Check the game before you press again.');
  }
  return {layout,tap,stacked:()=>small.matches,
    addEventListener(_,f){hear=f},
    start(){small.addEventListener('change',()=>{arrange();render()});suggest();open();setInterval(watch,1000)}};
})();

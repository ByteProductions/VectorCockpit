'use strict';
// Speaks ship warnings with the clips in ui/voice. The PC plays them from its own files and falls back to the
// Windows voice. A phone or tablet loads them once from the PC and needs one tap before its browser allows sound.
const voice=(()=>{
  // The service reminder follows a button press, so a paired device never needs it.
  const cues=['incoming','missile','pullup','terrain','hull','shields','oxygen','hit','proximity','jump','boostlow','boostout'];
  const sound=new Audio();
  let turn=0,allowed=false,silence;
  const kind=()=>['male','windows'].includes(config.voiceKind)&&!(remote&&config.voiceKind==='windows')?config.voiceKind:'female';
  function play(cue){
    const from=kind(),url=remote?remote.clip(from,cue):'voice/'+from+'/'+cue+'.mp3';
    if(!url){load();return false}
    const mine=++turn;
    sound.src=url;
    sound.play().then(()=>{if(!allowed){allowed=true;draw()}},e=>{
      // A newer warning interrupts this one on purpose.
      if(mine!==turn||e.name==='AbortError')return;
      if(!remote)send('voice',{cue});
      else if(e.name==='NotAllowedError'){allowed=false;draw()}
    });
    return true;
  }
  function say(cue){
    if(pinned||config.voice!==true)return;
    if(kind()==='windows')send('voice',{cue});else play(cue);
  }
  function stop(){
    turn++;
    sound.pause();
    send('voice',{cue:'stop'});
  }
  function sample(){
    if(kind()==='windows')send('voice',{cue:'missile',sample:true});
    else if(!play('missile'))notify('Voice clips are still loading. Try again in a moment.');
  }
  function load(){if(remote)remote.loadClips(kind(),cues)}
  // Half a second of nothing. Playing it inside a tap unlocks later warnings without a false alarm.
  function unlock(){
    if(allowed||config.voice!==true)return;
    if(!silence){
      const bytes=new Uint8Array(4044).fill(128),head=new DataView(bytes.buffer);
      [...'RIFF    WAVEfmt '].forEach((c,i)=>head.setUint8(i,c.charCodeAt(0)));
      head.setUint32(4,4036,true);head.setUint32(16,16,true);head.setUint16(20,1,true);head.setUint16(22,1,true);
      head.setUint32(24,8000,true);head.setUint32(28,8000,true);head.setUint16(32,1,true);head.setUint16(34,8,true);
      [...'data'].forEach((c,i)=>head.setUint8(36+i,c.charCodeAt(0)));head.setUint32(40,4000,true);
      silence=URL.createObjectURL(new Blob([bytes],{type:'audio/wav'}));
    }
    turn++;
    sound.src=silence;
    sound.play().then(()=>{allowed=true;draw()},()=>{});
  }
  function draw(){
    const b=$('soundButton'),on=config.voice===true;
    b.hidden=!remote;
    b.setAttribute('aria-pressed',String(on&&allowed));
    b.classList.toggle('waiting',on&&!allowed);
    b.title=!on?'Speak ship warnings on this device':allowed?'Spoken warnings are on':'Tap for sound';
    b.setAttribute('aria-label',b.title);
    b.querySelector('span').textContent=!on?'Sound off':allowed?'Sound on':'Tap for sound';
  }
  // Settings and the header button both end here.
  function changed(){
    if(config.voice===true)load();else stop();
    draw();
  }
  function init(){
    allowed=!remote;
    if(remote){
      $('voiceKind').querySelector('[value=windows]').remove();
      $('voiceLabel').textContent='Speak ship warnings on this device';
      document.addEventListener('click',unlock,true);
      if(config.voice===true)load();
    }
    $('soundButton').onclick=()=>{
      // The tap that unlocks sound must not also switch it off.
      if(config.voice===true&&!$('soundButton').classList.contains('waiting'))config.voice=false;
      else{config.voice=true;unlock()}
      save();changed();
      notify(config.voice?'Spoken warnings on. Keep this page open and the screen awake.':'Spoken warnings off');
    };
    $('voiceTest').onclick=sample;
    draw();
  }
  return {init,say,stop,changed,sound,kind};
})();

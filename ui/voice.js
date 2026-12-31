'use strict';
// Speaks ship warnings on the PC with the clips in ui/voice and falls back to the Windows voice.
// A paired phone or tablet shows the same warnings and never makes a sound.
const voice=(()=>{
  const sound=new Audio();
  let turn=0;
  const kind=()=>['male','windows'].includes(config.voiceKind)?config.voiceKind:'female';
  function play(cue){
    const mine=++turn;
    sound.src='voice/'+kind()+'/'+cue+'.mp3';
    sound.play().catch(e=>{
      // A newer warning interrupts this one on purpose.
      if(mine===turn&&e.name!=='AbortError')send('voice',{cue});
    });
  }
  function say(cue){
    if(remote||pinned||config.voice!==true)return;
    if(kind()==='windows')send('voice',{cue});else play(cue);
  }
  function stop(){
    turn++;
    sound.pause();
    send('voice',{cue:'stop'});
  }
  function sample(){
    if(kind()==='windows')send('voice',{cue:'missile',sample:true});else play('missile');
  }
  function init(){$('voiceTest').onclick=sample}
  return {init,say,stop,sound,kind};
})();

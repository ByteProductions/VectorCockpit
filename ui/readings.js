'use strict';
// Small helpers shared by the dash and the stream overlay.
const escapeText = s => String(s??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const pct = v=> Math.max(0,Math.min(100,v||0));
function levelTone(n){
  if(!Number.isFinite(n))return '';
  const percent=Math.round(n);
  return percent<20?'levelCritical':percent<50?'levelLow':'';
}
// NAV can take the shield system offline. Keep charge and power readings independent.
function navShieldsOff(s=data){
  const shld=s.alerts?.[3];
  return s.mode==='Navigation'&&s.shields===0&&(s.faces||[]).every(n=>n===0)&&
    !(shld>=3)&&(shld===2||s.shieldGen==='Off'||s.emitters==='Off');
}

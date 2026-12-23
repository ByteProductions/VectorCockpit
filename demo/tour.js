'use strict';
const frame=document.querySelector('iframe');
const hints={
  flight:'Try the gear, lights or VTOL switches. Tap the screen name at the top to explore all 16 displays.',
  quantum:'Watch the drive trails and the distance to Hurston. Switch between Follow and Top to compare views.',
  alert:'Try launching a decoy to clear the simulated missile alert. Watch the remaining charges.',
  landing:'Tap Gear on the landing display to deploy or retract it. Watch the warning change as you descend.',
  mfd:'Try the + and − buttons under Engines, then reset priority. Tap a display name to swap instruments.',
  foot:'Check your oxygen and the outside air. Open Emotes to try a simulated gesture.',
  mining:'Compare mining heads for this rock or check the sample order. Open Blueprints to track a recipe.'
};
const buttons=document.querySelectorAll('[data-scene]');
for(const button of buttons)button.onclick=()=>{
  const id=button.dataset.scene;
  if(!frame.contentWindow.chooseScenario?.(id))return;
  for(const b of buttons)b.setAttribute('aria-pressed',String(b===button));
  document.querySelector('#hint').textContent=hints[id];
};
document.querySelector('#reset').onclick=()=>location.reload();
// Preserve readable instruments on phones. Let narrow screens pan the panel.
new ResizeObserver(([entry])=>{
  const width=entry.contentRect.width;
  const scale=Math.min(1,Math.max(.78,width/1080));
  frame.style.transform='scale('+scale+')';
  frame.style.marginBottom=scale<1?(scale-1)*360+'px':'';
}).observe(frame.parentElement);

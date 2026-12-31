'use strict';
// One window for every setting. Display choices save as they change.
// The game link and its keys wait for Connect, because they apply to a whole connection.
const settingsView=(()=>{
  const before=[],watchers={};
  let last='set-look',active='';
  const parts=()=>[...$('settings').querySelectorAll('section[data-name]')].filter(s=>
    remote?s.hasAttribute('data-remote'):host||!s.hasAttribute('data-host'));
  function choose(id){
    const all=parts(),next=all.find(s=>s.id===id)||all[0];
    if(next.id!==active){
      watchers[active]?.(false);
      last=active=next.id;
      watchers[active]?.(true);
    }
    for(const s of $('settings').querySelectorAll('section[data-name]'))s.hidden=s!==next;
    $('settingsNav').replaceChildren(...all.map(s=>{
      const b=button(s.dataset.name,()=>choose(s.id));
      b.dataset.section=s.id;
      if(s===next)b.setAttribute('aria-current','true');
      return b;
    }));
    $('settings').classList.toggle('linking',next.hasAttribute('data-link'));
    $('settingsHint').textContent=next.hasAttribute('data-link')?'These start when you tap '+$('live').textContent+'.':next.id==='set-updates'?'':'Changes save as you make them.';
    $('settingsBody').scrollTop=0;
  }
  function open(id){
    if(pinned)return;
    for(const load of before)load();
    fill();
    if(!$('settings').open)show('settings');
    choose(id||last);
  }
  function fill(){
    $('serviceFuel').value=config.serviceFuel??25;
    $('voiceKind').value=voice.kind();
    $('textSize').value=textScale();
    $('clockStyle').value=halfDay()?'12':'24';
    for(const k of ['voice','restoreWindows'])$(k).checked=config[k]===true;
    for(const k of ['largeAlerts','lowAltitude','boostAlerts','updates'])$(k).checked=config[k]!==false;
    for(const k of ['name','font','accent','base'])$(k).value=config[k];
    $('brandColors').checked=config.brandColors!==false;
    brandRow();
    $('pagesNote').textContent='';
    drawTabs();
  }
  // Only the brand of the ship on screen, so a color can be matched while looking at it.
  function brandRow(){
    const brand=config.brandColors!==false&&brands.find();
    $('brandRow').hidden=!brand;
    if(!brand)return;
    $('brandRow').firstElementChild.textContent=brand[0]+' color';
    $('brandColor').value=brands.color(brand);
    $('brandColor').onchange=()=>{config.brandTints={...config.brandTints,[brand[0]]:$('brandColor').value};save()};
  }
  function drawTabs(){
    const pages=config.pages;
    $('pages').replaceChildren(...pages.map((p,i)=>{
      const row=document.createElement('div');row.className='row';
      const check=document.createElement('input');check.type='checkbox';check.checked=!p.hidden;check.ariaLabel='Show '+p.name;
      check.onchange=()=>{
        const only=!check.checked&&!pages.some(o=>o!==p&&!o.hidden);
        $('pagesNote').textContent=only?'Keep at least one screen visible.':'';
        if(only){check.checked=true;return}
        p.hidden=!check.checked;
        if(p.hidden&&page===p)selectPage(pages.find(o=>!o.hidden));
        save();
      };
      const input=document.createElement('input');input.type='text';input.value=p.name;input.maxLength=14;input.ariaLabel='Tab name '+(i+1);
      input.onchange=()=>{
        const name=input.value.trim();
        if(name){p.name=name;save()}
        input.value=p.name;
      };
      const up=button('↑',()=>{[pages[i-1],pages[i]]=[pages[i],pages[i-1]];save();drawTabs()});
      up.disabled=i===0;up.ariaLabel='Move '+p.name+' left';
      row.append(check,input,up);return row;
    }));
    $('newTab').disabled=pages.length>=32;
  }
  function init(){
    $('style').onclick=()=>open();
    $('settings').addEventListener('close',()=>{watchers[active]?.(false);active=''});
    for(const k of ['name','font','accent','base'])$(k).onchange=()=>{
      config[k]=$(k).value.trim()||defaults[k];
      $(k).value=config[k];save();
    };
    for(const k of ['voice','restoreWindows','largeAlerts','lowAltitude','boostAlerts','updates'])$(k).onchange=()=>{
      config[k]=$(k).checked;
      save();tick();
      if(k==='voice')voice.changed();
    };
    $('voiceKind').onchange=()=>{voice.stop();config.voiceKind=$('voiceKind').value;save();voice.changed()};
    $('serviceFuel').onchange=()=>{config.serviceFuel=Number($('serviceFuel').value);save();tick()};
    $('textSize').onchange=()=>{config.textSize=Number($('textSize').value);save()};
    $('clockStyle').onchange=()=>{config.clock=$('clockStyle').value;save();tick()};
    $('brandColors').onchange=()=>{config.brandColors=$('brandColors').checked;save();brandRow()};
    $('lookReset').onclick=()=>{
      delete config.brandTints;
      for(const k of ['font','accent','base'])config[k]=defaults[k];
      config.textSize=100;save();fill();
    };
    $('newTab').onclick=()=>{
      config.pages.push({name:'Custom '+(config.pages.length+1),items:[]});save();drawTabs();
      $('settingsBody').scrollTop=$('settingsBody').scrollHeight;
    };
    $('flightPick').onclick=()=>$('flightKeys').click();
  }
  return {init,open,before,watchers};
})();

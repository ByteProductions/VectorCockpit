'use strict';
// Cache only public fields. Tracked recipes are independent planner entries.
const blueprints=(()=>{
  let catalog,selected;
  function select(item){
    selected=item;
    const detail=$('wikiRecipe');
    for(const row of $('wikiRows').children)row.setAttribute('aria-pressed',String(row.dataset.id===item?.id));
    detail.replaceChildren();
    $('wikiTrack').disabled=!item?.parts.length;
    if(!item)return;
    function line(tag,text,style=''){
      const node=document.createElement(tag);node.className=style;node.textContent=text;detail.append(node);
    }
    line('h3',item.name);
    line('p',[item.kind,item.time].filter(Boolean).join(' · '));
    for(const [name,qty] of item.parts)detail.insertAdjacentHTML('beforeend',pair(name,qty));
    if(item.partial)line('p','Incomplete ingredients · Verify in game before saving.','caution');
    if(item.available)line('p','Available by default');
    if(item.missions)line('p','Possible missions · '+item.missions.join(' / '));
    else if(!item.available)line('p','No mission listed');
  }
  function draw(){
    const rows=$('wikiRows'),q=$('wikiSearch').value.trim().toLowerCase();
    $('wikiVersion').textContent='Sample recipes · For demonstration only';
    const found=catalog.items.filter(i=>[i.name,i.kind,...i.parts.map(p=>p[0])].join(' ').toLowerCase().includes(q));
    rows.replaceChildren();
    const current=found.find(i=>i.id===selected?.id)||found[0];
    let index=0;
    function more(){
      for(const item of found.slice(index,index+60)){
        const row=button(item.name,()=>select(item));
        row.dataset.id=item.id;rows.append(row);index++;
      }
      if(index<found.length){
        const next=button('Show more · '+(found.length-index),()=>{next.remove();more()});rows.append(next);
      }
    }
    // Keep the selected recipe visible even after loading missions on later pages.
    if(current&&found.indexOf(current)>=60){
      found.splice(found.indexOf(current),1);
      found.unshift(current);
    }
    more();rows.scrollTop=0;
    if(!found.length)rows.innerHTML=empty(catalog.items.length?'No matching recipes':'No catalog saved yet');
    select(current);
  }
  function open(){
    catalog={items:sampleRecipes};
    $('wikiSearch').oninput=draw;
    $('wikiTrack').onclick=()=>{
      const item=selected;
      const source='Demo'+(item.partial?' · Check ingredients':'');
      const ingredients=item.parts.map(([name,qty])=>name+' x '+qty).join(', ');
      const mission=item.missions?.join(' / ')||(item.available?'Available by default':'');
      $('blueprintView').close();
      entry('recipes',null,{values:[item.name,ingredients,mission,'',item.time],source});
    };
    $('wikiStatus').textContent='Changes last until you refresh the demo.';
    draw();show('blueprintView');
  }
  return {open};
})();

'use strict';
// Cache only public fields. Tracked recipes are independent planner entries.
const blueprints=(()=>{
  const cacheKey='edge-systems.blueprints.v1',api='https://api.star-citizen.wiki/api/blueprints';
  const uuid=/^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i;
  let catalog,selected,busy=false;
  function read(){
    try{
      const c=JSON.parse(localStorage.getItem(cacheKey));
      if(c?.version&&Array.isArray(c.items))return c;
    }catch{}
    return {items:[]};
  }
  async function get(suffix){
    const response=await fetch(api+suffix,{credentials:'omit',referrerPolicy:'no-referrer',
      redirect:'error',cache:'no-cache',signal:AbortSignal.timeout(20000)});
    if(!response.ok)throw Error();
    return response.json();
  }
  function compact(row){
    const name=row.output_name||row.output?.name||row.output_class||row.key;
    if(!name||!uuid.test(row.uuid)||!Array.isArray(row.ingredients))throw Error();
    const parts=[];
    let partial=row.ingredient_count!==row.ingredients.length;
    for(const i of row.ingredients){
      const qty=i.quantity_scu??i.quantity;
      if(!i.name||i.name.includes(',')||!(qty>0)){partial=true;continue}
      parts.push([i.name,String(qty)+(i.quantity_scu!=null?' SCU':'')]);
    }
    if(new Set(parts.map(p=>p[0])).size!==parts.length)partial=true;
    return {id:row.uuid,name,kind:row.output?.type_label||'',time:row.craft_time_label||'',
      available:row.is_available_by_default,count:row.unlocking_missions_count,parts,partial};
  }
  async function download(){
    const items=[],ids=new Set();
    let version,total,pages=1;
    for(let page=1;page<=pages;page++){
      $('wikiStatus').textContent='Downloading page '+page+(total?' / '+pages:'')+' from Star Citizen Wiki…';
      if(page>1)await new Promise(resolve=>setTimeout(resolve,750));
      const {data,meta}=await get('?page='+page);
      if(page===1){
        version=data[0]?.game_version;total=meta.total;pages=meta.last_page;
        if(!version||!Number.isInteger(total)||total<1||total>10000||
          !Number.isInteger(pages)||pages<1||pages>350)throw Error();
      }
      if(meta.current_page!==page||meta.total!==total||meta.last_page!==pages||!data.length)throw Error();
      for(const row of data){
        if(row.game_version!==version||ids.has(row.uuid))throw Error();
        ids.add(row.uuid);items.push(compact(row));
      }
    }
    if(items.length!==total)throw Error();
    const previous=read();
    const missions=new Map(previous.version===version?previous.items.map(i=>[i.id,i.missions]):[]);
    for(const item of items)item.missions=missions.get(item.id);
    return {items,version,date:Date.now()};
  }
  async function missions(item){
    if(!uuid.test(item.id))throw Error();
    $('wikiStatus').textContent='Checking mission rewards on Star Citizen Wiki…';
    const {data}=await get('/'+item.id),next=read();
    if(data.uuid!==item.id||data.game_version!==next.version||next.version!==catalog.version)throw Error();
    const names=[...new Set(data.unlocking_missions.map(m=>m.title).filter(Boolean))];
    if(!names.length)throw Error();
    next.items.find(i=>i.id===item.id).missions=names;
    return next;
  }
  async function update(item){
    if(busy)return;
    busy=true;$('wikiUpdate').disabled=true;
    const lookup=$('wikiRecipe').querySelector('button');
    if(lookup)lookup.disabled=true;
    try{
      await navigator.locks.request(cacheKey,{ifAvailable:true},async lock=>{
        if(!lock){$('wikiStatus').textContent='Another window is updating the catalog.';return}
        const next=item?await missions(item):await download();
        // One atomic write after validation. Leave space for planner updates.
        const json=JSON.stringify(next);
        if(json.length>2500000)throw Error();
        localStorage.setItem(cacheKey,json);
        catalog=next;draw();boards();
        $('wikiStatus').textContent='Saved on this PC · '+clockText(new Date().toLocaleTimeString('en-GB'));
      });
    }catch{
      $('wikiStatus').textContent=(item?'Mission lookup':'Update')+' failed · Check connection, patch and storage. Local data unchanged.';
    }finally{
      busy=false;$('wikiUpdate').disabled=false;
      const lookup=$('wikiRecipe').querySelector('button');
      if(lookup)lookup.disabled=false;
    }
  }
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
    else if(item.count){
      const lookup=button('Look up missions online · '+item.count,()=>update(item));
      lookup.disabled=busy;detail.append(lookup);
    }
    else if(!item.available)line('p','No mission listed');
  }
  function draw(){
    const rows=$('wikiRows'),q=$('wikiSearch').value.trim().toLowerCase();
    $('wikiVersion').textContent=catalog.version
      ?'Wiki '+catalog.version+' · '+catalog.items.length+' recipes · '+new Date(catalog.date).toLocaleDateString()+' · Check against your game patch'
      :'Tap Update database to download recipes from Star Citizen Wiki. Your planner stays on this PC.';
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
  // Always load through here so the demo can supply its own samples.
  function load(){
    catalog=read();return catalog;
  }
  function follow(item){
    const source='Wiki '+catalog.version.split('-')[0]+(item.partial?' · Check ingredients':'');
    const ingredients=item.parts.map(([name,qty])=>name+' x '+qty).join(', ');
    const mission=item.missions?.join(' / ')||(item.available?'Available by default':'');
    entry('recipes',null,{values:[item.name,ingredients,mission,'',item.time],source});
  }
  let tab,picked,pickedId,kind='',query='';
  function pick(record){picked=record;tab='tracked'}
  function boards(){document.querySelectorAll('.recipes .workbench').forEach(board)}
  const node=(tag,style,text='')=>{
    const n=document.createElement(tag);n.className=style;n.textContent=text;return n;
  };
  const rock=name=>oreNamed(name)?'RS '+ores[oreNamed(name)]:'';
  function material(name,qty,mark=''){
    return '<span>'+escapeText(mark+name)+'</span><small>'+rock(name)+'</small><b>'+escapeText(qty||'—')+'</b>';
  }
  function board(el){
    if(!catalog)load();
    const mine=book.recipes,saved=[el.querySelector('.boardRows')?.scrollTop,el.querySelector('.boardRecipe')?.scrollTop];
    const view=tab||(mine.length||!catalog.items.length?'tracked':'catalog'),tracked=view==='tracked';
    const bar=node('div','recipeBar'),grid=node('div','recipeBoard'),side=node('section',''),rows=node('div','scroll boardRows'),detail=node('div','scroll boardRecipe');
    const go=(id,label)=>{
      const b=button(label,()=>{tab=id;query='';boards()});b.setAttribute('aria-pressed',String(view===id));b.dataset.tab=id;return b;
    };
    const add=button('+ Your own',()=>entry('recipes')),browse=button('↗',open);
    browse.className='browseWiki';browse.setAttribute('aria-label','Open and update the blueprint catalog');
    bar.append(go('tracked','Tracked '+mine.filter(r=>!r.complete).length),go('catalog','Catalog '+catalog.items.length),add,browse);
    const search=node('input','');search.type='search';search.value=query;search.placeholder='Search items or materials';search.setAttribute('aria-label','Search blueprints');
    const finder=node('div','boardFind');finder.append(search);
    if(!tracked){
      const types=node('select','');types.setAttribute('aria-label','Blueprint type');
      types.append(new Option('All types',''),...[...new Set(catalog.items.map(i=>i.kind).filter(Boolean))].sort().map(k=>new Option(k,k)));
      types.value=kind;if(types.value!==kind)types.value=kind='';
      types.onchange=()=>{kind=types.value;draw()};finder.append(types);
    }
    side.append(finder,rows);grid.append(side,detail);el.replaceChildren(bar,grid);
    function draw(){
      const q=query.trim().toLowerCase();
      const found=tracked
        ?mine.filter(r=>r.values.join(' ').toLowerCase().includes(q)).sort((a,b)=>!!a.complete-!!b.complete)
        :catalog.items.filter(i=>(!kind||i.kind===kind)&&[i.name,i.kind,...i.parts.map(p=>p[0])].join(' ').toLowerCase().includes(q));
      const current=tracked?found.find(r=>r===picked)||found.find(r=>r.values[0]===picked?.values[0])||found[0]:found.find(i=>i.id===pickedId)||found[0];
      rows.replaceChildren();
      if(!found.length){
        rows.innerHTML=empty(q||kind?'No matching blueprints':tracked?'Nothing tracked yet':'No catalog on this PC yet');
        detail.innerHTML=empty(tracked?'Pick one from Catalog and tap Track this, or tap + Your own.':'Tap ↗ then Update database to download the recipes.');
        return;
      }
      let index=0;
      const names=new Set(mine.map(r=>r.values[0].toLowerCase()));
      function more(){
        for(const item of found.slice(index,index+60)){
          const row=button('',()=>{if(tracked)picked=item;else pickedId=item.id;for(const r of rows.children)r.setAttribute('aria-pressed',String(r===row));present(item);detail.scrollTop=0});
          const all=tracked?[...requirements(item.values[1]).keys()]:[];
          row.className='boardRow';row.classList.toggle('finished',!!item.complete);row.setAttribute('aria-pressed',String(item===current));
          row.innerHTML='<span>'+escapeText(tracked?item.values[0]:(names.has(item.name.toLowerCase())?'★ ':'')+item.name)+'</span><small>'+
            escapeText(tracked?(item.complete?'Done':all.filter(m=>item.done.includes(m)).length+' / '+all.length):item.kind)+'</small>';
          rows.append(row);index++;
        }
        if(index<found.length){
          const next=button('Show more · '+(found.length-index),()=>{next.remove();more()});rows.append(next);
        }
      }
      // A selection from a later page stays in view.
      if(found.indexOf(current)>=60){found.splice(found.indexOf(current),1);found.unshift(current)}
      more();present(current);
    }
    function present(item){
      const card=node('div','record boardCard');detail.replaceChildren(card);
      if(tracked)recipe(card,item);else preview(card,item);
    }
    search.oninput=()=>{query=search.value;draw()};
    draw();
    rows.scrollTop=saved[0]||0;detail.scrollTop=saved[1]||0;
  }
  function recipe(card,r){
    const [name,text,mission,place,time]=r.values,parts=[...requirements(text)],got=parts.filter(([m])=>r.done.includes(m)).length;
    const edit=button(name,()=>entry('recipes',r));edit.className='boardName';edit.title='Edit '+name;
    card.append(edit);
    card.insertAdjacentHTML('beforeend','<div class="boardCount"><strong>'+got+' / '+parts.length+'</strong> gathered<small>'+escapeText([time,r.source].filter(Boolean).join(' · '))+'</small></div>'+track(got*100/(parts.length||1),true));
    for(const [m,amount] of parts){
      const have=r.done.includes(m),b=button('',()=>{
        r.done=have?r.done.filter(x=>x!==m):[...r.done,m];storeBook();
      });
      b.className='boardPart';b.setAttribute('aria-pressed',String(have));b.innerHTML=material(m,amount,have?'✓ ':'○ ');card.append(b);
    }
    for(const [label,value] of [['From',mission],['Where',place]])if(value)card.insertAdjacentHTML('beforeend',pair(label,value));
    const done=button(r.complete?'Reopen':'Mark complete',()=>{r.complete=!r.complete;storeBook()});done.className='boardDone';card.append(done);
  }
  function preview(card,item){
    card.append(node('h3','boardName',item.name),node('div','boardMeta',[item.kind,item.time].filter(Boolean).join(' · ')));
    for(const [name,qty] of item.parts){const line=node('div','boardPart');line.innerHTML=material(name,qty);card.append(line)}
    if(item.partial)card.append(node('p','caution','Incomplete ingredients. Check in game.'));
    const from=item.missions?.join(' / ')||(item.available?'Available by default':item.count?item.count+' missions · tap ↗ to look them up':'No mission listed');
    card.insertAdjacentHTML('beforeend',pair('From',from));
    if(item.count&&!item.missions)card.lastChild.onclick=()=>{selected=item;open()};
    const add=button('Track this',()=>follow(item));add.className='boardDone primary';add.disabled=!item.parts.length;card.append(add);
  }
  function open(){
    load();
    $('wikiSearch').oninput=draw;
    $('wikiUpdate').onclick=()=>update();
    $('wikiTrack').onclick=()=>{
      $('blueprintView').close();follow(selected);
    };
    if(!busy)$('wikiStatus').textContent='Search works offline. Mission lookups send the public blueprint ID to the Wiki.';
    draw();show('blueprintView');
  }
  window.addEventListener('storage',e=>{
    if(e.key!==cacheKey)return;
    load();boards();
    if($('blueprintView').open)draw();
  });
  return {open,board,pick};
})();

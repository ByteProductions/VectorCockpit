'use strict';
// Deck: every ship control and emote as a large button, beside the favorites picked by hand.
// It lists the same actions as the two wheels and sends them through the same checks.
const deck=(()=>{
  const key='edge-systems.deck.v1',most=24;
  const sets={
    ship:{name:'Ship',source:shipActions,ready:()=>shipActions.ready(),wait:'Take a seat in a ship to use these controls.',
      all:()=>shipGroups.map(([id,label,,entries])=>({key:id,label,risky:id==='emergency',
        items:entries.map(e=>typeof e==='string'?{id:e,label:shipLabel(e),icon:actionMark(e)}:{id:e[0],label:e[1],icon:actionMark(e[0])})}))},
    emote:{name:'Emotes',source:emoteActions,ready:()=>suitHud.ready(),wait:'Stand up or go on EVA to use emotes.',
      all(){
        const known=new Set(emoteGroups.flatMap(g=>g[2].map(n=>'emote_'+n)));
        return emoteGroups.map(([id,label,names])=>({key:id,label,items:names.map(n=>emoteItem('emote_'+n))}))
          .concat(emoteActions.groups().filter(g=>g.items.some(i=>!known.has(i.id))));
      }}
  };
  // Shown until favorites are picked, so the controls every ship has are never a search away.
  const starters={ship:['lights','gear','atc','ready','doors','locks'],emote:[]};
  const chosen={};
  let set='ship',side=null,picking=false;
  function read(){
    let saved;
    try{saved=JSON.parse(localStorage.getItem(key))}catch{}
    return Object.fromEntries(Object.keys(sets).map(k=>[k,Array.isArray(saved?.[k])?[...new Set(saved[k])].filter(id=>typeof id==='string').slice(0,most):[...starters[k]]]));
  }
  // Sitting down or standing up brings the matching set forward. A choice by hand lasts until then.
  function follow(){
    const now=data.context==='foot'?'emote':'ship';
    if(side!==now){side=now;set=now;picking=false}
  }
  const live=()=>sets[set].ready()?sets[set].source.groups().filter(g=>g.items.length):[];
  const shade=group=>'--g:'+(wheelColors[group.key]||'var(--a)');
  function tile(item,group,current,favorites){
    const at=favorites.indexOf(item.id),off=picking?group.risky||at<0&&favorites.length>=most:!current||current.off;
    const state=picking?(at>=0?'Favorite '+(at+1):''):current?current.state||'':'Unavailable';
    return '<button class="deckTile'+(current?.lit&&!picking?' lit':'')+(group.risky?' risky':'')+(picking&&at>=0?' picked':'')+(off?'':' interactive')+'" data-deck="'+set+'" data-id="'+escapeText(item.id)+'"'+
      (picking?' aria-pressed="'+(at>=0)+'"':'')+(off?' disabled':'')+' style="'+shade(group)+'"><svg viewBox="0 0 32 32" aria-hidden="true">'+(item.icon||'')+'</svg>'+
      '<span>'+escapeText(item.label)+'</span><small>'+escapeText(state)+'</small></button>';
  }
  const lookup=groups=>new Map(groups.flatMap(group=>group.items.map(item=>[item.id,{item,group}])));
  function board(){
    follow();
    const groups=picking?sets[set].all():live(),group=groups.find(g=>g.key===chosen[set])||groups[0],now=lookup(live()),favorites=read()[set];
    const bar='<div class="deckBar">'+Object.entries(sets).map(([k,s])=>'<button data-deck-set="'+k+'" aria-pressed="'+(k===set)+'">'+s.name+'</button>').join('')+
      '<button data-deck-pick aria-pressed="'+picking+'">'+(picking?'Done':'Pick favorites')+'</button></div>';
    if(!group)return bar+empty(!actions.length?'Game buttons are off. Turn on Enable game buttons '+(remote?'on your PC, ':'')+'under Settings, Game link.':
      sets[set].ready()?'The game lists none of these actions right now.':sets[set].wait);
    return bar+'<div class="deckBar deckGroups">'+groups.map(g=>'<button data-deck-group="'+g.key+'" aria-pressed="'+(g===group)+'" style="'+shade(g)+'">'+escapeText(g.label)+'</button>').join('')+'</div>'+
      '<div class="scroll deckTiles">'+group.items.map(i=>tile(i,group,now.get(i.id)?.item,favorites)).join('')+'</div>';
  }
  function favoriteBoard(){
    follow();
    const favorites=read()[set],known=lookup(sets[set].all()),now=lookup(live());
    const tiles=favorites.filter(id=>known.has(id)&&!known.get(id).group.risky).map(id=>tile(known.get(id).item,known.get(id).group,now.get(id)?.item,favorites));
    return tiles.length?'<div class="scroll deckTiles">'+tiles.join('')+'</div>':
      empty(picking?'Tap a control to add it here.':'Tap Pick favorites, then the '+(set==='ship'?'controls':'emotes')+' you use most.');
  }
  function toggle(id){
    const all=read(),list=all[set],at=list.indexOf(id);
    if(at>=0)list.splice(at,1);
    else if(list.length<most&&sets[set].all().some(g=>!g.risky&&g.items.some(i=>i.id===id)))list.push(id);
    try{localStorage.setItem(key,JSON.stringify(all))}catch{notify('Favorites could not be saved.')}
  }
  function tap(e){
    const b=e.target.closest('[data-deck],[data-deck-set],[data-deck-group],[data-deck-pick]');
    if(!b||!e.isTrusted||editing)return;
    const {deck:kind,deckSet,deckGroup,id}=b.dataset;
    if(kind){
      if(kind!==set)return;
      if(!picking){
        const found=lookup(live()).get(id);
        if(found&&!found.item.off)sets[set].source.run(found.item);
        return;
      }
      toggle(id);
    }else if(deckSet){set=deckSet;picking=false}
    else if(deckGroup)chosen[set]=deckGroup;
    else picking=!picking;
    refresh(true);
    if(!kind)for(const el of document.querySelectorAll('.deck .deckTiles'))el.scrollTop=0;
  }
  function init(){
    $('grid').addEventListener('click',tap);
    window.addEventListener('storage',e=>{if(e.key===key)refresh()});
  }
  return {init,board,favoriteBoard};
})();
screenWidgets.favorites={name:'Favorites',size:[3,3],draw:deck.favoriteBoard};
screenWidgets.deck={name:'All controls',size:[5,4],draw:deck.board};

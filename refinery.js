'use strict';
// Local estimates only. The SDK has no refinery job feed. See README for method assumptions.
const refinery=(()=>{
  // Base yield % and illustrative fee per input SCU from a 32 SCU example.
  const methods={
    'Dinyx Solventation':[45,80],'Ferron Exchange':[45,100],'Pyrometric Chromalysis':[45,112],
    'Electrostarolysis':[38.25,96],'Thermonatic Deposition':[38.25,88],'Gaskin Process':[38.25,104],
    'Cormack Method':[31.5,92],'Kazen Winnowing':[31.5,88],'XCR Reaction':[31.5,120]
  };
  const number=v=>v==null||v===''?null:Number(v);
  const amount=(v,places=2)=>v==null?'—':v.toLocaleString('en-US',{maximumFractionDigits:places});
  const date=t=>new Date(t).toLocaleString(undefined,{month:'short',day:'numeric',hour:'2-digit',minute:'2-digit',hour12:halfDay()});
  const duration=v=>Number(v[2]||0)*60+Number(v[3]||0);
  function quote(v){
    const method=Object.hasOwn(methods,v[4])?methods[v[4]]:null;
    const raw=number(v[5]),price=number(v[8]);
    const estimate=method&&raw>0;
    const output=number(v[6])??(estimate?raw*method[0]/100:null);
    const fee=number(v[7])??(estimate?raw*method[1]:null);
    const profit=output!=null&&price!=null&&fee!=null?output*price-fee-(number(v[9])??0):null;
    return {output,fee,profit};
  }
  function totals(v){
    const {output,fee,profit}=quote(v);
    return '<div><span>'+(v[6]?'Quoted':'Est.')+' SCU</span><b>'+amount(output,4)+'</b></div>'+
      '<div><span>'+(v[7]?'Quoted':'Est.')+' fee</span><b>'+amount(fee)+'</b></div>'+
      '<div><span>Est. profit</span><b class="'+(profit==null?'':profit<0?'danger':'ok')+'">'+amount(profit)+'</b></div>';
  }
  function edit(order){
    const v=order?.values.slice()||[];
    const remaining=order?Math.max(0,Math.ceil((order.until-Date.now())/60000)):0;
    if(order){v[2]=Math.floor(remaining/60);v[3]=remaining%60}
    const fields=$('inputs'),summary=$('orderTotals');
    $('entry').classList.add('orderForm');
    $('entryTitle').textContent=order?'Edit refinery order':'New refinery order';
    $('entryError').textContent='';
    const method=document.createElement('label'),pick=document.createElement('select');
    method.append('Method',pick);
    pick.add(new Option('Manual quote',''));
    for(const name of Object.keys(methods))pick.add(new Option(name,name));
    pick.value=v[4]||'';
    function numeric(label,i){
      const group=document.createElement('div'),box=input(label,'number',v[i]??'').lastChild;
      group.className='orderNumber';
      box.setAttribute('aria-label',label);
      if(i<4){box.step=1;box.placeholder='0'}
      if(order?.complete&&i<4)box.disabled=true;
      const pad=numberPad(box,label,'order'+i);pad.disabled=box.disabled;
      group.append(label,pad,box);return group;
    }
    const station=input('Station','text',v[0]),ore=input('Material','text',v[1]);
    fields.replaceChildren(station,ore,numeric('Hours left',2),numeric('Minutes left',3),method,
      numeric('Raw SCU',5),numeric('Quoted SCU',6),numeric('Quoted fee',7),numeric('Sale / SCU',8),numeric('Other costs',9));
    for(const [label,options,id] of [[station,book.refinery.map(o=>o.values[0]),'stationNames'],[ore,[...targets(),...Object.keys(ores)],'oreNames']]){
      const list=document.createElement('datalist');list.id=id;label.lastChild.setAttribute('list',id);
      for(const item of new Set(options))list.append(new Option(item,item));
      fields.append(list);
    }
    const inputs=[...fields.querySelectorAll('input,select')];
    const read=()=>inputs.map(i=>i.value.trim());
    summary.hidden=false;
    fields.oninput=()=>{
      const values=read();
      summary.innerHTML='<div class="orderMoney">'+totals(values)+'</div>'+
        '<small>All costs in aUEC. Terminal quotes override base estimates. Include ore costs under Other costs.</small>';
    };
    fields.oninput();
    $('record').onclick=()=>{
      const values=read(),minutes=duration(values),retime=!order||minutes!==remaining;
      const error=msg=>{$('entryError').textContent=msg};
      if(!values[0]||!values[1])return error('Enter a station and material.');
      if(inputs.some(i=>!i.validity.valid)||minutes>525600||(retime&&minutes<=0))
        return error('Use nonnegative values and whole hours and minutes. Set a timer of up to one year.');
      if(values[5]!==''&&+values[5]===0)return error('Enter a positive raw quantity or leave it blank.');
      if(Object.values(quote(values)).some(n=>n!=null&&!Number.isFinite(n)))return error('Check the quantities and prices.');
      const r=order||{done:[],complete:false};
      if(retime){r.start=Date.now();r.until=r.start+minutes*60000}
      else if(!r.start)r.start=r.until-duration(r.values)*60000;
      r.values=values;
      if(!order){
        book.refinery.unshift(r);
        for(const list of document.querySelectorAll('.refinery .workbench,#orderList')){
          list.historyMode=false;list.query='';
        }
      }
      $('entry').close();storeBook();
    };
    show('entry');
  }
  function progress(order,now){
    const span=order.start!=null?order.until-order.start:duration(order.values)*60000;
    if(order.complete||order.until<=now)return 100;
    return span>0?Math.min(100,Math.max(0,100*(1-(order.until-now)/span))):0;
  }
  function updateCard(card,now){
    const o=card.order,rem=o.until-now,time=card.querySelector('[data-until]');
    const min=Math.ceil(rem/60000);
    time.textContent=o.complete?'Collected':rem<=0?'Ready':rem<60000?Math.ceil(rem/1000)+'s':Math.floor(min/60)+'h '+min%60+'m';
    time.className=rem<=0||o.complete?'ok':'caution';
    card.querySelector('progress').value=progress(o,now);
    const collect=card.querySelector('.collectOrder');
    if(collect)collect.hidden=rem>0;
  }
  function tick(){
    const now=Date.now(),ready=book.refinery.filter(o=>!o.complete&&o.until<=now);
    const badge=$('refineryReady');
    badge.hidden=!ready.length;
    const text='Refinery · '+ready.length+' ready';
    if(badge.textContent!==text)badge.textContent=text;
    document.querySelectorAll('.orderCard').forEach(card=>updateCard(card,now));
  }
  function open(){
    const list=$('orderList');
    list.historyMode=false;list.query='';
    mount(list);show('refineryView');
  }
  function orderCard(o){
    const card=document.createElement('div'),v=o.values;
    card.className='orderCard';card.order=o;
    const bar=document.createElement('div'),time=document.createElement('strong');
    bar.className='orderLine';time.dataset.until=o.until;
    const name=button(v[1]+' · '+v[0],()=>edit(o));
    name.className='orderEdit';name.title='Edit '+v[1]+' at '+v[0];
    bar.append(name,time);
    const progressBar=document.createElement('progress');progressBar.max=100;
    progressBar.setAttribute('aria-label',v[1]+' refining progress');
    const info=document.createElement('div');info.className='orderInfo';
    info.textContent=[v[4],v[5]?v[5]+' SCU in':'',o.collected?'Collected '+date(o.collected):'Due '+date(o.until)].filter(Boolean).join(' · ');
    card.append(bar,info,progressBar);
    if(v.slice(5).some(Boolean)){
      const money=document.createElement('div');money.className='orderMoney';
      money.innerHTML=totals(v);card.append(money);
    }
    const actions=document.createElement('div');actions.className='orderActions';
    const state=button(o.complete?'Reopen':'Collected',()=>{
      o.complete=!o.complete;o.collected=o.complete?Date.now():null;storeBook();
    });
    state.className=o.complete?'reopenOrder':'collectOrder';
    actions.append(state);
    for(const recipe of book.recipes.filter(r=>!r.complete)){
      const item=materials(recipe.values[1]).find(m=>m.toLowerCase()===v[1].toLowerCase()&&!recipe.done.includes(m));
      if(!item)continue;
      if(o.complete){
        const assign=button('Mark gathered · '+recipe.values[0],()=>{recipe.done.push(item);storeBook()});
        assign.className='assignMaterial';actions.append(assign);
      }else{
        const need=document.createElement('span');need.textContent='Needed · '+recipe.values[0];actions.append(need);
      }
    }
    card.append(actions);updateCard(card,Date.now());return card;
  }
  function mount(el){
    const expanded=el.id==='orderList',history=!!el.historyMode;
    const bar=document.createElement('div'),rows=document.createElement('div');
    bar.className='orderBar';rows.className='scroll orderRows';
    const jobs=book.refinery.filter(o=>!!o.complete===history);
    jobs.sort((a,b)=>history?(b.collected||b.until)-(a.collected||a.until):a.until-b.until);
    const active=book.refinery.filter(o=>!o.complete).length;
    const add=button('+ Order',()=>edit());add.className='newOrder';
    const live=button('Active '+active,()=>{el.historyMode=false;el.query='';mount(el)});
    const past=button('History '+(book.refinery.length-active),()=>{el.historyMode=true;el.query='';mount(el)});
    live.className='activeOrders';past.className='historyOrders';
    (history?past:live).setAttribute('aria-pressed','true');
    bar.append(add,live,past);
    if(!expanded){const expand=button('↗',open);expand.setAttribute('aria-label','Open refinery manager');bar.append(expand)}
    const filter=input('Filter orders','search',el.query||'').lastChild;
    filter.placeholder='Station, material or method';filter.setAttribute('aria-label','Filter orders');
    function draw(){
      el.query=filter.value;
      const q=el.query.trim().toLowerCase();
      rows.replaceChildren(...jobs.filter(o=>o.values.join(' ').toLowerCase().includes(q)).map(orderCard));
      if(!rows.childElementCount)rows.innerHTML=empty(q?'No matching orders':history?'Collected orders will appear here.':'Add an order with the time remaining at the terminal. Quantity and prices are optional.');
    }
    filter.oninput=draw;
    el.replaceChildren(bar);
    if(jobs.length)el.append(filter);
    el.append(rows);draw();
  }
  return {edit,quote,progress,tick,open,mount};
})();

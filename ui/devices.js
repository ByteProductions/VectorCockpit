'use strict';
// QR code, version 3 with low error correction: 29 modules a side and up to 53 bytes, enough for a home address.
function qrCells(text){
  const size=29, bytes=[...new TextEncoder().encode(text)];
  if(bytes.length>53)throw new RangeError('Address too long for this code');
  const bits=[];
  const put=(n,length)=>{for(let i=length-1;i>=0;i--)bits.push(n>>i&1)};
  put(4,4);put(bytes.length,8);bytes.forEach(b=>put(b,8));
  put(0,Math.min(4,440-bits.length));
  while(bits.length%8)bits.push(0);
  for(let pad=0xEC;bits.length<440;pad^=0xFD)put(pad,8);
  const words=Array.from({length:55},(_,i)=>parseInt(bits.slice(i*8,i*8+8).join(''),2));
  // Reed-Solomon remainder over GF(256) with 15 check words.
  const times=(a,b)=>{let r=0;for(;b;b>>=1){if(b&1)r^=a;a=a<<1^(a&128?0x11D:0)}return r};
  let poly=[1],root=1;
  for(let i=0;i<15;i++){
    const next=[...poly,0];
    poly.forEach((c,j)=>next[j+1]^=times(c,root));
    poly=next;root=times(root,2);
  }
  const rest=[...words,...Array(15).fill(0)];
  for(let i=0;i<55;i++){const lead=rest[i];poly.forEach((c,j)=>rest[i+j]^=times(c,lead))}
  const stream=[...words,...rest.slice(55)].flatMap(w=>Array.from({length:8},(_,i)=>w>>7-i&1));
  const cells=Array.from({length:size},()=>Array(size).fill(null));
  const square=(row,col,r,dark)=>{
    for(let y=-r;y<=r;y++)for(let x=-r;x<=r;x++)
      if(cells[row+y]&&col+x>=0&&col+x<size)cells[row+y][col+x]=+dark(Math.max(Math.abs(x),Math.abs(y)));
  };
  for(const [r,c] of [[3,3],[3,25],[25,3]])square(r,c,4,d=>d<4&&d!==2);
  square(22,22,2,d=>d!==1);
  for(let i=8;i<21;i++)cells[6][i]=cells[i][6]=+(i%2===0);
  // Low error correction with mask 0. The 10 check bits follow the standard's own polynomial.
  const kind=0b01000;let check=kind<<10;
  for(let i=14;i>=10;i--)if(check>>i&1)check^=0x537<<i-10;
  const format=(kind<<10|check)^0x5412;
  for(let i=0;i<15;i++){
    const bit=format>>i&1;
    cells[i<6?i:i<8?i+1:14+i][8]=bit;
    cells[8][i<8?28-i:i===8?7:14-i]=bit;
  }
  cells[21][8]=1;
  let at=0;
  for(let right=28,up=true;right>0;right-=2,up=!up){
    if(right===6)right--;
    for(let i=0;i<size;i++)for(const c of [right,right-1]){
      const r=up?28-i:i;
      if(cells[r][c]===null)cells[r][c]=(stream[at++]??0)^+((r+c)%2===0);
    }
  }
  return cells;
}
function qrPicture(text){
  const path=qrCells(text).flatMap((row,y)=>row.map((on,x)=>on?'M'+(x+4)+' '+(y+4)+'h1v1h-1z':'')).join('');
  return '<svg viewBox="0 0 37 37" role="img" aria-label="Code to scan" shape-rendering="crispEdges"><path fill="#fff" d="M0 0h37v37H0z"/><path fill="#000" d="'+path+'"/></svg>';
}
const deviceScreen=(()=>{
  let state={on:false,devices:[]},timer;
  const ask=(action,id)=>send('devices',{action,id});
  function draw(){
    const {on,address,problem,code,devices,full}=state;
    $('deviceOn').checked=on;
    $('deviceProblem').textContent=problem||'';
    const ready=on&&address&&code&&!full;
    $('devicePair').hidden=!ready;
    if(ready){
      const picture=qrPicture('http://'+address+'/pair/'+code);
      if($('deviceCode').innerHTML!==picture)$('deviceCode').innerHTML=picture;
      $('deviceAddress').textContent='http://'+address;
      $('deviceTyped').textContent=code;
    }
    $('deviceList').replaceChildren(...devices.map(d=>{
      const row=document.createElement('div'),words=document.createElement('span'),b=button('Remove',()=>ask('remove',d.id));
      row.className='row';
      words.textContent=d.name+' · '+(d.online?'Connected':'Not connected')+' · Added '+d.added;
      words.className=d.online?'good':'';
      b.setAttribute('aria-label','Remove '+d.name);
      row.append(words,b);return row;
    }));
    $('deviceEmpty').hidden=devices.length>0;
    $('deviceFull').hidden=!full;
  }
  function init(){
    // A code works only while this section is on screen.
    settingsView.watchers['set-devices']=shown=>{
      clearInterval(timer);
      ask(shown?'open':'closed');
      if(shown){draw();timer=setInterval(()=>ask('open'),60000)}
    };
    $('deviceOn').onchange=()=>ask($('deviceOn').checked?'on':'off');
  }
  return {init,receive(s){state=s;draw()}};
})();

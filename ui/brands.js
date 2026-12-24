'use strict';
// Color the ship screens by manufacturer. These are our own picks, not values from the game,
// so the color for the current ship can be changed in Settings. Each stays clear of the
// good, low, caution and critical colors.
const brands=(()=>{
  const list=[
    ['Aegis','#9db4ff',/^(aegis|aegs)/],['Anvil','#a9cf6b',/^(anvil|anvl)/],['Aopoa','#c6f27a',/^(aopoa|xnaa)/],
    ['Argo','#e3e08a',/^argo/],['Banu','#e0a898',/^banu/],['Consolidated Outland','#3fc3c9',/^(consolidated|cnou)/],
    ['Crusader','#78cbff',/^(crusader|crus)/],['Drake','#c4702f',/^(drake|drak)/],['Esperia','#c99bff',/^(esperia|espr|vanduul|vncl)/],
    ['Gatac','#9af0d8',/^(gatac|gama)/],['Grey\'s Market','#b3bcc8',/^(greys|glsn)/],['Kruger','#c9d6a4',/^(kruger|krig)/],
    ['Mirai','#ff9fd0',/^(mirai|mrai)/],['MISC','#7fe3ea',/^(misc|musashi)/],['Origin','#e4edf5',/^(origin|orig)/],
    ['RSI','#5aa6ff',/^(rsi|robertsspace)/]
  ];
  const screens=['flight','mfd','systems','weapons','nav'];
  let shown;
  const land=/ursa|lynx|cyclone|nova|storm|ranger|ballista|centurion|spartan|atls|_roc|_stv|_ptv|mule|mdc|mtc|csv/i;
  // A turret seat can arrive without its ship. Item names such as DRAK_... still start with the maker's code.
  const seatMaker=()=>/^[A-Z]{3,4}_/.test(data.seat??'')&&!land.test(data.seat)?data.seat:'';
  const grounded=()=>['foot','ground'].includes(data.context)||!!data.roverSeat||['Ground','Gravlev','Boat'].includes(data.vehicleType);
  function find(){
    if(grounded())return;
    for(const text of [data.maker,data.ship,seatMaker()]){
      const id=String(text??'').toLowerCase().replace(/[^a-z]/g,''),brand=id&&list.find(b=>b[2].test(id));
      if(brand)return brand;
    }
  }
  const color=([name,stock])=>/^#[0-9a-f]{6}$/i.test(config.brandTints?.[name])?config.brandTints[name]:stock;
  function current(){
    if(config.brandColors===false)return;
    // Mining is also a planner, so it takes the color only while a mining laser is in use.
    if(!screens.includes(page.id)&&!(page.id==='mining'&&data.context==='mining')&&!page.items.every(p=>pinned&&p.kind==='mfd'))return;
    const brand=find();
    return brand&&color(brand);
  }
  function paint(){
    const tint=current(),accent=tint||config.accent,next=accent+(tint?'/brand':'');
    if(next===shown)return;
    shown=next;
    const style=document.documentElement.style;
    style.setProperty('--a',accent);
    if(tint)style.setProperty('--halo','color-mix(in srgb,'+tint+' 52%,#000)');else style.removeProperty('--halo');
    // Spool is violet, so calibration keeps its cyan whatever the brand.
    if(tint)style.setProperty('--aim','#70def0');else style.removeProperty('--aim');
    lightHull(tint);
    motion.key=null;
  }
  return {list,find,color,paint};
})();

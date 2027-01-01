// Build a standalone static site from the desktop UI. Never publish the working tree.
import {readFileSync, writeFileSync, mkdirSync, readdirSync} from 'node:fs';
import {resolve,join} from 'node:path';
import {Script} from 'node:vm';

const out=resolve(process.argv[2]||'dist/demo');
mkdirSync(out,{recursive:true});
if(readdirSync(out).length)throw Error('Use an empty output directory');
const read=file=>readFileSync(new URL('../'+file,import.meta.url),'utf8').replaceAll('\r\n','\n');
function write(name,source){
  if(/chrome\??\.webview|postMessage\(|\bfetch\(|XMLHttpRequest|WebSocket|passphrase|localStorage|sessionStorage|type="password"|\.files\[|127\.0\.0\.1|api\.star-citizen\.wiki/i.test(source))
    throw Error('Unexpected desktop or network feature in '+name);
  if(name.endsWith('.js'))new Script(source,{filename:name});
  writeFileSync(join(out,name),source);
}
// Fail closed if the desktop source changes around any of the excluded sections.
function cut(text,from,to,replacement=''){
  const start=text.indexOf(from),end=to?text.indexOf(to,start+from.length):text.length;
  if(start<0||end<0)throw Error('Review demo build boundary: '+from);
  return text.slice(0,start)+replacement+text.slice(end);
}
let html=read('ui/index.html');
html=cut(html,'connect-src ','; base-uri',"connect-src 'none'");
html=cut(html,'<dialog id="forgetLink">','<dialog id="deckDialog">');
html=cut(html,'  <section id="set-connection"','  <section id="set-look"');
html=cut(html,'  <section id="set-devices"','  <section id="set-updates"');
html=cut(html,'  <div id="linkBar">','</dialog>\n<dialog id="updateView">');
html=html.replace('<script defer src="devices.js"></script>\n<script defer src="overlay.js"></script>\n','');
html=cut(html,'<dialog id="inventory">','<dialog id="confirmAction">');
html=html.replace('<title>Vector Cockpit</title>','<title>Vector Cockpit · Simulation</title>')
  .replace('<button id="inspect">Inspect game</button>','')
  .replace('<button id="connect">','<button id="connect" disabled title="Simulated readings only">')
  .replace('<script defer src="flight.js">','<script defer src="samples.js"></script>\n<script defer src="flight.js">')
  .replace('</head>',`<style>
    #auto,#wikiUpdate,#updateBox,label:has(#voice),#voiceRow,label:has(#restoreWindows){display:none!important}
    #connect:disabled{opacity:1;color:var(--warn)}
  </style></head>`);
for(const [,name] of html.matchAll(/(?:src|href)="([\w-]+\.(?:js|css))"/g)){
  if(name==='samples.js')continue;
  let s=read('ui/'+name).replaceAll('localStorage','sampleStore');
  if(name==='cockpit.js'){
    s=cut(s,'const host =','const key =','const host=null, send=()=>{};\n');
    s=cut(s,'let rememberedButtons','function setSource');
    s=cut(s,"$('demo').onclick",'function tick()');
    s=cut(s,"window.addEventListener('storage'", "$('grid').addEventListener");
    s=cut(s,'// Set only on a paired phone','const fields =','const remote=null;\n');
    s=cut(s,'if(remote){$(',null);
    s=s.replace('deviceScreen.init();\nstreamOverlay.init();\n','');
    s=s.replace("$('phrase').value=''; ",'').replace("'palette','inventory'","'palette'")
      .replace("send('startup');",'startDemo();');
  }
  if(name==='controls.js'){
    s=cut(s,'const keyChoices=',"$('commands').onclick",'function initControls(){\n  ');
    s=cut(s,"if(e.target.closest('[data-setup-power]')",'const assignment=');
    s=cut(s,'function drawInventory()',null);
    s=s.replace("simulatePower(name);notify(","simulateAction(name);notify(")
       .replace('Toggles run immediately. The game may reject actions outside the current mode.','All actions are simulated in this tab.');
  }
  if(name==='tools.js'){
    s=cut(s,'function parseBinds(', 'const toolWidgets=');
    s=s.replace('let book={crew:[],operations:[],recipes:[],refinery:[]};','let book=sampleBook();');
  }
  if(name==='blueprints.js'){
    s=cut(s,'  const cacheKey=', '  function select(item)', '  let catalog,selected;\n');
    s=cut(s,"    $('wikiVersion').textContent=", '    const found=',"    $('wikiVersion').textContent='Sample recipes · For demonstration only';\n");
    s=cut(s,"    else if(item.count)",'    else if(!item.available)');
    s=cut(s,"    $('wikiUpdate').onclick","    $('wikiTrack').onclick");
    s=cut(s,"  window.addEventListener('storage'",'  return {open');
    s=s.replace('catalog=read();','catalog={items:sampleRecipes};')
      .replace("const source='Wiki '+catalog.version.split('-')[0]","const source='Demo'")
      .replace("if(!busy)$('wikiStatus').textContent='Search works offline. Mission lookups send the public blueprint ID to the Wiki.';",
        "$('wikiStatus').textContent='Changes last until you refresh the demo.';");
  }
  write(name,s);
}
write('cockpit.html',html);
for(const name of ['index.html','samples.js','tour.js','tour.css'])write(name,read('demo/'+name));
write('LICENSE',read('LICENSE'));
write('.nojekyll','');

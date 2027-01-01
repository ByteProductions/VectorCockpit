using System.IO;
using VectorCockpit;

// Boost alerts, the gear-aware Terrain warning, the departure reminder and layouts saved while the Deck screen existed.
// EDGE_CHECK_ONLY=features stops the run after these.
static class FeatureChecks
{
    internal static async Task Run(Func<string,Task<string>> js,Func<string,string,Task> check,Func<string,Task> tap)
    {
        var failed=0;
        var only=Environment.GetEnvironmentVariable("EDGE_CHECK_ONLY")=="features";
        async Task Assert(string condition,string name)
        {
            try{await check(condition,name);}
            catch(Exception e) when(only){failed++;Console.WriteLine("FAIL "+name+" | "+e.Message.ReplaceLineEndings(" "));}
        }
        async Task Tap(string selector)
        {
            try{await tap(selector);}
            catch(Exception e) when(only){failed++;Console.WriteLine("FAIL tap | "+e.Message);}
        }
        await js("""
            window.featureKept={config:structuredClone(config),page:page.id};
            window.flightBase={...demo,stance:'Seated',landed:'Off',alerts:[],hull:100,faces:[50,50,50,50],travel:'Idle',air:'Safe',radar:null,climb:0,boost:80,boostLocked:false};
            window.speaker=()=>{const f=flightMonitor();return (more,t)=>{const cue=f.sample({...flightBase,...more},t);f.draw(t);return (cue||'')+'|'+($('flightWarning').hidden?'':$('flightWarning').textContent)+'|'+$('flightWarning').className}};
            """);

        await Assert("""
            (()=>{
              const say=speaker();
              const full=say({},100).startsWith('||'),low=say({boost:24},200)==='boostlow|Boost low|caution',held=say({boost:27},300)==='|Boost low|caution',clear=say({boost:31},400).startsWith('||');
              return full&&low&&held&&clear;
            })()
            ""","boost below a quarter is announced once and clears a little higher");
        await Assert("""
            (()=>{
              const say=speaker();say({},100);say({boost:20},200);
              const out=say({boost:0},300)==='boostout|Boost depleted|caution',locked=say({boost:9,boostLocked:true},400)==='|Boost depleted|caution',back=say({boost:12},500)==='|Boost low|caution';
              return out&&locked&&back;
            })()
            ""","empty or locked boost is announced straight after low boost");
        await Assert("""
            (()=>{
              const quiet=(first,then)=>{const say=speaker();say(first,100);return say(then,200).startsWith('||')};
              const never=quiet({boost:0},{boost:0}),swap=quiet({},{ship:'Other ship',boost:0}),missing=quiet({},{boost:null});
              const landed=quiet({},{boost:0,landed:'On'}),off=quiet({},{boost:0,engines:'Off'});
              config.boostAlerts=false;const muted=quiet({},{boost:0});delete config.boostAlerts;
              const say=speaker();say({},100);const hull=say({boost:0,hull:20},200).startsWith('hull|');
              return never&&swap&&missing&&landed&&off&&muted&&hull;
            })()
            ""","boost stays quiet with no charge seen, no reading, landed, engines off or switched off, and yields to hull critical");
        await Assert("(()=>{settingsView.open('set-warnings');const b=$('boostAlerts'),on=b.checked;b.click();const off=config.boostAlerts===false;b.click();$('settings').close();return on&&off&&config.boostAlerts===true})()","boost alerts have a switch in Warnings");
        foreach(var (cue,text) in new[]{("boostlow","Boost low"),("boostout","Boost depleted"),("service","Check repair, fuel and restock before you leave"),("pullup","Pull up"),("stop",""),("anything",null)})
            if(Cockpit.Phrase(cue)!=text)throw new Exception("Wrong phrase for "+cue);
        Console.WriteLine("PASS spoken phrases for boost and departure");

        await Assert("""
            (()=>{
              const say=speaker(),down={climb:-100,gear:'Deployed'};
              const quiet=say({...down,radar:900},100).startsWith('||'),close=say({...down,radar:450},200)==='pullup|Pull up|danger',back=say({...down,radar:900},300).startsWith('||');
              const moving=speaker()({...down,gear:'Deploying',radar:900},100).startsWith('||'),up=speaker()({...down,gear:'Retracted',radar:900},100)==='terrain|Terrain|caution',unknown=speaker()({...down,gear:null,radar:900},100)==='terrain|Terrain|caution';
              return quiet&&close&&back&&moving&&up&&unknown;
            })()
            ""","Terrain stays quiet with the gear down while Pull up still warns");

        await Assert("""
            (()=>{
              const kept=[data,mode],now=performance.now(),s={...flightBase,landed:'On',hull:80,hydrogen:90,quantum:10,pods:[{name:'Decoy',count:0},{name:'Noise',count:4}]};
              const ask=(more,message='v_atc_request • Ok')=>{mode='Live';data={...s,...more};service.reset();service.sample(data,now-900);service.sample(data,now);return departNotice(message)};
              const due=ask({})==='v_atc_request • Ok · Before you go: Repair, Refuel Quantum, Restock',ready=ask({hull:100,quantum:90,pods:[]})==='v_atc_request • Ok';
              const flying=ask({landed:'Off'})==='v_atc_request • Ok',refused=ask({},'v_atc_request • Rejected')==='v_atc_request • Rejected',other=ask({},'v_lights • Ok')==='v_lights • Ok';
              service.reset();[data,mode]=kept;
              return due&&ready&&flying&&refused&&other;
            })()
            ""","calling ATC while landed lists what is left to service");

        await Assert("!config.pages.some(p=>p.id==='deck')&&!screenWidgets.deck&&!screenWidgets.favorites&&typeof deck==='undefined'","Deck is gone from the screens and the panel list");
        await Assert("""
            (()=>{
              const saved=localStorage.getItem(key),load=change=>{const o=structuredClone(config);change(o);localStorage.setItem(key,JSON.stringify(o));return readLayout()};
              const deck=(...more)=>({id:'deck',name:'Deck',items:[{...panel('favorites',1,1,5,4)},{...panel('deck',6,1,7,4)},...more]}),count=config.pages.length;
              const plain=load(o=>{o.pages.splice(3,0,deck());o.pages[0].name='Mine'});
              const mixed=load(o=>{o.pages.push(deck(panel('fuel',1,1)));o.pages[0].items.push(panel('favorites',1,1));o.shipControls=[{ship:'Test',enabled:true,items:[panel('deck',1,1),panel('fuel',1,1)]}]});
              const alone=load(o=>{o.pages.forEach(p=>p.hidden=true);o.pages.push(deck())});
              saved===null?localStorage.removeItem(key):localStorage.setItem(key,saved);
              const kept=mixed.pages.find(p=>p.id==='deck'),clean=l=>!JSON.stringify(l).match(/"kind":"(deck|favorites)"/);
              return plain.pages.length===count&&plain.pages[0].name==='Mine'&&!plain.pages.some(p=>p.id==='deck')&&
                kept.items.length===1&&kept.items[0].kind==='fuel'&&mixed.pages.length===count+1&&mixed.shipControls[0].items.length===1&&
                alone.pages.length===count&&alone.pages.some(p=>!p.hidden)&&[plain,mixed,alone].every(clean);
            })()
            ""","a saved layout loses Deck, keeps the player's own panels and always shows a screen");
        await Assert("shipActions.groups()[0].key==='flight'&&shipActions.groups()[0].items[0].id==='lights'&&shipActions.groups().filter(g=>g.items.some(i=>i.id==='lights')).length===1","Lights is the first control of the first wheel group");
        await js("selectPage(config.pages.find(p=>p.id==='flight'));window.vectorBefore=page.vector;page.vector=false;document.head.insertAdjacentHTML('beforeend','<link id=remoteLook rel=stylesheet href=remote.css>');document.documentElement.classList.add('remote','stacked');render()");
        await Task.Delay(600);
        await Assert("(()=>{const at=k=>document.querySelector('#grid .'+k).offsetTop,b=document.querySelector('#grid .flight [data-control=lights]');return getComputedStyle($('grid')).overflowY==='auto'&&at('vehicle')<at('flight')&&at('flight')<at('drive')&&at('flight')<at('fuel')&&b.clientHeight>=40})()","an upright phone shows the ship switches right under the ship");
        const string label="(()=>{const t=document.querySelector('#grid .shipTap text');if(!t)return false;const r=t.getBoundingClientRect(),s=t.closest('svg').getBoundingClientRect(),f=t.parentNode.querySelector('path').getBoundingClientRect();return t.textContent==='Tap for wheel'&&r.height>=11&&r.left>=f.left&&r.right<=f.right&&r.bottom<=s.bottom})()";
        await Assert(label,"the ship says it opens the wheel on an upright phone");
        const string shown="[...document.querySelectorAll('#grid .flight .matrix .item')]";
        await Assert(shown+".length===4","a phone keeps its usual Flight buttons until the PC sends a choice");
        await js("window.actionsBefore=actions;actions=[...new Set([...actions,'v_invoke_ping'])];flightKeys.receive(['ping','lights','esp','nope']);refresh()");
        await Assert(shown+".map(b=>b.dataset.control).join()==='ping,lights,esp'&&"+shown+"[0].textContent==='Radar ping'&&!!document.querySelector('#grid .flight [data-control=atc]')&&!!document.querySelector('#grid .flight [data-control=ready]')","a phone shows the Flight buttons chosen on the PC, in order, with Call ATC and Flight ready");
        await js("flightKeys.receive(['gear','vtol','lights','coupled','limiter','cruise','esp']);refresh()");
        await Assert(shown+".length===7&&[...document.querySelectorAll('#grid .flight button')].every(b=>b.clientHeight>=40&&b.scrollWidth<=b.clientWidth+1&&b.scrollHeight<=b.clientHeight+1)&&(()=>{const f=document.querySelector('#grid .flight').getBoundingClientRect();return [...document.querySelectorAll('#grid .flight button')].every(b=>b.getBoundingClientRect().bottom<=f.bottom)})()","seven chosen buttons fit and stay finger sized on a phone");
        await Assert("(()=>{const b=[...document.querySelectorAll('#grid>article')].map(a=>a.getBoundingClientRect());return b.every((p,i)=>b.every((q,j)=>i===j||p.right<=q.left+1||q.right<=p.left+1||p.bottom<=q.top+1||q.bottom<=p.top+1))})()","no panel covers another on a phone with seven chosen buttons");
        await Assert("!config.flightKeys&&!JSON.parse(localStorage.getItem(key)||'{}').flightKeys","the PC's choice is not saved on the phone");
        await js("flightKeys.receive(null);actions=actionsBefore;refresh()");
        await js("document.documentElement.classList.remove('remote','stacked');$('remoteLook').remove();page.vector=vectorBefore;if(vectorBefore===undefined)delete page.vector;render()");
        await Task.Delay(300);
        await Assert(label,"the ship says it opens the wheel on the PC");
        await js("editing=true;render()");
        await Assert("!document.querySelector('.shipTap text')","the label is hidden while panels are being edited");
        await js("editing=false;render()");
        await js("window.keyPosts=[];window.keyPost=host.postMessage;host.postMessage=m=>m.type==='flightKeys'?keyPosts.push(m):keyPost.call(host,m);config.flightKeys=['ping','lights'];render();render()");
        await Assert("keyPosts.length===1&&keyPosts[0].keys.join()==='ping,lights'","the PC tells devices about a new Flight choice once");
        await js("delete config.flightKeys;render()");
        await Assert("keyPosts.length===2&&keyPosts[1].keys.length===7","going back to the stock Flight controls reaches devices too");
        await js("host.postMessage=keyPost");
        foreach(var kind in new[]{"female","male"})
            foreach(var cue in new[]{"incoming","missile","pullup","terrain","hull","shields","oxygen","hit","proximity","jump","boostlow","boostout","service"})
                if(Cockpit.Phrase(cue) is not {Length:>0}||!File.Exists(Path.Combine(AppContext.BaseDirectory,"ui","voice",kind,cue+".mp3")))throw new Exception("Missing voice clip "+kind+" "+cue);
        Console.WriteLine("PASS both voices have a clip for every spoken warning");
        await js("window.voicePosts=[];window.voicePost=host.postMessage;host.postMessage=m=>m.type==='voice'?voicePosts.push(m):voicePost.call(host,m);config.voice=true;delete config.voiceKind;settingsView.open('set-warnings')");
        await Assert("$('voiceKind').value==='female'&&[...$('voiceKind').options].map(o=>o.value).join()==='female,male,windows'","Warnings offers two ship voices and the Windows voice");
        await js("voice.say('pullup')");
        await Assert("voice.sound.src.endsWith('/voice/female/pullup.mp3')&&voice.sound.currentTime>0&&!voicePosts.length","a warning plays its clip without a tap");
        await js("voice.say('incoming')");
        await Assert("voice.sound.src.endsWith('/voice/female/incoming.mp3')&&voice.sound.currentTime>0&&!voicePosts.length","a newer warning replaces the one being spoken");
        await js("$('voiceKind').value='male';$('voiceKind').onchange();voice.say('hull')");
        await Assert("config.voiceKind==='male'&&voice.sound.src.endsWith('/voice/male/hull.mp3')&&voice.sound.currentTime>0","the chosen voice is used and saved");
        await js("voice.stop()");
        await Assert("voice.sound.paused&&voicePosts.at(-1).cue==='stop'","stop silences both voices");
        await js("voicePosts.length=0;voice.say('unknown')");
        await Assert("voicePosts.length===1&&voicePosts[0].type==='voice'&&voicePosts[0].cue==='unknown'","a clip that cannot play falls back to the Windows voice");
        await js("voicePosts.length=0;voice.sound.removeAttribute('src');config.voiceKind='windows';voice.say('terrain')");
        await Assert("voicePosts.length===1&&voicePosts[0].cue==='terrain'&&!voice.sound.getAttribute('src')","the Windows voice stays available");
        await js("voicePosts.length=0;config.voiceKind='female';config.voice=false;voice.say('terrain')");
        await Assert("!voicePosts.length&&!voice.sound.getAttribute('src')","spoken warnings stay silent when switched off");
        await js("$('voiceTest').click()");
        await Assert("voice.sound.src.endsWith('/voice/female/missile.mp3')&&voice.sound.currentTime>0","a sample plays before warnings are switched on");
        await js("voice.stop();host.postMessage=voicePost;$('settings').close()");
        await Assert("!$('soundButton')","spoken warnings are made for the PC only");
        await js("""
            config=featureKept.config;page=config.pages.find(p=>p.id===featureKept.page);data=demo;$('toast').textContent='';
            flightHud.reset();save();
            """);
        if(!only)return;
        Console.WriteLine(failed==0?"FEATURES PASS":"FEATURES FAIL "+failed);
        Environment.Exit(failed==0?0:1);
    }
}

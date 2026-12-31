using System.IO;
using VectorCockpit;

// Boost alerts, the gear-aware Terrain warning, the departure reminder and the Deck screen.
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
            window.featureKept={config:structuredClone(config),page:page.id,deck:localStorage.getItem('edge-systems.deck.v1')};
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

        await Assert("config.pages.findIndex(p=>p.id==='deck')===config.pages.findIndex(p=>p.id==='controls')-1","Deck sits before Controls");
        await Assert("""
            (()=>{
              const saved=localStorage.getItem(key),old=structuredClone(config);
              old.pages=old.pages.filter(p=>p.id!=='deck');old.pages[0].name='Mine';
              localStorage.setItem(key,JSON.stringify(old));const added=readLayout();
              added.pages.find(p=>p.id==='deck').hidden=true;localStorage.setItem(key,JSON.stringify(added));const again=readLayout();
              saved===null?localStorage.removeItem(key):localStorage.setItem(key,saved);
              return added.pages.length===old.pages.length+1&&added.pages[0].name==='Mine'&&again.pages.filter(p=>p.id==='deck').length===1&&again.pages.find(p=>p.id==='deck').hidden;
            })()
            ""","a saved layout gains Deck once and can hide it");
        await js("localStorage.removeItem('edge-systems.deck.v1');data=demo;$('toast').textContent='';selectPage(config.pages.find(p=>p.id==='deck'))");
        const string starters="[...document.querySelectorAll('.favorites [data-deck]')].map(b=>b.dataset.id).join()==='lights,gear,atc,ready,doors,locks'";
        await Assert(starters+"&&!localStorage.getItem('edge-systems.deck.v1')","Deck favorites start with the common ship controls");
        await Assert("document.querySelector('[data-deck-group]').getAttribute('aria-pressed')==='true'&&document.querySelector('.deck [data-deck]').dataset.id==='lights'&&shipActions.groups().filter(g=>g.items.some(i=>i.id==='lights')).map(g=>g.key).join()==='flight'","Lights is the first control of the first Deck and wheel group");
        await js("localStorage.setItem('edge-systems.deck.v1','broken');refresh(true)");
        await Assert(starters,"damaged favorites fall back to the common controls");
        await Tap("[data-deck-pick]");
        await Tap(".deck [data-deck=ship][data-id=vtol]");
        await Assert("JSON.parse(localStorage.getItem('edge-systems.deck.v1')).ship.join()==='lights,gear,atc,ready,doors,locks,vtol'","the first pick adds to the starting favorites");
        await Tap("[data-deck-pick]");
        await js("localStorage.setItem('edge-systems.deck.v1',JSON.stringify({ship:[],emote:[]}));refresh(true)");
        await Assert("document.querySelectorAll('.deckTile').length>0&&!!document.querySelector('.favorites .empty')","favorites that were cleared by hand stay empty");
        await js("selectPage(config.pages.find(p=>p.id==='flight'));window.vectorBefore=page.vector;page.vector=false;document.head.insertAdjacentHTML('beforeend','<link id=remoteLook rel=stylesheet href=remote.css>');document.documentElement.classList.add('remote','stacked');render()");
        await Task.Delay(600);
        await Assert("(()=>{const at=k=>document.querySelector('#grid .'+k).offsetTop,b=document.querySelector('#grid .flight [data-control=lights]');return getComputedStyle($('grid')).overflowY==='auto'&&at('vehicle')<at('flight')&&at('flight')<at('drive')&&at('flight')<at('fuel')&&b.clientHeight>=40})()","an upright phone shows the ship switches right under the ship");
        await js("document.documentElement.classList.remove('remote','stacked');$('remoteLook').remove();page.vector=vectorBefore;if(vectorBefore===undefined)delete page.vector;selectPage(config.pages.find(p=>p.id==='deck'))");
        await Tap("[data-deck-group=landing]");
        await Assert("document.querySelector('[data-deck-group=landing]').getAttribute('aria-pressed')==='true'&&!$('toast').textContent","choosing a Deck group sends nothing");
        await Tap("[data-deck-group=flight]");
        await Tap(".deck [data-deck=ship][data-id=lights]");
        await Assert("data.lights==='On'&&$('toast').textContent.includes('Simulated')&&document.querySelector('.deck [data-id=lights]').classList.contains('lit')","one Deck tap runs one action and shows the state");
        await js("data=demo;$('toast').textContent='';refresh(true)");
        await Tap("[data-deck-pick]");
        await Tap(".deck [data-deck=ship][data-id=lights]");
        await Tap("[data-deck-group=landing]");
        await Tap(".deck [data-deck=ship][data-id=gear]");
        await Assert("!$('toast').textContent&&data.lights==='Off'&&[...document.querySelectorAll('.favorites [data-deck]')].map(b=>b.dataset.id).join()==='lights,gear'","picking favorites keeps their order and sends nothing");
        await Tap("[data-deck-group=emergency]");
        await Assert("document.querySelectorAll('.deck [data-deck]').length===4&&[...document.querySelectorAll('.deck [data-deck]')].every(b=>b.disabled)","Emergency actions cannot be favorites");
        await Tap("[data-deck-pick]");
        await Tap(".favorites [data-id=lights]");
        await Assert("data.lights==='On'&&$('toast').textContent.includes('Simulated')","a favorite runs its action");
        await js("data=demo;$('toast').textContent='';window.dispatchEvent(new StorageEvent('storage',{key:'edge-systems.tapLock',newValue:'yes'}));refresh(true)");
        await Tap(".favorites [data-id=lights]");
        await Assert("tapLock.on()&&data.lights==='Off'&&$('toast').textContent.includes('locked')","the tap lock covers the Deck");
        await js("window.dispatchEvent(new StorageEvent('storage',{key:'edge-systems.tapLock',newValue:'no'}));$('toast').textContent=''");
        await Assert("(()=>{const f=JSON.parse(localStorage.getItem('edge-systems.deck.v1'));return f.ship.join()==='lights,gear'})()","favorites are saved on this PC");
        await js("actions=actions.filter(a=>a!=='v_lights');refresh(true)");
        await Assert("(()=>{const b=document.querySelector('.favorites [data-id=lights]');return b.disabled&&b.textContent.includes('Unavailable')})()","an unavailable favorite stays in place and is disabled");
        await js("actions=[...demoCommands];data={...demo,context:'foot'};refresh(true)");
        await Assert("document.querySelector('[data-deck-set=emote]').getAttribute('aria-pressed')==='true'&&!!document.querySelector('.deck [data-deck=emote]')&&!!document.querySelector('.favorites .empty')","standing up switches Deck to emotes with their own favorites");
        await js("$('toast').textContent=''");
        await Tap(".deck [data-id=emote_wave]");
        await Assert("$('toast').textContent.includes('emote wave')","a Deck emote plays once");
        await Tap("[data-deck-set=ship]");
        await Assert("!document.querySelector('.deck [data-deck]')&&document.querySelector('.deck').textContent.includes('Take a seat')","ship controls explain that they need a seat");
        await js("actions=[];data=demo;refresh(true)");
        await Assert("document.querySelector('.deck').textContent.includes('Game buttons are off')&&!document.querySelector('.deck .deckTile')","Deck explains read-only mode");
        await js("actions=[...demoCommands];data=demo;refresh(true)");
        await Tap("[data-deck-group=flight]");
        await Assert("[...document.querySelectorAll('article')].every(a=>a.scrollHeight<=a.clientHeight+1&&a.scrollWidth<=a.clientWidth+1)&&document.querySelectorAll('.deckTile').length>5&&[...document.querySelectorAll('.deckTile,.deckBar button')].every(b=>b.clientHeight>=40&&b.scrollWidth<=b.clientWidth+1)","Deck panels fit and buttons are finger sized");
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
            featureKept.deck===null?localStorage.removeItem('edge-systems.deck.v1'):localStorage.setItem('edge-systems.deck.v1',featureKept.deck);
            flightHud.reset();save();
            """);
        if(!only)return;
        Console.WriteLine(failed==0?"FEATURES PASS":"FEATURES FAIL "+failed);
        Environment.Exit(failed==0?0:1);
    }
}

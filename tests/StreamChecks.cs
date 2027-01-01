using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using VectorCockpit;

internal static class StreamChecks
{
    static void Verify(bool ok,string test){
        if(!ok)throw new Exception("Stream overlay: "+test);
        Console.WriteLine("PASS stream overlay "+test);
    }
    static JsonElement Json(string text)=>JsonDocument.Parse(text).RootElement.Clone();
    internal const string Good="""
        "live":true,"ship":"Spirit","maker":"Crusader","hull":96,"shields":82,"spool":40,"aim":20,"faces":[90,80,null,60],"turn":0.25,"climb":-0.5,"surge":0.1,"thrust":1,
        "boosting":true,"standby":false,"phase":"align","speed":328,"boost":80,"tint":"#66DAFA","alert":"hit","sample":true
        """;
    static readonly string[] Allowed="live ship maker hull shields spool aim faces turn climb surge thrust boosting standby phase speed boost tint alert sample".Split(' ');
    static string[] Names(JsonElement e)=>e.EnumerateObject().Select(p=>p.Name).Order().ToArray();

    // Read from the source, so a reading added later is covered without touching this file.
    internal static string[] Readings([System.Runtime.CompilerServices.CallerFilePath] string here=""){
        var source=File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!,"..","src","Game","Telemetry.cs"));
        var body=source[source.IndexOf("object Project(")..];
        body=body[body.IndexOf("return new")..body.IndexOf("public void Dispose")];
        return System.Text.RegularExpressions.Regex.Matches(body,@"(?<![\w.])([a-z]\w*)\s*=(?![=>])").Select(m=>m.Groups[1].Value).Append("events").Distinct().ToArray();
    }

    internal static async Task Run(string profile)
    {
        var directory=Path.Combine(profile,"stream");
        var ui=Path.Combine(AppContext.BaseDirectory,"ui");
        using var web=DeviceChecks.Browser();
        using var overlay=new StreamOverlay(directory,ui,0);
        JsonElement Status()=>Json(JsonSerializer.Serialize(overlay.Status()));
        Verify(overlay.Address==null&&!Status().GetProperty("on").GetBoolean()&&Status().GetProperty("link").ValueKind==JsonValueKind.Null,"is off until switched on");
        overlay.Turn(true);
        var address=overlay.Address!;
        var link=Status().GetProperty("link").GetString()!;
        var key=link.Split('/')[3];
        Verify(address.StartsWith("127.0.0.1:")&&link=="http://"+address+"/"+key+"/"&&key.Length==32,"only this PC can reach it");
        async Task<HttpStatusCode> Get(string url,HttpMethod? method=null,string? host=null){
            using var r=new HttpRequestMessage(method??HttpMethod.Get,url);
            if(host!=null)r.Headers.Host=host;
            using var a=await web.SendAsync(r,HttpCompletionOption.ResponseHeadersRead);return a.StatusCode;
        }
        var wrong="http://"+address+"/"+new string('0',32);
        foreach(var path in new[]{"/","/events","/stream.js"})
            Verify(await Get("http://"+address+path)==HttpStatusCode.NotFound&&await Get(wrong+path)==HttpStatusCode.NotFound&&
                await Get(link+path[1..],host:"evil.test")==HttpStatusCode.MisdirectedRequest&&await Get(link+path[1..],HttpMethod.Post)==HttpStatusCode.MethodNotAllowed,
                "refuses a missing or wrong key, host or method at "+path);
        Verify(await Get(link+"cockpit.js")==HttpStatusCode.NotFound&&await Get(link+"index.html")==HttpStatusCode.NotFound&&await Get(link+"%2e%2e/GUIDE.md")==HttpStatusCode.NotFound&&
            await Get(link+"stream.json")==HttpStatusCode.NotFound,"serves nothing but the overlay's own files");

        async Task<JsonElement?> Hear(StreamReader feed,string wanted)=>await DeviceChecks.Hear(feed,wanted) is {} line?Json(line[6..]):null;
        using var answer=await web.GetAsync(link+"events",HttpCompletionOption.ResponseHeadersRead);
        using var feed=new StreamReader(await answer.Content.ReadAsStreamAsync());
        Verify(await Hear(feed,"\"live\":false") is {} idle&&Names(idle).SequenceEqual(["live"]),"starts hidden");

        // Every reading the dash can get, each holding a marker that must never come out.
        var fields=Readings();
        Verify(fields.Length>60&&fields.Contains("location")&&fields.Contains("destination")&&fields.Contains("contract"),"is checked against every reading the dash gets");
        var leak=string.Join(",",fields.Where(f=>!Allowed.Contains(f)).Select((f,i)=>$"\"{f}\":"+(i%2==0?"\"LEAKED\"":"987654")));
        overlay.Show(Json("{"+leak+","+Good+"}"));
        var all=await Hear(feed,"\"live\":true");
        Verify(all is {} shown&&Names(shown).SequenceEqual(Allowed.Order())&&!shown.GetRawText().Contains("LEAKED")&&!shown.GetRawText().Contains("987654")&&
            shown.GetProperty("ship").GetString()=="Spirit"&&shown.GetProperty("faces").GetRawText()=="[90,80,null,60]"&&shown.GetProperty("turn").GetDouble()==.25,"drops everything not on the list");

        Dictionary<string,object?> Clean(string text,bool ship=true,bool speed=true,bool alerts=true)=>StreamOverlay.Clean(Json("{\"live\":true,"+text+"}"),ship,speed,alerts);
        foreach(var bad in new[]{"\"ship\":\"<b>x\"","\"ship\":\""+new string('a',41)+"\"","\"ship\":7","\"maker\":\"LEAKED\\n\"","\"hull\":900","\"hull\":-1","\"hull\":\"96\"","\"faces\":[1,2,3]","\"faces\":[1,\"LEAKED\"]","\"faces\":[1,999]",
            "\"turn\":5","\"boosting\":\"yes\"","\"sample\":1","\"phase\":\"LEAKED\"","\"climb\":9",
            "\"alert\":\"terrain\"","\"alert\":\"pullup\"","\"tint\":\"red\"","\"tint\":\"#12345g\"","\"tint\":\"url(x)\""})
            if(Clean(bad,speed:false).Keys.Any(k=>k!="live"))throw new Exception("Stream overlay kept a bad value: "+bad);
        Verify(Clean("\"hull\":96.7,\"turn\":0.12345") is {} tidy&&(int)tidy["hull"]! ==97&&(double)tidy["turn"]! ==.12,"refuses bad allowed values and rounds the rest");
        Verify((double)Clean("\"climb\":0.43")["climb"]! ==.5&&Clean("\"speed\":1e999,\"boost\":-4") is {} odd&&!odd.ContainsKey("speed")&&odd.TryGetValue("boost",out var none)&&none==null,"rounds the climb to rough steps and keeps a missing boost as missing");
        Verify(StreamOverlay.Clean(Json("{"+Good.Replace("\"live\":true","\"live\":false")+"}"),true,true,true).Keys.SequenceEqual(["live"])&&StreamOverlay.Clean(Json("[]"),true,true,true).Keys.SequenceEqual(["live"]),"sends nothing but off while it is not live");
        var body=Good.Replace("\"live\":true,","").Trim();
        Verify(!Clean(body,alerts:false).ContainsKey("alert")&&Clean(body,ship:false).Keys.Order().SequenceEqual(new[]{"alert","boost","live","sample","speed","tint"})&&!Clean(body,speed:false).Keys.Any(k=>k is "speed" or "boost"),"sends only the chosen parts");

        Verify(await Hear(feed,"\"live\":false") is not null,"hides old readings after two seconds");
        overlay.Choose(true,false,true);
        overlay.Show(Json("{"+Good+"}"));
        Verify(await Hear(feed,"\"live\":true") is {} part&&!part.TryGetProperty("speed",out _)&&Status().GetProperty("watching").GetBoolean(),"a changed choice applies at once");
        overlay.NewLink();
        Verify(await DeviceChecks.Hear(feed,"never sent") is null&&await Get(link+"events")==HttpStatusCode.NotFound&&Status().GetProperty("link").GetString()!=link,"a new link stops the old one");
        var kept=Status().GetProperty("link").GetString()!.Split('/')[3];
        using(var again=new StreamOverlay(directory,ui,0)){
            var s=Json(JsonSerializer.Serialize(again.Status()));
            Verify(s.GetProperty("link").GetString()!.Contains(kept)&&!s.GetProperty("speed").GetBoolean()&&s.GetProperty("ship").GetBoolean(),"keeps its link and choices after a restart");
        }
        using(var clash=new StreamOverlay(Path.Combine(profile,"stream-clash"),ui,int.Parse(address.Split(':')[1]))){
            clash.Turn(true);
            Verify(clash.Address==null&&Json(JsonSerializer.Serialize(clash.Status())).GetProperty("problem").GetString()!.Contains("in use"),"says when its port is taken");
        }
        overlay.Turn(false);
        bool closed=false;
        try{await Get(link);}catch(HttpRequestException){closed=true;}
        Verify(closed&&overlay.Address==null,"stops when switched off");
    }

    // Pretend keys and a pretend clock. No real key is read or pressed.
    internal static void Cover(string profile)
    {
        var taps=new HashSet<int>();bool front=true,modified=false;long now=0;int told=0;
        int[] keys=[113];
        using var map=new StarMapCover(()=>keys,k=>taps.Remove(k),()=>front,()=>modified,()=>now);
        map.Changed+=()=>told++;
        string? Press(int key){taps.Add(key);map.Poll();return map.Showing;}
        string? Later(){now+=5000;map.Poll();return map.Showing;}
        Verify(map.Showing==null&&Press(113)=="map"&&told==1,"the star map key covers the stream at once");
        Verify(Later()=="map","the cover stays while the map is open");
        Verify(Press(113)=="map"&&Later()==null&&told==2,"closing the map clears it once the map is gone");
        Press(113);Press(113);
        Verify(Press(113)=="map"&&Later()=="map","opening again while it clears keeps it covered");
        Press(112);
        Verify(Later()=="map"&&Press(113)=="map"&&Later()=="map","stays covered when F1 leaves it unsure");
        Verify(Press(27)=="map"&&Later()==null,"Escape closes the map too");
        Press(113);Press(112);
        Verify(Press(27)=="map"&&Later()==null,"Escape also ends an unsure cover");
        Press(113);
        map.Clear();
        Verify(map.Showing==null&&Later()==null,"the clear button always works");
        Verify(Press(27)==null&&Press(112)==null,"other keys never cover the stream");
        front=false;
        Verify(Press(113)==null,"keys count only with the game in front");
        front=true;
        Verify(Later()==null,"a key pressed elsewhere is not counted later");
        modified=true;
        Verify(Press(113)==null,"a key combination is not the star map key");
        modified=false;
        map.Hold();
        Verify(map.Showing=="hold"&&Press(113)=="map"&&Press(113)!=null&&Later()=="hold","a cover put on by hand stays until it is cleared");
        map.Clear();
        map.Ask();
        Verify(map.Showing=="map","Vector's own button covers before the map opens");
        map.Answer(false);
        Verify(Press(113)=="map"&&Later()=="map","a refused button leaves it covered");
        map.Ask();
        Verify(Later()=="map","Vector's button clears only after the game accepts it");
        map.Answer(true);
        Verify(Later()==null,"and then it clears");
        keys=[];
        Verify(Press(113)==null,"no readable key means nothing is watched");

        static string Bound(string rows){
            using var file=new MemoryStream(System.Text.Encoding.UTF8.GetBytes("<ActionMaps><actionmap name='spaceship_hud'>"+rows+"</actionmap></ActionMaps>"));
            return string.Join(",",KeyHints.StarMap(file));
        }
        static string Row(string input)=>"<action name='v_starmap'><rebind input='"+input+"'/></action>";
        Verify(Bound(Row("js2_ "))=="F2"&&Bound("")=="F2"&&Bound(Row("kb1_m"))=="M"&&Bound(Row("kb1_m")+Row("kb1_f2"))=="M,F2"&&Bound(Row("kb1_lalt+m"))==""&&Bound(Row("kb1_ "))=="","finds the star map key in the game's own settings");

        // The cover reaches OBS even when no readings do, and a saved file from before it keeps it on.
        var directory=Path.Combine(profile,"stream-cover");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory,"stream.json"),"{\"On\":false,\"Key\":\""+new string('A',32)+"\",\"Ship\":true,\"Speed\":true,\"Alerts\":true}");
        keys=[113];
        using var overlay=new StreamOverlay(directory,Path.Combine(AppContext.BaseDirectory,"ui"),0,map);
        bool Is(string name)=>Json(JsonSerializer.Serialize(overlay.Status())).GetProperty(name).GetBoolean();
        Verify(Is("cover"),"the star map cover is on unless it is switched off");
        Verify(overlay.Message()=="{\"live\":false}","sends no cover by itself");
        Verify(Press(113)==null,"no key is watched while the overlay is off");
        overlay.Turn(true);
        Press(113);
        Verify(overlay.Message()=="{\"live\":false,\"cover\":\"map\"}","sends the cover without readings");
        overlay.Choose(true,true,true,false);
        Verify(!Is("cover")&&overlay.Message()=="{\"live\":false}","switching it off takes the star map cover away");
        map.Hold();
        Verify(overlay.Message().Contains("\"hold\""),"the button still covers the stream");
        map.Clear();
    }

    // Opens the real link in a browser of its own, far off screen.
    internal static async Task Page(string profile)
    {
        var directory=Path.Combine(profile,"stream-page");
        var ui=Path.Combine(AppContext.BaseDirectory,"ui");
        int port;
        using(var free=new System.Net.Sockets.TcpListener(IPAddress.Loopback,0)){free.Start();port=((IPEndPoint)free.LocalEndpoint).Port;}
        var map=new StarMapCover(()=>[],_=>false,()=>false,()=>false,()=>Environment.TickCount64);
        var overlay=new StreamOverlay(directory,ui,port,map);
        var view=new WebView2();
        var window=new System.Windows.Window{Content=view,Left=-12000,Top=-12000,Width=800,Height=450,WindowStyle=System.Windows.WindowStyle.None,ShowInTaskbar=false,ShowActivated=false,WindowStartupLocation=System.Windows.WindowStartupLocation.Manual};
        string current="";
        var feeder=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
        feeder.Tick+=(_,_)=>{if(current!="")overlay.Show(Json("{"+current+"}"));};
        try{
            overlay.Turn(true);
            window.Show();
            await view.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(userDataFolder:Path.Combine(directory,"browser")));
            view.DefaultBackgroundColor=System.Drawing.Color.Transparent;
            var web=view.CoreWebView2;
            web.IsMuted=true;
            Task Size(int w,int h)=>web.CallDevToolsProtocolMethodAsync("Emulation.setDeviceMetricsOverride","{\"width\":"+w+",\"height\":"+h+",\"deviceScaleFactor\":1,\"mobile\":false}");
            await Size(1920,1080);
            async Task Until(string condition,string test,int seconds=6){
                string got="";
                for(var end=DateTime.UtcNow.AddSeconds(seconds);DateTime.UtcNow<end;await Task.Delay(50))
                    if((got=await web.ExecuteScriptAsync(condition))=="true"){Verify(true,test);return;}
                throw new Exception("Stream overlay: "+test+" | "+got+" | "+await web.ExecuteScriptAsync("document.body?.innerText"));
            }
            string Flying(string ship="Spirit",int hull=96,int shields=82,string faces="[90,90,90,90]",string phase="",string? speed="328",string alert="",int spool=0,int aim=0)=>
                $"\"live\":true,\"ship\":\"{ship}\",\"maker\":\"Crusader\",\"hull\":{hull},\"shields\":{shields},\"faces\":{faces},\"turn\":0.4,\"climb\":0.1,\"surge\":0,\"thrust\":0.5,\"boosting\":false,\"standby\":false,\"phase\":\"{phase}\",\"spool\":{spool},\"aim\":{aim},\"speed\":{speed??"null"},\"boost\":74,\"tint\":\"#78cbff\",\"alert\":\"{alert}\"";
            async Task Picture(string name){
                if(Environment.GetEnvironmentVariable("EDGE_PICTURES") is not {Length:>0} to)return;
                var shot=Json(await web.CallDevToolsProtocolMethodAsync("Page.captureScreenshot","{\"format\":\"png\"}"));
                Directory.CreateDirectory(to);File.WriteAllBytes(Path.Combine(to,name+".png"),shot.GetProperty("data").GetBytesFromBase64());
            }
            const string on="document.body.classList.contains('live')";
            feeder.Start();
            web.Navigate(overlay.Link);
            await Until("document.readyState==='complete'&&!"+on+"&&getComputedStyle($('ship')).opacity==='0'&&getComputedStyle($('pace')).opacity==='0'","shows nothing until the player flies");
            await Until("[document.documentElement,document.body].every(e=>getComputedStyle(e).backgroundColor==='rgba(0, 0, 0, 0)'&&getComputedStyle(e).backgroundImage==='none')","the background is see-through");
            current=Flying();
            await Until(on+"&&$('name').textContent==='Spirit'&&$('maker').textContent==='Crusader'&&$('hull').textContent==='96%'&&$('shields').textContent==='82%'&&$('speed').textContent==='328'&&$('boost').textContent==='74%'&&document.querySelectorAll('.shieldArc').length===4&&document.querySelectorAll('.airframe polygon').length>50&&document.documentElement.style.getPropertyValue('--a')==='#78cbff'","shows the ship, hull, shields and speed it was sent");
            await Until("window.pose=window.pose??document.querySelector('.airframe').innerHTML,document.querySelector('.airframe').innerHTML!==pose","the ship moves");
            foreach(var (w,h) in new[]{(1920,1080),(1280,720),(2560,1440)}){
                await Size(w,h);
                await Until("(()=>{const b=['ship','pace','alert'].map(i=>$(i).getBoundingClientRect());return innerWidth==="+w+"&&b.every(r=>r.left>=0&&r.top>=0&&r.right<=innerWidth&&r.bottom<=innerHeight)&&b[0].right<b[1].left&&b[2].bottom<b[0].top&&Math.abs(b[0].width/innerWidth-.47)<.06&&[...document.querySelectorAll('b,small,span')].every(e=>e.scrollWidth<=e.clientWidth+1||getComputedStyle(e).display==='inline')})()","fits at "+w+" x "+h);
            }
            await Size(1920,1080);
            await Task.Delay(700);await Picture("flying");
            current=Flying(faces:"[90,90,90,60]",alert:"hit");
            await Until("document.querySelector('[data-face=right]').classList.contains('lossFlash')&&document.querySelectorAll('.lossFlash').length===1","a shield hit flares that side only");
            await Until("$('alert').classList.contains('on')&&$('alertText').textContent==='Taking hits'&&$('alertNote').textContent==='Shields holding'","says it is taking hits");
            await Task.Delay(350);await Picture("hit");
            await Until("!document.querySelector('.lossFlash')","the flare ends");
            await Until("!$('alert').classList.contains('on')","an alert leaves by itself",8);
            current=Flying(alert:"missile");
            await Until("$('alertText').textContent==='Missile lock'&&$('alert').classList.contains('on')","shows a missile lock");
            await Task.Delay(6500);
            await Until("$('alert').classList.contains('on')","a missile alert stays while it is current",1);
            current=Flying();
            await Until("!$('alert').classList.contains('on')","and leaves when it is over");
            current=Flying(phase:"align",spool:60,aim:30);
            await Until("!!document.querySelector('.aligning [stroke-dasharray=\"60 100\"]')&&!!document.querySelector('.aligning [stroke-dasharray=\"30 100\"]')","the jump rings fill");
            await Task.Delay(300);await Picture("aligning");
            current=Flying(phase:"travel",speed:null);
            await Until("$('alertText').textContent==='Quantum jump'&&$('alert').classList.contains('on')&&$('speed').textContent==='Jump'&&getComputedStyle(document.querySelector('.quantumLines')).display!=='none'&&!/unnamed|destination|km/i.test(document.body.innerText)","a jump shows without a place, distance or speed");
            await Task.Delay(300);await Picture("jump");
            current=Flying(ship:"Ship",faces:"[40]");
            await Until("$('name').textContent==='Ship'&&document.querySelectorAll('.shieldArc.bubble').length===1&&!/unavailable|no vehicle/i.test(document.body.innerText)","an unknown ship with one shield still looks right");
            current=Flying().Replace("\"boost\":74","\"boost\":null");
            await Until("$('boost').textContent==='—'&&$('speed').textContent==='328'&&getComputedStyle($('pace')).opacity==='1'","a ship without boost keeps its speed");
            current=Flying();await Until("$('boost').textContent==='74%'","and shows boost again");
            current=Flying(faces:"[0,0,0,0]",shields:0).Replace("\"standby\":false","\"standby\":true");
            await Until("$('shields').textContent==='0%'&&!document.querySelector('.lossFlash')&&!$('shields').className","switching shields off does not look like a hit");
            current=Flying(faces:"[]");
            await Until("!document.querySelector('.shieldArc')&&"+on,"a ship without shields works");
            overlay.Choose(true,false,false);
            current=Flying(alert:"hull");
            await Until("getComputedStyle($('pace')).opacity==='0'&&getComputedStyle($('ship')).opacity==='1'&&!$('alert').classList.contains('on')","parts that are switched off stay off");
            overlay.Choose(true,true,true);
            current=Flying();
            await Until("getComputedStyle($('pace')).opacity==='1'","and come back");
            current="\"live\":false";
            await Until("!"+on+"&&getComputedStyle($('ship')).opacity==='0'","fades out on foot");
            current=Flying();await Until(on,"returns in the seat");
            current="";
            await Until("!"+on,"hides when readings stop",4);
            const string covered="(()=>{const r=$('cover').getBoundingClientRect(),s=getComputedStyle($('cover'));return s.opacity==='1'&&s.visibility==='visible'&&r.left<=0&&r.top<=0&&r.right>=innerWidth&&r.bottom>=innerHeight&&/^rgb\\(/.test(s.backgroundColor)})()";
            const string open="getComputedStyle($('cover')).opacity==='0'";
            await Until(open,"the stream is not covered by itself");
            map.Hold();
            await Until(covered+"&&$('coverText').textContent==='Stand by'","covers the whole picture, also without readings");
            map.Clear();await Until(open,"and uncovers it");
            map.Ask();current=Flying();
            await Until(covered+"&&$('coverText').textContent==='Star map open'&&"+on,"covers the picture for the star map");
            await Task.Delay(700);await Picture("cover");
            await Until("getComputedStyle($('cover')).transitionDuration==='0s'","the cover does not fade in");
            current="";
            await Task.Delay(2600);
            await Until(covered+"&&!"+on,"stays covered when readings stop");
            map.Clear();await Until(open,"clears after that");
            map.Ask();await Until(covered,"covers again");
            current=Flying(hull:95);
            overlay.Dispose();
            await Task.Delay(2500);
            await Until(covered,"stays covered while Vector is closed");
            map.Clear();
            overlay=new StreamOverlay(directory,ui,port,map);
            await Until(on+"&&$('hull').textContent==='95%'","comes back by itself after Vector restarts",12);
            await Until(open,"and clears when it is back");
            current=Flying()+",\"sample\":true";
            await Until("getComputedStyle($('sample')).display!=='none'&&$('sample').textContent==='Sample'","marks the sample");
            await Until("!document.querySelector('audio,video,button,input,a,.shipTap,[role=button],[tabindex]')&&!/voice|remote|cockpit/.test([...document.scripts].map(s=>s.src).join())","has no sound and nothing to press");
        }finally{feeder.Stop();overlay.Dispose();view.Dispose();window.Close();}
    }
}

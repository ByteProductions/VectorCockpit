using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using VectorCockpit;

internal static class DeviceChecks
{
    internal static void Verify(bool ok,string test){
        if(!ok)throw new Exception("Device screen: "+test);
        Console.WriteLine("PASS device screen "+test);
    }
    internal static HttpClient Browser()=>new(new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(8)};
    internal static HttpRequestMessage Ask(HttpMethod method,string url,string? cookie=null,string? code=null,string? origin=null){
        var r=new HttpRequestMessage(method,url);
        if(cookie!=null)r.Headers.Add("Cookie",cookie);
        if(origin!=null)r.Headers.Add("Origin",origin);
        if(code!=null)r.Content=new StringContent("code="+code,Encoding.ASCII,"application/x-www-form-urlencoded");
        r.Headers.Add("User-Agent","Mozilla/5.0 (iPhone; CPU iPhone OS 19_0 like Mac OS X)");
        return r;
    }
    internal static async Task<string?> Pair(HttpClient web,string url,string code){
        using var answer=await web.SendAsync(Ask(HttpMethod.Post,url+"/pair",code:code,origin:url));
        return answer.StatusCode==HttpStatusCode.SeeOther?answer.Headers.GetValues("Set-Cookie").Single().Split(';')[0]:null;
    }
    // Reads the feed until the wanted text arrives. Null means the feed ended or stayed silent.
    internal static async Task<string?> Hear(StreamReader feed,string wanted){
        try{
            while(await feed.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5)) is { } line)if(line.Contains(wanted))return line;
        }catch(Exception ex) when(ex is IOException or TimeoutException){}
        return null;
    }
    static async Task<string> Raw(string address,string text){
        var at=IPEndPoint.Parse(address);
        using var client=new TcpClient();
        await client.ConnectAsync(at);
        await client.GetStream().WriteAsync(Encoding.ASCII.GetBytes(text));
        using var reader=new StreamReader(client.GetStream());
        return await reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(8))??"";
    }

    internal static async Task Run(string profile)
    {
        var directory=Path.Combine(profile,"devices");
        var ui=Path.Combine(AppContext.BaseDirectory,"ui");
        using var web=Browser();
        using var screen=new DeviceScreen(directory,ui,IPAddress.Loopback,0);
        JsonElement Status()=>JsonDocument.Parse(JsonSerializer.Serialize(screen.Status())).RootElement;
        screen.ShowCode(true);
        Verify(screen.Address==null&&!Status().GetProperty("on").GetBoolean()&&Status().GetProperty("code").ValueKind==JsonValueKind.Null,"is off until switched on");
        screen.Turn(true);
        var url="http://"+screen.Address;
        var code=Status().GetProperty("code").GetString()!;
        async Task<HttpStatusCode> Get(string path,string? cookie=null){using var r=await web.SendAsync(Ask(HttpMethod.Get,url+path,cookie));return r.StatusCode;}

        var stranger=await web.GetStringAsync(url+"/");
        Verify(stranger.Contains("Connect this device")&&!stranger.Contains("<script")&&!stranger.Contains(code)&&
            await Get("/events")==HttpStatusCode.Unauthorized&&await Get("/cockpit.js")==HttpStatusCode.Unauthorized,"shows a stranger only the code box");
        Verify((await web.GetStringAsync(url+"/pair/"+code)).Contains("cannot press ship buttons")&&await Pair(web,url,"AAAAAAAA")==null&&
            !(await web.GetStringAsync(url+"/pair/%22%3E%3Cb%3E")).Contains("<b>"),"opening the link does not connect, a wrong code is refused and nothing is echoed");
        using(var other=await web.SendAsync(Ask(HttpMethod.Post,url+"/pair",code:code,origin:"http://example.test")))
            Verify(other.StatusCode==HttpStatusCode.Forbidden,"refuses a code sent from another site");
        var cookie=await Pair(web,url,code);
        Verify(cookie is {Length:71}&&await Pair(web,url,code)==null,"connects once per code");
        var saved=File.ReadAllText(Path.Combine(directory,"devices.json"));
        Verify(saved.Contains("iPhone")&&!saved.Contains(cookie![7..],StringComparison.OrdinalIgnoreCase),"saves the device name and never its key");

        var page=await (await web.SendAsync(Ask(HttpMethod.Get,url+"/",cookie))).Content.ReadAsStringAsync();
        Verify(page.Contains("connect-src 'self'; manifest-src 'self'; base-uri")&&!page.Contains("api.star-citizen.wiki")&&page.IndexOf("remote.js")<page.IndexOf("flight.js"),"serves the dash that can reach only this PC");
        var manifest=JsonDocument.Parse(await web.GetStringAsync(url+"/app.webmanifest")).RootElement;
        bool pictures=true;
        foreach(var icon in manifest.GetProperty("icons").EnumerateArray().Select(i=>i.GetProperty("src").GetString()!).Append("/icon-180.png")){
            var bytes=await web.GetByteArrayAsync(url+icon);
            var wide=System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16));
            pictures&=bytes[1]=='P'&&icon.Contains(wide.ToString());
        }
        Verify(manifest.GetProperty("display").GetString()=="standalone"&&pictures&&page.Contains("apple-touch-icon")&&page.Contains("app.webmanifest"),"can be added to the home screen with its own icon");
        screen.ShowCode(true);
        var scan="/pair/"+Status().GetProperty("code").GetString();
        var before=await (await web.SendAsync(Ask(HttpMethod.Get,url+scan))).Content.ReadAsStringAsync();
        Verify(before.Contains("Add to Home Screen")&&!before.Contains("app.webmanifest")&&await Get(scan,cookie)==HttpStatusCode.SeeOther&&
            !(await web.GetStringAsync(url+scan)).Contains("Add to Home Screen"),"an Apple icon keeps its code link and goes straight in once connected");
        screen.ShowCode(false);
        Verify(await Get("/cockpit.js",cookie)==HttpStatusCode.OK&&await Get("/../GUIDE.md",cookie)!=HttpStatusCode.OK&&await Get("/%2e%2e/GUIDE.md",cookie)==HttpStatusCode.NotFound&&
            await Get("/index.html",cookie)==HttpStatusCode.NotFound&&await Get("/telemetry.dpapi",cookie)==HttpStatusCode.NotFound,"serves only its own page files");
        using(var clip=await web.SendAsync(Ask(HttpMethod.Get,url+"/voice/female/pullup.mp3",cookie)))
            Verify(clip.StatusCode==HttpStatusCode.OK&&clip.Content.Headers.ContentType?.MediaType=="audio/mpeg"&&(await clip.Content.ReadAsByteArrayAsync()).Length>4000,"sends voice clips to a connected device");
        Verify(await Get("/voice/male/pullup.mp3")==HttpStatusCode.Unauthorized&&await Get("/voice/other/pullup.mp3",cookie)==HttpStatusCode.NotFound&&
            (await Raw(screen.Address!,$"GET /voice/female/../../index.html HTTP/1.1\r\nHost: {screen.Address}\r\nCookie: {cookie}\r\n\r\n")).Contains("404")&&await Get("/voice/LICENSE.txt",cookie)==HttpStatusCode.NotFound,"keeps voice clips from strangers and serves nothing else beside them");
        Verify(page.Contains("media-src blob:")&&!page.Contains("media-src 'self'"),"lets a device play only clips it has loaded");
        var own=screen.Address!;
        Verify((await Raw(own,$"GET /../GUIDE.md HTTP/1.1\r\nHost: {own}\r\nCookie: {cookie}\r\n\r\n")).Contains("404")&&
            (await Raw(own,$"GET / HTTP/1.1\r\nHost: evil.test\r\nCookie: {cookie}\r\n\r\n")).Contains("421")&&
            (await Raw(own,$"GET / HTTP/1.1\r\nHost: {own}\r\nHost: {own}\r\n\r\n")).Contains("400")&&
            (await Raw(own,$"POST /pair HTTP/1.1\r\nHost: {own}\r\nContent-Length: 99999\r\n\r\n")).Contains("400"),"refuses other host names, repeated headers and large requests");
        foreach(var path in new[]{"/","/tap","/events"})
            using(var command=await web.SendAsync(Ask(HttpMethod.Post,url+path,cookie,"x",url)))
                Verify(command.StatusCode==HttpStatusCode.MethodNotAllowed,"has no command route at "+path);

        screen.Source("Live",5);
        using var answer=await web.SendAsync(Ask(HttpMethod.Get,url+"/events",cookie),HttpCompletionOption.ResponseHeadersRead);
        using var feed=new StreamReader(await answer.Content.ReadAsStreamAsync());
        Verify(await Hear(feed,"\"mode\":\"Live\"") is not null,"sends the current source first");
        screen.Publish("{\"connection\":5,\"payload\":{\"type\":\"actions\",\"actions\":[\"v_secret\"]}}",5);
        screen.Publish("{\"connection\":4,\"payload\":{\"type\":\"frame\",\"data\":{\"old\":1}}}",4);
        screen.Publish("{\"connection\":5,\"payload\":{\"type\":\"frame\",\"data\":{\"speed\":41}}}",5);
        var heard=await Hear(feed,"payload");
        Verify(heard?.Contains("\"speed\":41")==true&&!heard.Contains("v_secret"),"forwards current readings and no command list");
        Verify(Status().GetProperty("devices")[0].GetProperty("online").GetBoolean(),"lists the device as connected");
        screen.Source("Offline",6);
        Verify(await Hear(feed,"\"mode\":\"Offline\"") is not null,"passes on a lost game connection");
        screen.Remove(Status().GetProperty("devices")[0].GetProperty("id").GetString()!);
        Verify(await Hear(feed,"never sent") is null&&await Get("/events",cookie)==HttpStatusCode.Unauthorized,"removing a device ends its feed at once");

        screen.ShowCode(true);
        code=Status().GetProperty("code").GetString()!;
        for(int i=0;i<10;i++)await Pair(web,url,"ZZZZZZZ"+(i%8+2));
        Verify(await Pair(web,url,code)==null,"drops the code after ten wrong tries");
        screen.ShowCode(true);code=Status().GetProperty("code").GetString()!;screen.ShowCode(false);
        Verify(await Pair(web,url,code)==null,"accepts no code with the window closed");
        screen.ShowCode(true);
        cookie=await Pair(web,url,Status().GetProperty("code").GetString()!);
        screen.Turn(false);
        bool closed=false;
        try{await Get("/",cookie);}catch(HttpRequestException){closed=true;}
        Verify(closed&&screen.Address==null,"stops listening when switched off");
        using(var again=new DeviceScreen(directory,ui,IPAddress.Loopback,0))Verify(again.Address==null,"stays off after a restart");
        screen.Turn(true);
        using(var again=new DeviceScreen(directory,ui,IPAddress.Loopback,0)){
            using var known=await web.SendAsync(Ask(HttpMethod.Get,"http://"+again.Address+"/",cookie));
            Verify((await known.Content.ReadAsStringAsync()).Contains("remote.js"),"remembers a connected device after a restart");
        }
        Verify(DeviceScreen.NameOf("Mozilla/5.0 (Linux; Android 16; Pixel) Mobile Safari")=="Android phone"&&DeviceScreen.NameOf("<b>")=="Device","names devices from fixed words");
    }
}

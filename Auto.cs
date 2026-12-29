using System;
using System.Linq;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.Security;
using System.Net.NetworkInformation;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Reflection;
using System.Runtime.Serialization.Json;

public class Auto {
 static string[] codes={"UZ","RU","SG","PH","US","TW"};
 static string[] cities={"Узбекистан","Россия","Сингапур","Филиппины","США","Тайвань"};
 static string[] catalogs={
 "https://raw.githubusercontent.com/GeorgeXie2333/vpngate-list-mirror/main/pool/servers.json",
 "https://raw.githubusercontent.com/GeorgeXie2333/vpngate-list-mirror/main/data/vpngate.csv",
 "https://cdn.jsdelivr.net/gh/GeorgeXie2333/vpngate-list-mirror@latest/data/vpngate.csv",
 "https://www.vpngate.net/api/iphone/"};
 static string Name(int i){return "OrbitGate-"+codes[i];}
 static Window win;
 static Button B(string n){return (Button)win.FindName(n);}
 static TextBlock T(string n){return (TextBlock)win.FindName(n);}
 static Brush Color(string x){return (Brush)new BrushConverter().ConvertFromString(x);}
 static int selected=1,active=-1;
 static bool busy,loading;
 static string message="",latency="—",stamp="поиск";
 static Button[] rows=new Button[6];
 static readonly string[] Known={"RU/hlebasibiri.opengw.net:992","UZ/vpn640729344.opengw.net:1355"};
 static string[] hosts=Known;
 static string speed="";
 static bool measuring;
 static int generation;
 static string[] DirectoryFor(int i){
  var cc=codes[i];
  try{
   var req=(HttpWebRequest)WebRequest.Create("https://vpnhub.me/en/"+cc.ToLowerInvariant()+"-sstp-vpn.html");
   req.Timeout=6500;req.ReadWriteTimeout=5000;req.AllowAutoRedirect=false;
   using(var response=req.GetResponse())using(var reader=new StreamReader(response.GetResponseStream())){
    char[] buf=new char[1500000];int len=reader.ReadBlock(buf,0,buf.Length);
    var matches=Regex.Matches(new string(buf,0,len),@"data-protocol=""sstp""\s+data-supported=""1""\s+data-host=""([a-z0-9-]{2,63}\.opengw\.net)""\s+data-tcp=""([0-9]{1,5})""");
    return matches.Cast<Match>().Where(m=>ValidPort(int.Parse(m.Groups[2].Value))).Select(m=>cc+"/"+m.Groups[1].Value+":"+m.Groups[2].Value).Distinct().Take(8).ToArray();
   }
  }catch{return new string[0];}
 }
 public class Pool {public Node[] servers {get;set;}}
 public class Node {
  public string hostname {get;set;}
  public string country_code {get;set;}
  public string last_seen_at {get;set;}
  public Target[] probe_targets {get;set;}
  public Result vpn_probe {get;set;}
 }
 public class Result {public string status {get;set;}}
 public class Target {public int port {get;set;}}
 static bool ValidPort(int p){return p==443||p==992||p==995||(p>=1024&&p<=65535);}
 static bool ValidHost(string h){return h!=null&&Regex.IsMatch(h,@"\A[a-z0-9][a-z0-9-]{0,61}[a-z0-9]\z");}
 static string[] ReadPool(string data){
  using(var stream=new MemoryStream(Encoding.UTF8.GetBytes(data))){
   var pool=(Pool)new DataContractJsonSerializer(typeof(Pool)).ReadObject(stream);
   var matches=pool.servers.Where(n=>n!=null&&codes.Contains(n.country_code)&&ValidHost(n.hostname)&&n.probe_targets!=null&&n.probe_targets.Length>0&&n.probe_targets[0]!=null&&ValidPort(n.probe_targets[0].port));
   return matches.OrderByDescending(n=>n.vpn_probe!=null&&n.vpn_probe.status=="verified").ThenByDescending(n=>n.last_seen_at,StringComparer.Ordinal)
    .GroupBy(n=>n.country_code).SelectMany(g=>g.Select(n=>n.country_code+"/"+n.hostname+".opengw.net:"+n.probe_targets[0].port).Distinct().Take(12)).ToArray();
  }
 }
 static string[] Parse(string data){
  var list=new List<string>();
  if(!data.TrimStart('\uFEFF').StartsWith("*vpn_servers"))return list.ToArray();
  foreach(string line in data.Split('\n')){
   var f=line.Trim().Split(',');
   if(f.Length<15||!codes.Contains(f[6])||!ValidHost(f[0]))continue;
   try{
    string cfg=Encoding.ASCII.GetString(Convert.FromBase64String(f.Last()));
    if(!Regex.IsMatch(cfg,@"(?m)^proto[ \t]+tcp(?:-client)?\s*$"))continue;
    var m=Regex.Match(cfg,@"(?m)^remote[ \t]+([0-9.]+)[ \t]+([0-9]{1,5})\s*$");
    if(!m.Success||m.Groups[1].Value!=f[1])continue;
    int port=int.Parse(m.Groups[2].Value);
    if(!ValidPort(port))continue;
    list.Add(f[6]+"/"+f[0]+".opengw.net:"+port);
   }catch(FormatException){}
  }
  return list.Distinct().ToArray();
 }
 static string[] Fetch(string url){
  try{
   var req=(HttpWebRequest)WebRequest.Create(url);req.Timeout=8500;req.ReadWriteTimeout=6000;req.AllowAutoRedirect=false;
   using(var response=req.GetResponse())using(var reader=new StreamReader(response.GetResponseStream())){
    bool json=url.EndsWith(".json");
    var buffer=new char[json?14000000:3000000];int count=reader.ReadBlock(buffer,0,buffer.Length);
    if(count<buffer.Length){string body=new string(buffer,0,count);return json?ReadPool(body):Parse(body);}
   }
  }catch{}
  return new string[0];
 }
 static string[] Candidates(int i){return hosts.Where(h=>h.StartsWith(codes[i]+"/")).Select(h=>h.Substring(3)).ToArray();}
 static DateTime lastRefresh=DateTime.MinValue;
 static string[] MergeCatalog(string[] found,string[] previous){
  if(found.Length==0)return previous;
  // New endpoints first. Retain a small fallback per country missing from a partial feed.
  return found.Concat(previous.Where(h=>!found.Any(x=>x.StartsWith(h.Substring(0,3))))
   .GroupBy(h=>h.Substring(0,3)).SelectMany(group=>group.Take(3))).Concat(Known).Distinct().ToArray();
 }
 static async Task Update(){
  if(loading)return;
  loading=true;Draw();
  try{
   var snapshots=await Task.WhenAll(catalogs.Select(u=>Task.Run(()=>Fetch(u))));
   var found=snapshots.SelectMany(x=>x).Distinct().ToArray();
   hosts=MergeCatalog(found,hosts);
   if(found.Length>0){
    lastRefresh=DateTime.UtcNow;
    stamp=DateTime.Now.ToString("HH:mm");
   }else stamp=hosts.Length>0?"резерв":"нет данных";
  }finally{loading=false;Draw();}
 }
 static bool Check(string endpoint){
  try{
   string[] a=endpoint.Split(':');
   using(var c=new TcpClient()){
    if(!c.ConnectAsync(a[0],int.Parse(a[1])).Wait(5500))return false;
    using(var tls=new SslStream(c.GetStream()))return tls.AuthenticateAsClientAsync(a[0]).Wait(7500);
   }
  }catch{return false;}
 }
 static int Run(string tool,string args,int timeout){
  var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,tool),args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true};
  using(var p=Process.Start(info)){
   p.StandardOutput.ReadToEndAsync();p.StandardError.ReadToEndAsync();
   if(!p.WaitForExit(timeout)){try{p.Kill();}catch{}return -1;}
   return p.ExitCode;
  }
 }
 static void Profile(int i,string endpoint){
  if(!Regex.IsMatch(endpoint,@"\A[a-z0-9-]{1,63}\.opengw\.net:[0-9]{1,5}\z")||!ValidPort(int.Parse(endpoint.Split(':')[1])))throw new Exception("Неизвестный адрес.");
  string cmd="$ErrorActionPreference='Stop';$n='"+Name(i)+"';$s='"+endpoint+"';"+
   "$old=Get-VpnConnection -Name $n -ErrorAction SilentlyContinue;"+
   "if($old){if($old.ConnectionStatus -ne 'Disconnected' -or $old.TunnelType -ne 'Sstp' -or $old.ServerAddress -notmatch '^[a-z0-9-]+\\.opengw\\.net(:[0-9]+)?$'){exit 5};"+
   "Set-VpnConnection -Name $n -ServerAddress $s -AuthenticationMethod MSChapv2 -EncryptionLevel Required -SplitTunneling:$false -UseWinlogonCredential:$false -Force}"+
   "else{Add-VpnConnection -Name $n -ServerAddress $s -TunnelType Sstp -AuthenticationMethod MSChapv2 -EncryptionLevel Required -SplitTunneling:$false -Force}";
  if(Run(@"WindowsPowerShell\v1.0\powershell.exe","-NoProfile -NonInteractive -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(cmd)),20000)!=0)throw new Exception("Windows не смогла обновить профиль "+Name(i)+". Проверь параметры VPN.");
 }
 static int Current(){
  var names=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up&&n.NetworkInterfaceType==NetworkInterfaceType.Ppp).Select(n=>n.Name).ToArray();
  for(int i=0;i<6;i++)if(names.Contains(Name(i)))return i;
  return -1;
 }
 public class Exit {public string ip {get;set;}public string country {get;set;}}
 static Exit Location(){
  try{
   var req=(HttpWebRequest)WebRequest.Create("https://ipinfo.io/json");req.Timeout=7000;req.ReadWriteTimeout=5000;req.AllowAutoRedirect=false;req.Proxy=null;req.KeepAlive=false;
   using(var response=req.GetResponse())using(var stream=response.GetResponseStream()){
    var e=(Exit)new DataContractJsonSerializer(typeof(Exit)).ReadObject(stream);
    IPAddress ip;if(e!=null&&IPAddress.TryParse(e.ip,out ip)&&Regex.IsMatch(e.country??"",@"\A[A-Z]{2}\z"))return e;
   }
  }catch{}
  return new Exit();
 }
 static string Measure(){
  try{
   var req=(HttpWebRequest)WebRequest.Create("https://speed.cloudflare.com/__down?bytes=2000000");
   req.Timeout=8000;req.ReadWriteTimeout=5000;req.AllowAutoRedirect=false;req.Proxy=null;req.KeepAlive=false;
   var sw=Stopwatch.StartNew();
   using(var response=req.GetResponse())using(var stream=response.GetResponseStream()){
    int read=0,n;byte[] buf=new byte[32768];
    while(read<2000000&&sw.ElapsedMilliseconds<15000&&(n=stream.Read(buf,0,buf.Length))>0)read+=n;
    if(read>=65536)return (read<2000000?"≈ ":"")+(read*8.0/1000000/sw.Elapsed.TotalSeconds).ToString("F2")+" Мбит/с";
   }
  }catch{}
  return "замер недоступен";
 }
 static IEnumerable<string> Live(string[] pool){
  var tasks=pool.Distinct().Take(8).Select(h=>Task.Run(()=>Check(h)?h:null)).ToList();
  while(tasks.Count!=0){
   int k=Task.WaitAny(tasks.ToArray());string h=tasks[k].Result;tasks.RemoveAt(k);
   if(h!=null)yield return h;
  }
 }
 static string Dial(int i,string[] pool){
  int result=0;
  var before=Location();
  foreach(string h in Live(pool).Take(3)){
   if(Current()!=-1)throw new Exception("Сначала отключи активный туннель.");
   Profile(i,h);
   result=Run("rasdial.exe",Name(i)+" vpn vpn",75000);
   if(result==0){
    System.Threading.Thread.Sleep(800);
    var exit=Location();
#if CHECK
    Console.WriteLine("Observed "+exit.country+" interface "+Current());
#endif
    if(exit.country!=codes[i]||exit.ip==before.ip||Current()!=i){System.Threading.Thread.Sleep(1500);exit=Location();}
    if(Current()==i&&exit.country==codes[i]&&before.ip!=null&&exit.ip!=before.ip)return "IP изменился · "+cities[i]+" · "+h;
    if(Run("rasdial.exe",Name(i)+" /disconnect",15000)!=0)throw new Exception("Проверь активный туннель в настройках Windows.");
    result=-2;continue;
   }
   if(result==-1){Run("rasdial.exe",Name(i)+" /disconnect",10000);break;}
  }
  if(result==0)throw new Exception("Серверы не ответили или не прошли проверку TLS. Попробуй позже.");
  if(result==-2)throw new Exception("Страну выхода подтвердить не удалось. Туннель отключён.");
  throw new Exception("Windows не подключилась. Код SSTP "+result+". Попробуй позже.");
 }
 static void Draw(){
  bool on=active>=0;
  for(int i=0;i<6;i++){
   rows[i].Content=codes[i]+"     "+cities[i]+(active==i?"   ●":hosts.Length>0?"   ·  "+Candidates(i).Length:"");
   rows[i].Background=Color(i==selected?"#5842BF":"Transparent");rows[i].IsEnabled=!busy;
  }
  T("Engine").Text=loading?"Обновление списка…":"VPN Gate   /   "+stamp;
  T("City").Text=cities[selected]+"   ·   SSTP";
  T("Note").Text="VPN Gate ведёт журналы. "+(selected==3||selected==5?"Город может отличаться. ":"")+"При обрыве VPN трафик может пойти напрямую.";
  T("State").Text=busy?"Подожди…":on?"Подключено":"VPN отключён";
  T("Detail").Text=message!=""?message:on?cities[active]+"  ·  VPN продолжит работать после закрытия окна.":loading?"Ищу серверы VPN Gate…":hosts.Length==0?"Каталог недоступен. Повтори поиск.":Candidates(selected).Length==0?"Серверов в этой стране пока нет. Обнови список позже.":"Orbit проверит доступность серверов, а после подключения сверит IP и страну через IPinfo.";
  B("Connect").Content=on?"Отключить · "+codes[active]:"Подключить";
  B("Connect").IsEnabled=!busy&&(!loading||on);
  B("Source").IsEnabled=!busy&&!loading;
  B("Import").IsEnabled=!busy&&!on;
  T("Ping").Text="Пинг до 1.1.1.1    "+latency+(speed==""?"":"     ·     "+speed);
  B("Remove").Content=measuring?"Замер…":"Измерить скорость";
  B("Remove").IsEnabled=!busy&&!measuring;
  ((System.Windows.Shapes.Ellipse)win.FindName("Disc")).Fill=Color(on?"#B6F2DF":"#E5E0FF");
  ((System.Windows.Shapes.Path)win.FindName("Power")).Stroke=Color(on?"#00785B":"#5842BF");
  Shell.Render(win,rows);
 }
 static async void Connect(){
  if(busy)return;
  int i=selected;busy=true;generation++;speed="";message="";Draw();
  try{
   active=Current();
   if(active>=0){
    message="Отключаю VPN…";Draw();
    int a=active;
    if(await Task.Run(()=>Run("rasdial.exe",Name(a)+" /disconnect",15000))!=0)throw new Exception("Проверь подключение в параметрах Windows.");
   }else{
    if(DateTime.UtcNow-lastRefresh>=TimeSpan.FromMinutes(1))await Update();
    if(Candidates(i).Length==0||!Known.Any(x=>x.StartsWith(codes[i]+"/")))hosts=(await Task.Run(()=>DirectoryFor(i))).Take(3).Concat(hosts).Distinct().ToArray();
    var pool=Candidates(i);
    if(pool.Length==0){message=hosts.Length==0?"Не удалось получить серверы.":"Нет серверов в этой стране. Другая страна не выбрана.";return;}
    message="Проверяю TLS и подключаюсь через Windows…";Draw();
    message=await Task.Run(()=>Dial(i,pool));return;
   }
   message="";await Task.Delay(800);
  }catch(Exception e){message=e.Message;}
  finally{busy=false;active=Current();latency="—";Draw();}
 }
 static async void Tick(){
  if(busy)return;
  int a=Current();
  if(active!=a){generation++;speed="";message=a<0?"Соединение прервано. Интернет может идти напрямую.":"";active=a;latency="—";}
  Draw();
  if(a>=0)try{using(var ping=new Ping()){var r=await ping.SendPingAsync("1.1.1.1",1800);if(!busy&&active==a)latency=r.Status==IPStatus.Success?r.RoundtripTime+" мс":"—";}}catch{}
  Draw();
 }
 static void Init(){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))win=(Window)XamlReader.Load(stream);
  Shell.Attach(win,Draw,true);
  for(int i=0;i<6;i++){
   int index=i;
   var b=new Button{Foreground=Brushes.White,HorizontalContentAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,2,0,2),Height=46};
   b.Click+=(s,e)=>{selected=index;message="";Draw();};rows[i]=b;((StackPanel)win.FindName("Regions")).Children.Add(b);
  }
  B("Remove").Foreground=Color("#4B37AF");
  B("Remove").Click+=async(s,e)=>{
   int token=generation;measuring=true;Draw();
   try{string sample=await Task.Run(()=>Measure());if(token==generation&&active==Current())speed=sample;}
   finally{measuring=false;Draw();}
  };
  B("Source").Click+=async(s,e)=>{message="";await Update();};
  B("Install").Click+=(s,e)=>Process.Start("ms-settings:network-vpn");
  B("Guide").Click+=(s,e)=>Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Shell.Guide));
  B("Import").Click+=(s,e)=>Process.Start(new ProcessStartInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"OrbitWireGuard.exe")){UseShellExecute=true});
  B("Connect").Click+=(s,e)=>Connect();win.Closing+=(s,e)=>{e.Cancel=busy;};Draw();
 }
 [STAThread] static int Main(string[] args){
  try{
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
#if CHECK
   if(args.Contains("--smoke")){
    if(Current()!=-1)return 6;
    int index=args.Length>1?Array.IndexOf(codes,args[1]):1;
    if(index<0)return 5;
    try{
     var r=Fetch(catalogs[0]);Console.WriteLine("Servers "+r.Length);
     hosts=Known.Concat(DirectoryFor(index).Take(3)).Concat(r).Distinct().ToArray();
     Console.WriteLine(codes[index]+" candidates "+Candidates(index).Length);
     Console.WriteLine(Dial(index,Candidates(index)));Console.WriteLine(Measure());
     return Current()==index?0:8;
    }finally{if(Current()==index)Run("rasdial.exe",Name(index)+" /disconnect",15000);}
   }
#endif
   #if CHECK
   if(args.Contains("--catalog")){
    hosts=Task.WhenAll(catalogs.Select(u=>Task.Run(()=>Fetch(u)))).Result.SelectMany(h=>h).Distinct().ToArray();
    for(int i=0;i<6;i++){var h=Candidates(i);Console.WriteLine(codes[i]+" "+h.Length);}
    return hosts.Length>0?0:3;
   }
   #endif
   var app=new Application();Init();
   if(args.Contains("--test")){
    var merged=MergeCatalog(new[]{"RU/new.opengw.net:443"},new[]{"RU/old.opengw.net:443","US/old.opengw.net:443"});
    if(merged[0]!="RU/new.opengw.net:443"||!merged.Contains("US/old.opengw.net:443")||merged.Contains("RU/old.opengw.net:443")||MergeCatalog(new string[0],merged)!=merged)return 9;
    string line="vpn123,1.2.3.4,0,0,0,USA,US,0,0,0,0,0,0,0,"+Convert.ToBase64String(Encoding.ASCII.GetBytes("proto tcp\r\nremote 1.2.3.4 1443\r\n"));
    var parsed=Parse("*vpn_servers\n"+line+"\n"+line.Replace("vpn123","bad;host")+"\n"+line.Replace(",US,",",JP,")+"\n"+line);
    if(parsed.Length!=1||parsed[0]!="US/vpn123.opengw.net:1443")return 2;
    if(ReadPool(@"{""servers"":[{""hostname"":""node"",""country_code"":""RU"",""probe_targets"":[{""port"":992}]}]}").Length!=1)return 4;loading=true;Draw();var surface=(Grid)win.Content;win.Content=null;surface.Background=win.Background;surface.Resources=win.Resources;surface.Measure(new Size(914,642));surface.Arrange(new Rect(0,0,914,642));surface.UpdateLayout();
    var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(914,642,96,96,PixelFormats.Pbgra32);bmp.Render(surface);
    var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));using(var f=File.Create("preview.png"))enc.Save(f);return 0;
   }
   app.DispatcherUnhandledException+=(s,e)=>{MessageBox.Show(Shell.Translate(e.Exception.Message),"Orbit VPN");e.Handled=true;};
   var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(6)};timer.Tick+=(s,e)=>Tick();timer.Start();
   var refresh=new DispatcherTimer{Interval=TimeSpan.FromMinutes(15)};refresh.Tick+=async(s,e)=>{if(!busy&&!loading)await Update();};refresh.Start();
   win.Loaded+=async(s,e)=>{Tick();await Update();};return app.Run(win);
  }catch(Exception e){if(args.Length>0)Console.Error.WriteLine(e);else MessageBox.Show(Shell.Translate(e.Message),"Orbit VPN");return 1;}
 }
}






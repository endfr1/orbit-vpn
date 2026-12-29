using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.ServiceProcess;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Reflection;
using Microsoft.Win32;

class Orbit {
 static string[] codes={"UZ","RU","SG","PH","US","TW"};
 static string[] cities={"Узбекистан","Россия","Сингапур","Манила","США","Тайбэй"};
 static string[] urls={"","russia","singapore","philippines","united-states",""};
 static string[] hints={"Для Windows нужен свой .conf. На iPhone проверь Узбекистан в VPN.lat.","Выбери Moscow с пометкой FREE.","У бесплатных профилей короткий срок действия.","Проверь поле Location — нужна Manila, например Philippines 8.","Выбери доступный сервер United States с пометкой FREE.","Для Windows нужен свой .conf. На iPhone есть Тайвань, город не подтверждён."};
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WireGuard");
 static string exe=Path.Combine(root,"wireguard.exe"),wg=Path.Combine(root,"wg.exe");
 static string Name(int i){return "Orbit-"+codes[i];}
 static string PathFor(int i){return Path.Combine(root,"Data","Configurations",Name(i)+".conf");}
 static bool Has(int i){return File.Exists(PathFor(i)+".dpapi");}
 static bool Ready(){return File.Exists(exe)&&File.Exists(wg);}
 static Window win;
 static Button B(string n){return (Button)win.FindName(n);}
 static TextBlock T(string n){return (TextBlock)win.FindName(n);}
 static Brush Color(string x){return (Brush)new BrushConverter().ConvertFromString(x);}
 static int selected=1,active=-1;
 static bool busy,testing,connected;
 static string latency="—";
 static int generation;
 static Button[] rows=new Button[6];
 static void Open(string url){Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
 static string Run(string file,string args){
  var info=new ProcessStartInfo(file,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=root};
  using(var p=Process.Start(info)){
   var read=p.StandardOutput.ReadToEndAsync();var err=p.StandardError.ReadToEndAsync();
   if(!p.WaitForExit(20000))throw new Exception("Windows не ответила вовремя. Проверь состояние WireGuard.");
   if(p.ExitCode!=0)throw new Exception("WireGuard отклонил команду. Проверь профиль и журнал WireGuard.");
   err.Wait();return read.Result;
  }
 }
 static ServiceControllerStatus? Status(string name){
  using(var s=new ServiceController(name)){
   try{return s.Status;}catch(InvalidOperationException e){
    var cause=e.InnerException as System.ComponentModel.Win32Exception;
    if(cause!=null && cause.NativeErrorCode==1060)return null;
    throw;
   }
  }
 }
 static string Tunnel(int i){return "WireGuardTunnel$"+Name(i);}
 static int Current(){
  if(Ready())for(int i=0;i<6;i++)if(Status(Tunnel(i))!=null)return i;
  return -1;
 }
 static void Validate(string cfg){
  string section="";bool priv=false,pub=false,ep=false,route=false;
  foreach(string line in cfg.Split('\n')){
   var s=line.Split('#')[0].Trim().ToLowerInvariant();
   if(s.Length==0)continue;
   if(s=="[interface]"&&section==""){section="i";continue;}
   if(s=="[peer]"&&section=="i"){section="p";continue;}
   var kv=s.Split(new[]{'='},2);
   if(kv.Length!=2||kv[1].Trim()==""||section=="")throw new Exception("Нужен стандартный профиль WireGuard с одним сервером.");
   string k=kv[0].Trim(),v=kv[1].Trim();
   string keys=section=="i"?"privatekey address dns listenport mtu":"publickey presharedkey allowedips endpoint persistentkeepalive";
   if(!keys.Split(' ').Contains(k))throw new Exception("Недопустимый параметр в .conf. Команды и скрипты запрещены.");
   if(k=="privatekey"||k=="publickey"||k=="presharedkey"){
    if(Convert.FromBase64String(v.Length==44?kv[1].Trim():"").Length!=32)throw new Exception("Ошибка ключа WireGuard.");
   }
   priv|=k=="privatekey";pub|=k=="publickey";ep|=k=="endpoint";
   route|=k=="allowedips"&&v.Split(',').Any(x=>x.Trim()=="0.0.0.0/0");
  }
  if(!(priv&&pub&&ep&&route))throw new Exception("Требуется профиль с ключами, Endpoint и маршрутом 0.0.0.0/0.");
 }
 static void Import(int i,string file){
  if(new FileInfo(file).Length>65536)throw new Exception("Слишком большой файл.");
  string cfg=File.ReadAllText(file,new UTF8Encoding(false,true));Validate(cfg);
  if(Status("WireGuardManager")!=ServiceControllerStatus.Running)Run(exe,"/installmanagerservice");
  string dest=PathFor(i);
  for(int j=0;j<50&&!Directory.Exists(Path.GetDirectoryName(dest));j++)Thread.Sleep(100);
  if(Has(i)||File.Exists(dest))throw new Exception("Профиль уже существует. Сначала удали старый.");
  using(var f=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
   try{var bytes=Encoding.UTF8.GetBytes(cfg);f.Write(bytes,0,bytes.Length);}
   catch{f.SetLength(0);throw;}
  }
  for(int j=0;j<100;j++){
   if(Has(i)&&!File.Exists(dest))return;
   Thread.Sleep(100);
  }
  File.Delete(dest);
  if(!Has(i))throw new Exception("WireGuard не сохранил профиль. Проверь формат .conf и службу WireGuardManager.");
 }
 static void Draw(){
  bool ready=Ready(),has=Has(selected),on=active>=0;
  for(int i=0;i<6;i++){
   rows[i].Content=codes[i]+"     "+cities[i]+(active==i?"   ●":Has(i)?"   ✓":"");
   rows[i].Background=Color(i==selected?"#5842BF":"Transparent");
  }
  T("Engine").Text=ready?"WireGuard установлен":"Нет WireGuard";
  T("City").Text=cities[selected]+(has?"  ·  профиль добавлен":"");
  T("Note").Text=has?"Для замены отключи туннель и удали профиль. Исходный файл останется у тебя.":hints[selected]+(urls[selected]==""?"":" Создай временный профиль и скачай .conf.");
  B("Source").Content=urls[selected]==""?"Варианты для iPhone ↗":"Получить профиль ↗";
  B("Import").IsEnabled=ready&&!has;
  B("Remove").Visibility=has&&active!=selected?Visibility.Visible:Visibility.Collapsed;
  T("State").Text=on?(connected?"Сервер ответил":"Нет подтверждения"):"VPN отключён";
  T("Detail").Text=on?cities[active]+(connected?"  ·  Недавний обмен ключами. При закрытии VPN останется включён.":"  ·  Проверь сеть и срок профиля. Служба туннеля установлена.") :
   !ready?"Установи WireGuard для Windows.":has?"Выбрано подключение — "+cities[selected]:"Выбери локацию слева и импортируй профиль WireGuard (.conf).";
  B("Connect").Content=on?"Отключить · "+codes[active]:!ready?"Скачать WireGuard":has?"Подключить":"Добавить профиль";
  T("Ping").Text="Пинг до 1.1.1.1    "+latency;
  ((System.Windows.Shapes.Ellipse)win.FindName("Disc")).Fill=Color(connected?"#B6F2DF":on?"#FFE5AE":"#E5E0FF");
  ((System.Windows.Shapes.Path)win.FindName("Power")).Stroke=Color(connected?"#00785B":on?"#926310":"#5842BF");
  Shell.Render(win,rows);
 }
 static async void Refresh(){
  if(busy||testing)return;
  testing=true;
  try{
   int i=Current();
   if(active!=i){active=i;connected=false;latency="—";}
   Draw();if(i<0)return;
   int token=generation;
   var result=await Task.Run(()=>{
    string ms="—";bool ok=false;
    if(Status(Tunnel(i))==ServiceControllerStatus.Running){
     try{using(var p=new Ping()){var r=p.Send("1.1.1.1",1400);if(r.Status==IPStatus.Success)ms=r.RoundtripTime+" мс";}}catch(PingException){}
     string data=Run(wg,"show "+Name(i)+" latest-handshakes");
     long stamp;
     if(long.TryParse(data.Trim().Split('\t').Last(),out stamp)){
      double age=(DateTime.UtcNow-new DateTime(1970,1,1)).TotalSeconds-stamp;ok=age>=0&&age<180;
     }
    }
    return Tuple.Create(ok,ms);
   });
   if(token==generation){connected=result.Item1;latency=result.Item2;Draw();}
  }catch{connected=false;latency="—";Draw();T("State").Text=Shell.Translate("Статус неизвестен");T("Detail").Text=Shell.Translate("Проверь службу в WireGuard.");}
  finally{testing=false;}
 }
 static async void Work(Action task){
  if(busy)return;busy=true;generation++;win.IsEnabled=false;
  T("State").Text=Shell.Translate("Обработка…");
  try{await Task.Run(task);}
  catch(Exception e){MessageBox.Show(win,Shell.Translate(e.Message),"Orbit VPN");}
  finally{win.IsEnabled=true;busy=false;Refresh();}
 }
 static void Pick(){
  var d=new OpenFileDialog{Filter="WireGuard (*.conf)|*.conf",Multiselect=false};
  int i=selected;if(d.ShowDialog(win)==true)Work(()=>Import(i,d.FileName));
 }
 static void Init(){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))win=(Window)XamlReader.Load(stream);
  Shell.Attach(win,Draw,false);
  for(int i=0;i<6;i++){
   int index=i;
   var b=new Button{Foreground=Brushes.White,HorizontalContentAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,2,0,2),Height=46};
   b.Click+=(s,e)=>{selected=index;Draw();};
   rows[i]=b;((StackPanel)win.FindName("Regions")).Children.Add(b);
  }
  string install="https://www.wireguard.com/install/";
  B("Install").Click+=(s,e)=>Open(install);
  B("Guide").Click+=(s,e)=>Open(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Shell.Guide));
  B("Source").Click+=(s,e)=>Open(urls[selected]==""?"https://vpn.lat/"+(selected==0?"uzbekistan":"taiwan")+"-vpn":"https://www.vpnjantit.com/free-wireguard-"+urls[selected]);
  B("Import").Click+=(s,e)=>Pick();
  B("Remove").Click+=(s,e)=>{
   int i=selected;
   if(MessageBox.Show(win,Shell.Translate("Удалить "+Name(i)+" из WireGuard на этом компьютере?"),"Orbit VPN",MessageBoxButton.YesNo)==MessageBoxResult.Yes)
    Work(()=>{if(Status(Tunnel(i))==null)File.Delete(PathFor(i)+".dpapi");});
  };
  B("Connect").Click+=(s,e)=>{
   int i=selected,a=active;
   if(a>=0)Work(()=>Run(exe,"/uninstalltunnelservice "+Name(a)));
   else if(!Ready())Open(install);
   else if(!Has(i))Pick();
   else Work(()=>{if(Current()==-1)Run(exe,"/installtunnelservice \""+PathFor(i)+".dpapi\"");});
  };
  win.Closing+=(s,e)=>{e.Cancel=busy;};
  Draw();
 }
 [STAThread] static int Main(string[] args){
  try{
   var app=new Application();
   if(args.Contains("--test")){
    Init();var surface=(Grid)win.Content;win.Content=null;surface.Background=win.Background;surface.Resources=win.Resources;surface.Measure(new Size(914,642));surface.Arrange(new Rect(0,0,914,642));surface.UpdateLayout();
    var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(914,642,96,96,PixelFormats.Pbgra32);
    bmp.Render(surface);
    var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();
    enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
    using(var f=File.Create("preview.png"))enc.Save(f);
    string key=Convert.ToBase64String(new byte[32]);
    string sample="[Interface]\nPrivateKey="+key+"\n[Peer]\nPublicKey="+key+"\nEndpoint=example.com:51820\nAllowedIPs=0.0.0.0/0, ::/0";
    Validate(sample);
    foreach(string bad in new[]{sample+"\nPostUp=bad",sample.Replace("0.0.0.0/0","10.0.0.0/8"),"invalid"}){
     try{Validate(bad);return 2;}catch{}
    }
    return 0;
   }
   app.DispatcherUnhandledException+=(s,e)=>{MessageBox.Show(Shell.Translate(e.Exception.Message),"Orbit VPN");e.Handled=true;};
   Init();var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(6)};
   timer.Tick+=(s,e)=>Refresh();timer.Start();win.Loaded+=(s,e)=>Refresh();return app.Run(win);
  }catch(Exception e){if(args.Contains("--test"))Console.Error.WriteLine(e);else MessageBox.Show(Shell.Translate(e.Message),"Orbit VPN");return 1;}
 }
}



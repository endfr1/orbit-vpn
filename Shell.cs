using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shell;
using System.Windows.Automation;
using System.Collections.Generic;

static class Shell {
    static readonly string preference = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitVPN","language.txt");
    public static bool English;
    public static string Guide { get { return English ? "VPN-en.html" : "VPN.html"; } }

    static readonly Dictionary<string,string> Messages = new Dictionary<string,string> {
        {"Узбекистан","Uzbekistan"},
        {"Россия","Russia"},
        {"Сингапур","Singapore"},
        {"Филиппины","Philippines"},
        {"США","United States"},
        {"Тайвань","Taiwan"},
        {"поиск","searching"},
        {"резерв","backup"},
        {"нет данных","no data"},
        {"Неизвестный адрес.","Unknown address."},
        {"Windows не смогла обновить профиль ","Windows could not update the profile "},
        {". Проверь параметры VPN.",". Check your VPN settings."},
        {" Мбит/с"," Mbps"},
        {"замер недоступен","speed unavailable"},
        {"Сначала отключи активный туннель.","Disconnect the active tunnel first."},
        {"IP изменился · ","IP changed · "},
        {"Проверь активный туннель в настройках Windows.","Check the active tunnel in Windows settings."},
        {"Серверы не ответили или не прошли проверку TLS. Попробуй позже.","No server responded with a valid TLS connection. Try again later."},
        {"Страну выхода подтвердить не удалось. Туннель отключён.","Could not verify the exit country. Tunnel disconnected."},
        {"Windows не подключилась. Код SSTP ","Windows could not connect. SSTP code "},
        {". Попробуй позже.",". Try again later."},
        {"Обновление списка…","Refreshing…"},
        {"VPN Gate ведёт журналы. ","VPN Gate keeps logs. "},
        {"Город может отличаться. ","The city may vary. "},
        {"При обрыве VPN трафик может пойти напрямую.","If the VPN drops, traffic may leave directly."},
        {"Подожди…","Please wait…"},
        {"Подключено","Connected"},
        {"VPN отключён","VPN disconnected"},
        {"  ·  VPN продолжит работать после закрытия окна.","  ·  The VPN stays connected when you close this window."},
        {"Ищу серверы VPN Gate…","Looking for VPN Gate servers…"},
        {"Каталог недоступен. Повтори поиск.","Catalog unavailable. Try again."},
        {"Серверов в этой стране пока нет. Обнови список позже.","No servers here yet. Refresh the list later."},
        {"Orbit проверит доступность серверов, а после подключения сверит IP и страну через IPinfo.","Orbit checks the servers, then verifies your IP and country with IPinfo."},
        {"Отключить · ","Disconnect · "},
        {"Подключить","Connect"},
        {"Пинг до 1.1.1.1    ","Ping to 1.1.1.1    "},
        {"Замер…","Measuring…"},
        {"Измерить скорость","Test speed"},
        {"Отключаю VPN…","Disconnecting…"},
        {"Проверь подключение в параметрах Windows.","Check your connection in Windows settings."},
        {"Не удалось получить серверы.","Could not load servers."},
        {"Нет серверов в этой стране. Другая страна не выбрана.","No servers in this country. Orbit kept your selection."},
        {"Проверяю TLS и подключаюсь через Windows…","Checking TLS and connecting through Windows…"},
        {"Соединение прервано. Интернет может идти напрямую.","Connection lost. Traffic may leave directly."},
        {" мс"," ms"},
        {"Обновить список","Refresh list"},
        {"VPN в Windows  ↗","Windows VPN  ↗"},
        {"WireGuard вручную","Manual WireGuard"},
        {"Манила","Manila"},
        {"Тайбэй","Taipei"},
        {"Для Windows нужен свой .conf. На iPhone проверь Узбекистан в VPN.lat.","Import your own .conf on Windows. On iPhone, check VPN.lat for Uzbekistan."},
        {"Выбери Moscow с пометкой FREE.","Look for Moscow marked FREE."},
        {"У бесплатных профилей короткий срок действия.","Free profiles expire quickly."},
        {"Проверь поле Location — нужна Manila, например Philippines 8.","Check Location for Manila, e.g. Philippines 8."},
        {"Выбери доступный сервер United States с пометкой FREE.","Choose an available United States server marked FREE."},
        {"Для Windows нужен свой .conf. На iPhone есть Тайвань, город не подтверждён.","Import your own .conf on Windows. VPN.lat lists Taiwan, but the city may vary."},
        {"Windows не ответила вовремя. Проверь состояние WireGuard.","Windows timed out. Check WireGuard."},
        {"WireGuard отклонил команду. Проверь профиль и журнал WireGuard.","WireGuard rejected the command. Check your profile and WireGuard log."},
        {"Нужен стандартный профиль WireGuard с одним сервером.","Choose a standard WireGuard profile with one peer."},
        {"Недопустимый параметр в .conf. Команды и скрипты запрещены.","Unsupported .conf option. Scripts and commands are not allowed."},
        {"Ошибка ключа WireGuard.","Invalid WireGuard key."},
        {"Требуется профиль с ключами, Endpoint и маршрутом 0.0.0.0/0.","Include keys, an Endpoint and a 0.0.0.0/0 route."},
        {"Слишком большой файл.","File too large."},
        {"Профиль уже существует. Сначала удали старый.","Profile already exists. Remove it first."},
        {"WireGuard не сохранил профиль. Проверь формат .conf и службу WireGuardManager.","WireGuard could not save the profile. Check its format and the WireGuardManager service."},
        {"WireGuard установлен","WireGuard installed"},
        {"Нет WireGuard","WireGuard missing"},
        {"  ·  профиль добавлен","  ·  profile added"},
        {"Для замены отключи туннель и удали профиль. Исходный файл останется у тебя.","To replace this profile, disconnect the tunnel and remove the profile. Your original file stays intact."},
        {" Создай временный профиль и скачай .conf."," Create a temporary profile and download the .conf file."},
        {"Варианты для iPhone ↗","iPhone options ↗"},
        {"Получить профиль ↗","Get profile ↗"},
        {"Сервер ответил","Server responded"},
        {"Нет подтверждения","Unconfirmed"},
        {"  ·  Недавний обмен ключами. При закрытии VPN останется включён.","  ·  Recent handshake. Closing Orbit leaves the VPN connected."},
        {"  ·  Проверь сеть и срок профиля. Служба туннеля установлена.","  ·  Check your network and profile expiry. The tunnel service is installed."},
        {"Установи WireGuard для Windows.","Install WireGuard for Windows."},
        {"Выбрано подключение — ","Selected location · "},
        {"Выбери локацию слева и импортируй профиль WireGuard (.conf).","Choose a location and import a WireGuard profile (.conf)."},
        {"Скачать WireGuard","Get WireGuard"},
        {"Добавить профиль","Add profile"},
        {"Статус неизвестен","Status unknown"},
        {"Проверь службу в WireGuard.","Check the WireGuard service."},
        {"Обработка…","Working…"},
        {"Удалить ","Remove "},
        {" из WireGuard на этом компьютере?"," from WireGuard on this computer?"},
        {"Импорт .conf","Import .conf"},
        {"Удалить профиль","Remove profile"},
        {"Скачать WireGuard  ↗","Get WireGuard  ↗"}
    };
    static readonly string[] Parts=Messages.Keys.OrderByDescending(x=>x.Length).ToArray();
    public static string Translate(string value) {
        if(!English || String.IsNullOrEmpty(value))return value;
        string direct;
        if(Messages.TryGetValue(value,out direct))return direct;
        // Composite labels may include a city, status and numeric values.
        foreach(string key in Parts) value=value.Replace(key,Messages[key]);
        return value;
    }

    public static void Render(Window w,Button[] rows) {
        if(!English)return;
        foreach(var row in rows)row.Content=Translate(row.Content as string);
        foreach(string name in new[]{"State","Engine","Detail","City","Note","Ping"}) {
            var label=(TextBlock)w.FindName(name);
            label.Text=Translate(label.Text);
        }
        foreach(string name in new[]{"Connect","Source","Remove","Install","Import"}) {
            var button=(Button)w.FindName(name);
            button.Content=Translate(button.Content as string);
        }
    }
    public static void Attach(Window w,Action draw,bool auto) {
        bool test=Environment.GetCommandLineArgs().Contains("--test");
        English=test ? Environment.GetCommandLineArgs().Contains("--en") :
            System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="ru";
        if(!test && File.Exists(preference)) {
            try {English=File.ReadAllText(preference)=="en";} catch(IOException){} catch(UnauthorizedAccessException){}
        }
        WindowChrome.SetWindowChrome(w,new WindowChrome {
            CaptionHeight=57, ResizeBorderThickness=new Thickness(6),
            GlassFrameThickness=new Thickness(0), CornerRadius=new CornerRadius(0),
            UseAeroCaptionButtons=false
        });
        Func<string,Button> button=n=>(Button)w.FindName(n);
        foreach(string name in new[]{"Minimize","Maximize","Dismiss","Language"})
            WindowChrome.SetIsHitTestVisibleInChrome(button(name),true);
        button("Minimize").Click+=(s,e)=>w.WindowState=WindowState.Minimized;
        button("Maximize").Click+=(s,e)=>w.WindowState=w.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
        button("Dismiss").Click+=(s,e)=>w.Close();
        Action title=()=>{
            bool full=w.WindowState==WindowState.Maximized;
            button("Maximize").Content=full?"\uE923":"\uE922";
            foreach(string name in new[]{"Minimize","Maximize","Dismiss","Language"}) {
                string label=name=="Minimize"?(English?"Minimize":"Свернуть"):
                    name=="Dismiss"?(English?"Close":"Закрыть"):
                    name=="Language"?(English?"Русский":"English"):
                    full?(English?"Restore":"Восстановить"):(English?"Maximize":"Развернуть");
                button(name).ToolTip=label;
                AutomationProperties.SetName(button(name),label);
            }
        };
        w.StateChanged+=(s,e)=>{
            ((Grid)w.Content).Margin=w.WindowState==WindowState.Maximized?SystemParameters.WindowResizeBorderThickness:new Thickness(0);
            title();
        };
        Action labels=()=>{
            title();
            button("Language").Content=English?"RU":"EN";
            ((TextBlock)w.FindName("Locations")).Text=English?"LOCATIONS":"ЛОКАЦИИ";
            ((TextBlock)w.FindName("Heading")).Text=English?"Connection":"Подключение";
            button("Guide").Content=English?"iPhone setup  ↗":"Настройка iPhone  ↗";
            button("Install").Content=auto?"VPN в Windows  ↗":"Скачать WireGuard  ↗";
            button("Import").Content=auto?"WireGuard вручную":"Импорт .conf";
            if(auto) button("Source").Content="Обновить список";
            else button("Remove").Content="Удалить профиль";
        };
        button("Language").Click+=(s,e)=>{
            English=!English;
            labels();draw();
            if(!test)try{
                Directory.CreateDirectory(Path.GetDirectoryName(preference));
                File.WriteAllText(preference,English?"en":"ru");
            }catch(IOException){}catch(UnauthorizedAccessException){}
        };
        labels();
    }
}

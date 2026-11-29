//!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
//!!                                                     !!
//!!   https.net сервер на C#.    Автор: A.Б.Корниенко   !!
//!!   Головной блок              версия от 29.11.2026   !!
//!!                                                     !!
//!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!

using https1;
using https2;
using System;
using System.IO;
using System.Net;
using System.Web;
using System.Text;
using System.Buffers;
using System.Drawing;
using Microsoft.Win32;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Reflection;
using System.Net.Sockets;
using System.Diagnostics;
using System.Buffers.Text;
using System.Net.Security;
using System.Windows.Forms;
using System.ComponentModel;
using System.Runtime.Loader;
using System.Threading.Tasks;
using System.Net.Http.Headers;
using System.Threading.Channels;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Collections.Concurrent;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using Microsoft.Extensions.FileProviders;
using System.Security.Cryptography.X509Certificates;

static class ComRunner {
  private readonly record struct WorkItem(Func<object> Work, TaskCompletionSource<object> Tcs);

  private static readonly Channel<WorkItem> _channel = Channel.CreateUnbounded<WorkItem>(
                 new UnboundedChannelOptions { SingleReader = false, SingleWriter = false });

  // Запускаем фиксированный пул выделенных MTA-потоков (например, по числу экземпляров VFP)
  public static void StartWorkers(int workerCount) {
    for (int i = 0; i < workerCount; i++) {
      var thread = new Thread(WorkerLoop) {
          IsBackground = true,
          Name = $"VFP-COM-Worker-{i}"
      };
      thread.SetApartmentState(ApartmentState.MTA);
      thread.Start();
    }
  }

  public static Task<object> Run(Func<object> work) {
    var tcs = new TaskCompletionSource<object>(
                  TaskCreationOptions.RunContinuationsAsynchronously);
    if(!_channel.Writer.TryWrite(new WorkItem(work, tcs)))
        tcs.SetException(new InvalidOperationException("ComRunner channel closed."));
    return tcs.Task;
  }

  public static async Task<bool> Run(Func<bool> work) {
    var res = await Run(() => (object)work()).ConfigureAwait(false);
    return (bool)res;
  }

  private static void WorkerLoop() {
    var reader = _channel.Reader;
    while (reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult()) {
      while (reader.TryRead(out var item)) {
        try {
          item.Tcs.SetResult(item.Work());
        } catch (Exception ex) {
          item.Tcs.SetException(ex);
        }
      }
    }
  }
}

public class F : Form {
    public static readonly Encoding UTF8= new UTF8Encoding(encoderShouldEmitUTF8Identifier:false);
    static readonly HttpRequestOptionsKey<AddressFamily> FamilyKey = new("AddressFamily");
    static readonly HttpClient client = new(new SocketsHttpHandler {
      ConnectCallback= async (ctx, ct) => {
        var ips = await Dns.GetHostAddressesAsync(ctx.DnsEndPoint.Host, ct);
        IPAddress ip = ips[0];
        if (ctx.InitialRequestMessage != null &&
            ctx.InitialRequestMessage.Options.TryGetValue(FamilyKey, out var fam)) {
          var found = Array.Find(ips, x => x.AddressFamily == fam);
          if (found != null) ip = found;
        }
        var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp) {
            NoDelay = true
        };
        try {
          await socket.ConnectAsync(ip, ctx.DnsEndPoint.Port, ct);
          return new NetworkStream(socket, ownsSocket: true);
        } catch {
          socket.Dispose();
          throw;
        }
      }
    }) { Timeout = TimeSpan.FromSeconds(15) };
    ToolStripMenuItem menuQ = new ToolStripMenuItem();
    ToolStripMenuItem menuF = new ToolStripMenuItem();
    ToolStripMenuItem menuS = new ToolStripMenuItem();
    ToolStripMenuItem menuR = new ToolStripMenuItem();
    ContextMenuStrip menu = new ContextMenuStrip();
    IContainer conta = new Container();
    CancellationTokenSource cts;
    NotifyIcon nIcon;
    TextBox textBox1;
    string[] param;

    const string hn="https.net";
    const string fn=hn+".xml", fn_=hn+"_.xml",
                 hs=hn+" server", leftSp="                       \t";
    public const string DI="index.html", stopIconText= hs+" is stopped",
                 logX=hn+".x.log", logY=hn+".y.log", DirectorySessions="Sessions",
           //!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
                 ver="version 2.6.3", verD="November 2026";   //!!
           //!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
    public const  int i8=1500000, i9=2147483647;
    public static int i, k, port, port1, Port, Port1, post, st, qu, bu, bu2, db, db1, maxVFP,
                  logi=0, log9=int.MaxValue, st1, stf, qu1, tw, iIP, iIP1,
                  lastDay= DateTime.UtcNow.Day,  // день последнего запуска прверки сертификата
                  HeaderBufSize= 1024,    // 1 KB  - первоначальный размер буфера заголовков
                  HeaderBufSize2= 3072,   // 3 KB  - последующий размер буфера заголовков
                  MaxHeaderSize= 29696;   // 29 KB - максимальный размер под заголовки
                                          //         за минусом текущего буфера
    static readonly ConcurrentDictionary<string, bool> fileCache=
                                                       new(StringComparer.OrdinalIgnoreCase);
    static readonly ConcurrentDictionary<string, bool>.AlternateLookup<ReadOnlySpan<char>>
                              fileLookup= fileCache.GetAlternateLookup<ReadOnlySpan<char>>();
    static readonly ConcurrentDictionary<string, bool> dirCache=
                                                       new(StringComparer.OrdinalIgnoreCase);
    static readonly ConcurrentDictionary<string, bool>.AlternateLookup<ReadOnlySpan<char>>
                              dirLookup= dirCache.GetAlternateLookup<ReadOnlySpan<char>>();
    public static string DocumentRoot, Folder=Thread.GetDomain().BaseDirectory, DirectoryCs,
                  DirectoryIndex, fullRoot, pfxPw, cfToken=string.Empty, logZ=string.Empty;
    static readonly Channel<ReadOnlyMemory<char>> logQueue =
                  Channel.CreateUnbounded<ReadOnlyMemory<char>>(
                  new UnboundedChannelOptions { SingleReader = true });
    private static string Fullexe = Folder+hn+".exe";
    public static bool notExit=false, notQuit=true, VFP9, VFPclr;
    public static Icon ico = Icon.ExtractAssociatedIcon(Fullexe);
    public static readonly byte[] CachedDateBytes = new byte[29];
    public static ConcurrentDictionary<string, byte> dirtyPrg=
                       new(StringComparer.OrdinalIgnoreCase);
    public static SslServerAuthenticationOptions cert = null;
    static List<DnsRecord> DnsCache = new List<DnsRecord>();
    static DateTime CertWriteTime = DateTime.UtcNow;
    static readonly object logFlush = new object();
    public static IPAddress IP = IPAddress.None;
    public static ConcurrentStack<int> freeVFP;
    static PhysicalFileProvider fileProvider;
    public static StreamWriter logSW = null;
    public static Session[] session = null;
    public static FileStream logFS = null;
    static FileSystemWatcher siteWatcher;
    public static dynamic[] vfp = null;
    static string IPv6 = string.Empty;
    public static Type vfpa = null;
    public static byte[] vfpb;
    public static int[] vfpi;
    static string CerFile;
    int a9=1000, s9=32767;
    static Server ser;
    bool l=true;      // Аргументы запуска верные

    // Делегат cs-скрипта: принимает (env, inputStream),
    //                     возвращает (строку статуса, output)
    public delegate Task<(string status, byte[] body)> ScriptDelegate(
                    Dictionary<string, string> env, Stream input);

    // Запись в кэше для одного файла index.dll
    public sealed class DllCacheEntry {
      public AssemblyLoadContext Context;
      public Dictionary<string, ScriptDelegate> Scripts;
    }

    // Словарь путей к index.dll
    public static readonly ConcurrentDictionary<string, int> Dlls =
                           new(StringComparer.OrdinalIgnoreCase);

    public static DllCacheEntry[] aDll = new DllCacheEntry[256];
    static readonly object dllLock = new();
    static int nDlls= -1;

    public class DnsRecord {
       public string ZoneId { get; set; }
       public string AaaaId { get; set; }
    }

    protected override void Dispose( bool disposing ) {
      // Clean up any container being used.
      if( disposing )
          if (conta != null) conta.Dispose();            
      base.Dispose( disposing );
    }

    void nIcon_BalloonTipClosed(object Sender, EventArgs e) {

      // Отображались ошибки в параметрах запуска
      this.Close();
    }

    void nIcon_BalloonTipClicked(object Sender, EventArgs e) {

      // Отображались ошибки в параметрах запуска
      this.Close();
    }

    void nIcon_DoubleClick(object Sender, EventArgs e) {
      // Set the WindowState to normal if the form is minimized.
      if(this.WindowState == FormWindowState.Minimized) {
         this.Show();
         this.WindowState = FormWindowState.Normal;
      }
      this.CenterToScreen();
      this.Activate();
    }
    void menuS_Click(object Sender, EventArgs e) {
      if(nIcon.Text==stopIconText) RunServer(param);
    }
    void menuF_Click(object Sender, EventArgs e) {
      StopServer();
    }
    void menuR_Click(object Sender, EventArgs e) {
      StopServer();
      RunServer(param);
    }
    void menuQ_Click(object Sender, EventArgs e) {
      notQuit = false;
      StopServer();
    }
    void StopIcon() {
      // Отобразить значок выключения
      if(notQuit) {
        nIcon.Icon = SystemIcons.Exclamation;
        nIcon.Text = stopIconText;
      }
    }

    [STAThread]
    static void Main (string[] args) {

      // Включаем поддержку непредусмотренных кодировок для всего приложения
      // Обязательно указывается в первой строке:
      System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

      Directory.SetCurrentDirectory(Folder);
      if(ico == null) ico = SystemIcons.Shield;

      // https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.notifyicon?view=windowsdesktop-9.0&redirectedfrom=MSDN
      Application.Run( new F(args));

    }

    public F(string[] args) {
      this.WindowState = FormWindowState.Minimized;
      this.FormBorderStyle = FormBorderStyle.FixedToolWindow;
      InitLogging();   // Включаем журнал
      this.FormClosing += Form_Close;
      this.ShowInTaskbar = false;
      this.Shown += Form_Shown;

      // Initialize menu
      this.menu.Items.AddRange( new ToolStripMenuItem[] {this.menuR,this.menuS,this.menuF,this.menuQ});

      // Убираем левую область для иконок
      this.menu.ShowCheckMargin = false;
      this.menu.ShowImageMargin = false;

      this.menuR.Text = "&Restart";
      this.menuR.Click += new EventHandler(this.menuR_Click);

      this.menuS.Text = "&Start";
      this.menuS.Click += new EventHandler(this.menuS_Click);

      this.menuF.Text = "St&op";
      this.menuF.Click += new EventHandler(this.menuF_Click);

      this.menuQ.Text = "E&xit";
      this.menuQ.Click += new EventHandler(this.menuQ_Click);

      // Set up how the form should be displayed.
      this.ClientSize = new Size(900,650);
      this.Text = hs;

      // Create the NotifyIcon.
      this.nIcon = new NotifyIcon(this.conta);

      // The Icon property sets the icon that will appear
      // in the systray for this application.
      nIcon.Icon = ico;

      // The ContextMenu property sets the menu that will
      // appear when the systray icon is right clicked.
      nIcon.ContextMenuStrip = this.menu;

      // The Text property sets the text that will be displayed,
      // in a tooltip, when the mouse hovers over the systray icon.
      nIcon.Text = hs+" is starting...";
      nIcon.Visible = true;

      // Событие закрытия уведомления
      nIcon.BalloonTipClosed += new EventHandler(nIcon_BalloonTipClosed);
      nIcon.BalloonTipClicked += new EventHandler(nIcon_BalloonTipClicked);

      // Handle the DoubleClick event to activate the form.
      nIcon.DoubleClick += new EventHandler(this.nIcon_DoubleClick);

      AppDomain.CurrentDomain.ProcessExit += (sender, eventArgs) =>
      {
        notQuit = false;
        StopServer();
      };

      // Анонимная функция перехвата и вывода ошибки
      AppDomain.CurrentDomain.UnhandledException += (sender, eventArgs) =>
      {
        log("\t"+((Exception)eventArgs.ExceptionObject).ToString());
        StopServer();
      };

      // Подписываемся на событие изменения адресов
      NetworkChange.NetworkAddressChanged += OnNetworkAddressChanged;

      // Закрываем старые процессы FoxPro9
      CleanUpOrphanedFoxPro();

      param = (string[])args.Clone();
      ThreadPool.GetMaxThreads(out s9, out a9);

      RunServer(args);
    }

    void Form_Shown(object sender, EventArgs e) {
      if(this.WindowState == FormWindowState.Minimized) {
        this.Hide();
      } else {
        this.Show();
      }
    }

    void Form_Close(object sender, CancelEventArgs e) {
      if (notQuit && session != null) {
        e.Cancel = true;  // кнопка больше не закрывает форму
        this.WindowState = FormWindowState.Minimized;
        this.Hide();
      }
    }

    // Закрываем старые экземпляры FoxPro9, потерявшие управление
    void CleanUpOrphanedFoxPro() {
      // Находим все процессы по исходному имени файла
      var processes = Process.GetProcessesByName("foxpro9"); 

      foreach (var proc in processes) {
        try { proc.Kill(); } catch { }
      }
    }

    private async void RunServer(string[] args){

      // Установить значения сервера по умолчанию
      pfxPw=cfToken=string.Empty;
      CerFile="kornienko.ru.pfx";
      DocumentRoot="../www/";
      iIP=iIP1=Port=Port1=0;
      DirectoryIndex=DI;
      post=33554432;
      log9=10000;
      port1=8880;
      port=8443;
      bu=131072;
      tw=5000;
      qu=1500;
      st=500;
      qu1=32;
      st1=16;
      db=32;
      db1=2;

      if(getArgs(args)){
        if(notQuit) {
          InitLogging2();

          // Создать объект cert
          if(!File.Exists(CerFile)) {
            CerFile=DocumentRoot+CerFile;
            if(!File.Exists(CerFile)) CerFile=string.Empty;
          }
          if(CerFile==string.Empty) {
            log("\tCertificate was not found.");
            port=Port=0;
          } else {
            if(!TryUpdateSslOptions(File.GetLastWriteTimeUtc(CerFile))) {
              log($"\tCertificate error.");
              cert = null;
            }
            if(cert==null) port=Port=0;
          }
          if(port>0 || Port>0 || port1>0 || Port1>0) {
            // Вычислить размер поля и формата в журнал для записи номеров сессий
            stf = st.ToString().Length + 1;

            // Буфер должен быть больше максимально возможного заголовка
            if(MaxHeaderSize + HeaderBufSize2 > bu) {
              bu2 = bu / 7;
              if      (bu2 < 64)  HeaderBufSize = 64;
              else if (bu2 < 128) HeaderBufSize = 128;
              else if (bu2 < 256) HeaderBufSize = 256;
              else if (bu2 < 512) HeaderBufSize = 512;
              else                HeaderBufSize = 1024;
              HeaderBufSize2 = HeaderBufSize*3;
              MaxHeaderSize = HeaderBufSize + HeaderBufSize2;
              bu = MaxHeaderSize + HeaderBufSize2;
            }

            // Разделить буфер для ускорения чтения
            bu2 = (bu-1)/2;

            // Создать объекты сессий предварительно очистив сессии от предыдущих запусков
            i = st;         // Начальное число соединений
            ThreadPool.SetMinThreads(i,a9);
            session = new Session[i];
            try{
              ParallelOptions options = new ParallelOptions() {
                 MaxDegreeOfParallelism = Environment.ProcessorCount * 2 
              };
              Parallel.For(0, i, options, j => { 
                 session[j] = new Session(j); 
              });
              notExit=true;
            } catch {
              log("\tThere were problems when creating threads. Try updating Windows.");
            }
          }
        }
        if(notExit) {

          // Запустить и настроить экземпляр FoxPro9
          VFPclr = false;
          vfpa = Type.GetTypeFromProgID("foxpro9.Shell");
          if(vfpa!=null){
            vfp = new dynamic[db];
            vfpb = new byte[db];
            vfpi = new int[db];
            try {
              vfp[0] = Activator.CreateInstance(vfpa);
              vfpb[0]= 1;
            } catch {
              log("\tCOM server \"foxpro9.Shell\" is not registered in Windows registry.");
              vfpa = null;
            }
            if(vfpa!=null){

              VFP9= vfp[0].Eval("VERSION(5)") <= 900;
              maxVFP= VFP9? 16777184 : 67108832;
              VFPclr= vfp[0].Eval("file(THIS.VFPclear)");
              vfpi[0]= vfp[0].ProcessID;

              // Свободные номера баз данных
              freeVFP= new ConcurrentStack<int>();
              for (i=db; i>0; ) freeVFP.Push(--i);
            }
          }

          // Создать начальное количество COM FoxPro9
          if(vfpa!=null){
            ComRunner.StartWorkers(db);  // Инициализация выделенных STA-потоков
            if(db1>0) {
              if(db1>db) db1=db;
              for (i=1; i<db1; i++) if(start_VFP(i,1)) break;
            } else {
              vfpQuit(in db1);
              vfpb[0]=0;
            }
          }

          // Подписываемся на папку с документами
          fullRoot = Path.GetFullPath(DocumentRoot);
          if(siteWatcher != null) {
            siteWatcher.EnableRaisingEvents = false;
            siteWatcher.Changed -= OnSiteFileChanged;
            siteWatcher.Created -= OnSiteFileChanged;
            siteWatcher.Deleted -= OnSiteFileChanged;
            siteWatcher.Renamed -= OnSiteFileChanged;
            siteWatcher.Dispose();
            siteWatcher= null;
          }
          fileProvider?.Dispose();

          // Если папка DocumentRoot изменилась
          string newFullRoot= Path.GetFullPath(DocumentRoot);
          if(!string.Equals(fullRoot, newFullRoot, StringComparison.OrdinalIgnoreCase)) {
            fileCache.Clear();
            dirCache.Clear();
            dirtyPrg.Clear();
          }
          fullRoot = newFullRoot;

          // Запускаем заново
          fileProvider= new PhysicalFileProvider(fullRoot);
          siteWatcher = new FileSystemWatcher(fullRoot) {
            IncludeSubdirectories= true,
            NotifyFilter= NotifyFilters.FileName |
                          NotifyFilters.DirectoryName |
                          NotifyFilters.CreationTime |
                          NotifyFilters.LastWrite,
            InternalBufferSize = 65536
          };
          siteWatcher.Changed += OnSiteFileChanged;
          siteWatcher.Created += OnSiteFileChanged;
          siteWatcher.Deleted += OnSiteFileChanged;
          siteWatcher.Renamed += OnSiteFileChanged;
          siteWatcher.EnableRaisingEvents = true;

          // Запускаем движок https
          if(Directory.Exists(DirectorySessions)) Directory.Delete(DirectorySessions,true);
          ser = new Server();
          if(ser.Start(
             new IPEndPoint(IPAddress.IPv6Any, port),
             new IPEndPoint(IPAddress.IPv6Any, Port),
             new IPEndPoint(IPAddress.IPv6Any, port1),
             new IPEndPoint(IPAddress.IPv6Any, Port1))) {

            // Отобразить значок работы
            nIcon.Icon = ico;  // SystemIcons.Shield;
            nIcon.Text = $"{hs} is running";
            string pp = ((port > 0 || Port > 0) && (port1 > 0 || Port1 > 0)) ?
                  "Both https- and http" : (port > 0 || Port > 0 ? "https" : "http");
            log($"\tThe {hs} {ver} is running.\r\n{leftSp}{pp}-sessions are available.");

            // Имитируем сетевое событие для синхронизации IP при старте
            OnNetworkAddressChanged(null, null);

          } else {
            notExit = false;   // Отметить для возможности снятия, т.к. сервер запущен

            // Отобразить значок выключения
            this.StopIcon();
          }
        } else {

          // Отобразить значок выключения
          this.StopIcon();
        }

      }else{

        // Неверные параметры запуска, закрыть приложение
        log("\tError in launch arguments.");
        nIcon.Text = hs;
        this.Show();
        this.WindowState = FormWindowState.Normal;
        this.CenterToScreen();
        this.Activate();
      }
    }

    public void StopServer(){
      if(notExit){
        notExit = false;

        // Остановить движок
        ser.Stop();

        // Отобразить значок выключения
        this.StopIcon();

        // Закрыть все процессы VFP
        if(vfpa != null) for(i=0; i<db; i++) if(vfpb[i]>0) vfpQuit(in i);
        vfpb = null;
        vfpa = null;
        vfpi = null;
        vfp = null;
    
        log("\tThe "+stopIconText+".");
      }
      if(!notQuit) this.Close();
    }

    // Формирование сертификата
    static bool TryUpdateSslOptions(DateTime newWriteTime) {
      try {
        var newCert =
               new SslServerAuthenticationOptions {
               ServerCertificate = X509CertificateLoader.LoadPkcs12FromFile(CerFile, pfxPw),
               EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
               CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
               ClientCertificateRequired = false };
        cert = newCert;
        CertWriteTime = newWriteTime;
        return true;
      } catch { }
      return false;
    }

    // Обработчик события с защитой от нескольких близких повторов
    void OnNetworkAddressChanged(object sender, EventArgs e) {
      if(cfToken.Length > 0) {   // Раз событие назначается при старте, проверяем наличие токена
        cts?.Cancel();
        cts = new CancellationTokenSource();
        _= Task.Run(async () => {
           try {
             await Task.Delay(3000, cts.Token);          // Ждем 3 секунды
      
             // И только когда сеть «успокоилась», вызываем ваш метод обновления
             await UpdateCfAsync();
           } catch { }
        });
      }
    }

    // Определение реального внешнего IPv6
    string GetIPv6() {
      UnicastIPAddressInformation bestAddress = null;
      long maxLifetime = -1;
      foreach (var netInterface in NetworkInterface.GetAllNetworkInterfaces()) {
        // Проверяем только активные физические сети и Wi-Fi
        if (netInterface.OperationalStatus == OperationalStatus.Up && 
            netInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback && 
            netInterface.NetworkInterfaceType != NetworkInterfaceType.Tunnel) {
            foreach (var ip in netInterface.GetIPProperties().UnicastAddresses) {
              if (ip.Address.AddressFamily == AddressFamily.InterNetworkV6) {
                // 1. Фильтруем локальные, служебные и ULA адреса (fe80::, fd00::, fc00::, ::1)
                if (ip.Address.IsIPv6LinkLocal || ip.Address.IsIPv6SiteLocal ||
                  IsUniqueLocal(ip.Address) || IPAddress.IsLoopback(ip.Address)) continue;

                // 2. Проверяем, что адрес находится в рабочем и предпочтительном состоянии
                if (ip.DuplicateAddressDetectionState != DuplicateAddressDetectionState.Preferred)
                  continue;

                // 3. Считываем оставшееся время жизни адреса (в секундах)
                long currentLifetime = ip.AddressValidLifetime;

                // Если время жизни "бесконечно" (infinite), .NET может вернуть UInt32.MaxValue.
                // Присваиваем ему максимально возможный вес.
                if (currentLifetime == uint.MaxValue) currentLifetime = long.MaxValue;

                // 4. Сравниваем: выбираем адрес, у которого осталось БОЛЬШЕ ВСЕГО времени жизни
                if (currentLifetime > maxLifetime) {
                  maxLifetime = currentLifetime;
                  bestAddress = ip;
                }
              }
            }
        }
      }
      return bestAddress != null ? bestAddress.Address.ToString() : string.Empty;
    }
    bool IsUniqueLocal(IPAddress address) {
      // Побитовая проверка маски fc00::/7 для отсечения уникальных локальных адресов (ULA),
      // таких как fd7e::
      byte[] bytes = address.GetAddressBytes();
      return bytes.Length > 0 && (bytes[0] & 0xFE) == 0xFC;
    }

    // API-запрос
    async Task<string> RequestAsync(HttpMethod method, string url, string token, string jsonBody = "") {
      for (int attempt = 1; attempt <= 2; attempt++) {
        try {
          using var request = new HttpRequestMessage(method, url);
          request.Options.Set(FamilyKey, attempt == 1 ?
                  AddressFamily.InterNetwork : AddressFamily.InterNetworkV6);
          request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
          request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

          if(jsonBody.Length > 0) {
            request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
          }

          using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);
          if(response.IsSuccessStatusCode) {
            return await response.Content.ReadAsStringAsync();
          }
        } catch { }

        if(attempt == 1) await Task.Delay(5000);
      }

      int k = 0;
      char[] rentBuffer = ArrayPool<char>.Shared.Rent(128);
      if(rentBuffer.AsSpan().TryWrite($"\tError. Request to {new Uri(url).Host} failed.", out k)) {
        log2(rentBuffer.AsMemory(0, k));
      } else {
        ArrayPool<char>.Shared.Return(rentBuffer);
      }
      return string.Empty;
    }

    // Обновление записей AAAA
    async Task UpdateCfAsync() {
      if(DnsCache.Count == 0) {
        // Первое обращение
        await Task.Delay(TimeSpan.FromMinutes(2));
        string zonesJson = await RequestAsync(HttpMethod.Get,
                          "https://api.cloudflare.com/client/v4/zones", cfToken);
        if (zonesJson.Length == 0) return;
        using var zonesDoc = JsonDocument.Parse(zonesJson);
        if(zonesDoc.RootElement.GetProperty("success").GetBoolean()) {
          foreach (var zone in zonesDoc.RootElement.GetProperty("result").EnumerateArray()) {
            await Task.Delay(1000);
            string zoneId = zone.GetProperty("id").GetString();
            string dnsUrl = $"https://api.cloudflare.com/client/v4/zones/{zoneId}/dns_records?type=AAAA";
            string dnsJson = await RequestAsync(HttpMethod.Get, dnsUrl, cfToken);
            if (dnsJson.Length == 0) continue;
            using var dnsDoc = JsonDocument.Parse(dnsJson);
            if (dnsDoc.RootElement.GetProperty("success").GetBoolean()) {
              foreach (var record in dnsDoc.RootElement.GetProperty("result").EnumerateArray()) {
                if(IPv6.Length == 0) IPv6= record.GetProperty("content").GetString();
                DnsCache.Add(new DnsRecord {
                    ZoneId = zoneId,
                    AaaaId = record.GetProperty("id").GetString(),
                });
              }
            }
          }
        }
      }
      if(DnsCache.Count > 0) {
        string newIPv6 = GetIPv6();
        if(newIPv6.Length>0 && IPv6 != newIPv6) {
          foreach (var record in DnsCache) {
            await Task.Delay(1000);
            string updateUrl = $"https://api.cloudflare.com/client/v4/zones/{record.ZoneId}/dns_records/{record.AaaaId}";
            string jsonBody = $"{{\"content\":\"{newIPv6}\"}}";
            string responseJson = await RequestAsync(HttpMethod.Patch, updateUrl, cfToken, jsonBody);
            if (responseJson.Length > 0) {
              using var responseDoc = JsonDocument.Parse(responseJson);
              if (!responseDoc.RootElement.GetProperty("success").GetBoolean()) {
                RunUpdateCfAgain();
                return;
              }
            } else {
              RunUpdateCfAgain();
              return;
            }
          }
          IPv6= newIPv6;
        }
      }
    }

    // Повторить через 5 минут, если произошла ошибка обмена с DNS-сервером
    void RunUpdateCfAgain() {
      _ = Task.Run(async () => {
        await Task.Delay(TimeSpan.FromMinutes(5));
        await UpdateCfAsync();
      });
    }

    static void OnSiteFileChanged(object sender, FileSystemEventArgs e) {
      if(string.IsNullOrEmpty(e.Name)) return;

      // Игнорируем файлы и папки в самом корне www (в них нет разделителя подпапки)
      if(!e.Name.Contains('\\')) return;

      string relPath = e.Name.Replace('\\', '/');
      if(relPath.EndsWith(".prg", StringComparison.OrdinalIgnoreCase))
                                  dirtyPrg[relPath] = 0;

      if(e.ChangeType is WatcherChangeTypes.Deleted or WatcherChangeTypes.Renamed) {
        fileCache.Clear();
        dirCache.Clear();
      } else {
        fileCache.TryRemove(relPath, out _);
        dirCache.TryRemove(relPath, out _);
      }
    }

    // Быстрая проверка наличия файла
    public static bool FileExists(ReadOnlySpan<char> relativePath, bool isDir) {
      var lookup= isDir? dirLookup: fileLookup;

      // 1. Поиск в RAM по Span — 0 аллокаций!
      if(lookup.TryGetValue(relativePath, out bool exists)) return exists;

      // 2. Промах мимо кэша — один раз лезем на диск
      string relStr = relativePath.ToString();
      var fileInfo = fileProvider.GetFileInfo(relStr);

      exists= isDir? (fileInfo.Exists && fileInfo.IsDirectory):
                     (fileInfo.Exists && !fileInfo.IsDirectory);

      // Защита памяти от ботов (аналог SizeLimit = 10000)
      var targetCache = isDir? dirCache: fileCache;
      if(targetCache.Count >= 10000) targetCache.Clear();

      targetCache[relStr]= exists;

      return exists;
    }

    public static void vfpQuit(in int i) {
      if(vfp[i] != null) {
        try {
          if(Marshal.IsComObject(vfp[i]))
           Marshal.FinalReleaseComObject(vfp[i]);
        } finally {
          vfp[i] = null;
        }
      }
    }

    static void InitLogging() {
      lock (logFlush) {
        if(logFS == null) {
          FileInfo infoX = new FileInfo(logX);
          FileInfo infoY = new FileInfo(logY);

          // Если файла нет, LastWriteTime сам вернет минимальную дату (1601 год)
          FileInfo newerFile = (infoX.LastWriteTime >= infoY.LastWriteTime) ? infoX : infoY;
          FileInfo olderFile = (infoX.LastWriteTime >= infoY.LastWriteTime) ? infoY : infoX;

          // Проверяем Exists только здесь, чтобы не упасть при чтении .Length
          if(newerFile.Exists && newerFile.Length < 75L * log9) {
            logZ = newerFile.FullName;
            logi = (int)(newerFile.Length / 75);
            log1(true);
          } else {
            logZ = olderFile.FullName;
            log1();
          }
        }
      }
    }

    public static void log(object x) {
      // Ваша отладочная логика синхронизации файлов остается неизменной
      lock (logFlush) {
        try {
          if(log9 > 0 && logi >= log9) {
            logA();
          } else if (log9 > 0) {
            logi++;
          }

          // Вызываем специальную отладочную перегрузку logB
          logBDebug(x);

          // Принудительный сброс на диск — гарантирует, что при падении лог сохранится
          logSW?.Flush();
          logFS?.Flush();
        } catch (ObjectDisposedException) {
          log9 = 0;
        }
      }
    }

    // Специальная перегрузка logB для отладки (принимает любой тип данных)
    private static void logBDebug(object x) {
      // Форматируем время на стеке, чтобы не мусорить в куче хотя бы на дате
      Span<char> timeBuffer = stackalloc char[23];
      if(DateTime.Now.TryFormat(timeBuffer, out _, "dd.MM.yyyy HH:mm:ss.fff")) {
        Console.Out.Write(timeBuffer);
      }

      // Извлекаем строку из объекта (для отладки это допустимо)
      string message = x?.ToString() ?? "null";
      Console.Out.Write(message);
      Console.Out.WriteLine();
    }

    // ВТОРАЯ ИНИЦИАЛИЗАЦИЯ (Вызывать, когда считали конфиг и уже известно значение log9)
    // Запускает фоновые задачи записи и таймер сброса для высоконагруженного F.log2()
    static void InitLogging2() {
      if(log9 > 0) {
        // Запускаем асинхронный цикл обработки очереди в фоне.
        // Опция LongRunning подсказывает .NET, что эта задача будет жить вечно, 
        // и планировщик выделит под неё оптимальный ресурс ThreadPool.
        Task.Factory.StartNew(
            WriteLoopAsync, 
            CancellationToken.None, 
            TaskCreationOptions.LongRunning, 
            TaskScheduler.Default
        );
      }

      // Запускаем асинхронный таймер сброса буферов на диск раз в 2 секунды.
      // Так как он большую часть времени спит, обычного Task.Run более чем достаточно.
      _ = Task.Run(FlushLoopAsync);
    }

    // Полностью асинхронный фоновый обработчик очереди (0 блокировок потоков)
    static async Task WriteLoopAsync() {
      Thread.CurrentThread.Priority = ThreadPriority.Lowest;

      var reader = logQueue.Reader;
      try {
        await foreach (ReadOnlyMemory<char> x in reader.ReadAllAsync().ConfigureAwait(false)) {
          try {
            if(log9 > 0 && logi >= log9 && logFS != null) {
              logA();
            } else {
              logi++;
            }
            if(logFS == null) InitLogging();
            try {
              // 1. Физически записываем лог на диск через StreamWriter
              logB(x); 
            } finally {
              // 2. ВСТАВЛЯЕМ СЮДА: Возврат массива в пул после успешной записи
              if(MemoryMarshal.TryGetArray(x, out var segment) && segment.Array != null) {
                 ArrayPool<char>.Shared.Return(segment.Array);
              }
            }
          } catch (ObjectDisposedException) {
            log9 = 0;
          }
        }
      } catch { }
    }

    // Таймер сброса буфера на диск раз в 2 секунды
    static async Task FlushLoopAsync() {
      using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
      DateTime now;
    
      // Чистый асинхронный цикл — 0 блокировок потоков ОС
      while (await timer.WaitForNextTickAsync().ConfigureAwait(false)) {
        now= DateTime.UtcNow;

        // ЭКОНОМИЧНЫЙ БЛОК ПРОВЕРКИ СУТОЧНОЙ ЗАДАЧИ
        if(now.Day != lastDay) {
          lastDay= now.Day;
          _= Task.Run(() => DailyTask());
        }

        if(log9 > 0) {
          try {
            // Оставляем lock, так как этот таймер работает параллельно 
            // с фоновым потоком записи WriteLoop
            lock (logFlush) {
              if(logSW != null && logFS != null) {
                // Сбрасываем буферы на диск
                logSW.Flush();
                logFS.Flush();
              }
            }
          } catch { }
        }

        // Актуальное время для заголовка Date (работает со стеком/буфером, 0 аллокаций)
        // Предполагается, что CachedDateBytes — это Span<char> или Span<byte> (для UTF-8 используется UTF8.TryFormat)
        now.TryFormat(CachedDateBytes, out _, "R");
      }
    }

    internal static void log1(bool append = false) {
      // Настраиваем FileStream с оптимизированным размером буфера для частой записи
      logFS = new FileStream(logZ, append? FileMode.Append: FileMode.Create, FileAccess.Write,
                             FileShare.ReadWrite, bufferSize: 4096, useAsync: true);

      // Инициализируем StreamWriter строго в UTF-8 без BOM (стандарт для логов)
      logSW = new StreamWriter(logFS, UTF8);

      // Перенаправляем потоки вывода C#. Теперь любой Console.Write будет писать напрямую в файл лога
      Console.SetError(logSW);
      Console.SetOut(logSW);
    }

    internal static void logA() {
      logi = 1;
      logZ = (logY == logZ) ? logX : logY;
      logSW?.Close();
      logFS?.Close();
      log1();
    }

    internal static void logB(ReadOnlyMemory<char> x) {
      Span<char> timeBuffer = stackalloc char[23];
      if(DateTime.Now.TryFormat(timeBuffer, out int charsWritten, "dd.MM.yyyy HH:mm:ss.fff")) {
        Console.Out.Write(timeBuffer);
        Console.Out.Write(x.Span);
        Console.Out.WriteLine();
      } else {
        Console.Out.Write(x.Span);
        Console.Out.WriteLine(); 
      }
    }

    // МЕТОД 2: Высоконагруженный фоновый логгер.
    public static void log2(ReadOnlyMemory<char> x) {
      // Если журнал выключен ИЛИ очередь не смогла принять запись —
      // возвращаем массив в пул
      if (log9 <= 0 || !logQueue.Writer.TryWrite(x)) {
        if(MemoryMarshal.TryGetArray(x, out var segment) && segment.Array != null) {
          ArrayPool<char>.Shared.Return(segment.Array);
        }
      }
    }

    // Суточная задача, которая уходит в пул потоков
    static void DailyTask() {
      if(!File.Exists(CerFile)) return;
      try {

        // БЛОК САМОЙ СУТОЧНОЙ ЗАДАЧИ
        DateTime newWriteTime = File.GetLastWriteTimeUtc(CerFile);
        if(newWriteTime != CertWriteTime) _= TryUpdateSslOptions(newWriteTime);

      } catch { }
    }

    // Проверки IP
    public static bool ifIP(IPAddress incomingIP) {
      if(incomingIP.Equals(Volatile.Read(ref IP))) return true;
      iIP = iIP1 = 0;                     // Если был другой IP, то сбрасываем счетчики
      return false;
    }

    // Уменьшить счетчик IP
    public static void DecrIP(IPAddress incomingIP) {
      if(ifIP(incomingIP)) Interlocked.Decrement(ref iIP);
    }

    // Уменьшить счетчик IP1
    public static void DecrIP1(IPAddress incomingIP) {
      if(ifIP(incomingIP)) Interlocked.Decrement(ref iIP1);
    }

    public static int valInt(string x, int maxLength = 11) {
      if(x.Length == 0) return i9;
      if(int.TryParse(x.AsSpan(0, x.Length < maxLength ? x.Length : maxLength),
                      out int z)) return z;
      return i9;
    }

    public static int valInt(ReadOnlySpan<byte> x) {
      if(x.IsEmpty) return i9;
      if(Utf8Parser.TryParse(x, out int z, out int i)) {
        if(i == x.Length || x[i] == 32) return z;
      }
      return i9;
    }

    // Определить порт/ы иъ строки аршументов
    (int k1, int k2) valInt2(string x, int kmax) {
      if(x.Length == 0) return (0, 0);
      string[] parts = x.Split('/', 2);
      int k1 = valInt(parts[0]); 
      int k2 = 0;
      if(parts.Length > 1) {
        k2= valInt(parts[1]);
        if (k2 < 0 || k2 > kmax) k2= 0;
      }
      if (k1 < 0 || k1 > kmax) k1= 0;
      return (k1, k2);
    }

    // Загрузка DLL
    public static int start_DLL(string relativePath) {
      // 1. Загружаем index.dll с диска в выгружаемый контекст
      Assembly assembly;
      var fileInfo= fileProvider.GetFileInfo(relativePath);
      var alc= new AssemblyLoadContext(null, isCollectible: true);
      try {
        using Stream dllStream = fileInfo.CreateReadStream();
        assembly= alc.LoadFromStream(dllStream);
      } catch {
        alc.Unload();
        return -1;
      }

      // 2. Находим существующий слот m или выделяем новый с авторасширением массива
      int m= F.Dlls.GetOrAdd(relativePath, _ => {
        lock (dllLock) {
          nDlls++;
          if(nDlls >= aDll.Length)
             Array.Resize(ref aDll, aDll.Length * 2);
          return nDlls;
        }
      });

      // 3. Собираем словарь скриптов внутри этой DLL
      var scriptsMap= new Dictionary<string, ScriptDelegate>(StringComparer.OrdinalIgnoreCase);
      foreach (var type in assembly.GetTypes()) {
        if(!type.IsPublic || type.IsAbstract) continue;
        var method= type.GetMethod("EvalAsync",
                    [typeof(Dictionary<string, string>), typeof(Stream)]);
        if(method != null && method.ReturnType == typeof(Task<(string, byte[])>)) {
          var instance = Activator.CreateInstance(type);
          scriptsMap[type.Name] = method.CreateDelegate<ScriptDelegate>(instance);
        }
      }

      // 4. Подписываемся на обновление файла (при перезаписи ячейка aDll[m] обнулится)
      var changeToken= fileProvider.Watch(relativePath);
      IDisposable reg= null;
      reg= changeToken.RegisterChangeCallback(_ => {
        reg?.Dispose();
        var oldEntry= Interlocked.Exchange(ref aDll[m], null);
        oldEntry?.Context.Unload();
      }, null);

      aDll[m] = new DllCacheEntry {
        Context = alc,
        Scripts = scriptsMap
      };
      return m;
    }

    // Запуск VFP
    public static bool start_VFP(int m, byte b=2) {
      try {
        vfp[m]= Activator.CreateInstance(vfpa);
        vfpi[m]= vfp[m].ProcessID;
        vfpb[m]= b;
        return false;
      } catch { }
      return true;
    }

    // Подготовим VFP к новым заданиям
    public static void clear_prg(int m) {
      if(vfpb[m]>0) {
        try {
          if(vfp[m].clearPRG(VFPclr)) {
            vfpQuit(in m);
            _= start_VFP(m,1);
          }
        } catch {
          vfpQuit(in m);
          vfpb[m]=0;
        }
      }
      if(vfpb[m]==0) {
        killVFP(m);
        _= start_VFP(m,1);
      }
      freeVFP.Push(m);
    }

    // Аварийно снимаем COM-процесс
    static void killVFP(int m) {
      try { Process.GetProcessById(vfpi[m]).Kill(); }
      catch { }
      vfpQuit(in m);
    }

    // Выполнить команду "schtasks"
    bool schtasks(ref string par){
      bool ret;
      string output;
      byte[] buf = new byte[100];
      var ps = new ProcessStartInfo();
      ps.FileName = "schtasks";
      ps.CreateNoWindow = true;
      ps.UseShellExecute = false;
      ps.RedirectStandardOutput = true;
      ps.Arguments = par;
      try {
        Process p = Process.Start(ps);
        output = Encoding.GetEncoding(866).GetString(buf, 0,
                 p.StandardOutput.BaseStream.Read(buf,0,100));
        p.WaitForExit();
        ret = true;
      } catch {
        output = "FAILED :-(";
        ret = false;
      }
      if(output.Length>2) {
        nIcon.ShowBalloonTip(6100, "Schtasks command", output,
              ret? ToolTipIcon.Info:ToolTipIcon.Error);
      }
      if(File.Exists(fn_)) {
        if(File.Exists(fn)) {
          File.Delete(fn_);
        } else {
          File.Move(fn_,fn);
        }
      }
      return ret;
    }

    int odd(string z) {
      return (z.Length - z.Replace("'", string.Empty).Length)%2 +
             (z.Length - z.Replace("\"", string.Empty).Length)%2;
    }

    string toStd(string z) {
      return z.Contains(" ")? "\""+z+"\"": z;
    }

    bool toArg(string[] args) {
      return ++i<args.Length;
    }

    string unProtect(string enc) {
      if(enc.Length > 1) {
        const byte b4=4, b64=64, b70=70, b91=91;
        Encoding win1251 = Encoding.GetEncoding(1251);
        byte[] b1 = new Byte[enc.Length];
        win1251.GetBytes(enc,0,b1.Length,b1,0);
        Random rnd2 = new Random(GetMachineSeed());
        byte[] bs = new Byte[b1.Length];
        byte[] bb = new Byte[b1.Length];
        for(int p=0; p<b1.Length; p++) bs[p] = (byte)p;
        rnd2.NextBytes(bb);
        Array.Sort(bb,bs);
        Array.Sort(bs,b1);
        byte len = b1[0];
        if(len<b64) {
          len += b4;
        } else{
          len -= (len<b91 ? b64 : b70);
        }
        if(b1.Length>len) {
          return win1251.GetString(b1,1,len);
        }
      }
      return string.Empty;
    }

    int GetMachineSeed() {
      try {
        using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
               @"SOFTWARE\Microsoft\Cryptography")) {
          string machineId = key?.GetValue("MachineGuid")?.ToString();
          if (string.IsNullOrEmpty(machineId)) {
            machineId = Environment.MachineName +
                        Environment.GetFolderPath(Environment.SpecialFolder.Windows);
          }
          int seed = 0;
          foreach (char c in machineId) {
            seed = (((seed << 5) - seed) + c) & 0x3FFFFFF;
          }
          return seed;
        }
      } catch { }
      return 5839201; 
    }

    bool getArgs(String[] args){
      const int b9=262144, p9=65535, post9=33554432, b0=512, log0=80;
      string tx=string.Empty, ts=string.Empty, cA="Arguments>";
      int k1, t9=10;

      // Если введён ключ вида /? или -? или /help или -help
      if (args.Length == 1) l = args[0].Length>9;

      if(File.Exists(fn)) {
        if(args.Length==0 || !l) {
          tx = File.ReadAllText(fn);
          k = tx.IndexOf("<"+cA,StringComparison.OrdinalIgnoreCase)+11;
          tx = tx.Substring(k, tx.IndexOf("</"+cA,StringComparison.OrdinalIgnoreCase)-k).
               Replace("\t", " ").Replace("\r"," ").Replace("\n"," ").Trim();
          k1 = k = 0;
          while (k<tx.Length) {
            i = tx.IndexOf(" ", k);
            if(i < 0) {
              k = tx.Length;
            } else {
              if(odd(tx.Substring(k1, i-k1)) == 0) {
                if(i>k) {
                  tx = tx.Substring(0, i)+"\t"+tx.Substring(i+1);
                } else {
                  tx = tx.Substring(0, i)+tx.Substring(i+1);
                  i--;
                }
                k1 = i + 1;
              }
              k = i + 1;
            }
          }
          args = tx.Split('\t');
          for (i = 0; i<args.Length; i++) {
            if (args[i].Length > 1) {
              if (args[i][0]==args[i][args[i].Length - 1]) {
                if (args[i][0]=='"' || args[i][0]=='\'')
                    args[i] = args[i].Substring(1, args[i].Length-2);
              }
            }
          }
        }
        tx = string.Empty;
      } else if(args.Length > 0) {

        bool hasSpace = Fullexe.Contains(' ');
        string quote = hasSpace ? "\"" : "";
        tx = $"""
<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
  <Triggers>
    <BootTrigger>
      <Enabled>true</Enabled>
    </BootTrigger>
  </Triggers>
  <Principals>
    <Principal>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
  </Settings>
  <Actions>
    <Exec>
      <Command>{quote}{Fullexe}{quote}</Command>
      <Arguments></Arguments>
    </Exec>
  </Actions>
</Task>
""";
      }

      // Разбор параметров
      for (i = 0; i < args.Length; i++){
        switch (args[i]){
        case "-p":
          if(toArg(args)) (port,Port)= valInt2(args[i], p9);
          break;
        case "-p1":
          if(toArg(args)) (port1,Port1)= valInt2(args[i], p9);
          break;
        case "-b":
          if(toArg(args)){
            k=valInt(args[i]);
            if(k<b0){
              bu=b0;
            }else{
              bu=(k <= b9)? k : b9;
            }
          }            
          break;
        case "-q":
          if(toArg(args)){
            k=valInt(args[i]);
            qu=(k > 0)? k : i9;
          }            
          break;
        case "-q1":
          if(toArg(args)) {
            k=valInt(args[i]);
            qu1= k > 0? k : 1;
          }
          break;
        case "-s":
          if(toArg(args)){
            k=valInt(args[i]);
            st= k>1? (k<=s9? k : s9) : 2;
          }            
          break;
        case "-s1":
          if(toArg(args)) {
            k=valInt(args[i]);
            st1= k > 0? k : 1;
          }
          break;
        case "-f":
          if(toArg(args)){
            k=valInt(args[i]);
            if(k >= 0 && k <= s9) db=k;
          }            
          break;
        case "-f1":
          if(toArg(args)){
            k=valInt(args[i]);
            if(k >= 0 && k <= s9) db1=k;
          }            
          break;
        case "-w":
          if(toArg(args)){
            k=valInt(args[i]);
            tw=((k > 0 && k <= t9)? k : t9)*1000;
          }            
          break;
        case "-log":
          if(toArg(args)){
            k=valInt(args[i]);
            log9=(k < log0)? 0 : k;
          }            
          break;
        case "-post":
          if(toArg(args)){
            k=valInt(args[i]);
            post=(k > 0)? k : post9;
          }            
          break;
        case "-d":
          if(toArg(args)) DocumentRoot=
            (args[i].EndsWith("/")||args[i].EndsWith("\\"))?args[i]:args[i]+"/";
          break;
        case "-i":
          if(toArg(args)) DirectoryIndex=args[i];
          break;
        case "-c":
          if(toArg(args)) CerFile=args[i];
          break;
        case "-pfx-enc":
          if(toArg(args)) pfxPw=unProtect(args[i]);
          break;
        case "-cloudflare-enc":
          if(toArg(args)) cfToken=unProtect(args[i]);
          break;
        case "/regserver":
          ts = "/create /tn "+hn+" /ru system /xml "+fn_;
          if(tx.Length > 0) File.WriteAllText(fn_,tx);
          i = args.Length;
          notQuit = false;
          break;
        case "/unregserver":
          ts = "/delete /f /tn \\"+hn;
          i = args.Length;
          notQuit = false;
          break;
        default:
          l = false;
          break;
        }
      }

      // Корректировка некоторых параметров
      k= st + 1000;
      if(qu<k) qu= k;
      k = DirectoryIndex.LastIndexOf('.');
      DirectoryCs= k>=0? $"{DirectoryIndex.AsSpan(0,k)}.dll": $"{DirectoryIndex}.dll";

      if(ts.Length > 0) schtasks(ref ts);
      if(!Controls.Contains(textBox1)) {
        textBox1 = new TextBox()
        {
          Location = new Point(5,5),
          Size = new Size(this.ClientSize.Width-10,this.ClientSize.Height-10)
        };
        textBox1.TabStop = false;
        textBox1.ReadOnly = true;
        textBox1.WordWrap = true;
        textBox1.Multiline = true;
        textBox1.Font = new Font("Consolas", 13);
        textBox1.ScrollBars = ScrollBars.Vertical;
        Controls.Add(textBox1);
      }
      textBox1.Text = $"""
Multithreaded {hs} {ver}, (C) a.kornienko.ru {verD}.

USAGE:
    https.net [Parameter1 Value1] [Parameter2 Value2] ...
    https.net /regserver              Starting the server when the computer is turned on.
    https.net /unregserver            Deleting the server startup task.

    If necessary, Parameter and Value pairs are specified. If the value is text and contains
    spaces, then it must be enclosed in quotation marks. You can also specify the parameters
    string in the "{fn}" file in the <Arguments></Arguments> section.

Parameters:                                                                  Values:
     -d      Folder containing the domains.                                      {DocumentRoot}
     -i      Main document in the folder. Its base name (before the dot) is     {DirectoryIndex}
             also used for the C# script assembly (.dll, e.g. index.dll).
             Pre-compressed static files of the name.extension.gz type are
             also supported, for example - index.html.gz or library.js.gz etc.
     -c      Name of the file containing the PFX certificate for the TLS 1.3     {CerFile}
             protocol. If the path is not specified, the certificate is 
             searched for in the folder where the https.net server is located
             and in the root folder containing the domains.
     -pfx-enc                                                                    {(pfxPw.Length>0? "*****": pfxPw)}
             Encrypted password for the PFX certificate (specified in -c).
             The string must be pre-encrypted using the protect.net.exe.
     -cloudflare-enc                                                             {(cfToken.Length>0? "*****": cfToken)}
             Encrypted Cloudflare API token for automatic deployment of AAAA
             DNS records. The string must be pre-encrypted using the
             protect.net.exe.
     -p      Port for https-connection. Format: port[/secondaryPort]. Zero to    {port}{(Port>0? $"/{Port}": "")}
             disable this connection.
     -p1     Port for http-connection.  Format: port[/secondaryPort]. Zero to    {port1}{(Port1>0? $"/{Port1}": "")}
             disable this connection.
     -b      Size of read/write buffers.                                         {bu}
     -q      Allowable number of requests in the queue.                          {qu}
     -q1     Allowed number of requests in the queue per IP.                     {qu1}
     -s      Number of requests being processed at the same time. Maximum        {st}
             value is {s9}.
     -s1     Allowed number of simultaneously processed requests per IP.         {st1}
     -w      Allowed time to reserve an open channel for request that did not    {tw/1000}
             started. From 1 to {t9} seconds.
     -f      Maximum number of dynamically launched FoxPro9.exe instances.       {db}
             FoxPro9.exe COMs are created as needed, depending on the number
             of concurrent requests. The maximum value is {s9}.
     -f1     The initial number of pre-created FoxPro9.exe COMs.                 {db1}
     -log    Size of the query log in rows. The log consists of two              {log9}
             interleaved versions https.net.x.log and https.net.y.log. If the
             size is set to less than {log0}, then the log is not kept.
     -post   Maximum size of the accepted request to transfer to the script      {post}
             file. If it is exceeded, the request is placed in a file,
             the name of which is passed to the script in the environment
             variable POST_FILENAME. Other generated environment variables -
             SERVER_PROTOCOL, SCRIPT_FILENAME, QUERY_STRING, REMOTE_ADDR. If
             the form-... directive is missing from the request data, then
             incoming data stream will be placed entirely in a file. This
             feature can be used to transfer files to the server. In this
             case, the file name is passed in POST_FILENAME.
""";
      return l;
    }
}

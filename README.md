# https.net
High-performance multithreaded https.net server on .NET 10 with hot-reloadable C# scripts (in-memory DLL), Visual FoxPro over COM, and built-in DoS protection.  

Высокопроизводительный многопоточный https.net сервер на .NET 10 с поддержкой C#-скриптов на лету (in-memory DLL), Visual FoxPro на COM и встроенной защитой от DoS-атак.
### General information
The root folder for domains (www by default) should contain folders corresponding to the domain name and subdomain of the requested resource. If the request is http://a.kornienko.ru:8880 or https://a.kornienko.ru:8443, the root folder for domains should contain a folder named a., for example: D:/work/www/a.. If you need this same folder to open at a different address, you should create a symbolic link to this folder so that one folder is accessible from two different paths. To do this, use the Windows mklink command with the /d switch.  

The number of threads should not be set to the maximum possible. The default is 500. Watch the log, the last numeric field in each entry shows the number of the running thread. Over time, you will understand how many simultaneous threads you have in use. This value is probably significantly less than 500.  

For maximum performance, instead of spawning external interpreters, the https.net server uses compiled C# assemblies (index.dll) that are loaded directly into server memory and automatically hot-reloaded whenever the file is updated on disk. The source code of the sample index.cs assembly (with built-in standalone console debugging) is provided in the NET10 folder of the repository. This does not apply to .prg scripts, which use a pool of foxpro9.Shell COM servers as their background handler.  

By default, the https.net server executes dynamic scripts written in C# (via .dll assemblies invoked by URL with the .cs extension or without an extension) and Visual FoxPro (.prg). The base name of the assembly container is configured server-wide via the -i parameter (defaulting to index.html / index.dll), defining a unified entry point across all folders and domains.  

The "-c filename.pfx" parameter specifies the name of the file containing your site's certificate. You can obtain such a file for free, for example, using the wacs.exe console program from the official website win-acme.com. To obtain a certificate for a second-level domain and all its third-level subdomains, you must specify two hosts in the wacs.exe responses, for example,  and *.. In this case, you will need to confirm twice (for each host separately) that you are the owner/administrator of these hosts using DNS-1. If confirmation is successful, you will receive a single certificate file for both hosts with encryption keys. The https.net server monitors the certificate file for changes. If the certificate changes, https.net will automatically update it without interrupting service.  

The https.net server can update dynamic IPv6 in Cloudflare's AAAA DNS records. To do this, specify the -cloudflare-enc parameter, followed by an encrypted token with read access to the zone list and edit DNS records. The token is encrypted using the protect.net.exe console utility. The utility's parameter specifies the string to be encrypted. The encryption key is tied to the Windows 10/11 operating system. If the operating system is reinstalled, decryption will not occur, nor will the dynamic IPv6 update be performed.  

Prg scripts are processed using COM technology and the included FoxPro9.exe repeater (32-bit), not CGI. COM objects are created as client requests are processed. If a Prg error occurs, a description of the error is returned to the script in the ERROR_MESS variable. Below are examples of a test C# (.cs) script, a Prg file, and the output from the test. Also included is the output from a similar Prg file, but with an error (the last line break ";" is missing). There is no need to worry about memory leaks in the FoxPro9.exe process; in case of significant leaks, the https.net server will soft-restart FoxPro9.exe. The repeater compiles prg files whenever a prg file is modified or the corresponding fxp bytecode is missing.
```PowerShell
PS D:\> D:\work\httpd\https.net.exe /?
Multithreaded https.net server version 2.6.3, (C) a.kornienko.ru November 2026.

USAGE:
    https.net [Parameter1 Value1] [Parameter2 Value2] ...
    https.net /regserver              Starting the server when the computer is turned on.
    https.net /unregserver            Deleting the server startup task.

    If necessary, Parameter and Value pairs are specified. If the value is text and contains
    spaces, then it must be enclosed in quotation marks. You can also specify the parameters
    string in the "https.net.xml" file in the <Arguments></Arguments> section.

Parameters:                                                                  Values:
     -d      Folder containing the domains.                                      ../www/
     -i      Main document in the folder. Its base name (before the dot) is     index.html
             also used for the C# script assembly (.dll, e.g. index.dll).
             Pre-compressed static files of the name.extension.gz type are
             also supported, for example - index.html.gz or library.js.gz etc.
     -c      Name of the file containing the PFX certificate for the TLS 1.3     kornienko.ru.pfx
             protocol. If the path is not specified, the certificate is 
             searched for in the folder where the https.net server is located
             and in the root folder containing the domains.
     -pfx-enc                                                                    
             Encrypted password for the PFX certificate (specified in -c).
             The string must be pre-encrypted using the protect.net.exe.
     -cloudflare-enc                                                             
             Encrypted Cloudflare API token for automatic deployment of AAAA
             DNS records. The string must be pre-encrypted using the
             protect.net.exe.
     -p      Port for https-connection. Format: port[/secondaryPort]. Zero to    8443
             disable this connection.
     -p1     Port for http-connection.  Format: port[/secondaryPort]. Zero to    8880
             disable this connection.
     -b      Size of read/write buffers.                                         131072
     -q      Allowable number of requests in the queue.                          1500
     -q1     Allowed number of requests in the queue per IP.                     32
     -s      Number of requests being processed at the same time. Maximum        500
             value is 32767.
     -s1     Allowed number of simultaneously processed requests per IP.         16
     -w      Allowed time to reserve an open channel for request that did not    5
             started. From 1 to 10 seconds.
     -f      Maximum number of dynamically launched FoxPro9.exe instances.       32
             FoxPro9.exe COMs are created as needed, depending on the number
             of concurrent requests. The maximum value is 32767.
     -f1     The initial number of pre-created FoxPro9.exe COMs.                 2
     -log    Size of the query log in rows. The log consists of two              10000
             interleaved versions https.net.x.log and https.net.y.log. If the
             size is set to less than 80, then the log is not kept.
     -post   Maximum size of the accepted request to transfer to the script      33554432
             file. If it is exceeded, the request is placed in a file,
             the name of which is passed to the script in the environment
             variable POST_FILENAME. Other generated environment variables -
             SERVER_PROTOCOL, SCRIPT_FILENAME, QUERY_STRING, REMOTE_ADDR. If
             the form-... directive is missing from the request data, then
             incoming data stream will be placed entirely in a file. This
             feature can be used to transfer files to the server. In this
             case, the file name is passed in POST_FILENAME.
```
### Общие сведения
Корневая папка для доменов (по умолчанию www) должна содержать папки, соответствующие доменному имени и поддомену запрашиваемого ресурса. Если запрос выглядит как http://a.kornienko.ru:8880 или https://a.kornienko.ru:8443, то в корневой папке для доменов должна быть папка с именем a.kornienko.ru, например: D:/work/www/a.kornienko.ru. Если вам нужно, чтобы эта же папка также открывалась и по другому адресу, то вы должны на эту папку создать соответствующую символическую ссылку, чтобы одна папка была доступна по двум разным путям. Для этого воспользуйтесь командой Windows mklink с ключем /d.  

Число потоков не следут задавать максимально возможным. По умолчанию — 500. Наблюдайте за журналом, в последнем числовом поле в каждой записи отображен номер работающего потока. Со временем вы поймете какое число одновременных потоков у вас используется. Вероятно это значение значительно меньше 500.  

Для максимальной производительности сервер https.net вместо запуска внешних интерпретаторов использует скомпилированные C#-сборки (index.dll), которые загружаются непосредственно в память сервера и автоматически перезагружаются «на лету» при обновлении файла на диске. Исходный код тестовой сборки index.cs (с поддержкой автономной отладки в консоли) приведён в репозитории в папке NET10. Это не относится к скриптам .prg, для которых в качестве фонового обработчика используется пул COM-серверов foxpro9.Shell.   

По умолчанию сервер https.net обрабатывает динамические скрипты на C# (через сборки .dll, вызываемые по URL с расширением .cs или без расширения) и на Visual FoxPro (.prg). При этом имя основного файла-контейнера сборки задаётся на уровне сервера параметром -i (по умолчанию index.html / index.dll), определяя единую точку входа для всех папок и доменов.  

В параметре "-c имя.файла.pfx" указывается имя файла с сертификатом вашего сайта. Получить такой файл бесплатно можно, например, с помощью консольной программы wacs.exe с официального сайта win-acme.com. Для того чтобы получить сертификат на домен второго уровня и все его поддомены третих уровней, в ответах к wacs.exe нужно указать два хоста, например, kornienko.ru и *.kornienko.ru. В этом случае вам нужно будет два раза (на каждый хост отдельно) подтвердить методом DNS-1, что вы владелец/администратор этих хостов. Если подтверждение прошло успешно, то у вас появится единый файл сертификата на оба хоста с ключами шифрования. Сервер https.net следит за изменением файла сертификата. Если сертификат изменился https.net автоматически обновит его не прерывая работу.  

Сервер https.net может обновлять динамический IPv6 в записях AAAA DNS-серверов Cloudflare. Для этого необходимо задать параметр
-cloudflare-enc, после которого указать зашифрованный токен с доступом чтения списка зон и редактирования DNS-записей. Шифрование токена производится с помощью консольной утилиты protect.net.exe. Параметром к утилите задается шифруемая строка.  Ключ шифрования привязан к операционной системе Windows 10/11. Если ОС переустановлена, дешифрация происходить не будет, как не будет производится и обновление динамического IPv6.  

Обработка prg-скриптов происходит с использованием технологии COM и прилагаемого повторителя FoxPro9.exe (32 бит), а не CGI. COM-объекты создаются по мере выполнения запросов от клиентов. В случае ошибки в prg описание этой ошибки возвращается скрипту в переменной ERROR_MESS. Ниже приведены примеры тестового C#-скрипта, файла prg и результат его работы. А также результат работы с аналогичным файлом prg, но с ошибкой (отсутствует разрыв последней строки ";"). Беспокоиться об утечках памяти в процессе FoxPro9.exe не надо, в случае значительных утечек, https.net-сервер мягко перезапускает FoxPro9.exe. Повторитель компилирует prg-файлы при изменении prg-файла или при отсутствии fxp- байткода.
### Пример C# .NET10 скрипта index.cs
```C#
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;

//!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
//!!   ТОЧКА ВХОДА ДЛЯ АВТОНОМНОЙ ОТЛАДКИ (при запуске index.exe)    !!
//!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
string scriptName = args.Length > 0 ?
                    Path.GetFileNameWithoutExtension(args[0]) : "Test";

// Объект переменных окружения:
var debugEnv = new Dictionary<string,
                   string>(StringComparer.OrdinalIgnoreCase) {
    ["Accept-Language"] = "ru-RU,ru;q=0.9",
    ["SERVER_PROTOCOL"] = "HTTP/1.1",
    ["SCRIPT_FILENAME"] = Path.GetFullPath($"{scriptName}.cs"),
    ["POST_FILENAME"] = "",
    ["QUERY_STRING"] = "123",
    ["REMOTE_ADDR"] = "127.0.0.1",
    ["User-Agent"] = "ConsoleDebugger/1.0",
    ["Cookie"] = ""
};

// Стандартный ввод:
Stream debugInput = Console.IsInputRedirected
    ? Console.OpenStandardInput()
    : new MemoryStream(Encoding.UTF8.GetBytes("test_post_data=hello"));

// Находим класс по имени и вызываем его метод EvalAsync
var scriptType = typeof(Program).Assembly.GetTypes()
    .First(t => t.Name.Equals(scriptName, StringComparison.OrdinalIgnoreCase));
var instance = Activator.CreateInstance(scriptType);
var method = scriptType.GetMethod("EvalAsync");
var (status, body) =
    await (Task<(string, byte[])>)method.Invoke(instance, [debugEnv, debugInput]);

// Выводим резальтат на консоль
if(status!=null) Console.WriteLine(status);
if(body!=null) Console.OpenStandardOutput().Write(body);

//!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
//!!  Тест. Вывод переменных окружения.                  24.11.2026  !!
//!!  вызывается по URL .../test.cs?123 или .../test?456             !!
//!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
public class Test {
  public async Task<(string status, byte[] body)> EvalAsync(
               Dictionary<string, string> env, Stream input) {
    using var reader = new StreamReader(input, Encoding.UTF8, leaveOpen: true);
    string getEnv(string key) => env.TryGetValue(key, out var v) ? v : "";
    string STD_INPUT = await reader.ReadToEndAsync();

    string html= $"""
Content-Type: text/html; charset=utf-8

<h1>Привет мир из C# .NET10!</h1>
<h3>Переменные окружения:</h3>
Accept-Language={getEnv("Accept-Language")};<br>
SERVER_PROTOCOL={getEnv("SERVER_PROTOCOL")};<br>
SCRIPT_FILENAME={getEnv("SCRIPT_FILENAME")};<br>
POST_FILENAME={getEnv("POST_FILENAME")};<br>
QUERY_STRING={getEnv("QUERY_STRING")};<br>
REMOTE_ADDR={getEnv("REMOTE_ADDR")};<br>
User-Agent={getEnv("User-Agent")};<br>
Cookie={getEnv("Cookie")};<br>
STD_INPUT={STD_INPUT}.
""";
    // P.S.
    // Также могут быть доступны и многие другие переменные окружения.
    // Названия переменных соответствуют их названиям в заголовках
    // поступившего запроса.

    // Необязательный возврат статуса (null = стандартный "200 OK")
    return (null, Encoding.UTF8.GetBytes(html));
   }
}

//!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
//!!   Проверка POST-запроса.                            26.11.2026  !!
//!!   вызывается по URL .../post.cs или .../post                    !!
//!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
public class Post {
  public async Task<(string status, byte[] body)> EvalAsync(
               Dictionary<string, string> env, Stream input) {
    using var reader = new StreamReader(input, Encoding.UTF8, leaveOpen: true);
    string STD_INPUT = await reader.ReadToEndAsync();
    string DT = DateTime.Now.ToString("ddd MMM dd HH:mm:ss yyyy",
                                      System.Globalization.CultureInfo.InvariantCulture);

    string resp = $"Content-Type: text/plain; charset=utf-8\r\n\r\n{DT} response body: {STD_INPUT}";
    return (null, Encoding.UTF8.GetBytes(resp));
  }
}
```
Примеры онлайн:
- https://a.kornienko.ru:8443/test.cs?lkdlkdlkdlkdlkd
- https://a.kornienko.ru:8443/post.html

The visual result of the C# .NET10 script:
![The visual result of the cs script](docs/pic/photo_2026-11-29_21-05-56.jpg)
### Пример Visual Foxpro скрипта test.prg
```xBase
* * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * *
*  Тест. Вывод переменных окружения.                   версия 26.06.2026  *
* * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * *
  #DEFINE CRLF 0h0D0A
  STD_INPUT= Strconv(env.STD_INPUT,11)

* Параметр charset="windows-1251" означает, что кодировка передаваемого текста -
* "windows-1251".
  env.STD_OUTPUT= 'Content-Type: text/html; charset="windows-1251"' + CRLF + CRLF

  env.STD_OUTPUT= env.STD_OUTPUT + ;
     "<h1>Привет мир из Visual FoxPro!</h1>" + ;
     "<h3>Переменные окружения:</h3>" + ;
     "Accept_Language=" + iif(vartype(env.Accept_Language)="U", ;
                      "",env.Accept_Language) + ";<br>" + CRLF + ;
     "SERVER_PROTOCOL=" + env.SERVER_PROTOCOL + ";<br>" + CRLF + ;
     "SCRIPT_FILENAME=" + env.SCRIPT_FILENAME + ";<br>" + CRLF + ;
     "POST_FILENAME=" + env.POST_FILENAME + ";<br>" + CRLF +;
     "QUERY_STRING=" + env.QUERY_STRING + ";<br>" + CRLF + ;
     "REMOTE_ADDR=" + env.REMOTE_ADDR + ";<br>" + CRLF + ;
     "User_Agent=" + iif(varype(env.User_Agent)="U", ;
                 "",env.User_Agent) + ";<br>" + CRLF + ;
     "STD_INPUT=" + env.STD_INPUT + ";<br>" + CRLF + ;
     "Cookie=" + iif(vartype(env.Cookie)="U",  ;
             "",env.Cookie) + ";<br>" + CRLF +  ;
     "ERROR_CODE=" + tran(env.ERROR_CODE) + ";<br>" + CRLF

  IF env.ERROR_CODE > 0
    env.STD_OUTPUT= env.STD_OUTPUT+ "ERROR_MESS=" + env.ERROR_MESS
  ENDI

* P.S.
* Также могут быть доступны и многие другие переменные окружения.
* Перед использованием таких переменных следует проверять их
* наличие. Названия прочих переменных окружения соответстуют
* названиям заголовков в поступившем запросе.
```
Пример онлайн https://a.kornienko.ru:8443/test.prg?lkdlkdlkdlkdlkd  

The visual result of the prg script:
![The visual result of the prg script](docs/pic/photo_2026-11-29_20-53-21.jpg)

If there is an error in the prg file:
![If there is an error in the prg file](docs/pic/photo_2026-11-29_20-53-10.jpg)
### Входящий поток POST и кодировка
Сервер https.net принимает и передаёт скрипту входящий поток как есть и поэтому кодировка потока не изменяется.
#### Обработчик FoxPro9.exe
Для prg скриптов в качастве стандартного ввода-вывода для FoxPro9.exe сервер использует свойство COM STD_INPUT, записывая в него массив байт byte[]. Для VFP это свойство имеет тип Blob. Обычно входящий поток поступает в кодировке UTF-8. Поэтому prg скрипт должен конвертировать эти данные в свою внутреннюю системную кодировку. В VFP для этого есть удобная функция Strconv(). Чтобы конвертировать весь входящий поток POST из UTF-8 используется обращение `STD_INPUT=Strconv(env.STD_INPUT,11)`. Если у вас в данных POST не ожидаются буквы национальных алфавитов, а только цифры, буквы английского алфавита и стандартные знаки, то конвертировать входящий поток не обязательно.  

В VFP со временем происходит утечка памяти. Поэтому очень важно по окончании работы prg делать очистку всех, созданных вами, объектов.  
##### Очистка VFP после окончания работы prg скрипта
После окончания работы prg скрипта FoxPro9.exe выполняет комады:
```xBase
CLEAR EVENTS        && Остановка очередей событий
CLOSE DATABASES ALL && Безопасное закрытие таблиц и сброс буферов данных
CLOSE ALL           && Закрытие низкоуровневых файлов и текстовых потоков
CLEAR PROGRAM       && Очистка кэша скомпилированных prg из памяти
CLEAR MEMORY        && Очистка локальной памяти без повреждения свойств класса
```
Однако вместо этих команд вы можете использовать свой вариант очистки, создав файл VFPclear.prg в папке с файлом FoxPro9.exe. Важно, чтобы вы не забыли добавить в этот файл указанные выше команды, в противном случае FoxPro9 может работать не стабильно.  
#### Передача входящего потока в файл
Сервер https.net воспринимает поток POST, если он присутствует, в двух вариантах — как стандартный ввод или как принимаемый произвольный файл, в зависимости от заголовка "Content-Disposition". Если в этом заголовке обнаружен параметр "filename", то весь поток POST помещается в указанный параметром filename файл.
### Исходящий поток и кодировка
Исходящий поток формирует сам скрипт. Этот поток как правило предназначен для обозревателя интернет на стороне клиента. И здесь надо учитывать, что не все обозреватели принимают кодировку по умолчанию UTF-8. Например, обозреватель Edge считает кодировкой по умолчанию национальную кодировку Windows, например, Windows-1251. Поэтому не лишним будет указать необходимую кодировку в заголовке Content-Type в параметре charset, например, `Content-Type: text/plain; charset="utf-8"`. Серверы передают исходящий поток как есть.  
#### Обработчик FoxPro9.exe
Для оброботчика FoxPro9.exe, чтобы формировать строки, содержащие символы национальных алфавитов, в кодировке UTF-8, существует команда `UTFstring=Strconv(VFPstring,9)`.
#### Вставка файла в исходящий поток
Сервер https.net предусматривает скоростной метод вставки содержимого локального файла в исходящий поток. Файл вставляется минуя буферы памяти непосредственно в трафик ответа. Для этого в строке возврата статуса нужно указать параметр filename, например:
```
200 OK; filename=D:/myFolder/myFile.pdf
```
Передаваемый статус будет 200 OK, а в конец ответа в трафик будет добавлено содержимое файла D:/myFolder/myFile.pdf. Если к файлу нужны какие-то сопровождающие заголовки, например Content-Length, то их должен вставить сам скрипт.
### Обсуждение
Задать вопрос или обсудить тему, касающуюся сервера https.net или VFP/VFPA, вы можете в разделе проекта `Issues` > `New issue`.  

### История версий
В папке https.net всегда можно скачать последнюю рабочую версию https.net.exe.  
  
1.0. Январь 2023. Первая версия.  
1.1. Февраль 2023. По рекомендации MS Corp. убраны массивы с динамически изменяющимися размерами в целях уменьшения нагрузки на системный сборщик мусора в ОП. Добавлено кэширование небольших файлов с целью увеличения скорости работы сервера.  
1.2. Апрель 2023. Реализовано сохранение буферов журнала запросов при бездействии сервера в течении 3 с.  
1.3. Май 2023. Исправлена ошибка буферизации при кешировании небольших файлов.  
1.4. Ноябрь 2023. При отсылке результата скрипта теперь не отсылается заголовок длины этого результата и не закрывается блок заголовков в целях соблюдения приемственности известных http-серверов, например такого, как Apache.  
1.5. Январь 2024. Добавлена переменная окружения SCRIPT_FILENAME.  
1.6. Январь 2024. Исправлена ошибка кодировки при скачивании файлов через пользовательские скрипты.  
1.7. Февраль 2024. Устранено исключение, появляющееся при закрытии сервера.  
1.8. Март 2024. Добавлено чтение имени файла из заголовка вида Content-Disposition: attachment; filename="filename.jpg" (Используется при загрузке файлов методом POST).  
1.81. Март 2024. Ужесточена безопасность. Клиент сможет делать запросы к ресурсам только в пределах папки с доменом/поддоменом и только к файлам с разрешенными расширениями. Добавлена возможность использования СУБД MS Foxpro 9/10(Advanced) через COM технологию с расширением скриптов — prg.  
1.82. Март 2024. Убран концевой перевод строки после возвращаемых данных пользовательских скриптов.  
1.83. Март 2024. Добавлено использование кодовой страницы конфигурации СУБД VFP при возвращении результата prg файла.  
1.9. Апрель 2024. Добавлен параметр используемой сервером кодовой страницы -cp для обработки текстовых потоков.  
1.91. Апрель 2024. Добавлено немного больше асинхронности между сессиями.  
1.92. Апрель 2024. Увеличена стабильность существования потоков сессий.  
1.93. Апрель 2024. Заменён класс асинхронного цикла верхнего уровня, порождающего потоки, на класс параллельного выполнения.  
1.94. Апрель 2024. Увеличено число рабочих потоков. Запись в журнал переведена в отдельный поток с меньшим приоритетом.   
1.95. Апрель 2024. Число рабочих потоков увеличено до максимума, до значения, заданного параметром -s. При этом контроль правильности задания этого параметра ложится на пользователя путем анализа журнала, где первые две записи фиксируют время запуска сервера и время инициализации задач.  
2.0-2.1. Май-июнь 2024. Оптимизация кода.  
2.11-2.12. Июнь 2024. Обработка случая разрыва связи с клиентом.  
2.13-2.14. Июнь 2024. Теперь переменная окружения SCRIPT_FILENAME содержит полный путь к скрипту.  
2.15. Июнь 2024. Предусмотрен случай закрытия процесса VFP пользовательским prg.  
2.2. Июль 2024. Оптимизация кода. Добавление разрешения для проверки доменов сервера методом http-1 при получении сертификатов, необходимых для работы через протокол https.   
2.21-2.22. July 2024. The default code page is now taken from the Windows code page data. The help text has been translated into English.  
2.23. July 2024. Synchronization bug.  
2.24. July 2024. Put request bug.  
2.3. August 2024. When sending the script result, the "Content-Type: text/html" header is no longer added in order to maintain the continuity of well-known http servers, such as Apache. Just like when using Apache and others, user now has to generate this header himself.  
2.31. August 2024. Fixed a bug when using the -i command line option. Added automatic substitution of the extension, if it is missing. First, a resource without an extension is perceived as a folder, if such a folder is missing, then default script extension for the script is added, if the file is missing, then the server tries to execute the script with the prg extension, if this file is not found, then the html extension is substituted.    
2.32. August 2024. Added recognition of the POST length limit for different versions of MS VFP and VFPA.  
2.33. August 2024. The HTTP_COOKIE environment variable has been removed, and HTTP_HEADERS has been added.  
2.3.4. August 2024. Fixed VFP COM crash error. The version has been moved from the Debug state to Release.  
2.3.5. August 2024. After finishing the prg script, the "clear prog" command is added.  
2.3.6. August 2024. Message is available for the case of using outdated versions of Windows.  
2.3.7. August 2024. Bug of incorrect processing of command line parameters has been fixed.  
2.3.8. August 2024. Fixed an exception that is likely to occur when a connection is broken.  
2.3.9. August 2024. Caching of small files is now done asynchronously.  
2.3.10. August 2024. Asynchrony of extracting files from the cache has been removed, and asynchrony of transferring files over a socket has been reduced due to errors that occur.  
2.3.11. August 2024. Additional command line parameter control is set.  
2.4. September 2024. Added file name decoding command to download files with names in national Windows encodings. If a critical VFP error occurs when trying to execute the prg script, then now the error message is converted to UTF-8 encoding.  
2.4.1. September 2024. Added the ability to replace the standard set of VFP commands to clean up trash after the script is finished before executing the next script written in prg. The availability of the new set of commands is checked in the sys(2004)+'VFPclear.prg' file. If no such prg is found, then the standard set of commands is executed: clean even, clear prog, clear all, close data all and close all.  
2.4.2. September 2024. The request log contains the number of the task in which it is being processed.  
2.5.0. October 2024. The European encoding has been replaced with UTF-8. After switching the log to another file, all entries in this log are deleted for easy readability.  
2.5.1. October 2024. Now the encoding specified in the charset parameter in the Content-Type header is applied, if it is specified correctly. UTF-8 is used by default.  
2.5.2. October 2024. Fixed a flaw for redirecting to index.html.  
2.5.3. October 2024. Fixed the error of adding a small file to the dictionary.  
2.5.4. October 2024. Caching of small files has been removed due to the lack of effect. Default read/write buffer size has been increased.  
2.5.5-2.6.0. October-November 2024. Fixing the task stack overflow error.  
2.6.1. November 2024. Default values have been changed for more stable server functioning. The SERVER_PROTOCOL environment variable has been added.  
2.6.2-2.6.3. November 2024. Added syntactic control of the query method. The value of the response duration in ms has been added to the log, the symbol "-" when the server refuses to process the request, and some other changes in the log.  
2.6.4. November 2024. Minor corrections. Fixed bug blocking the SSL stream in https.net server.  
2.6.5-2.6.6. November 2024. If the file name with the default extension matches the existing directory name, then the request is now considered for an existing file.  
2.6.7. November 2024. Information about the server version has been added to the log.  
2.6.8. November 2024. Fixed a bug for the API variant.  
2.6.9. November 2024. It is set to cancel the request if the client, having established a connection, does not start sending headers within 10 seconds. Such requests could block the server. If execution error occurs, the message is now sent to the http.net.err.log file.  
2.6.10. November 2024. The logs are switched between each other when one of them is filled up to a set number of lines.  
2.7.0. Added an option to start the server with the command line parameters located in the file.  
3.0.0. January 2025. The appearance of the program has been changed from a console application to a form. The icon has been added to the tray. Now one socket buffer is used to read the request, and the same is used to write the response. The _Screen.STD_IO object has been added to VFP, which is used as standard input/output. The Return operator is now used only in API mode to return the HTTP status code. Double buffering is also used. In fact, one buffer is equal to half of the value specified by the parameters. Double buffering improves server performance.  
3.1.0. February 2025. Code optimization, added deletion of the client's session folder after performing a POST to a file.  
3.1.1. February 2025. Increasing the maximum number of threads and default databases used.  
3.2.0. March 2025. Added launch of vfp instance if user quit it.  
3.2.1. March 2025. Since this version, the VFP.memlib COM server is used to implement streams.  
3.2.2. March 2025. Removed left spaces from header values ​​(after colons) placed in the HTTP_HEADERS variable.  
3.2.3. March 2025. Fixed a bug with desynchronization of the prg result output.  
3.2.4. March 2025. Added protection against DoS-​​attacks. Thanks to the hackers for testing my server sometimes :-)  
3.2.5. March 2025. The client connection time limit is set according to the -w command line parameter.  
3.2.6. March 2025. Fixed bugs in versions 3.2.4 and 3.2.5.  
3.2.7. March 2025. The capacity of the simophore has been reduced by 1 to fix a stack zeroing bug during a DoS-attack.  
3.3.0. April 2025. The capacity of the simophore has been reduced by 2 to fix a stack zeroing bug during a DoS-attack.  
3.3.1. April 2025. Changed default values. Handles stack zeroing exception during DoS-attacks.  
3.3.2. April 2025. Added connection reset in case of DoS-attack.  
3.3.3. April 2025. Added additional control over DoS-attack (only for https). The blocked IP is marked in the log as "--".  
3.3.4. April 2025. Reduced the threshold for blocking DoS-attacks.  
3.3.5. April 2025. Replaced default script handler with Python. Switched to fast start initCGI protocol.  
3.4.0. May 2025. The HTTP_HEADERS environment variable has been removed, and added environment variables for each header in the request with names matching the names of these headers.  
3.4.1. May 2025. Tightened blocking against DoS-attacks.  
3.4.2. May 2025. The blocking against DoS-attacks has been softened so that decent clients are not blocked. The number of simultaneous requests from one client has been increased to 100.  
3.5.0. June 2025. The threshold for DoS-attacks has been slightly weakened. Failed connections are no longer recorded in the log.  
3.6.0. November 2025. Fixed COM VFP.memlib32 loading error when using VFP9. The visual form with parameters is now hidden while the server is running.  
3.7.0-3.7.2. December 2025. Instead of a file with a parameter string, an XML task file is now used, which includes a standard argument string used to launch the server if it is started without parameters. Options for starting the server with the /regserver and /unregserver switches have also been added.  
3.7.3. December 2025. DoS-attack detection mechanism has been changed. Thanks, hackers. Keep up the attacks — it's fun.  
3.7.4. December 2025. Thanks to the hacker for the efficiency. The criteria for DoS-attacks have been tightened.  
3.7.5. December 2025. Small bug in working with XML file.  
3.7.6. December 2025. Added the s1 parameter — the number of allowed threads waiting for a request on a single IP address. Reducing this number protects the server from DoS-attacks.  
3.7.7. December 2025. The parameters string is now insensitive to excessive spaces, tabs, and line breaks. The default values ​​have also been changed. The number of threads is now 100, and the number of pending threads per IP is 3.  
3.7.8 http.net / 1.7.8 https.net. December 2025. Bug with providing help and displaying the parameters string. Now you can use /? or -? or /help or -help or basically anything without spaces less than 10 characters.  
3.7.9 http.net / 1.7.9 https.net. December 2025. Bug in response header "404 Not Found".  
3.8.0 http.net / 1.8.0 https.net. January 2026. Adjusting the DOS-attack threshold. They haven't been around for a while.  
3.8.1 http.net / 1.8.1 https.net. January 2026. Added a fine-tuning parameter, qu1, which affects the blocking of DOS-attacks. Reducing this value to 3 completely blocks all attacks. Such attacks are very effective on an HTTPS-server, as while the HTTP-server skips the queue, the HTTPS-server spends time analyzing the encryption conditions. During this time, such attacks can consume the entire available queue and block server operation.  
3.8.2 http.net / 1.8.2 https.net. February 2026. A socket queue allocation error was fixed, preventing all server threads from being used. Handler launches are now performed asynchronously with header reading, which should also improve server performance.  
3.9.0 http.net / 1.9.0 https.net. April 2026. The maximum handshake time for establishing a TLS connection has been increased from 200 ms to 2000 ms. The default values ​​for q1 and s1 have been increased. Support for certificates encrypted with TLS version 1.3 has been added. VFP processes are now terminated if they execute PRG scripts that last longer than 25 minutes.  
3.9.1 http.net / 1.9.1 https.net. April 2026. Before creating a new COM "VisualFoxPro.Application", added cleaning of the previous COM and calling of the garbage collector.  
3.9.2 http.net / 1.9.2 https.net. April 2026. ATTENTION! Using a certificate with TLS 1.2 encryption is no longer supported; only TLS 1.3 is supported. The maximum number of default databases has been increased to 50.  
2.0.0 https.net. May 2026. Два сервера теперь объеденены в один. По рекомендации ИИ все операции тепенрь полностью асинхронны (почти). Произведен переход на C# .NET10. Сервер стал отдавать запросы заметно быстрее при первом обращении. Теперь скорость загрузки файлов сравнима, как при повторной загрузке из кеша. Добавлен параметр -p1 — это порт для http-соединений. По умолчанию его значение 8080. Если указать значение 0, то http работать не будет, только https. Если отсутствует сертификат или -p 0, то сервер будет принимать только http-соединения. В противном случае будут работать оба протокола — http и https.  
2.0.1 https.net. May 2026. В версии 2.0.0 была допущена ошибка отсутствия асинхронного ожидания вывода статических данных. Ошибка исправлена.  
2.0.2 May 2026. Исправлена ошибка, допущенная в прошлых версиях, не позволяющая динамически создавать новые COM Visual FoxPro. Движок сервера
server.cs практически полностью переписан ИИ google.com. По утверждению ИИ теперь сервер стал действительно очень производительным! Добавлены
параметры f, f1 и n1. Теперь максимальное число процессов CGI и процессов vfp9.exe или vfpa.exe задаётся отдельными параметрами n и f
соответственно. Параметры n1 и f1 задают число процессов запускаемых при старте сервера. Ранее запускалось по одному процессу CGI и VFP. Сейчас по умолчанию n1=2 и f1=2, а максимальное число процессов CGI — 16, максимальное число процессов VFP по умолчанию тоже 16. Разделение этих параметров позаолит также совсем отключить CGI или VFP, установив максимальное число в 0. Теоретически эти значения можно увеличивать до 1000, но это связано с наличием свободной памяти и аппаратной мощности вычислительного оборудования.  
2.0.3 May 2026. Серьезные изменения во всех модулях. Много быстрей стал движок. Кардинально переделан механизм логирования. Произведено тестирование сервера. Высочайшие показатели для слабого ПК с двумя ядрами и 8Гб ОП! Тест на 50000 запросов на 200 сессиях движка:  
D:\work\https.net>bombardier-windows-amd64.exe -c 200 -n 50000 http://localhost:8080/  
Bombarding http://localhost:8080/ with 50000 request(s) using 200 connection(s)  
 50000 / 50000 [===============================================================] 100.00% 1233/s 40s  
Done!  
Statistics        Avg      Stdev        Max  
  Reqs/sec      1239.08     142.80    2429.22  
  Latency      161.35ms     8.54ms   263.03ms  
  HTTP codes:  
    1xx - 0, 2xx - 49999, 3xx - 0, 4xx - 0, 5xx - 0  
    others - 1  
  Errors:  
    dial tcp [::1]:8080: connectex: No connection could be made because the target machine actively refused it. - 1  
  Throughput:     2.22MB/s  
2.1.0 June 2026. Кардинальные изменения. ИИ gooole.com утверждает, что прямой обмен без прослойки VFP.Memlib32/VFP.Memlib
сервер сделает быстрее. Кроме того ИИ рекомендует не использовать в качестве движка сам VisualFoxPro.Application, а построить
легковесный COM-повторитель prg, использующий библиотеки Runtime. Поэтому, к сожалению, эта версия будет не совместима с предыдущей по переменным окружения. Выше заменён пример доступа к переменным окружения. Теперь вы можете не использовать VFP.Memlib32/VFP.Memlib, данные будут помещаться на COM, который одновременно является повторителем команд и функций Visual Foxpro. Текст повторителя и библиотеки Runtime опубликованы. Также прилагаются командные файлы регистрации библиотеки-ядра Visual FoxPro и повторителя VFoxPro.exe. Эта архитектура будет более производительная, чем предыдущие версии.  
2.1.1 https.net, 0.0.1 VFoxPro(Engine) June 2026. В связи с тем, что расширение VFPclear.prg ранее располагалось в папке с vfp9.exe/vfpa.exe, а с переходом на Runtime это расширение переехало в эту папку, путь в обоих программах заменён на путь расположения самого VFoxPro.exe.  
2.1.2 June 2026. Исправлены замеченные ошибки. В журнал добавлена информация об обработчике (Python и VFoxPro). Дополнительно к номеру сессии через дробь выводится номер обработчика.  
2.1.3-2.1.5 June 2026. В журнал добавлена информация о типе соединения (http/https) и выровнены колонки. Добавлена поддержка IPv6. Очень значительные исправления от ИИ. ИИ считает, что для сервера необходимо свести к минимуму использование строк типа string. Кроме того ИИ убрал копирование трафика, теперь трафик передается прямо из входного потока. Но не все предложения ИИ оказываются эфективными. Например, в результате рекомендуемого ИИ отказа запуска COM VFoxPro через Task.Run, была весьма сильно потеряна производительность ответов prg-скриптов. Поэтому Task.Run были возвращены на прежнее место. Объем текста сильно возрос. Там где раньше просто складывались несколько строк, теперь присутствует сложная логика с арендой памяти и копированием туда байт-кодов бывших строк. Возможно в будущем эти места можно будет как-то унифицировать и упростить.  
2.2.0 July 2026. Изменения в названии COM, теперь исполняемый файл FoxPro9.exe, а название COM foxpro9.Shell. Добавлен секретный параметр для ультра быстрой отправки файла в ответе, просто в строке со статусом ответа надо добавить параметр filename.  
2.2.1 July 2026. Обеспечена возможность использовать строку со статусом возврата во всех случаях независимо от наличия в запросе расширения.  
2.3.0 August 2026. Внедрено отслеживание изменения сертификата. Если сертификат изменился сервер мягко обновляет соответствующий объект в памяти программы. Также изменился порт по умолчанию на 8880 в связи с его совместимостью на проксирование на сервисе Cloudflare.  
2.3.1 August 2026. Добавлена возможность задавать пароль сертификату. Добавлена возможность обновления IPv6 адреса в записях AAAA на сервисе Cloudflare. Адрес берется из свойств сетевой карты, где работает https.net.  
2.4.0 September 2026. Исправлена не критическая ошибка, имеющая место при отсутствии параметра -cloudflare-enc.  
2.4.1 September 2026. Теперь https.net умеет слушать по одному дополнительному порту на каждом протоколе (https и http).
Номер дополнительного порта задается рядом с основным через "/", например: -p 443/8443.  
2.4.2 September 2026. Для ясности файл index.html в корневой папке для доменов переименован в файл 404.html. Добавлен механизм кеширования файлов класс PhysicalFileProvider. Спасибо ИИ от Google.  
2.4.3 September 2026. Оптимизация движка.  
2.4.4 September 2026. Доработана схема обновления динамического IPv6 на CloudFlare при нестабильной работе протокола v6 через IPv4.  
2.5.0 - 2.5.1 October 2026. Исправлена ошибка шифрования токена/пароля. Заменена утилита шифрования токена/пароля protect.net.exe. Исправлена ошибка соединения при нестабильном IPv4 или IPv6 с сервером api.cloudflare.com.  
2.6.0 November 2026. Вместо Python-скриптов реализован механизм работы со скриптами на C# .NET10.  
2.6.1 November 2026. Теперь prg-скрипты при изменении компилируются на лету благодаря подписки на C#. Повторитель foxpro9.Shell тоже изменен (новая версия 0.0.4). Теперь метод Eval() может принимать логический параметр необходимости компиляции.  
2.6.2 November 2026. Убрано излишнее переключение файлов журнала X и Y. Теперь один файл с логами не переключается на второй файл пока его размер не достигнет примерного значения, заданного аргументами сервера.  
2.6.2 November 2026. Удалены дублирующие подписки на prg-файлы. Изменен Повторитель foxpro9.Shell, версия 0.0.5! Повторитель теперь делит STD_INPUT на чанки. Это полезно, если общий объем POST слишком большой для VFP9/VFPA. Также это снимает нагрузку с сервера. Для этой же цели теперь формирование объекта окружения env происходит полностью на стороне повторителя, за исключением дополнительных чанков env.STD_INPUT1, env.STD_INPUT2 и т.д. Сообщения о возможных ошибках в скриптах теперь выводятся не в тексте, а в html.

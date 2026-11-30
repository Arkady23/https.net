* * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * *
*  Test. Output of environment variables.             version 30.11.2026  *
* * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * *
  #DEFINE CRLF 0h0D0A
  STD_INPUT= Strconv(env.AllPost(),11)

* The charset="windows-1251" parameter specifies that the transmitted text
* encoding is "windows-1251".
  env.STD_OUTPUT= 'Content-Type: text/html; charset="windows-1251"' + CRLF + CRLF

  env.STD_OUTPUT= env.STD_OUTPUT + ;
     "<h1>Привет мир из Visual FoxPro!</h1>" + ;
     "<h3>Переменные окружения:</h3>" + ;
     "User_Agent=" + iif(varType(env.User_Agent)="U", "", env.User_Agent) + ;
                  ";<br>" + CRLF + ;
     "Accept_Language=" + iif(varType(env.Accept_Language)="U", "", ;
                  env.Accept_Language) + ";<br>" + CRLF + ;
     "Cookie=" + iif(varType(env.Cookie)="U", "", env.Cookie) + ;
                  ";<br>" + CRLF + ;
     "SERVER_PROTOCOL=" + env.SERVER_PROTOCOL + ";<br>" + CRLF + ;
     "SCRIPT_FILENAME=" + env.SCRIPT_FILENAME + ";<br>" + CRLF + ;
     "POST_FILENAME=" + env.POST_FILENAME + ";<br>" + CRLF +;
     "QUERY_STRING=" + env.QUERY_STRING + ";<br>" + CRLF + ;
     "REMOTE_ADDR=" + env.REMOTE_ADDR + ";<br>" + CRLF + ;
     "STD_INPUT=" + m.STD_INPUT + ";<br>" + CRLF

* P.S.
* Many other environment variables may also be available.
* You should check for their existence before using them.
* The names of additional environment variables correspond
* to the header names in the incoming request.

RETURN "200 OK"    && If the return status is "200 OK", RETURN
*                     can be omitted.

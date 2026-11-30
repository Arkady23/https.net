* * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * *
*  POST request test.                                 version 30.11.2026  *
* * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * *
  #DEFINE CRLF 0h0D0A
  SET DATE TO BRITISH

  env.STD_OUTPUT= "Content-Type: text/html" + CRLF + CRLF + ;
      TRAN(DATETIME()) + " POST via PRG: " + env.AllPost()

*RETURN "200 OK"    && If the return status is "200 OK", RETURN
*                   && can be omitted.

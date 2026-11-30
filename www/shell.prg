*!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
*!!  Data exchange between https.net server and scripts via  !!
*!!  COM EXE repeater                                        !!
*!!  Authors: A.Kornienko & AI Collaborator      29.11.2026  !!
*!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!

*  COM Wrapper for Visual FoxPro 9: FoxPro9.Shell (C)
* =============================================================
* 1. The C# server maintains an isolated pool of VFoxPro.exe
*    (32-bit) processes.
* 2. Environment variables and POST data are passed without
*    memory duplication via a single global pointer env.
* 3. The DO() method executes external .prg scripts with
*    path isolation.
* 4. After each request, the clearPRG() method performs targeted
*    resource cleanup (CLOSE/CLEAR) and monitors the SYS(1001)
*    memory pool.
* 5. If a script hangs, the C# server performs a hard kill
*    by PID.

DEFINE CLASS Shell AS Custom OLEPUBLIC
  * --- COM wrapper working properties ---
  STD_INPUT = ""
  STD_OUTPUT = ""
  ERROR_MESS = ""
  ERROR_CODE = 0
  ProcessID = 0
  CHUNK_COUNT = 0
    
  * Store initial (maximum) available pool memory size
  * and full path to the allowed garbage cleanup program
  PROTECTED InitialAvailablePool, VFPclear

  PROCEDURE Init
    * Set default environment settings
    THIS.SetDefaultEnvironment()

    =SYS(1104)      && Purge memory buffers
    THIS.InitialAvailablePool = VAL(SYS(1001))
    THIS.VFPclear = ADDBS(JUSTPATH(_VFP.ServerName)) + "VFPclear.prg"
    THIS.ProcessID = _VFP.ProcessId
  ENDPROC

  * Append data chunk to STD_INPUT
  PROCEDURE STD_INPUTADD(n, Value)
    THIS.AddProperty("STD_INPUT"+TRAN(m.n), m.Value)
    THIS.CHUNK_COUNT = m.n
  ENDPROC

  PROCEDURE SetVar(VarName, Value)
    THIS.AddProperty(m.VarName, m.Value)
  ENDPROC

  * Method to execute .prg scripts
  FUNCTION DO(res, aEnv)
    EXTERNAL ARRAY aEnv
    LOCAL i, cPath, l, prg, n, ret, heads[1]
    PUBLIC env

    THIS.STD_INPUT = aEnv[7]
    THIS.AddProperty("REMOTE_ADDR", aEnv[1])
    THIS.AddProperty("QUERY_STRING", aEnv[5])
    THIS.AddProperty("POST_FILENAME", aEnv[6])
    THIS.AddProperty("SERVER_PROTOCOL", aEnv[2])
    THIS.AddProperty("SCRIPT_FILENAME", aEnv[3])
    env = THIS
    l = m.res
    i = rat("/", THIS.SCRIPT_FILENAME)
    prg = subs(THIS.SCRIPT_FILENAME, m.i+1)
    res = JUSTSTEM(m.prg)+"()"

    TRY
      cPath = '"'+LEFT(THIS.SCRIPT_FILENAME, m.i)+'"'
      SET DEFA TO (m.cPath)
      IF m.l      && If C# reported that .prg was modified on disk
        COMPILE (m.prg) NODEBUG
      ENDI
      n = ALINES(heads, aEnv[4], 4, 0h0D, 0h0A)
      FOR i = 1 TO m.n
        THIS.AddProperty(ALLT(CHRTRAN(STREXTRACT(heads[i],"",":"),"-", "_")), ;
                         ALLT(STREXTRACT(heads[i],":"), 0, 0h20))
      ENDFOR
      ret = EVALUATE(m.res)
    CATCH TO oException
      IF oException.ErrorNo = 1 AND NOT m.l
        TRY
          COMPILE (m.prg) NODEBUG
          ret = EVALUATE(m.res)
        CATCH TO oException
          THIS.SetCatchError(m.oException, "DO")
          STORE "" TO THIS.STD_OUTPUT, ret
        ENDTRY
      ELSE
        THIS.SetCatchError(m.oException, "DO")
        STORE "" TO THIS.STD_OUTPUT, ret
      ENDI
    ENDTRY
    DO CASE
    CASE VARTYPE(m.ret) # "C" OR EMPTY(m.ret)
       RETURN THIS.ToBlob()
    CASE EMPTY(THIS.STD_OUTPUT)
       RETURN m.ret
    ENDCASE
    PUBL aRet[2]
    aRet[1] = m.ret
    aRet[2] = THIS.ToBlob()
    RETURN @aRet
  ENDFUNC

  * Method to evaluate expressions
  PROCEDURE Eval(res)
    LOCAL ret

    TRY
      ret = EVALUATE(m.res)
    CATCH TO oException
      THIS.SetCatchError(m.oException, "EVAL")
      STORE "" TO THIS.STD_OUTPUT, ret
    ENDTRY
    IF VARTYPE(m.ret) = "C"
      RETURN CAST(m.ret AS W)
    ENDIF
    RETURN m.ret
  ENDPROC
        
  PROCEDURE clearPRG(isCustomClear)
    LOCAL i, PropCount, PropName, CurrentAvailablePool, Props[1]

    * --- 1. EXTENSION without VFP core cleanup ---
    * If .T. is passed, run custom VFPclear.prg script
    IF m.isCustomClear
      TRY
        DO (THIS.VFPclear)
      CATCH TO oException
        IF oException.ErrorNo = 1
          TRY
            COMPILE (THIS.VFPclear) NODEBUG
            DO (THIS.VFPclear)
          CATCH TO oException
            THIS.SetCatchError(m.oException, "CUSTOM CLEAR")
            THIS.DefaultClear()
          ENDTRY
        ELSE
          THIS.DefaultClear()
        ENDI
      ENDTRY

    * --- 2. SYSTEM CORE CLEANUP (when VFPclear.prg is absent) ---
    ELSE
      THIS.DefaultClear()
    ENDIF

    * --- 3. Restore default environment settings ---
    THIS.SetDefaultEnvironment()

    * --- 4. SYSTEM CLEANUP OF DYNAMIC PROPERTIES ---
    PropCount = AMEMBERS(Props, THIS, 0)
    FOR i = 1 TO m.PropCount
       PropName = Props[m.i]
       IF PEMSTATUS(THIS, m.PropName, 4) AND NOT INLIST(m.PropName, "PROCESSID", ;
              "CHUNK_COUNT", "STD_INPUT", "STD_OUTPUT", "ERROR_MESS", "ERROR_CODE")
          THIS.RemoveProperty(m.PropName)
       ENDIF
    ENDFOR

    * --- 5. CHECK FOR ACCEPTABLE MEMORY LEAK ---
    =SYS(1104) 
    CurrentAvailablePool = VAL(SYS(1001))
    IF m.CurrentAvailablePool < (THIS.InitialAvailablePool * 0.5)
       RETURN .T.  
    ENDIF
    RETURN .F.
  ENDPROC

  * Merge all POST request chunks into a single Blob
  FUNCTION AllPost()
    LOCAL i, cRes
    IF EMPTY(THIS.CHUNK_COUNT)
      RETURN THIS.STD_INPUT
    ENDIF
    cRes = THIS.STD_INPUT
    FOR i = 1 TO THIS.CHUNK_COUNT
      cRes = m.cRes + EVALUATE("THIS.STD_INPUT" + TRAN(m.i))
    ENDFOR
    RETURN m.cRes
  ENDFUNC

  * Internal method to restore default settings
  PROTECTED PROCEDURE SetDefaultEnvironment
    =SYS(2335,0)    && Confirm unattended server mode
    =SYS(3101,0)    && Disable COM automatic code page conversion
    
    * Basic safe system settings
    SET NEAR ON
    SET TALK OFF
    SET EXACT ON
    SET NOTIFY OFF
    SET CENTURY ON
    SET DELETED ON
    SET MARK TO '.'
    SET HOURS TO 24
    STOR 0 TO THIS.ERROR_CODE, THIS.CHUNK_COUNT
    STOR "" TO THIS.ERROR_MESS, THIS.STD_INPUT, THIS.STD_OUTPUT
  ENDPROC

  PROTECTED PROCEDURE DefaultClear
    TRY
      CLEAR EVENTS        && Stop event loops
      CLOSE DATABASES ALL && Safely close tables and flush data buffers
      CLOSE ALL           && Close low-level files and text streams
      CLEAR PROGRAM       && Clear compiled .prg cache from memory
      CLEAR MEMORY        && Clear local memory without damaging class properties
    CATCH
    ENDTRY
  ENDPROC

  PROTECTED FUNCTION ToBlob
    RETURN CAST(THIS.STD_OUTPUT AS W)
  ENDFUNC

  * Internal method for centralized TRY-CATCH exception logging
  PROTECTED PROCEDURE SetCatchError(oException, ContextText)
    THIS.ERROR_CODE = oException.ErrorNo
    THIS.ERROR_MESS = CAST(STRCONV(m.ContextText + " ERROR: " + oException.Message + ;
                      " (Code: " + TRAN(oException.ErrorNo) + ")" + ;
                      " in " + ALLTRIM(oException.Procedure) + ;
                      " Line: " + TRAN(oException.LineNo),9) AS W)
  ENDPROC
ENDDEFINE

@echo off
rem Compila sin Visual Studio ni NuGet, usando el csc.exe que ya trae Windows (.NET Framework 4.x).
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist bin mkdir bin

"%CSC%" /nologo /target:winexe /codepage:65001 /optimize+ /debug- /platform:anycpu /out:bin\RiotPathRepair.exe /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /win32icon:RiotPathRepair\Assets\app.ico /resource:RiotPathRepair\Assets\app.ico,RiotPathRepair.app.ico /recurse:RiotPathRepair\*.cs
if errorlevel 1 (
  echo.
  echo COMPILACION FALLIDA
) else (
  for %%F in (bin\RiotPathRepair.exe) do echo.& echo COMPILACION OK - %%~zF bytes
)
pause

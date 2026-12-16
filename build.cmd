@echo off
setlocal
cd /d "%~dp0"
set "compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
for /r "%SystemRoot%\Microsoft.NET\assembly\GAC_MSIL\System.Speech" %%f in (System.Speech.dll) do if exist "%%f" set "speech=%%f"
if not defined speech exit /b 2
"%compiler%" /nologo /utf8output /codepage:65001 /target:winexe /out:GlideDesk.exe /r:"%speech%" /r:System.Net.Http.dll /r:System.Web.Extensions.dll Desktop.cs Bar.cs Planner.cs Tests.cs
if errorlevel 1 exit /b 1
if /i "%1"=="test" (
 start "" /wait GlideDesk.exe --test
 if errorlevel 1 exit /b 1
 echo Offline tests passed
)

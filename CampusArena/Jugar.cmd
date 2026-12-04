@echo off
setlocal
cd /d "%~dp0"
set "compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%compiler%" (
  echo Abre CampusArena.sln con Visual Studio y ejecuta el proyecto con F5.
  pause
  exit /b 1
)
if not exist bin mkdir bin
"%compiler%" /nologo /target:winexe /out:bin\CampusArena.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll Juego.cs Materias.cs Escenario.cs
if errorlevel 1 (
  pause
  exit /b 1
)
start "" "bin\CampusArena.exe"

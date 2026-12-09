@echo off
rem ====== ЄДИНИЙ ФАЙЛ ДЛЯ ЗАПУСКУ ======
rem Тиснеш цей файл один раз: вмикає автозапуск при вмиканні Windows
rem і одразу запускає вікно "Почати запис".
setlocal
set "HERE=%~dp0"

rem автозапуск при вмиканні Windows
set "OUT=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\recorder_autostart.vbs"
> "%OUT%" echo CreateObject("WScript.Shell").Run "powershell -NoProfile -ExecutionPolicy Bypass -File ""%HERE%recorder_tray.ps1""",0,False

rem запустити зараз (з'явиться вікно "Почати запис")
start "" wscript "%HERE%start_tray.vbs"

echo.
echo Gotovo! Avtozapusk uvimkneno i vikno "Pochaty zapys" zaraz vidkryyetsya.
echo Vymknuty avtozapusk: Win+R -^> shell:startup -^> vydaly recorder_autostart.vbs
echo.
pause

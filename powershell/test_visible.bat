@echo off
echo Zapuskayu recorder_tray.ps1 u VYDYMOMU rezhymi...
echo Yakshcho z'yavytsya vikno "Pochaty zapys" - znachyt usе OK.
echo Yakshcho vnyzu bude CHERVONYY tekst pomylky - sfotografuy yoho i nadishly meni.
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0recorder_tray.ps1"
echo.
echo ===== kinets. Yakshcho bula pomylka - vona vyshche =====
pause

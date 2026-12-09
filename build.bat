@echo off
rem Local build on Windows: uses the C# compiler that ships with .NET Framework 4.x
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%~dp0dist" mkdir "%~dp0dist"
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:"%~dp0dist\Recorder.exe" /win32icon:"%~dp0assets\recorder.ico" "%~dp0src\Recorder.cs"
if errorlevel 1 (echo BUILD FAILED & pause & exit /b 1)
echo OK: dist\Recorder.exe
pause

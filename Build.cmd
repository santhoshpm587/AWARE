@echo off
cd /d "%~dp0"
setlocal
set "output=Release"
if "%~1"=="--test-build" set "output=Tests"
if not exist "%output%" mkdir "%output%"
set "fx=%windir%\Microsoft.NET\Framework64\v4.0.30319"
"%fx%\csc.exe" /nologo /optimize+ /target:winexe /platform:x64 /win32manifest:Aware.manifest /out:"%output%\Aware.exe" /lib:"%fx%\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll /main:Aware *.cs

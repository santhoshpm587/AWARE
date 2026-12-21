@echo off
setlocal
cd /d "%~dp0.."
call Build.cmd --test-build || exit /b 1
set "compiler=%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "refs=/lib:%windir%\Microsoft.NET\Framework64\v4.0.30319\WPF /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll"
"%compiler%" /nologo /platform:x64 /out:Tests\CoreTests.exe Core.cs Report.cs Disk.cs Tests\CoreTests.cs || exit /b 1
Tests\CoreTests.exe %1 || exit /b 1
"%compiler%" /nologo /platform:x64 /define:LOGIC /out:Tests\CalendarTests.exe Deadline.cs Disk.cs Tests\CalendarTests.cs || exit /b 1
Tests\CalendarTests.exe || exit /b 1
for %%i in (Visual ShellTests) do (
 "%compiler%" /nologo /platform:x64 %refs% /out:Tests\%%i.exe /main:%%i *.cs Tests\%%i.cs || exit /b 1
 Tests\%%i.exe || exit /b 1
)

"%compiler%" /nologo /platform:x64 %refs% /win32manifest:Aware.manifest /out:Tests\Live.exe /r:Tests\Aware.exe Tests\Live.cs || exit /b 1
Tests\Live.exe

$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Force Release | Out-Null
& "$fx\csc.exe" /nologo /optimize+ /target:winexe /platform:x64 /win32manifest:Aware.manifest /out:Release\Aware.exe /lib:"$fx\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll /main:Aware *.cs
if($LASTEXITCODE){throw "Build failed"}

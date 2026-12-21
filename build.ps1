# Builds bin\ClawdPlay.exe with the C# compiler that ships with Windows (.NET Framework 4).
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force bin | Out-Null
$common = @('/nologo', '/target:winexe', '/codepage:65001', '/optimize+', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Core.dll')

# 1st pass: build, then let the program draw its own icon
& $csc @common '/out:bin\ClawdPlay.exe' ClawdPlay.cs
if ($LASTEXITCODE) { throw 'build failed' }
Start-Process -Wait -FilePath "$PSScriptRoot\bin\ClawdPlay.exe" -ArgumentList '--make-icon', "`"$PSScriptRoot\clawd-play.ico`""

# 2nd pass: build again with the icon embedded
& $csc @common '/out:bin\ClawdPlay.exe' '/win32icon:clawd-play.ico' ClawdPlay.cs
if ($LASTEXITCODE) { throw 'build failed' }
Get-Item bin\ClawdPlay.exe

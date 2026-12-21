# Installs "Clawd とあそぶ" for the current user: copies the exe and adds a Start menu shortcut.
$ErrorActionPreference = 'Stop'
$name = 'Clawd ' + [char]0x3068 + [char]0x3042 + [char]0x305D + [char]0x3076   # "Clawd とあそぶ"
$dest = Join-Path $env:LOCALAPPDATA 'Programs\ClawdPlay'
$exe = Join-Path $dest 'ClawdPlay.exe'

Get-Process ClawdPlay -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'bin\ClawdPlay.exe') $exe -Force
Copy-Item (Join-Path $PSScriptRoot 'uninstall.ps1') (Join-Path $dest 'uninstall.ps1') -Force

$shell = New-Object -ComObject WScript.Shell
$lnk = $shell.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Programs')) "$name.lnk"))
$lnk.TargetPath = $exe
$lnk.WorkingDirectory = $dest
$lnk.IconLocation = "$exe,0"
$lnk.Description = $name
$lnk.Save()

Start-Process $exe
"Installed: $exe"

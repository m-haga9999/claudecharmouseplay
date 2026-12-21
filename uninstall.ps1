# Removes "Clawd とあそぶ": the program, its Start menu shortcut and settings.
$name = 'Clawd ' + [char]0x3068 + [char]0x3042 + [char]0x305D + [char]0x3076   # "Clawd とあそぶ"
Get-Process ClawdPlay -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) "$name.lnk") -ErrorAction SilentlyContinue
Remove-Item (Join-Path $env:LOCALAPPDATA 'ClawdPlay') -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $env:LOCALAPPDATA 'Programs\ClawdPlay') -Recurse -Force -ErrorAction SilentlyContinue
"Uninstalled"

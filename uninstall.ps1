$ErrorActionPreference = 'SilentlyContinue'
$dest = Join-Path $env:LOCALAPPDATA 'lsle'
$old = Join-Path $env:LOCALAPPDATA 'DeepSeekIsland'

Get-Process lsle, DeepSeekIsland | Stop-Process -Force
Start-Sleep -Milliseconds 400

$startup = [Environment]::GetFolderPath('Startup')
$programs = [Environment]::GetFolderPath('Programs')
Remove-Item (Join-Path $startup 'DeepSeek Island.lnk') -Force
Remove-Item (Join-Path $startup 'Isle岛.lnk') -Force
Remove-Item (Join-Path $startup 'lsle岛.lnk') -Force
Remove-Item (Join-Path $programs 'DeepSeek 灵动岛.lnk') -Force
Remove-Item (Join-Path $programs 'Isle岛.lnk') -Force
Remove-Item (Join-Path $programs 'lsle岛.lnk') -Force
Remove-Item $dest -Recurse -Force
Remove-Item $old -Recurse -Force

Write-Host "lsle岛已卸载。" -ForegroundColor Green
